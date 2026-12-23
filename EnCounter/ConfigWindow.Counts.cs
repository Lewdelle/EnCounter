using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using EnCounter.Core;
using EnCounter.Ui;

namespace EnCounter;

public sealed partial class ConfigWindow
{
    private enum Zaehlbereich { Event, Person }

    private enum Sortierung { Summe, Name, Empfangen, Gegeben }

    private static readonly Zaehlbereich[] Zaehlbereiche = [Zaehlbereich.Event, Zaehlbereich.Person];

    private sealed record ZaehlerStand(string Basis, CounterKey Person, int Empfangen, int Gegeben);

    private sealed record ZaehlerZeile(string Id, string Name, string Zusatz, string? Basis, List<ZaehlerStand> Staende)
    {
        public int Empfangen { get; } = Staende.Sum(s => s.Empfangen);

        public int Gegeben { get; } = Staende.Sum(s => s.Gegeben);
    }

    private sealed class ZaehlerModell
    {
        public int Signatur;
        public string Suche = string.Empty;
        public Sortierung Sortierung;
        public List<ZaehlerZeile> Events = [];
        public List<ZaehlerZeile> Personen = [];
        public bool Leer;
    }

    private Zaehlbereich zaehlbereich;
    private Sortierung sortierung;
    private string zaehlerSuche = string.Empty;
    private ZaehlerModell? zaehlerModell;
    private readonly HashSet<string> aufgeklappt = [];
    private readonly float[] zeilenbreite = new float[2];

    private int ZaehlerSignatur()
    {
        var hash = new HashCode();
        foreach (var (schluessel, staende) in counters.Entries)
        {
            hash.Add(schluessel);
            foreach (var (person, anzahl) in staende)
            {
                hash.Add(person);
                hash.Add(anzahl);
            }
        }

        foreach (var regel in config.Rules)
            hash.Add(regel.Name);

        // Die Namen im Modell sind übersetzt gebaut.
        hash.Add(Loc.Current);

        return hash.ToHashCode();
    }

    private ZaehlerModell HoleZaehlerModell()
    {
        var signatur = ZaehlerSignatur();
        if (zaehlerModell is { } m && m.Signatur == signatur && m.Suche == zaehlerSuche && m.Sortierung == sortierung)
            return m;

        var staende = Zaehlerstaende();
        var events = staende.GroupBy(s => s.Basis)
            .Select(g => new ZaehlerZeile($"e{g.Key}", Beschreibe(g.Key), string.Empty, g.Key, Sortiert(g)));
        var personen = staende.GroupBy(s => s.Person)
            .Select(g => new ZaehlerZeile($"p{g.Key.Name}@{g.Key.WorldId}", TitleTemplate.FirstName(g.Key.Name),
                                          WorldCatalog.NameOf(data, g.Key.WorldId), null, Sortiert(g)));

        return zaehlerModell = new ZaehlerModell
        {
            Signatur = signatur,
            Suche = zaehlerSuche,
            Sortierung = sortierung,
            Events = Aufbereitet(events),
            Personen = Aufbereitet(personen),
            Leer = staende.Count == 0,
        };
    }

    private List<ZaehlerStand> Zaehlerstaende() =>
        [.. counters.Entries
            .SelectMany(e => e.Value.Where(p => p.Value > 0)
                .Select(p => (Basis: Basisschluessel(e.Key), Person: p.Key, Gegeben: IstGegeben(e.Key), Anzahl: p.Value)))
            .GroupBy(e => (e.Basis, e.Person))
            .Select(g => new ZaehlerStand(g.Key.Basis, g.Key.Person,
                g.Where(e => !e.Gegeben).Sum(e => e.Anzahl), g.Where(e => e.Gegeben).Sum(e => e.Anzahl)))];

    private static List<ZaehlerStand> Sortiert(IEnumerable<ZaehlerStand> staende) =>
        [.. staende.OrderByDescending(s => s.Empfangen + s.Gegeben)];

