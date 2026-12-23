namespace EnCounter.Core;

// Der Zähler gehört dem Ereignis, nicht der Regel: Regeln für dasselbe Emote teilen sich den Stand.
public static class CounterScope
{
    public const string EmotePrefix = "e:";

    public const string TextPrefix = "t:";

    public const string RulePrefix = "r:";

    public const string GivenSuffix = ":g";

    public static string ForEvent(Rule rule, IncomingEvent e)
    {
        var basis = IsEmote(e.Channel)
            ? EmotePrefix + e.EmoteId
            : TextSchluessel(rule, e);

        return e.Outgoing ? basis + GivenSuffix : basis;
    }

    public static Selection ForRule(Rule rule, bool outgoing)
    {
        var suffix = outgoing ? GivenSuffix : string.Empty;

        if (IstEmoteRegel(rule))
        {
            if (rule.EmoteIds.Count == 0)
                return new Selection([], EmotePrefix, suffix);

            return new Selection([.. rule.EmoteIds.Select(id => EmotePrefix + id + suffix)], null, suffix);
        }

        if (rule.TriggerTexts.Count == 0)
            return new Selection([RulePrefix + rule.Id + suffix], null, suffix);

        return new Selection(
            [.. rule.TriggerTexts
                .Where(t => !string.IsNullOrWhiteSpace(t))
                .Select(t => TextPrefix + Normalisiere(t) + suffix)],
            null, suffix);
    }

    public sealed record Selection(IReadOnlyList<string> Keys, string? Prefix, string Suffix);

    private static string TextSchluessel(Rule rule, IncomingEvent e)
    {
        foreach (var wort in rule.TriggerTexts)
        {
            if (string.IsNullOrWhiteSpace(wort))
                continue;

            if (e.Text.Contains(wort, StringComparison.CurrentCultureIgnoreCase))
                return TextPrefix + Normalisiere(wort);
        }

        return RulePrefix + rule.Id;
    }

    public static string Normalisiere(string wort) => wort.Trim().ToLowerInvariant();

    private static bool IstEmoteRegel(Rule rule) =>
        rule.Channels.Contains(ChatChannel.StandardEmote) ||
        rule.Channels.Contains(ChatChannel.CustomEmote);

    private static bool IsEmote(ChatChannel channel) =>
        channel is ChatChannel.StandardEmote or ChatChannel.CustomEmote;
}
