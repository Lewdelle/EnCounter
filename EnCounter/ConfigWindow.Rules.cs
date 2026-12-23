using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using EnCounter.Core;
using EnCounter.Ui;

namespace EnCounter;

public sealed partial class ConfigWindow
{
    private void DrawRegelseite()
    {
        DrawLinkeSpalte(ImGui.GetContentRegionAvail().X < Widgets.S(900) ? Widgets.S(250) : Widgets.S(280));

        ImGui.SameLine(0, Widgets.S(14));

        ImGui.BeginChild("editor", Vector2.Zero, false, ImGuiWindowFlags.NoScrollbar | ImGuiWindowFlags.NoScrollWithMouse);

        if (Gewaehlt is { } regel)
        {
            // Ohne eigene ID schreibt ImGui den Text eines bearbeiteten Feldes in die neu gewählte Regel.
            ImGui.PushID(regel.Id);
            DrawEditor(regel);
            ImGui.PopID();
        }
        else
            ImGui.TextColored(Theme.Muted, Loc.T("No rule selected. Create one with New rule.", "Keine Regel ausgewählt. Lege mit dem Knopf Neue Regel eine an."));

        ImGui.EndChild();
    }

    private Rule? Gewaehlt =>
        ausgewaehlt >= 0 && ausgewaehlt < config.Rules.Count ? config.Rules[ausgewaehlt] : null;

    private static bool ZaehltRichtung(Rule regel, bool outgoing)
    {
        if (!IstEmoteRegel(regel))
            return !outgoing;

        return regel.Direction switch
        {
            CountDirection.Received => !outgoing,
            CountDirection.Given => outgoing,
            _ => true,
        };
    }

    // Den Zähler teilen sich mehrere Regeln, deshalb zählen hier nur die genannten Personen.
    private int StandDerRegel(Rule regel, bool outgoing)
    {
        var auswahl = CounterScope.ForRule(regel, outgoing);

        if (regel.OnlyFrom.Count == 0)
            return counters.GetTotal(auswahl);

        var summe = 0;

        foreach (var (person, anzahl) in counters.GetAll(auswahl))
        {
            var welt = WorldCatalog.NameOf(data, person.WorldId);

            if (regel.OnlyFrom.Any(e => RuleMatcher.Matches(e, person.Name, welt)))
                summe += anzahl;
        }

        return summe;
    }

    private string Standzeile(Rule regel)
    {
        var empfangen = ZaehltRichtung(regel, false) ? StandDerRegel(regel, false) : -1;
        var gegeben = ZaehltRichtung(regel, true) ? StandDerRegel(regel, true) : -1;

        if (!IstEmoteRegel(regel))
            return Loc.T($"{empfangen} counted · chat", $"{empfangen} gezählt · Chat");

        if (empfangen >= 0 && gegeben >= 0)
            return Loc.T($"{empfangen} received · {gegeben} given", $"{empfangen} empfangen · {gegeben} gegeben");

        return empfangen >= 0
            ? Loc.T($"{empfangen} received", $"{empfangen} empfangen")
            : Loc.T($"{gegeben} given", $"{gegeben} gegeben");
    }

    private void Tausche(int a, int b)
    {
        (config.Rules[a], config.Rules[b]) = (config.Rules[b], config.Rules[a]);
        ausgewaehlt = b;
        save();
    }

    private void DrawLinkeSpalte(float breite)
    {
        ImGui.BeginChild("rules", new Vector2(breite, 0));

        Widgets.SectionHeader($"{Loc.T("Rules", "Regeln")} · {config.Rules.Count}");
        if (Widgets.PrimaryButton(Loc.T("New rule", "Neue Regel"), FontAwesomeIcon.Plus))
            ImGui.OpenPopup("neueregel");

        DrawVorlagenmenue();

        ImGui.Spacing();

        ImGui.BeginChild("rulelist", new Vector2(0, 0));
        for (var i = 0; i < config.Rules.Count; i++)
            DrawRegelkarte(i, config.Rules[i]);
        ImGui.EndChild();

        ImGui.EndChild();
    }

