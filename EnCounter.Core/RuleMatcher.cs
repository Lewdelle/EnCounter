namespace EnCounter.Core;

public static class RuleMatcher
{
    public static bool Matches(Rule rule, IncomingEvent e, string ownFirstName)
    {
        if (!rule.Enabled)
            return false;

        if (e.FromSelf && !e.Outgoing)
            return false;

        if (!rule.Channels.Contains(e.Channel))
            return false;

        if (IsEmote(e.Channel))
        {
            if (!MatchesDirection(rule.Direction, e.Outgoing))
                return false;

            if (!e.Outgoing && !e.TargetedAtMe)
                return false;

            if (rule.EmoteIds.Count > 0 && !rule.EmoteIds.Contains(e.EmoteId))
                return false;
        }

        if (rule.OnlyFrom.Count > 0 && !rule.OnlyFrom.Any(n => IstDieselbePerson(n, e)))
            return false;

        // Ein Emote hat keinen Text; die Bedingungen würden es immer verwerfen.
        if (IsEmote(e.Channel))
            return true;

        if (rule.RequiresOwnName && !IsDirected(e.Channel) &&
            !e.Text.Contains(ownFirstName, StringComparison.CurrentCultureIgnoreCase))
            return false;

        if (rule.TriggerTexts.Count == 0)
            return true;

        return rule.TriggerTexts.Any(t =>
            !string.IsNullOrWhiteSpace(t) &&
            e.Text.Contains(t, StringComparison.CurrentCultureIgnoreCase));
    }

    private static bool MatchesDirection(CountDirection wanted, bool outgoing) => wanted switch
    {
        CountDirection.Received => !outgoing,
        CountDirection.Given => outgoing,
        _ => true,
    };

    // Kürzere Formen als Vorname Nachname@Welt treffen nie, weil Namen nur pro Welt eindeutig sind.
    private static bool IstDieselbePerson(string eingetragen, IncomingEvent e) =>
        Matches(eingetragen, e.SenderName, e.SenderWorld);

    public static bool Matches(string? eingetragen, string name, string welt)
    {
        if (!IstVollstaendig(eingetragen))
            return false;

        var eintrag = eingetragen!.Trim();
        var at = eintrag.IndexOf('@');

        var eintragName = eintrag[..at].Trim();
        var eintragWelt = eintrag[(at + 1)..].Trim();

        return string.Equals(eintragName, name, StringComparison.CurrentCultureIgnoreCase) &&
               string.Equals(eintragWelt, welt, StringComparison.CurrentCultureIgnoreCase);
    }

    public static bool IstVollstaendig(string? eintrag)
    {
        if (string.IsNullOrWhiteSpace(eintrag))
            return false;

        var at = eintrag.IndexOf('@');
        if (at <= 0 || at == eintrag.Length - 1)
            return false;

        var name = eintrag[..at].Trim();
        var welt = eintrag[(at + 1)..].Trim();

        if (welt.Length == 0)
            return false;

        var leer = name.IndexOf(' ');

        return leer > 0 && leer < name.Length - 1;
    }

    private static bool IsEmote(ChatChannel channel) =>
        channel is ChatChannel.StandardEmote or ChatChannel.CustomEmote;

    private static bool IsDirected(ChatChannel channel) =>
        channel is ChatChannel.TellIncoming;
}
