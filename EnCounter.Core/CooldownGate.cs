namespace EnCounter.Core;

public sealed class CooldownGate
{
    private readonly Dictionary<(string RuleId, CounterKey Person), DateTime> letzte = [];

    public bool Allow(string ruleId, CounterKey person, int seconds, DateTime now)
    {
        if (seconds <= 0)
            return true;

        var schluessel = (ruleId, person);

        if (letzte.TryGetValue(schluessel, out var zuletzt) &&
            now - zuletzt < TimeSpan.FromSeconds(seconds))
            return false;

        letzte[schluessel] = now;
        return true;
    }

    public void Clear() => letzte.Clear();

    // Gehört zu jedem Zurücksetzen, sonst schluckt die Bremse den ersten Treffer.
    public void Clear(string ruleId)
    {
        foreach (var schluessel in letzte.Keys.Where(k => k.RuleId == ruleId).ToList())
            letzte.Remove(schluessel);
    }

    public void Clear(string ruleId, CounterKey person) => letzte.Remove((ruleId, person));
}