    private List<ZaehlerZeile> Aufbereitet(IEnumerable<ZaehlerZeile> zeilen)
    {
        var suche = zaehlerSuche.Trim();
        bool Passt(string text) => text.Contains(suche, StringComparison.CurrentCultureIgnoreCase);

        var treffer = zeilen.Where(z => suche.Length == 0 || Passt(z.Name)
            || z.Staende.Any(s => Passt(s.Person.Name) || Passt(Beschreibe(s.Basis))));

        return sortierung switch
        {
            Sortierung.Name => [.. treffer.OrderBy(z => z.Name, StringComparer.CurrentCultureIgnoreCase)],
            Sortierung.Empfangen => [.. treffer.OrderByDescending(z => z.Empfangen)],
            Sortierung.Gegeben => [.. treffer.OrderByDescending(z => z.Gegeben)],
            _ => [.. treffer.OrderByDescending(z => z.Empfangen + z.Gegeben)],
        };
    }

    private void DrawGlobaleZaehler()
    {
        var modell = HoleZaehlerModell();
        var abstand = Widgets.S(14);
        var platz = ImGui.GetContentRegionAvail().X;
        var nebeneinander = platz >= Widgets.S(1000);
        var suchbreite = Widgets.S(nebeneinander ? 300 : 200);

        if (!nebeneinander)
        {
            Widgets.Segmented("zaehlbereich", Zaehlbereiche, Zaehlertitel, ref zaehlbereich, platz - suchbreite - ImGui.GetStyle().ItemSpacing.X);
            ImGui.SameLine();
        }

        ImGui.SetNextItemWidth(suchbreite);
        Widgets.SearchField("##zaehlersuche", Loc.T("Event or person", "Event oder Person"), ref zaehlerSuche);
        ImGui.Spacing();

        if (modell.Leer)
        {
            ImGui.TextColored(Theme.Muted, Loc.T("Nothing counted yet. Counts appear here as soon as a rule counts something.",
                                                 "Noch nichts gezählt. Zähler erscheinen hier, sobald eine Regel etwas zählt."));
            return;
        }

        if (!nebeneinander)
        {
            DrawZaehlerliste(zaehlbereich, modell, platz);
            return;
        }

        var spalte = MathF.Floor((platz - abstand) / 2);
        DrawZaehlerliste(Zaehlbereich.Event, modell, spalte);
        ImGui.SameLine(0, abstand);
        DrawZaehlerliste(Zaehlbereich.Person, modell, spalte);
    }

    private static string Zaehlertitel(Zaehlbereich b) =>
        b == Zaehlbereich.Event ? Loc.T("By event", "Nach Event") : Loc.T("By person", "Nach Person");

    private static float Zahlenspalte => Widgets.S(84);

    private void DrawZaehlerliste(Zaehlbereich art, ZaehlerModell modell, float breite)
    {
        var zeilen = art == Zaehlbereich.Event ? modell.Events : modell.Personen;

        ImGui.BeginChild($"liste{art}", new Vector2(breite, 0));
        Widgets.SectionHeader($"{Zaehlertitel(art)} · {zeilen.Count}",
            Loc.T("Click a row to see its details. Click a heading to sort.\n" +
                  "Counters belong to the event and are shared by all rules.\n" +
                  "Counts can only be reset, not typed in.",
                  "Klick auf eine Zeile zeigt die Einzelheiten, Klick auf eine Überschrift sortiert.\n" +
                  "Zähler gehören dem Event und werden von allen Regeln geteilt.\n" +
                  "Zähler lassen sich nur zurücksetzen, nicht eintippen."));

        if (zeilen.Count == 0)
            ImGui.TextColored(Theme.Muted, Loc.T("No matches.", "Keine Treffer."));
        else
            DrawSpaltenkoepfe(art);

        ImGui.BeginChild("zeilen", Vector2.Zero);
        zeilenbreite[(int)art] = ImGui.GetContentRegionAvail().X;
        foreach (var zeile in zeilen)
            DrawZaehlerzeile(zeile);
        ImGui.EndChild();
        ImGui.EndChild();
    }

