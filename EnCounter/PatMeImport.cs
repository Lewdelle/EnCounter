using System.Text.Json;
using EnCounter.Core;

namespace EnCounter;

public static class PatMeImport
{
    public const string SammelName = "(imported)";

    // PatMe benennt Zähler immer englisch, über die Spieltabelle fände sie ein deutscher Client nicht.
    private static readonly Dictionary<string, uint> PatMeEmotes = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Pet"] = 105,
        ["Dote"] = 146,
        ["Hug"] = 112,
    };

    public sealed record Stand(uint EmoteId, bool Gegeben, ulong Cid, int Anzahl, string Quelle);

    public sealed record Charakter(ulong Cid, string Name);

    public sealed record Fund(
        List<Stand> Staende,
        List<Charakter> Charaktere,
        ulong EigeneCid,
        List<LocText> Hinweise,
        bool HonorificGefunden,
        bool PatMeGefunden)
    {
        public Charakter? Eigener =>
            EigeneCid == 0 ? null : Charaktere.FirstOrDefault(c => c.Cid == EigeneCid);

        public bool Leer => Staende.All(s => s.Anzahl <= 0);

        public bool HatAus(string quelle) => Staende.Any(s => s.Quelle == quelle && s.Anzahl > 0);

        public sealed record Posten(uint EmoteId, bool Gegeben, int Anzahl,
                                    IReadOnlyList<(string Quelle, int Wert)> Quellen)
        {
            public bool Uneinig => Quellen.Count > 1 && Quellen.Select(q => q.Wert).Distinct().Count() > 1;
        }

        // Je Quelle summiert; über die Quellen hinweg gilt der höhere Wert, die Summe wäre doppelt.
        public IEnumerable<Posten> Uebernehmbar(bool alleCharaktere)
        {
            var gewaehlt = alleCharaktere
                ? null
                : Eigener?.Cid ?? (EigeneCid == 0 ? null : EigeneCid);

            var jeQuelle = Staende
                .Where(s => s.Anzahl > 0 && (gewaehlt is null || s.Cid == gewaehlt))
                .GroupBy(s => (s.EmoteId, s.Gegeben, s.Quelle))
                .Select(g => (g.Key.EmoteId, g.Key.Gegeben, g.Key.Quelle, Summe: g.Sum(s => s.Anzahl)));

            return jeQuelle
                .GroupBy(x => (x.EmoteId, x.Gegeben))
                .Select(g => new Posten(
                    g.Key.EmoteId,
                    g.Key.Gegeben,
                    g.Max(x => x.Summe),
                    [.. g.Select(x => (x.Quelle, x.Summe)).OrderBy(x => x.Quelle)]))
                .OrderBy(p => p.Gegeben)
                .ThenByDescending(p => p.Anzahl);
        }
    }

    public static Fund Lesen(string konfigOrdner, ulong eigeneCid)
    {
        var hinweise = new List<LocText>();

        var honorificDatei = Path.Combine(konfigOrdner, "PatMeHonorific.json");
        var patMeDatei = Path.Combine(konfigOrdner, "PatMe.json");

        var staende = new List<Stand>();
        var charaktere = LiesPatMe(patMeDatei, staende, hinweise);

        LiesHonorific(honorificDatei, staende, hinweise);

        if (staende.Count > 0 && eigeneCid == 0)
            hinweise.Add(new("Not logged in - the current character cannot be told apart.",
                             "Nicht eingeloggt - der aktuelle Charakter lässt sich nicht erkennen."));
        else if (staende.Count > 0 && staende.All(s => s.Cid != eigeneCid))
            hinweise.Add(new("Neither plugin has counts for the character you are playing.",
                             "Keines der Plugins hat Zähler für den Charakter, den du spielst."));

        return new Fund(staende, charaktere, eigeneCid, hinweise,
                        File.Exists(honorificDatei), File.Exists(patMeDatei));
    }

    // Gesetzt statt addiert, damit doppeltes Importieren nichts verdoppelt.
    public static int Anwenden(Fund fund, CounterStore counters, bool alleCharaktere)
    {
        var person = new CounterKey(SammelName, 0);
        var eingetragen = 0;

        foreach (var posten in fund.Uebernehmbar(alleCharaktere))
        {
            var schluessel = CounterScope.EmotePrefix + posten.EmoteId +
                             (posten.Gegeben ? CounterScope.GivenSuffix : string.Empty);

            counters.Set(schluessel, person, posten.Anzahl);
            eingetragen++;
        }

        return eingetragen;
    }

    private static List<Charakter> LiesPatMe(string pfad, List<Stand> staende, List<LocText> hinweise)
    {
        var charaktere = new List<Charakter>();

        if (!File.Exists(pfad))
            return charaktere;

        try
        {
            using var datei = JsonDocument.Parse(File.ReadAllText(pfad));

            if (!datei.RootElement.TryGetProperty("EmoteData", out var liste))
                return charaktere;

            var unbekannt = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var besitzer in liste.EnumerateArray())
            {
                var cid = Zahl(besitzer, "CID");
                charaktere.Add(new Charakter(cid, Text(besitzer, "Name") ?? "?"));

                if (!besitzer.TryGetProperty("Counters", out var eintraege))
                    continue;

                foreach (var z in eintraege.EnumerateArray())
                {
                    var name = Text(z, "Name");
                    if (string.IsNullOrEmpty(name)) continue;
                    if (!z.TryGetProperty("Value", out var v) || !v.TryGetInt32(out var wert)) continue;
                    if (wert <= 0) continue;

                    if (!PatMeEmotes.TryGetValue(name, out var emoteId))
                    {
                        unbekannt.Add(name);
                        continue;
                    }

                    staende.Add(new Stand(emoteId, false, cid, wert, "PatMe"));
                }
            }

            foreach (var k in unbekannt)
                hinweise.Add(new($"PatMe counter \"{k}\" has no known emote here and was skipped.",
                                 $"PatMe-Zähler \"{k}\" passt zu keinem bekannten Emote und wurde übersprungen."));
        }
        catch (Exception e)
        {
            hinweise.Add(new($"PatMe.json could not be read: {e.GetType().Name}", $"PatMe.json konnte nicht gelesen werden: {e.GetType().Name}"));
        }

        return charaktere;
    }

    private static void LiesHonorific(string pfad, List<Stand> staende, List<LocText> hinweise)
    {
        if (!File.Exists(pfad))
            return;

        try
        {
            using var datei = JsonDocument.Parse(File.ReadAllText(pfad));

            if (!datei.RootElement.TryGetProperty("Counters", out var liste))
                return;

            foreach (var eintrag in liste.EnumerateArray())
            {
                if (!eintrag.TryGetProperty("Key", out var schluessel)) continue;
                if (!eintrag.TryGetProperty("Value", out var v) || !v.TryGetInt32(out var wert)) continue;
                if (wert <= 0) continue;

                var emoteId = (uint)Zahl(schluessel, "EmoteId");
                if (emoteId == 0) continue;

                // 0 ist empfangen, alles andere gegeben.
                var gegeben = Zahl(schluessel, "Direction") != 0;

                staende.Add(new Stand(emoteId, gegeben, Zahl(schluessel, "CharacterId"),
                                      wert, "PatMe Honorific"));
            }
        }
        catch (Exception e)
        {
            hinweise.Add(new($"PatMeHonorific.json could not be read: {e.GetType().Name}", $"PatMeHonorific.json konnte nicht gelesen werden: {e.GetType().Name}"));
        }
    }

    private static string? Text(JsonElement e, string feld) =>
        e.TryGetProperty(feld, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

    private static ulong Zahl(JsonElement e, string feld) =>
        e.TryGetProperty(feld, out var v) && v.TryGetUInt64(out var wert) ? wert : 0ul;
}
