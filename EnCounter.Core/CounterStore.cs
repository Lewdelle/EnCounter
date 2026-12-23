namespace EnCounter.Core;

public sealed class CounterStore
{
    private readonly Dictionary<string, Dictionary<CounterKey, int>> counters = [];

    public IReadOnlyDictionary<string, Dictionary<CounterKey, int>> Entries => counters;

    public int Increment(string ruleId, CounterKey key)
    {
        if (!counters.TryGetValue(ruleId, out var perPerson))
            counters[ruleId] = perPerson = [];

        perPerson.TryGetValue(key, out var count);
        return perPerson[key] = count + 1;
    }

    // Bis 0.3.1.0 wurde nur der Vorname gespeichert.
    public void MergeShortName(string ruleId, CounterKey person)
    {
        var leer = person.Name.IndexOf(' ');
        if (leer <= 0)
            return;

        if (!counters.TryGetValue(ruleId, out var perPerson))
            return;

        var kurz = new CounterKey(person.Name[..leer], person.WorldId);

        if (!perPerson.Remove(kurz, out var alt))
            return;

        perPerson[person] = perPerson.GetValueOrDefault(person) + alt;
    }

    public int GetPersonal(string ruleId, CounterKey key) =>
        counters.TryGetValue(ruleId, out var p) && p.TryGetValue(key, out var c) ? c : 0;

    public int GetTotal(string ruleId) =>
        counters.TryGetValue(ruleId, out var p) ? p.Values.Sum() : 0;

    public IReadOnlyList<(CounterKey Person, int Count)> GetAll(string ruleId)
    {
        if (!counters.TryGetValue(ruleId, out var perPerson))
            return [];

        return [.. perPerson
            .Select(e => (Person: e.Key, Count: e.Value))
            .OrderByDescending(e => e.Count)
            .ThenBy(e => e.Person.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    public int PersonCount(string ruleId) =>
        counters.TryGetValue(ruleId, out var p) ? p.Count : 0;

    public void Set(string ruleId, CounterKey key, int value)
    {
        if (value <= 0)
        {
            Remove(ruleId, key);
            return;
        }

        if (!counters.TryGetValue(ruleId, out var perPerson))
            counters[ruleId] = perPerson = [];

        perPerson[key] = value;
    }

    public void Remove(string ruleId, CounterKey key)
    {
        if (counters.TryGetValue(ruleId, out var perPerson))
            perPerson.Remove(key);
    }

    public void Reset(string ruleId) => counters.Remove(ruleId);

    public void Rekey(string fromRuleId, string toRuleId)
    {
        if (fromRuleId == toRuleId)
            return;

        if (!counters.Remove(fromRuleId, out var quelle))
            return;

        if (!counters.ContainsKey(toRuleId))
            counters[toRuleId] = quelle;
    }

    public IEnumerable<string> Resolve(CounterScope.Selection auswahl)
    {
        if (auswahl.Prefix is null)
            return auswahl.Keys.Where(counters.ContainsKey);

        return counters.Keys.Where(k => PasstZumPraefix(k, auswahl));
    }

    // Das Präfix e: passt auch auf e:146:g, deshalb die Richtung mitprüfen.
    private static bool PasstZumPraefix(string schluessel, CounterScope.Selection auswahl)
    {
        if (!schluessel.StartsWith(auswahl.Prefix!, StringComparison.Ordinal))
            return false;

        var istGegeben = schluessel.EndsWith(CounterScope.GivenSuffix, StringComparison.Ordinal);
        var willGegeben = auswahl.Suffix == CounterScope.GivenSuffix;

        return istGegeben == willGegeben;
    }

    public int GetTotal(CounterScope.Selection auswahl) =>
        Resolve(auswahl).Sum(GetTotal);

    public int GetPersonal(CounterScope.Selection auswahl, CounterKey key) =>
        Resolve(auswahl).Sum(k => GetPersonal(k, key));

    public IReadOnlyList<(CounterKey Person, int Count)> GetAll(CounterScope.Selection auswahl)
    {
        var zusammen = new Dictionary<CounterKey, int>();

        foreach (var schluessel in Resolve(auswahl))
            foreach (var (person, anzahl) in counters[schluessel])
                zusammen[person] = zusammen.GetValueOrDefault(person) + anzahl;

        return [.. zusammen
            .Select(e => (Person: e.Key, Count: e.Value))
            .OrderByDescending(e => e.Count)
            .ThenBy(e => e.Person.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    public void Reset(CounterScope.Selection auswahl)
    {
        foreach (var schluessel in Resolve(auswahl).ToList())
            counters.Remove(schluessel);
    }

    public void Remove(CounterScope.Selection auswahl, CounterKey key)
    {
        foreach (var schluessel in Resolve(auswahl).ToList())
            counters[schluessel].Remove(key);
    }

    public void Load(Dictionary<string, Dictionary<CounterKey, int>> data)
    {
        counters.Clear();
        foreach (var (rule, perPerson) in data)
            counters[rule] = new Dictionary<CounterKey, int>(perPerson);
    }
}