    private string vorlagenSuche = string.Empty;
    private string gefiltertNach = string.Empty;
    private List<EmoteEntry> emoteTreffer = [];

    private void DrawVorlagenmenue()
    {
        if (!Widgets.BeginPopup("neueregel"))
            return;

        var zeile = ImGui.GetFrameHeight();
        var breite = Widgets.S(320);
        foreach (var vorlage in RulePresets.All)
        {
            var (name, zusatz) = Vorlagentext(vorlage);
            breite = Math.Max(breite, zeile + ImGui.CalcTextSize(name).X + ImGui.CalcTextSize(zusatz).X + 50);
        }

        if (ImGui.IsWindowAppearing())
        {
            vorlagenSuche = string.Empty;
            ImGui.SetKeyboardFocusHere();
        }

        ImGui.SetNextItemWidth(breite);
        Widgets.SearchField("##vorlagensuche", Loc.T("Search emote…", "Emote suchen…"), ref vorlagenSuche);
        ImGui.Spacing();

        var sucht = !string.IsNullOrWhiteSpace(vorlagenSuche);
        if (sucht)
            DrawEmoteTreffer(breite);

        foreach (var vorlage in RulePresets.All)
        {
            var emote = RulePresets.EmoteIds(vorlage).FirstOrDefault();
            if (sucht && emote != 0)
                continue;

            var (name, zusatz) = Vorlagentext(vorlage);
            var spielname = emote == 0 ? null : EmoteCatalog.Find(data, emote)?.Name;
            var symbol = vorlage == RulePreset.Chat ? FontAwesomeIcon.Comment : FontAwesomeIcon.Plus;

            if (!Menuezeile($"##neu{vorlage}", breite, emote == 0 ? 0 : EmoteCatalog.IconOf(data, emote), symbol, spielname ?? name, zusatz))
                continue;

            var neu = RulePresets.Create(vorlage, Loc.Current == Language.German);
            neu.Name = spielname ?? neu.Name;
            NimmRegelAuf(neu);
        }

        ImGui.EndPopup();
    }

    private void DrawEmoteTreffer(float breite)
    {
        if (gefiltertNach != vorlagenSuche)
        {
            gefiltertNach = vorlagenSuche;
            emoteTreffer = [.. EmoteCatalog.All(data).Where(e => Passt(e, vorlagenSuche))];
        }

        ImGui.BeginChild("vorlagentreffer", new Vector2(breite, Widgets.S(200)));

        if (emoteTreffer.Count == 0)
            ImGui.TextColored(Theme.Muted, Loc.T("No emote found.", "Kein Emote gefunden."));

        var groesse = new Vector2(ImGui.GetContentRegionAvail().X, ImGui.GetFrameHeight());
        foreach (var emote in emoteTreffer)
        {
            // Unsichtbare Zeilen nur als Platzhalter, ein Buchstabe trifft Hunderte Emotes.
            if (!ImGui.IsRectVisible(groesse))
            {
                ImGui.Dummy(groesse);
                continue;
            }

            if (!Menuezeile($"##treffer{emote.Id}", groesse.X, emote.Icon, FontAwesomeIcon.Plus, emote.Name, emote.Command))
                continue;

            NimmRegelAuf(RulePresets.ForEmote(emote.Id, emote.Name, Loc.Current == Language.German));
            // Ein Klick im Kindfenster schließt das Menü nicht von selbst.
            ImGui.CloseCurrentPopup();
        }

        ImGui.EndChild();
        ImGui.Separator();
    }

    private static bool Passt(EmoteEntry emote, string suche) =>
        emote.Name.Contains(suche, StringComparison.CurrentCultureIgnoreCase) ||
        emote.Command.Contains(suche, StringComparison.CurrentCultureIgnoreCase);

