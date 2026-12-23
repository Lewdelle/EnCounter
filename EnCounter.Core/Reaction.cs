namespace EnCounter.Core;

public enum ReactionEmote { Same, Custom }

public enum ReactionTarget { Person, None }

public sealed record PendingReaction(
    string RuleId,
    uint EntityId,
    string Name,
    uint WorldId,
    uint EmoteId,
    ReactionTarget Target,
    DateTime Due);

public sealed class ReactionScheduler
{
    public const int DefaultCooldownSeconds = 60;
    // Unter 10 Sekunden könnten sich zwei Nutzer endlos gegenseitig antworten.
    public const int MinCooldownSeconds = 10;
    public const int MaxCooldownSeconds = 600;
    public const int MinDelayMs = 1000;
    public const int MaxDelayMs = 2000;

    public static readonly TimeSpan GlobalPause = TimeSpan.FromSeconds(5);

    private readonly Dictionary<CounterKey, DateTime> blockedUntil = [];
    private DateTime nextAllowed = DateTime.MinValue;
    private PendingReaction? pending;

    public bool IsWaiting => pending is not null;

    public static Rule? Pick(IEnumerable<Rule> matching) =>
        RulePriority.Winner(matching.Where(r => r.ReactionEnabled && (r.ReactionKind != ReactionEmote.Custom || r.ReactionEmoteIds.Count > 0)), emote: true);

    public PendingReaction? Plan(IEnumerable<Rule> matching, IncomingEvent e, uint entityId, DateTime now, Random random)
    {
        if (e.Outgoing || e.FromSelf || !e.TargetedAtMe ||
            e.Channel is not (ChatChannel.StandardEmote or ChatChannel.CustomEmote))
            return null;

        if (pending is not null || now < nextAllowed || Pick(matching) is not { } rule)
            return null;

        var person = new CounterKey(e.SenderName, e.SenderWorldId);
        if (blockedUntil.TryGetValue(person, out var until) && now < until)
            return null;

        var emoteId = e.EmoteId;
        if (rule.ReactionKind == ReactionEmote.Custom)
            emoteId = rule.ReactionEmoteIds[random.Next(rule.ReactionEmoteIds.Count)];

        var pause = Math.Clamp(rule.ReactionCooldownSeconds, MinCooldownSeconds, MaxCooldownSeconds);
        blockedUntil[person] = now.AddSeconds(pause);
        nextAllowed = now + GlobalPause;

        var due = now.AddMilliseconds(random.Next(MinDelayMs, MaxDelayMs + 1));
        return pending = new PendingReaction(rule.Id, entityId, e.SenderName, e.SenderWorldId, emoteId, rule.ReactionTarget, due);
    }

    // Eine verfallene Reaktion soll die Person nicht für die volle Pause sperren.
    public void Dropped(PendingReaction reaction, DateTime now) =>
        blockedUntil[new CounterKey(reaction.Name, reaction.WorldId)] = now.AddSeconds(MinCooldownSeconds);

    public PendingReaction? TakeDue(DateTime now)
    {
        if (pending is not { } due || now < due.Due)
            return null;

        pending = null;
        return due;
    }
}
