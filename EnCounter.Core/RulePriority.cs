namespace EnCounter.Core;

public static class RulePriority
{
    public static int Of(Rule rule)
    {
        var punkte = 0;

        if (rule.OnlyFrom.Count > 0)
            punkte += 2;

        if (rule.EmoteIds.Count > 0 || rule.TriggerTexts.Count > 0)
            punkte += 1;

        return punkte;
    }

    public static Rule? Winner(IEnumerable<Rule> passende)
    {
        Rule? beste = null;
        var bestePunkte = int.MinValue;

        foreach (var regel in passende)
        {
            var punkte = Of(regel);

            if (punkte <= bestePunkte)
                continue;

            beste = regel;
            bestePunkte = punkte;
        }

        return beste;
    }
}