    private static bool Menuezeile(string id, float breite, uint spielIcon, FontAwesomeIcon symbol, string name, string zusatz)
    {
        var zeile = ImGui.GetFrameHeight();
        var groesse = zeile - 4;
        var pos = ImGui.GetCursorScreenPos();
        var gewaehlt = Widgets.MenuEntry(id, size: new Vector2(breite, zeile));
        var draw = ImGui.GetWindowDrawList();

        if (spielIcon != 0)
            Widgets.GameIconAt(pos + new Vector2(4, 2), spielIcon, groesse);
        else
            Widgets.IconAt(draw, pos + new Vector2(4, 2), new Vector2(groesse), symbol, Theme.Accent);

        var text = pos + new Vector2(groesse + 14, (zeile - ImGui.GetTextLineHeight()) / 2);
        draw.AddText(text, Theme.U32(Theme.Text), name);
        draw.AddText(text + new Vector2(ImGui.CalcTextSize(name).X + 10, 0), Theme.U32(Theme.Muted), zusatz);

        return gewaehlt;
    }

    private void NimmRegelAuf(Rule regel)
    {
        config.Rules.Add(regel);
        ausgewaehlt = config.Rules.Count - 1;
        save();
    }

    private (string Name, string Zusatz) Vorlagentext(RulePreset vorlage) => vorlage switch
    {
        RulePreset.Hug => (Loc.T("Hug", "Umarmen"), Befehle(vorlage)),
        RulePreset.Pet => (Loc.T("Pet", "Streicheln"), Befehle(vorlage)),
        RulePreset.Dote => (Loc.T("Dote", "Kussregen"), Befehle(vorlage)),
        RulePreset.Chat => (Loc.T("Words in chat", "Wörter im Chat"), Loc.T("e.g. love you", "z. B. hab dich lieb")),
        _ => (Loc.T("Empty rule", "Leere Regel"), Loc.T("set up yourself", "selbst einrichten")),
    };

    private string Befehle(RulePreset vorlage) =>
        string.Join(", ", RulePresets.EmoteIds(vorlage).Select(id => EmoteCatalog.Find(data, id)?.Command).OfType<string>());

    private void DrawRegelkarte(int index, Rule regel)
    {
        var befunde = RuleHealth.Check(regel);
        var schlimmste = RuleHealth.Worst(befunde);

        var geklickt = Widgets.Card($"rule{index}", breite =>
        {
            var start = ImGui.GetCursorScreenPos();
            var zeile = ImGui.GetTextLineHeight();

            ImGui.SetCursorScreenPos(start + new Vector2(0, (zeile - Widgets.S(16)) / 2 + 1));
            var an = regel.Enabled;
            if (Widgets.Toggle($"on{index}", ref an))
            {
                regel.Enabled = an;
                save();
            }

            var art = IstEmoteRegel(regel) ? "Emote" : "Chat";
            var artBreite = Widgets.PillWidth(art, false);
            var rechts = start.X + breite;
            var warnBreite = 0f;

            var warnSymbol = schlimmste == HealthSeverity.Blockierend ? FontAwesomeIcon.TimesCircle : FontAwesomeIcon.ExclamationTriangle;

            if (schlimmste is >= HealthSeverity.Warnung)
            {
                ImGui.PushFont(UiBuilder.IconFont);
                warnBreite = ImGui.CalcTextSize(warnSymbol.ToIconString()).X + Widgets.S(6);
                ImGui.PopFont();
            }

            var nameStart = new Vector2(start.X + Widgets.S(38), start.Y);
            var nameEnde = new Vector2(rechts - artBreite - warnBreite - Widgets.S(6), start.Y + zeile + 2);
            ImGui.SetCursorScreenPos(nameStart);
            var nameFarbe = regel.Enabled ? Theme.Text : Theme.Muted;
            ImGui.PushClipRect(nameStart, nameEnde, true);
            ImGui.TextColored(nameFarbe, regel.Name);
            ImGui.PopClipRect();

            if (ImGui.CalcTextSize(regel.Name).X > nameEnde.X - nameStart.X && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(nameStart, nameEnde))
                ImGui.SetTooltip(regel.Name);

            if (warnBreite > 0)
            {
                ImGui.SetCursorScreenPos(new Vector2(rechts - artBreite - warnBreite, start.Y));
                Widgets.Icon(warnSymbol, schlimmste == HealthSeverity.Blockierend ? Theme.Danger : Theme.Warning);
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip(string.Join("\n", befunde.Where(b => b.Severity >= HealthSeverity.Warnung).Select(b => Loc.T(b.Message, b.MessageDe))));
            }

            ImGui.SetCursorScreenPos(new Vector2(rechts - artBreite, start.Y - Widgets.S(2)));
            Widgets.Pill(art, Theme.Border, Theme.Muted);

            ImGui.SetCursorScreenPos(new Vector2(start.X + Widgets.S(38), start.Y + zeile + Widgets.S(3)));
            ImGui.TextColored(Theme.Muted, Standzeile(regel));
        }, ausgewaehlt == index, 10);

        if (geklickt)
            ausgewaehlt = index;
    }