    private void DrawSpaltenkoepfe(Zaehlbereich art)
    {
        var start = ImGui.GetCursorScreenPos();
        var rechts = start.X + (zeilenbreite[(int)art] > 0 ? zeilenbreite[(int)art] : ImGui.GetContentRegionAvail().X) - Widgets.S(6) - Widgets.IconButtonWidth(FontAwesomeIcon.Undo) - 8;

        void Kopf(string text, Sortierung nach, float x, bool pfeilLinks)
        {
            var aktiv = sortierung == nach;
            var groesse = ImGui.CalcTextSize(text);
            var pfeil = new Vector2(Widgets.S(14), groesse.Y);
            var links = aktiv && pfeilLinks ? x - pfeil.X : x;
            ImGui.SetCursorScreenPos(new Vector2(links, start.Y));
            if (ImGui.InvisibleButton($"kopf{nach}", new Vector2(groesse.X + (aktiv ? pfeil.X : 0), groesse.Y)))
                sortierung = aktiv ? Sortierung.Summe : nach;

            var hovered = ImGui.IsItemHovered();
            var draw = ImGui.GetWindowDrawList();
            draw.AddText(new Vector2(x, start.Y), Theme.U32(aktiv ? Theme.Accent : hovered ? Theme.Text : Theme.Muted), text);
            if (aktiv)
                Widgets.IconAt(draw, new Vector2(pfeilLinks ? links : x + groesse.X, start.Y), pfeil,
                    nach == Sortierung.Name ? FontAwesomeIcon.ArrowUp : FontAwesomeIcon.ArrowDown, Theme.Accent);
            if (hovered)
                ImGui.SetTooltip(aktiv ? Loc.T("Click to sort by the sum again.", "Klick sortiert wieder nach der Summe.") : Loc.T("Click to sort by this.", "Klick sortiert danach."));
        }

        var empfangen = Loc.T("Received", "Empfangen");
        var gegeben = Loc.T("Given", "Gegeben");
        Kopf(art == Zaehlbereich.Event ? "Event" : "Person", Sortierung.Name, start.X + Widgets.S(12), false);
        Kopf(empfangen, Sortierung.Empfangen, rechts - Zahlenspalte - ImGui.CalcTextSize(empfangen).X, true);
        Kopf(gegeben, Sortierung.Gegeben, rechts - ImGui.CalcTextSize(gegeben).X, true);
    }

    private void DrawZaehlerzeile(ZaehlerZeile zeile)
    {
        const float Rand = 6f;
        var offen = aufgeklappt.Contains(zeile.Id);
        var hoehe = ImGui.GetFrameHeight() + Widgets.S(Rand) * 2;

        if (!offen && !ImGui.IsRectVisible(new Vector2(ImGui.GetContentRegionAvail().X, hoehe)))
        {
            ImGui.Dummy(new Vector2(1, hoehe));
            return;
        }

        var geklickt = Widgets.Card(zeile.Id, breite =>
        {
            DrawStandzeile(zeile.Basis, zeile.Name, zeile.Zusatz, zeile.Empfangen, zeile.Gegeben, breite, 0);
            if (zeile.Basis is { } basis)
            {
                if (Widgets.ShiftButton("alle", FontAwesomeIcon.Undo, new("reset this event for everyone", "dieses Event für alle zurückzusetzen")))
                    SetzeEventZurueck(basis);
            }
            else
                ImGui.Dummy(new Vector2(1, ImGui.GetFrameHeight()));

            if (!offen)
                return;

            foreach (var stand in zeile.Staende)
            {
                var unterzeile = ImGui.GetFrameHeight();
                if (!ImGui.IsRectVisible(new Vector2(breite, unterzeile)))
                {
                    ImGui.Dummy(new Vector2(1, unterzeile));
                    continue;
                }

                var jeEvent = zeile.Basis is not null;
                DrawStandzeile(jeEvent ? null : stand.Basis,
                    jeEvent ? TitleTemplate.FirstName(stand.Person.Name) : Beschreibe(stand.Basis),
                    jeEvent ? WorldCatalog.NameOf(data, stand.Person.WorldId) : string.Empty,
                    stand.Empfangen, stand.Gegeben, breite, jeEvent ? ImGui.GetFrameHeight() + 6 : Widgets.S(24));

                if (Widgets.ShiftButton($"{stand.Basis}{stand.Person.Name}{stand.Person.WorldId}", FontAwesomeIcon.Undo,
                        new("reset received and given for this person and event", "empfangen und gegeben für diese Person und dieses Event zurückzusetzen")))
                    SetzePersonZurueck(stand);
            }
        }, selected: offen, padding: Rand);

        if (geklickt && !aufgeklappt.Remove(zeile.Id))
            aufgeklappt.Add(zeile.Id);
    }

