namespace EnCounter.Core;

public sealed record InstalledPlugin(string InternalName, string? Origin, bool IsDev);

public sealed record RepoMoveStatus(bool Needed, bool CanRemoveOld, IReadOnlyList<string> Waiting, IReadOnlyList<string> NotOffered);

public static class RepoMove
{
    // offered ist null, solange Dalamud die neue Repo nicht geladen hat.
    public static RepoMoveStatus Evaluate(string oldUrl, string newUrl, IReadOnlyCollection<string> entries,
        IReadOnlyCollection<string>? offered, IEnumerable<InstalledPlugin> installed)
    {
        if (newUrl.Length == 0)
            return new(false, false, [], []);

        var hasOld = entries.Any(e => SameUrl(e, oldUrl));
        var hasNew = entries.Any(e => SameUrl(e, newUrl));
        var waiting = installed.Where(p => !p.IsDev && SameUrl(p.Origin, oldUrl)).Select(p => p.InternalName).ToList();
        var notOffered = offered is null ? [] : waiting.Where(name => !offered.Contains(name)).ToList();

        return new(
            hasOld || waiting.Count > 0,
            hasOld && hasNew && offered is not null && waiting.Count == 0,
            waiting,
            notOffered);
    }

    public static bool SameUrl(string? a, string? b) =>
        a is not null && b is not null
        && string.Equals(a.Trim().TrimEnd('/'), b.Trim().TrimEnd('/'), StringComparison.OrdinalIgnoreCase);
}
