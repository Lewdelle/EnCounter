namespace EnCounter.Core;

public static class RulePriority
{
    public static int Of(Rule rule, bool emote)
    {
        var punkte = 0;

        if (rule.OnlyFrom.Count > 0)
            punkte += 2;

        // Nur was für dieses Ereignis galt, Reste der anderen Art sind ausgeblendet.
        if (emote ? rule.EmoteIds.Count > 0 : rule.TriggerTexts.Count > 0)
            punkte += 1;

        return punkte;
    }

    public static Rule? Winner(IEnumerable<Rule> passende, bool emote)
    {
        Rule? beste = null;
        var bestePunkte = int.MinValue;

        foreach (var regel in passende)
        {
            var punkte = Of(regel, emote);

            if (punkte <= bestePunkte)
                continue;

            beste = regel;
            bestePunkte = punkte;
        }

        return beste;
    }
}
