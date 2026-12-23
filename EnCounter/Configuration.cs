using Dalamud.Configuration;
using EnCounter.Core;

namespace EnCounter;

[Serializable]
public sealed class Configuration : IPluginConfiguration
{
    // 1: Zähler am Regelnamen, 2: an Rule.Id, 3: am Ereignis, 4: Reste des PatMe-Imports entfernt.
    public const int CurrentVersion = 4;

    public int Version { get; set; } = CurrentVersion;

    public List<Rule> Rules { get; set; } = [];

    public bool Paused { get; set; }

    public string? Language { get; set; }

    public string LastSeenVersion { get; set; } = string.Empty;

    public List<CounterEntry> Counters { get; set; } = [];

    public sealed class CounterEntry
    {
        public string RuleId { get; set; } = string.Empty;

        public string RuleName { get; set; } = string.Empty;

        public string PlayerName { get; set; } = string.Empty;
        public uint WorldId { get; set; }
        public int Count { get; set; }
    }

    // Muss vor ToStore laufen.
    public bool Migrate()
    {
        var geaendert = false;

        foreach (var regel in Rules)
        {
            if (regel.EnsureId())
                geaendert = true;

            var persoenlich = TitleTemplate.Modernise(regel.PersonalTemplate);
            if (persoenlich != regel.PersonalTemplate)
            {
                regel.PersonalTemplate = persoenlich;
                geaendert = true;
            }

            var allgemein = TitleTemplate.Modernise(regel.GeneralTemplate);
            if (allgemein != regel.GeneralTemplate)
            {
                regel.GeneralTemplate = allgemein;
                geaendert = true;
            }
        }

        foreach (var eintrag in Counters)
        {
            if (!string.IsNullOrEmpty(eintrag.RuleId))
                continue;

            var regel = Rules.FirstOrDefault(r => r.Name == eintrag.RuleName);
            if (regel is null)
                continue;

            eintrag.RuleId = regel.Id;
            geaendert = true;
        }

        if (Version < 3 && AufEreignisschluessel())
            geaendert = true;

        if (Version < 4 && EntferneImportReste())
            geaendert = true;

        // Zähler gelöschter Regeln bleiben absichtlich, sie gehören dem Ereignis.

        if (Version != CurrentVersion)
        {
            Version = CurrentVersion;
            geaendert = true;
        }

        return geaendert;
    }

    // Stände ohne gültigen Schlüssel stammen aus dem PatMe-Import von 0.3.0.0.
    private bool EntferneImportReste()
    {
        var entfernt = Counters.RemoveAll(e =>
            !e.RuleId.StartsWith(CounterScope.EmotePrefix, StringComparison.Ordinal) &&
            !e.RuleId.StartsWith(CounterScope.TextPrefix, StringComparison.Ordinal) &&
            !e.RuleId.StartsWith(CounterScope.RulePrefix, StringComparison.Ordinal));

        return entfernt > 0;
    }

    // Treffen zwei Regeln denselben Schlüssel, gilt der höhere Stand, die Summe wäre doppelt.
    private bool AufEreignisschluessel()
    {
        if (Counters.Count == 0)
            return false;

        var abbildung = new Dictionary<string, string>();

        foreach (var regel in Rules)
        {
            abbildung[regel.LegacyCounterId(false)] = Zielschluessel(regel, false);
            abbildung[regel.LegacyCounterId(true)] = Zielschluessel(regel, true);
        }

        var neu = new Dictionary<(string Schluessel, string Person, uint Welt), int>();

        foreach (var eintrag in Counters)
        {
            if (!abbildung.TryGetValue(eintrag.RuleId, out var ziel))
                continue;

            var schluessel = (ziel, eintrag.PlayerName, eintrag.WorldId);
            neu[schluessel] = Math.Max(neu.GetValueOrDefault(schluessel), eintrag.Count);
        }

        Counters = [.. neu.Select(e => new CounterEntry
        {
            RuleId = e.Key.Schluessel,
            PlayerName = e.Key.Person,
            WorldId = e.Key.Welt,
            Count = e.Value,
        })];

        return true;
    }

    private static string Zielschluessel(Rule regel, bool outgoing)
    {
        var auswahl = CounterScope.ForRule(regel, outgoing);

        if (auswahl.Prefix is not null)
            return auswahl.Prefix + "legacy:" + regel.Id + auswahl.Suffix;

        return auswahl.Keys.Count > 0
            ? auswahl.Keys[0]
            : CounterScope.RulePrefix + regel.Id + auswahl.Suffix;
    }

    public bool EnsureDefaults()
    {
        if (Rules.Count > 0)
            return false;

        var german = Loc.Current == EnCounter.Language.German;
        foreach (var preset in RulePresets.Starting)
            Rules.Add(RulePresets.Create(preset, german));

        return true;
    }

    public CounterStore ToStore()
    {
        var daten = new Dictionary<string, Dictionary<CounterKey, int>>();

        foreach (var e in Counters)
        {
            if (string.IsNullOrEmpty(e.RuleId))
                continue;

            if (!daten.TryGetValue(e.RuleId, out var proPerson))
                daten[e.RuleId] = proPerson = [];

            proPerson[new CounterKey(e.PlayerName, e.WorldId)] = e.Count;
        }

        var store = new CounterStore();
        store.Load(daten);
        return store;
    }

    // RuleId trägt seit Fassung 3 den Ereignisschlüssel, nicht die Id einer Regel.
    public void FromStore(CounterStore store)
    {
        Counters = [.. store.Entries.SelectMany(raum =>
            raum.Value.Select(person => new CounterEntry
            {
                RuleId = raum.Key,
                PlayerName = person.Key.Name,
                WorldId = person.Key.WorldId,
                Count = person.Value,
            }))];
    }
}
