using System.Reflection;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ECommons.Reflection;

namespace EnCounter;

public enum DependencyKind
{
    Required,
    AnyOf,
    Conflict,
}

public sealed record Dependency(
    string DisplayName,
    string InternalName,
    LocText Purpose,
    string Website,
    string[] Repositories);

public sealed record DependencyGroup(LocText Title, DependencyKind Kind, IReadOnlyList<Dependency> Items);

public enum InstallState { Missing, Installed, Loaded }

public sealed class InstallException(LocText text) : Exception(text.En)
{
    public LocText Text { get; } = text;
}

// Greift per Reflection in Dalamud-Interna und kann nach Dalamud-Updates brechen.
public sealed class Dependencies(IDalamudPluginInterface pluginInterface, IPluginLog log, IReadOnlyList<DependencyGroup> groups)
{
    public const string MainRepository = "https://kamori.goats.dev/Plugin/PluginMaster";

    public IReadOnlyList<DependencyGroup> Groups { get; } = groups;

    private readonly System.Collections.Concurrent.ConcurrentDictionary<string, bool> installing = new();

    public System.Collections.Concurrent.ConcurrentDictionary<string, LocText> Messages { get; } = new();

    public bool IsInstalling(Dependency dependency) => installing.ContainsKey(dependency.InternalName);

    public (InstallState State, string? Version) StateOf(Dependency dependency)
    {
        var plugin = pluginInterface.InstalledPlugins
            .FirstOrDefault(p => string.Equals(p.InternalName, dependency.InternalName, StringComparison.OrdinalIgnoreCase));

        if (plugin is null)
            return (InstallState.Missing, null);

        return (plugin.IsLoaded ? InstallState.Loaded : InstallState.Installed, plugin.Version.ToString());
    }

    public void Install(Dependency dependency)
    {
        if (StateOf(dependency).State == InstallState.Installed)
        {
            pluginInterface.OpenPluginInstallerTo(Dalamud.Interface.PluginInstallerOpenKind.InstalledPlugins, dependency.DisplayName);
            return;
        }

        if (dependency.Repositories.Length == 0 || !installing.TryAdd(dependency.InternalName, true))
            return;

        Messages[dependency.InternalName] = new("Installing…", "Installiere…");
        _ = InstallAsync(dependency);
    }

    private async Task InstallAsync(Dependency dependency)
    {
        try
        {
            var loaded = await InstallFromRepositoryAsync(dependency).ConfigureAwait(false);
            Messages[dependency.InternalName] = loaded
                ? new("Installed.", "Installiert.")
                : new("Installed, but not loaded. Check the plugin installer.", "Installiert, aber nicht geladen. Prüfe den Plugin-Installer.");
            log.Information("{Plugin} installiert, geladen: {Loaded}.", dependency.DisplayName, loaded);
        }
        catch (Exception e)
        {
            var baseException = e.GetBaseException();
            var reason = baseException is InstallException known ? known.Text : new LocText(baseException.Message, baseException.Message);
            Messages[dependency.InternalName] = new($"Couldn't install: {reason.En}", $"Installieren fehlgeschlagen: {reason.De}");
            log.Error(e, "Installieren von {Plugin} fehlgeschlagen.", dependency.DisplayName);
        }
        finally
        {
            installing.TryRemove(dependency.InternalName, out _);
        }
    }

    private static async Task<bool> InstallFromRepositoryAsync(Dependency dependency)
    {
        var repoUrl = dependency.Repositories.FirstOrDefault(r => r == MainRepository || DalamudReflector.HasRepo(r)) ?? dependency.Repositories[0];

        var manifests = await DalamudReflector.GetPluginMaster(repoUrl).ConfigureAwait(false);
        if (manifests is null || manifests.Count == 0)
            throw new InstallException(new($"No plugins found in {repoUrl}.", $"Keine Plugins in {repoUrl} gefunden."));

        var manifest = manifests.FirstOrDefault(m => string.Equals((string)m.GetFoP("InternalName"), dependency.InternalName, StringComparison.Ordinal))
            ?? throw new InstallException(new($"{dependency.DisplayName} isn't listed in {repoUrl}.", $"{dependency.DisplayName} steht nicht in {repoUrl}."));

        // Das Haupt-Repository ist fest eingebaut und würde als Fremd-Repository doppelt geführt.
        if (repoUrl != MainRepository && !DalamudReflector.HasRepo(repoUrl))
            DalamudReflector.AddRepo(repoUrl, enabled: true);

        DalamudReflector.SaveDalamudConfig();
        DalamudReflector.ReloadPluginMasters();

        var pluginManager = DalamudReflector.GetPluginManager();
        var install = pluginManager.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public)
            .Where(m => m.Name == "InstallPluginAsync")
            .OrderBy(m => m.GetParameters().Length)
            .FirstOrDefault()
            ?? throw new InstallException(new("Dalamud's PluginManager.InstallPluginAsync wasn't found.", "Dalamuds PluginManager.InstallPluginAsync wurde nicht gefunden."));

        if (install.Invoke(pluginManager, BindArguments(install, manifest)) is not Task task)
            throw new InstallException(new("InstallPluginAsync didn't return a task.", "InstallPluginAsync hat keinen Task geliefert."));

        await task.ConfigureAwait(false);
        var result = task.GetFoP("Result");
        return result is not null && (bool)result.GetFoP("IsLoaded");
    }

    private static object?[] BindArguments(MethodInfo method, object manifest) =>
        [.. method.GetParameters().Select(p => p.Name switch
        {
            "repoManifest" => manifest,
            "useTesting" => false,
            "reason" => Dalamud.Plugin.PluginLoadReason.Installer,
            _ => p.HasDefaultValue ? p.DefaultValue : p.ParameterType.IsValueType ? Activator.CreateInstance(p.ParameterType) : null,
        })];
}
