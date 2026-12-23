using Dalamud.Plugin.Services;

namespace EnCounter;

public sealed record ChangelogEntry(string Version, string Date)
{
    public IReadOnlyList<LocText> Infos { get; init; } = [];
    public IReadOnlyList<LocText> Features { get; init; } = [];
    public IReadOnlyList<LocText> Changes { get; init; } = [];
    public IReadOnlyList<LocText> Fixes { get; init; } = [];
}

public sealed record WelcomeContent(
    string Name,
    string Version,
    LocText Purpose,
    IReadOnlyList<LocText> Steps,
    Action<float> DrawSettings);

public enum WelcomeAction
{
    None,
    ShowWelcome,
    ShowChangelog,
}

public static class WelcomeRules
{
    public static WelcomeAction Decide(bool configExists, string? seenVersion, string runningVersion)
    {
        if (!configExists)
            return WelcomeAction.ShowWelcome;

        if (!TryParse(runningVersion, out var running))
            return WelcomeAction.None;

        if (!TryParse(seenVersion, out var seen))
            return WelcomeAction.ShowChangelog;

        return seen < running ? WelcomeAction.ShowChangelog : WelcomeAction.None;
    }

    public static string? Baseline(bool configExists, string? seenVersion, string runningVersion) =>
        configExists ? seenVersion : runningVersion;

    public static bool IsNew(string entryVersion, string? baseline, string runningVersion)
    {
        if (!TryParse(entryVersion, out var entry))
            return false;

        if (!TryParse(baseline, out var from))
            return TryParse(runningVersion, out var running) && entry == running;

        return entry > from;
    }

    public static bool TryParse(string? text, out Version version)
    {
        version = new Version();
        if (string.IsNullOrWhiteSpace(text))
            return false;

        var trimmed = text.Trim();
        if (trimmed.StartsWith('v') || trimmed.StartsWith('V'))
            trimmed = trimmed[1..];

        if (!Version.TryParse(trimmed, out var parsed))
            return false;

        version = new Version(parsed.Major, parsed.Minor, Math.Max(parsed.Build, 0), Math.Max(parsed.Revision, 0));
        return true;
    }
}

public sealed class Welcome : IDisposable
{
    private readonly IClientState clientState;
    private readonly string running;
    private readonly Action<string> saveSeen;
    private Action? open;

    public Welcome(IClientState clientState, string runningVersion, bool configExists, string? seenVersion, Action<string> saveSeen)
    {
        this.clientState = clientState;
        running = runningVersion;
        this.saveSeen = saveSeen;
        Pending = WelcomeRules.Decide(configExists, seenVersion, runningVersion);
        Baseline = WelcomeRules.Baseline(configExists, seenVersion, runningVersion);
    }

    public WelcomeAction Pending { get; private set; }

    public string? Baseline { get; }

    public bool IsNew(string entryVersion) => WelcomeRules.IsNew(entryVersion, Baseline, running);

    public void Start(Action openWelcome, Action openChangelog)
    {
        if (Pending == WelcomeAction.None)
            return;

        open = Pending == WelcomeAction.ShowWelcome ? openWelcome : openChangelog;
        if (clientState.IsLoggedIn)
            Show();
        else
            clientState.Login += Show;
    }

    private void Show()
    {
        clientState.Login -= Show;
        if (Pending == WelcomeAction.None)
            return;

        Pending = WelcomeAction.None;
        open?.Invoke();
        saveSeen(running);
    }

    public void Dispose() => clientState.Login -= Show;
}