    private void DrawEditorKopf(Rule regel)
    {
        var abstand = ImGui.GetStyle().ItemSpacing.X;
        var knoepfe = Widgets.IconButtonWidth(FontAwesomeIcon.ArrowUp) + Widgets.IconButtonWidth(FontAwesomeIcon.ArrowDown)
                    + Widgets.IconButtonWidth(FontAwesomeIcon.Copy) + Widgets.IconButtonWidth(FontAwesomeIcon.Trash) + abstand * 4;

        var name = regel.Name;
        ImGui.SetNextItemWidth(-knoepfe);
        if (Widgets.TextField("##name", Loc.T("Rule name", "Regelname"), ref name, 64))
        {
            regel.Name = name;
            save();
        }

        var reihenfolge = Loc.T("Among equally specific rules, the upper one shows its title.", "Bei gleich genauen Regeln zeigt die obere ihren Titel.");
        var kannHoch = ausgewaehlt > 0;
        var kannRunter = ausgewaehlt < config.Rules.Count - 1;

        ImGui.SameLine();
        ImGui.BeginDisabled(!kannHoch);
        var hoch = Widgets.IconButton("up", FontAwesomeIcon.ArrowUp);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip($"{Loc.T("Move up.", "Nach oben.")} {reihenfolge}");

        ImGui.SameLine();
        ImGui.BeginDisabled(!kannRunter);
        var runter = Widgets.IconButton("down", FontAwesomeIcon.ArrowDown);
        ImGui.EndDisabled();
        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip($"{Loc.T("Move down.", "Nach unten.")} {reihenfolge}");

        ImGui.SameLine();
        if (Widgets.IconButton("dup", FontAwesomeIcon.Copy, Loc.T("Duplicate: same settings. Rules for the same emotes or words share their count.", "Duplizieren: gleiche Einstellungen. Regeln für dieselben Emotes oder Wörter teilen sich den Stand.")))
        {
            config.Rules.Insert(ausgewaehlt + 1, regel.Copy($"{regel.Name} {Loc.T("(copy)", "(Kopie)")}"));
            ausgewaehlt++;
            save();
            return;
        }

        ImGui.SameLine();

        if (Widgets.ShiftButton("del", FontAwesomeIcon.Trash, new("delete this rule - its counts are kept", "diese Regel zu löschen - die Zählerstände bleiben erhalten")))
        {
            config.Rules.RemoveAt(ausgewaehlt);
            ausgewaehlt = Math.Min(ausgewaehlt, config.Rules.Count - 1);
            save();
            return;
        }

        if (hoch && kannHoch)
            Tausche(ausgewaehlt, ausgewaehlt - 1);
        else if (runter && kannRunter)
            Tausche(ausgewaehlt, ausgewaehlt + 1);
    }
}