    // Lässt den Cursor dort stehen, wo der Knopf der Zeile hingehört.
    private void DrawStandzeile(string? basis, string name, string zusatz, int empfangen, int gegeben, float breite, float einzug)
    {
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();
        var hoehe = ImGui.GetFrameHeight();
        var y = start.Y + (hoehe - ImGui.GetTextLineHeight()) / 2;
        var x = start.X + 6 + einzug;
        var knopf = start.X + breite - Widgets.IconButtonWidth(FontAwesomeIcon.Undo);
        var rechts = knopf - 8;

        if (basis is not null)
        {
            var groesse = hoehe - 2;
            if (basis.StartsWith(CounterScope.EmotePrefix, StringComparison.Ordinal))
                Widgets.GameIconAt(new Vector2(x, start.Y + 1), uint.TryParse(basis[CounterScope.EmotePrefix.Length..], out var id) ? EmoteCatalog.IconOf(data, id) : 0, groesse);
            else
                Widgets.IconAt(draw, new Vector2(x, start.Y + 1), new Vector2(groesse), FontAwesomeIcon.Comment, Theme.Muted);
            x += groesse + 8;
        }

        draw.PushClipRect(new Vector2(x, start.Y), new Vector2(rechts - Zahlenspalte - Widgets.S(44), start.Y + hoehe), true);
        draw.AddText(new Vector2(x, y), Theme.U32(Theme.Text), name);
        draw.AddText(new Vector2(x + ImGui.CalcTextSize(name).X + 8, y), Theme.U32(Theme.Muted), zusatz);
        draw.PopClipRect();

        void Zahl(int wert, float ende)
        {
            var text = wert > 0 ? wert.ToString() : "-";
            draw.AddText(new Vector2(ende - ImGui.CalcTextSize(text).X, y), Theme.U32(wert > 0 ? Theme.Text : Theme.Muted), text);
        }

        Zahl(empfangen, rechts - Zahlenspalte);
        Zahl(gegeben, rechts);
        ImGui.SetCursorScreenPos(new Vector2(knopf, start.Y));
    }

    private void SetzeEventZurueck(string basis)
    {
        foreach (var schluessel in new[] { basis, basis + CounterScope.GivenSuffix })
        {
            counters.Reset(schluessel);

            // Ohne das schluckt die Bremse den nächsten Treffer nach dem Zurücksetzen.
            cooldowns.Clear(schluessel);
        }

        save();
    }

    private void SetzePersonZurueck(ZaehlerStand stand)
    {
        foreach (var schluessel in new[] { stand.Basis, stand.Basis + CounterScope.GivenSuffix })
        {
            counters.Remove(schluessel, stand.Person);
            cooldowns.Clear(schluessel, stand.Person);
        }

        save();
    }

    private static bool IstGegeben(string schluessel) =>
        schluessel.EndsWith(CounterScope.GivenSuffix, StringComparison.Ordinal);

    private static string Basisschluessel(string schluessel) =>
        IstGegeben(schluessel)
            ? schluessel[..^CounterScope.GivenSuffix.Length]
            : schluessel;

    private string Beschreibe(string schluessel)
    {
        var basis = Basisschluessel(schluessel);

        const string legacy = CounterScope.EmotePrefix + "legacy:";

        if (basis.StartsWith(legacy, StringComparison.Ordinal))
            return Regelname(basis[legacy.Length..], Loc.T("any emote", "beliebiges Emote"));

        if (basis.StartsWith(CounterScope.EmotePrefix, StringComparison.Ordinal))
        {
            var rest = basis[CounterScope.EmotePrefix.Length..];

            return uint.TryParse(rest, out var id) ? EmoteCatalog.NameOf(data, id) : rest;
        }

        if (basis.StartsWith(CounterScope.TextPrefix, StringComparison.Ordinal))
            return $"\"{basis[CounterScope.TextPrefix.Length..]}\"";

        if (basis.StartsWith(CounterScope.RulePrefix, StringComparison.Ordinal))
            return Regelname(basis[CounterScope.RulePrefix.Length..], Loc.T("any message", "beliebige Nachricht"));

        return basis;
    }

    private string Regelname(string id, string zusatz)
    {
        var regel = config.Rules.FirstOrDefault(r => r.Id == id);

        return regel is null
            ? $"{Loc.T("deleted rule", "gelöschte Regel")} ({zusatz})"
            : $"{regel.Name} ({zusatz})";
    }
}
