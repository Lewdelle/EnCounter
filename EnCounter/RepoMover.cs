using System.Collections;
using System.Reflection;
using Dalamud.Plugin.Services;
using ECommons.Reflection;
using EnCounter.Core;

namespace EnCounter;

// Greift wie Dependencies per Reflection in Dalamud-Interna und kann nach Dalamud-Updates brechen.
public sealed class RepoMover(IPluginLog log)
{
    private const string OldUrl = "https://raw.githubusercontent.com/Enjuchan/EnjuPlugins/main/repo.json";

    private const string NewUrl = "https://raw.githubusercontent.com/Lewdelle/LewdellePlugins/main/repo.json";

    private const BindingFlags Members = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;

    private volatile bool busy;

    public bool Busy => busy;

    public LocText? Error { get; private set; }

    public RepoMoveStatus Status { get; private set; } = new(false, false, [], []);

    public void Refresh()
    {
        if (busy)
            return;

        try
        {
            Status = Read();
        }
        catch (Exception e)
        {
            Fail(e);
        }
    }

    public void MoveToNew() => Run(async () =>
    {
        EnableNewEntry();
        await ReloadAsync().ConfigureAwait(false);

        var offered = Offered() ?? throw new InstallException(new(
            "The new repository couldn't be loaded. Check your connection and try again.",
            "Die neue Repo konnte nicht geladen werden. Prüfe deine Verbindung und versuch es noch einmal."));

        foreach (var plugin in LocalPlugins())
        {
            var manifest = plugin.GetFoP("manifest");
            if (IsDev(plugin) || !RepoMove.SameUrl(Origin(manifest), OldUrl) || !offered.Contains(NameOf(manifest)))
                continue;

            manifest.SetFoP("InstalledFromUrl", NewUrl);
            Method(plugin, "SaveManifest").Invoke(plugin, ["repository moved"]);
        }

        // Erst jetzt gehören die Plugins zur neuen Repo, deshalb die Updates neu ermitteln.
        await ReloadAsync().ConfigureAwait(false);
    });

    public void RemoveOld() => Run(async () =>
    {
        if (!Read().CanRemoveOld)
            return;

        var entries = Entries();
        foreach (var entry in entries.Cast<object>().Where(e => RepoMove.SameUrl(UrlOf(e), OldUrl)).ToList())
            entries.Remove(entry);

        DalamudReflector.SaveDalamudConfig();
        await ReloadAsync().ConfigureAwait(false);
    });

    private void Run(Func<Task> action)
    {
        if (busy)
            return;

        busy = true;
        Error = null;
        _ = Task.Run(async () =>
        {
            try
            {
                await action().ConfigureAwait(false);
                Status = Read();
            }
            catch (Exception e)
            {
                Fail(e);
            }
            finally
            {
                busy = false;
            }
        });
    }

    private void Fail(Exception e)
    {
        var cause = e.GetBaseException();
        Error = cause is InstallException known ? known.Text : new LocText(cause.Message, cause.Message);
        log.Error(e, "Umzug auf die neue Repo fehlgeschlagen.");
    }

    private static RepoMoveStatus Read() => RepoMove.Evaluate(
        OldUrl,
        NewUrl,
        Entries().Cast<object>().Select(UrlOf).ToList(),
        Offered(),
        LocalPlugins().Select(p =>
        {
            var manifest = p.GetFoP("manifest");
            return new InstalledPlugin(NameOf(manifest), Origin(manifest), IsDev(p));
        }));

    private static void EnableNewEntry()
    {
        if (!DalamudReflector.HasRepo(NewUrl))
            DalamudReflector.AddRepo(NewUrl, enabled: true);

        foreach (var entry in Entries().Cast<object>().Where(e => RepoMove.SameUrl(UrlOf(e), NewUrl)))
            entry.SetFoP("IsEnabled", true);

        DalamudReflector.SaveDalamudConfig();
    }

    private static HashSet<string>? Offered()
    {
        var repo = ((IEnumerable)DalamudReflector.GetPluginManager().GetFoP("Repos")).Cast<object>()
            .FirstOrDefault(r => RepoMove.SameUrl((string)r.GetFoP("PluginMasterUrl"), NewUrl));

        if (repo is null || repo.GetFoP("State").ToString() != "Success" || repo.GetFoP("PluginMaster") is not IEnumerable master)
            return null;

        return master.Cast<object>().Select(NameOf).ToHashSet();
    }

    private static async Task ReloadAsync()
    {
        var manager = DalamudReflector.GetPluginManager();
        if (Method(manager, "SetPluginReposFromConfigAsync").Invoke(manager, [true]) is Task task)
            await task.ConfigureAwait(false);
    }

    private static MethodInfo Method(object target, string name)
    {
        for (var type = target.GetType(); type is not null; type = type.BaseType)
        {
            if (type.GetMethod(name, Members | BindingFlags.DeclaredOnly) is { } method)
                return method;
        }

        throw new MissingMethodException(target.GetType().Name, name);
    }

    private static IList Entries() =>
        (IList)DalamudReflector.GetService("Dalamud.Configuration.Internal.DalamudConfiguration").GetFoP("ThirdRepoList");

    private static List<object> LocalPlugins() =>
        ((IEnumerable)DalamudReflector.GetPluginManager().GetFoP("InstalledPlugins")).Cast<object>().ToList();

    private static string UrlOf(object entry) => (string?)entry.GetFoP("Url") ?? string.Empty;

    private static string NameOf(object manifest) => (string)manifest.GetFoP("InternalName");

    private static string? Origin(object manifest) => (string?)manifest.GetFoP("InstalledFromUrl");

    private static bool IsDev(object plugin) => (bool)plugin.GetFoP("IsDev");
}
