using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Plugin.Services;
using EnCounter.Core;
using EnCounter.Ui;

namespace EnCounter;

public sealed partial class ConfigWindow
{
    private enum Bereich { Trigger, Title, Look, Reaction }

    private enum Art { Emotes, Chat }

    private static readonly Bereich[] Bereiche = [Bereich.Trigger, Bereich.Title, Bereich.Look, Bereich.Reaction];
    private static readonly Art[] Arten = [Art.Emotes, Art.Chat];
    private static readonly CountDirection[] Richtungen = [CountDirection.Received, CountDirection.Given, CountDirection.Both];

    private sealed record ArtMerker(
        Rule Regel, LocText Hinweis, List<ChatChannel> Kanaele, List<string> TriggerTexte,
        bool EigenerName, List<uint> EmoteIds);

    private Bereich bereich;
    private ArtMerker? artMerker;

    private void DrawEditor(Rule regel)
    {
        if (artMerker is not null && artMerker.Regel != regel)
            artMerker = null;

        var platz = ImGui.GetContentRegionAvail().X;
        if (platz < Widgets.S(800))
        {
            DrawEditorKopf(regel);
            if (Gewaehlt != regel)
                return;

            DrawTitelVorschau(regel, kompakt: true);
            DrawBefunde(regel);
            DrawBereich(regel);
            return;
        }

        var vorschau = Math.Clamp(platz * 0.32f, Widgets.S(300), Widgets.S(440));
        ImGui.BeginChild("links", new Vector2(platz - vorschau - Widgets.S(14), 0));
        DrawEditorKopf(regel);
        var nochDa = Gewaehlt == regel;
        if (nochDa)
        {
            ImGui.Spacing();
            DrawBereich(regel);
        }
        ImGui.EndChild();

        if (!nochDa)
            return;

        ImGui.SameLine(0, Widgets.S(14));
        ImGui.BeginChild("vorschau", Vector2.Zero);
        Widgets.SectionHeader(Loc.T("Preview", "Vorschau"));
        DrawTitelVorschau(regel, kompakt: false);
        DrawBefunde(regel);
        ImGui.EndChild();
    }

    private static void DrawBefunde(Rule regel)
    {
        var befunde = RuleHealth.Check(regel).Where(b => b.Severity >= HealthSeverity.Warnung).ToList();
        if (befunde.Count == 0)
            return;

        foreach (var befund in befunde.OrderByDescending(b => b.Severity))
        {
            ImGui.PushStyleColor(ImGuiCol.Text, befund.Severity == HealthSeverity.Blockierend ? Theme.Danger : Theme.Warning);
            ImGui.TextWrapped(Loc.T(befund.Message, befund.MessageDe));
            ImGui.PopStyleColor();
        }

        ImGui.Spacing();
    }

    private void DrawBereich(Rule regel)
    {
        Widgets.Segmented("bereich", Bereiche, Bereichsname, ref bereich, ImGui.GetContentRegionAvail().X);
        ImGui.Spacing();

        // Je Bereich ein eigener Scrollstand.
        ImGui.BeginChild($"inhalt{bereich}", Vector2.Zero);
        switch (bereich)
        {
            case Bereich.Trigger:
                DrawAusloeser(regel);
                break;
            case Bereich.Title:
                DrawVorlagen(regel);
                break;
            case Bereich.Look:
                DrawFarben(regel);
                break;
            default:
                DrawReaktion(regel);
                break;
        }

        ImGui.EndChild();
    }

    private static string Bereichsname(Bereich b) => b switch
    {
        Bereich.Trigger => Loc.T("Trigger", "Auslöser"),
        Bereich.Title => Loc.T("Title", "Titel"),
        Bereich.Look => Loc.T("Look", "Aussehen"),
        _ => Loc.T("Reaction", "Reaktion"),
    };

    private static bool IstEmoteRegel(Rule regel) =>
        regel.Channels.Contains(ChatChannel.StandardEmote) ||
        regel.Channels.Contains(ChatChannel.CustomEmote);

    private static void Abschnitt(string titel, string? hilfe, Action<float> inhalt)
    {
        Widgets.SectionHeader(titel, hilfe);
        Widgets.Card(titel, breite =>
        {
            ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + breite);
            inhalt(breite);
            ImGui.PopTextWrapPos();
        });
        ImGui.Spacing();
    }

    private void DrawTitelVorschau(Rule regel, bool kompakt)
    {
        var beide = IstEmoteRegel(regel) && regel.Direction == CountDirection.Both;

        Widgets.Card("vorschau", breite =>
        {
            DrawVorschauzeile(regel, beide, outgoing: false, kompakt, breite);
            if (beide)
                DrawVorschauzeile(regel, beide, outgoing: true, kompakt, breite);

            if (kompakt)
                return;

            var beispiel = regel.ShowName
                ? $"{Loc.T("Example", "Beispiel")}: {TitleTemplate.ExampleName}, {TitleTemplate.ExamplePersonalCount}"
                : Loc.T($"Example: {TitleTemplate.ExampleTotalCount} in total", $"Beispiel: {TitleTemplate.ExampleTotalCount} insgesamt");
            ImGui.TextColored(Theme.Muted, beispiel);
        }, padding: kompakt ? 8f : 12f);

        ImGui.Spacing();
    }

    private void DrawVorschauzeile(Rule regel, bool beide, bool outgoing, bool kompakt, float breite)
    {
        var text = TitleTemplate.Preview(regel, outgoing);
        var zaehler = $"{text.Length} / {TitleTemplate.MaxTitleLength}";
        var zaehlerFarbe = text.Length > TitleTemplate.MaxTitleLength ? Theme.Danger : Theme.Muted;
        var richtung = Richtungsname(outgoing ? CountDirection.Given : CountDirection.Received);
        var draw = ImGui.GetWindowDrawList();
        var start = ImGui.GetCursorScreenPos();

        if (!kompakt)
        {
            if (beide)
                ImGui.TextColored(Theme.Muted, richtung);

            var titel = ImGui.GetCursorScreenPos();
            draw.PushClipRect(titel, new Vector2(start.X + breite, titel.Y + ImGui.GetTextLineHeight() + 3), true);
            ZeichneTitel(regel, text, titel + Vector2.One);
            draw.PopClipRect();
            ImGui.Dummy(new Vector2(breite, ImGui.GetTextLineHeight() + 2));

            var knopf = ImGui.GetCursorScreenPos();
            DrawZeigeknopf(regel, text, outgoing, kompakt: false);
            draw.AddText(new Vector2(start.X + breite - ImGui.CalcTextSize(zaehler).X, knopf.Y + ImGui.GetStyle().FramePadding.Y), Theme.U32(zaehlerFarbe), zaehler);
            ImGui.Spacing();
            return;
        }

        var hoehe = ImGui.GetFrameHeight();
        var mitte = start.Y + (hoehe - ImGui.GetTextLineHeight()) / 2;
        var x = start.X;
        if (beide)
        {
            var flaeche = new Vector2(Widgets.S(20), hoehe);
            Widgets.IconAt(draw, start, flaeche, outgoing ? FontAwesomeIcon.ArrowRight : FontAwesomeIcon.ArrowLeft, Theme.Accent);
            ImGui.Dummy(flaeche);
            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(richtung);
            x += flaeche.X + 6;
        }

        var auge = Widgets.IconButtonWidth(FontAwesomeIcon.Eye);
        var zaehlerX = start.X + breite - auge - 6 - ImGui.CalcTextSize(zaehler).X;

        draw.PushClipRect(new Vector2(x - 1, start.Y), new Vector2(zaehlerX - 6, start.Y + hoehe), true);
        ZeichneTitel(regel, text, new Vector2(x, mitte));
        draw.PopClipRect();

        draw.AddText(new Vector2(zaehlerX, mitte), Theme.U32(zaehlerFarbe), zaehler);
        ImGui.SetCursorScreenPos(new Vector2(start.X + breite - auge, start.Y));
        DrawZeigeknopf(regel, text, outgoing, kompakt: true);
    }

    private void DrawZeigeknopf(Rule regel, string text, bool outgoing, bool kompakt)
    {
        var grund = !HonorificDa() ? Loc.T("Honorific is missing.", "Honorific fehlt.")
            : eigeneCid() == 0 ? Loc.T("Log in with a character first.", "Logge dich erst mit einem Charakter ein.")
            : text.Length == 0 ? Loc.T("The title is empty.", "Der Titel ist leer.")
            : text.Length > TitleTemplate.MaxTitleLength ? Loc.T("The title is too long.", "Der Titel ist zu lang.")
            : null;

        var beschriftung = Loc.T("Show in game", "Im Spiel zeigen");
        ImGui.BeginDisabled(grund is not null);
        var geklickt = kompakt
            ? Widgets.IconButton($"zeig{outgoing}", FontAwesomeIcon.Eye)
            : Widgets.Button($"{beschriftung}##{outgoing}");
        ImGui.EndDisabled();

        if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
            ImGui.SetTooltip(grund ?? $"{beschriftung}. {Loc.T("Nothing is counted.\nPlayers who sync with you may see the sample title.", "Dabei wird nichts gezählt.\nMitspieler mit Sync-Plugin können den Beispieltitel sehen.")}");

        if (geklickt && grund is null)
            presenter.Show(text, regel);
    }

    private static readonly Vector2[] GlowRichtungen =
    [
        new(-1, -1), new(0, -1), new(1, -1), new(-1, 0), new(1, 0), new(-1, 1), new(0, 1), new(1, 1),
    ];

    private static void ZeichneTitel(Rule regel, string text, Vector2 start)
    {
        var draw = ImGui.GetWindowDrawList();

        if (text.Length == 0)
        {
            draw.AddText(start, Theme.U32(Theme.Muted), Loc.T("(empty)", "(leer)"));
        }
        else if (!regel.UseColours)
        {
            draw.AddText(start, Theme.U32(Theme.Text), text);
        }
        else
        {
            var farbe = new Vector4(regel.ColourR, regel.ColourG, regel.ColourB, 1f);
            var glow = new Vector4(regel.GlowR, regel.GlowG, regel.GlowB, 1f);
            var zweite = new Vector4(regel.Colour3R, regel.Colour3G, regel.Colour3B, 1f);

            var zeichen = new List<(string Text, float X)>();
            var x = 0f;
            foreach (var rune in text.EnumerateRunes())
            {
                var s = rune.ToString();
                zeichen.Add((s, x));
                x += ImGui.CalcTextSize(s).X;
            }

            var glowFarbe = Theme.U32(glow);
            foreach (var versatz in GlowRichtungen)
            {
                if (regel.UseGradient)
                    foreach (var (z, zx) in zeichen)
                        draw.AddText(start + versatz + new Vector2(zx, 0), glowFarbe, z);
                else
                    draw.AddText(start + versatz, glowFarbe, text);
            }

            if (regel.UseGradient)
            {
                for (var i = 0; i < zeichen.Count; i++)
                {
                    var t = zeichen.Count > 1 ? i / (float)(zeichen.Count - 1) : 0f;
                    draw.AddText(start + new Vector2(zeichen[i].X, 0), Theme.U32(Vector4.Lerp(farbe, zweite, t)), zeichen[i].Text);
                }
            }
            else
            {
                draw.AddText(start, Theme.U32(farbe), text);
            }
        }
    }

    private void DrawAusloeser(Rule regel)
    {
        var istEmote = IstEmoteRegel(regel);
        DrawArtwahl(regel, istEmote);

        if (istEmote)
        {
            DrawRichtung(regel);
            DrawEmoteAuswahl(regel);
        }
        else
        {
            DrawKanaele(regel);
            DrawTrigger(regel);
        }

        DrawNurVon(regel);
        DrawBremse(regel);
    }

    private void DrawNurVon(Rule regel)
    {
        var hilfe = Loc.T("Only these people count - and this rule's text wins over a general one.\n" +
                          "Enter the full name and world, for example: Stella Nordlys@Shiva.\n" +
                          "Names are only unique per world, so partial names never match.",
                          "Nur diese Personen zählen - und der Text dieser Regel hat Vorrang vor einer allgemeinen.\n" +
                          "Gib den vollen Namen mit Welt ein, etwa Stella Nordlys@Shiva.\n" +
                          "Namen sind nur pro Welt eindeutig, deshalb treffen Teilnamen nie zu.");

        Abschnitt(Loc.T("Only from", "Nur von"), hilfe, breite =>
        {
            if (regel.OnlyFrom.Count == 0)
                ImGui.TextColored(Theme.Muted, Loc.T("Anyone counts.", "Alle zählen."));

            var entfernen = -1;
            var erste = true;
            for (var i = 0; i < regel.OnlyFrom.Count; i++)
            {
                var name = regel.OnlyFrom[i];
                var vollstaendig = RuleMatcher.IstVollstaendig(name);
                var beschriftung = vollstaendig ? TitleTemplate.FirstName(name) : name;
                var tooltip = vollstaendig ? name : Loc.T("Incomplete - never matches. Use Firstname Lastname@World.", "Unvollständig - trifft nie zu. Nutze Vorname Nachname@Welt.");

                Widgets.Flow(ref erste, Widgets.TagChipWidth(beschriftung, false), 12f);
                if (Widgets.TagChip($"per{i}", beschriftung, vollstaendig ? null : Theme.Danger, 0, tooltip))
                    entfernen = i;
            }

            if (entfernen >= 0)
            {
                regel.OnlyFrom.RemoveAt(entfernen);
                save();
            }

            if (regel.OnlyFrom.Count > 0)
                ImGui.Spacing();

            var abstand = ImGui.GetStyle().ItemSpacing.X;
            var ziel = aktuellesZiel();
            var hinzufuegen = Loc.T("Add", "Hinzufügen");
            var aktuellesZielText = Loc.T("Current target", "Aktuelles Ziel");
            var feld = breite - Widgets.ButtonWidth(hinzufuegen) - Widgets.ButtonWidth(aktuellesZielText) - abstand * 2;
            var eigeneZeile = feld < Widgets.S(190);

            ImGui.SetNextItemWidth(eigeneZeile ? breite : feld);
            Widgets.TextField("##newperson", Loc.T("Firstname Lastname@World", "Vorname Nachname@Welt"), ref neuerName, 64);

            if (!eigeneZeile)
                ImGui.SameLine();
            if (Widgets.Button($"{hinzufuegen}##person") && !string.IsNullOrWhiteSpace(neuerName))
            {
                regel.OnlyFrom.Add(neuerName.Trim());
                neuerName = string.Empty;
                save();
            }

            ImGui.SameLine();

            ImGui.BeginDisabled(ziel is null);
            var gewaehlt = Widgets.Button(aktuellesZielText);
            ImGui.EndDisabled();

            if (ziel is null)
            {
                if (ImGui.IsItemHovered(ImGuiHoveredFlags.AllowWhenDisabled))
                    ImGui.SetTooltip(Loc.T("Target a player in game to use this.", "Wähle im Spiel einen Spieler als Ziel, um das zu nutzen."));
            }
            else
            {
                if (ImGui.IsItemHovered())
                    ImGui.SetTooltip(Loc.T($"Add {ziel}", $"{ziel} hinzufügen"));

                if (gewaehlt && !regel.OnlyFrom.Contains(ziel, StringComparer.CurrentCultureIgnoreCase))
                {
                    regel.OnlyFrom.Add(ziel);
                    save();
                }
            }
        });
    }

    private void DrawArtwahl(Rule regel, bool istEmote)
    {
        Abschnitt(Loc.T("Listens to", "Hört auf"), null, breite =>
        {
            var art = istEmote ? Art.Emotes : Art.Chat;
            if (Widgets.Segmented("art", Arten, a => a == Art.Emotes ? "Emotes" : "Chat", ref art, breite))
                WechsleArt(regel, istEmote, art);

            ImGui.TextColored(Theme.Muted, istEmote
                ? Loc.T("Counts emotes like /hug or /dote, taken straight from the game.", "Zählt Emotes wie /hug oder /dote, direkt aus dem Spiel.")
                : Loc.T("Counts chat messages containing one of your trigger words.", "Zählt Chatnachrichten, die eines deiner Triggerwörter enthalten."));

            if (artMerker is not null && artMerker.Regel == regel)
            {
                ImGui.AlignTextToFramePadding();
                ImGui.TextUnformatted(artMerker.Hinweis.ToString());
                ImGui.SameLine();
                if (Widgets.Button(Loc.T("Undo", "Rückgängig")))
                {
                    regel.Channels.Clear();
                    regel.Channels.AddRange(artMerker.Kanaele);
                    regel.TriggerTexts.Clear();
                    regel.TriggerTexts.AddRange(artMerker.TriggerTexte);
                    regel.RequiresOwnName = artMerker.EigenerName;
                    regel.EmoteIds.Clear();
                    regel.EmoteIds.AddRange(artMerker.EmoteIds);
                    artMerker = null;
                    save();
                    return;
                }
            }

            // Regeln aus älteren Fassungen: Die Chatkanäle sind hier unsichtbar, zählen aber weiter.
            if (!istEmote)
                return;

            var uebrig = regel.Channels.Count(k => !Emotekanaele.Contains(k));

            if (uebrig > 0)
            {
                ImGui.AlignTextToFramePadding();
                ImGui.TextColored(Theme.Danger, Loc.T($"This rule also still listens to {uebrig} chat channel(s).",
                    uebrig == 1 ? "Diese Regel hört außerdem noch auf 1 Chatkanal." : $"Diese Regel hört außerdem noch auf {uebrig} Chatkanäle."));
                ImGui.SameLine();

                if (Widgets.Button(Loc.T("Remove them", "Entfernen")))
                {
                    regel.Channels.RemoveAll(k => !Emotekanaele.Contains(k));
                    save();
                }
            }

            var textreste = regel.TriggerTexts.Count > 0 || regel.RequiresOwnName;
            if (!textreste)
                return;

            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(Theme.Warning, Loc.T("Trigger words or the name check are left over and ignored for emotes.",
                "Triggerwörter oder die Namensprüfung sind übrig und werden bei Emotes ignoriert."));
            ImGui.SameLine();

            if (!Widgets.Button(Loc.T("Clear them", "Löschen")))
                return;

            regel.TriggerTexts.Clear();
            regel.RequiresOwnName = false;
            save();
        });
    }

    private void WechsleArt(Rule regel, bool istEmote, Art neu)
    {
        if (istEmote == (neu == Art.Emotes))
            return;

        artMerker = new ArtMerker(regel, neu == Art.Chat ? new LocText("Switched to Chat.", "Zu Chat gewechselt.") : new LocText("Switched to Emotes.", "Zu Emotes gewechselt."),
            [.. regel.Channels], [.. regel.TriggerTexts], regel.RequiresOwnName, [.. regel.EmoteIds]);

        if (neu == Art.Chat)
        {
            foreach (var k in Emotekanaele)
                regel.Channels.Remove(k);

            if (regel.Channels.Count == 0)
                regel.Channels.Add(ChatChannel.Say);
        }
        else
        {
            regel.Channels.Clear();
            regel.Channels.AddRange(Emotekanaele);
        }

        save();
    }

    private void DrawKanaele(Rule regel)
    {
        Abschnitt(Loc.T("Channels", "Kanäle"), null, _ =>
        {
            var spalten = Kanalspalten;
            DrawKanalgruppe(regel, Loc.T("General", "Allgemein"), spalten[0]);
            DrawKanalgruppe(regel, Loc.T("Group", "Gruppe"), spalten[1].Concat(spalten[2]));
            DrawKanalgruppe(regel, "Linkshells", Linkshells.Select((k, i) => ($"{i + 1}", k)));
            DrawKanalgruppe(regel, Loc.T("Cross-world linkshells", "Weltenübergreifende Linkshells"), WeltLinkshells.Select((k, i) => ($"{i + 1}", k)));
        });
    }

    private void DrawKanalgruppe(Rule regel, string titel, IEnumerable<(string Beschriftung, ChatChannel Kanal)> kanaele)
    {
        ImGui.TextColored(Theme.Muted, titel);

        var erste = true;
        foreach (var (beschriftung, kanal) in kanaele)
        {
            Widgets.Flow(ref erste, Widgets.ChipWidth(beschriftung), 12f);
            Kanalchip(regel, beschriftung, kanal);
        }

        ImGui.Spacing();
    }

    private void Kanalchip(Rule regel, string beschriftung, ChatChannel kanal)
    {
        var an = regel.Channels.Contains(kanal);

        if (!Widgets.Chip(kanal.ToString(), beschriftung, an))
            return;

        if (an)
            regel.Channels.Remove(kanal);
        else
            regel.Channels.Add(kanal);

        save();
    }

    private void DrawTrigger(Rule regel)
    {
        Abschnitt(Loc.T("Trigger words", "Triggerwörter"),
            Loc.T("Any of these must appear in the message. Empty: every message counts.", "Eines davon muss in der Nachricht vorkommen. Leer: Jede Nachricht zählt."), breite =>
        {
            if (regel.TriggerTexts.Count == 0)
                ImGui.TextColored(Theme.Muted, Loc.T("Empty: every message counts.", "Leer: Jede Nachricht zählt."));

            var entfernen = -1;
            var erste = true;
            for (var i = 0; i < regel.TriggerTexts.Count; i++)
            {
                var wort = regel.TriggerTexts[i];
                Widgets.Flow(ref erste, Widgets.TagChipWidth(wort, false), 12f);
                if (Widgets.TagChip($"trg{i}", wort))
                    entfernen = i;
            }

            if (entfernen >= 0)
            {
                regel.TriggerTexts.RemoveAt(entfernen);
                save();
            }

            if (regel.TriggerTexts.Count > 0)
                ImGui.Spacing();

            var hinzufuegen = Loc.T("Add", "Hinzufügen");
            ImGui.SetNextItemWidth(Math.Max(Widgets.S(120), breite - Widgets.ButtonWidth(hinzufuegen) - ImGui.GetStyle().ItemSpacing.X));
            var enter = Widgets.TextField("##newtrigger", Loc.T("Add a word or phrase…", "Wort oder Satz hinzufügen…"), ref neuerTrigger, 128,
                ImGuiInputTextFlags.EnterReturnsTrue);
            ImGui.SameLine();
            var knopf = Widgets.Button($"{hinzufuegen}##trigger");

            if ((enter || knopf) && !string.IsNullOrWhiteSpace(neuerTrigger))
            {
                regel.TriggerTexts.Add(neuerTrigger.Trim());
                neuerTrigger = string.Empty;
                save();
            }

            // Enter nimmt dem Feld den Fokus; für mehrere Wörter hintereinander soll er bleiben.
            if (enter)
                ImGui.SetKeyboardFocusHere(-1);

            ImGui.Spacing();

            var eigenerName = regel.RequiresOwnName;
            if (Widgets.ToggleRow(Loc.T("Message must contain my name", "Nachricht muss meinen Namen enthalten"), ref eigenerName, breite,
                    Loc.T("Ignored in Tell - those are addressed to you anyway.", "Bei Flüstern ignoriert - die sind ohnehin an dich gerichtet.")))
            {
                regel.RequiresOwnName = eigenerName;
                save();
            }
        });
    }

    private void DrawRichtung(Rule regel)
    {
        Abschnitt(Loc.T("Direction", "Richtung"), null, breite =>
        {
            var richtung = regel.Direction;
            if (Widgets.Segmented("richtung", Richtungen, Richtungsname, ref richtung, breite))
            {
                regel.Direction = richtung;
                save();
            }

            ImGui.TextColored(Theme.Muted, Loc.T("The counter is always kept per other person, never for yourself.", "Der Zähler läuft immer pro anderer Person, nie für dich selbst."));
        });
    }

    private static string Richtungsname(CountDirection richtung) => richtung switch
    {
        CountDirection.Received => Loc.T("They emote me", "Sie emoten mich"),
        CountDirection.Given => Loc.T("I emote them", "Ich emote sie"),
        _ => Loc.T("Both", "Beides"),
    };

    private void DrawBremse(Rule regel)
    {
        Abschnitt(Loc.T("Spam guard", "Spam-Schutz"), null, breite =>
        {
            var sekunden = regel.CooldownSeconds;
            if (Sekundenregler(Loc.T("Cooldown per person", "Cooldown pro Person"), ref sekunden, 0, breite))
            {
                regel.CooldownSeconds = sekunden;
                save();
            }

            ImGui.TextColored(Theme.Muted, sekunden == 0
                ? Loc.T("Every single event counts - a macro can run the number up.", "Jedes einzelne Ereignis zählt - ein Makro kann die Zahl hochtreiben.")
                : Loc.T($"The same person counts again after {sekunden}s at the earliest.", $"Dieselbe Person zählt frühestens nach {sekunden} s wieder."));
        });
    }

    private static bool Sekundenregler(string titel, ref int sekunden, int min, float breite, int max = 60)
    {
        var start = ImGui.GetCursorScreenPos();
        var titelBreite = Widgets.S(170);
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(titel);
        ImGui.SetCursorScreenPos(start + new Vector2(titelBreite, 0));

        var wert = (float)sekunden;
        var format = sekunden == 0 ? Loc.T("off", "aus") : "%.0f s";
        if (!Widgets.Slider($"##{titel}", ref wert, min, max, format, breite - titelBreite))
            return false;

        var neu = Math.Clamp((int)MathF.Round(wert), min, max);
        if (neu == sekunden)
            return false;

        sekunden = neu;
        return true;
    }

    private void DrawEmoteAuswahl(Rule regel)
    {
        Abschnitt("Emotes", null, breite =>
        {
            if (regel.EmoteIds.Count == 0)
            {
                Widgets.Pill(Loc.T("All emotes", "Alle Emotes"), Theme.Border, Theme.Text);
                ImGui.TextColored(Theme.Muted, regel.Direction == CountDirection.Given
                    ? Loc.T("Empty: every emote you aim at someone counts.", "Leer: Jedes Emote, das du auf jemanden richtest, zählt.")
                    : Loc.T("Empty: every emote aimed at you counts.", "Leer: Jedes Emote, das auf dich gerichtet ist, zählt."));
            }

            EmoteWahl(regel.EmoteIds, ref emoteSuche, breite);
        });
    }

    private void EmoteWahl(List<uint> gewaehlte, ref string suche, float breite)
    {
        var katalog = EmoteCatalog.All(data);
        uint entfernen = 0;
        var erste = true;
        foreach (var id in gewaehlte)
        {
            var eintrag = katalog.FirstOrDefault(e => e.Id == id);
            var name = eintrag?.Name ?? $"#{id}";

            Widgets.Flow(ref erste, Widgets.TagChipWidth(name, true), 12f);
            if (Widgets.TagChip($"emo{id}", name, null, eintrag?.Icon ?? 0))
                entfernen = id;
        }

        if (entfernen != 0)
        {
            gewaehlte.Remove(entfernen);
            save();
        }

        if (gewaehlte.Count > 0)
            ImGui.Spacing();

        ImGui.SetNextItemWidth(breite);
        Widgets.SearchField("##emotesuche", Loc.T("Add emote…", "Emote hinzufügen…"), ref suche);

        if (string.IsNullOrWhiteSpace(suche))
            return;

        var liste = new Vector2(breite, Widgets.S(180));
        var ecke = ImGui.GetCursorScreenPos();
        Bite.Fill(ImGui.GetWindowDrawList(), ecke, ecke + liste, Widgets.S(16f), Theme.U32(Theme.Input));
        Bite.Stroke(ImGui.GetWindowDrawList(), ecke, ecke + liste, Widgets.S(16f), Theme.U32(Theme.CardBorder));
        ImGui.PushStyleVar(ImGuiStyleVar.WindowPadding, new Vector2(10, 8));
        ImGui.BeginChild("emoteliste", liste, false, ImGuiWindowFlags.AlwaysUseWindowPadding);
        ImGui.PopStyleVar();

        var treffer = 0;
        var zeile = ImGui.GetFrameHeight();
        foreach (var emote in katalog)
        {
            if (gewaehlte.Contains(emote.Id))
                continue;

            if (!Passt(emote, suche))
                continue;

            if (++treffer > 40)
            {
                ImGui.TextColored(Theme.Muted, Loc.T("...more matches, refine the search.", "...weitere Treffer, grenze die Suche ein."));
                break;
            }

            var pos = ImGui.GetCursorScreenPos();
            var gewaehlt = Widgets.MenuEntry($"##pick{emote.Id}", size: new Vector2(0, zeile));

            var draw = ImGui.GetWindowDrawList();
            var icon = zeile - 4;
            Widgets.GameIconAt(pos + new Vector2(2, 2), emote.Icon, icon);
            var textY = pos.Y + (zeile - ImGui.GetTextLineHeight()) / 2;
            var x = pos.X + icon + 10;
            draw.AddText(new Vector2(x, textY), Theme.U32(Theme.Text), emote.Name);
            draw.AddText(new Vector2(x + ImGui.CalcTextSize(emote.Name).X + 10, textY), Theme.U32(Theme.Muted), emote.Command);

            if (!gewaehlt)
                continue;

            gewaehlte.Add(emote.Id);
            suche = string.Empty;
            save();
            break;
        }

        if (treffer == 0)
            ImGui.TextColored(Theme.Muted, Loc.T("Nothing found.", "Nichts gefunden."));

        ImGui.EndChild();
    }

    private string reaktionSuche = string.Empty;

    private static readonly ReactionEmote[] Reaktionsarten = [ReactionEmote.Same, ReactionEmote.Custom];
    private static readonly ReactionTarget[] Reaktionsziele = [ReactionTarget.Person, ReactionTarget.None];

    private void DrawReaktion(Rule regel)
    {
        var grund = !IstEmoteRegel(regel)
                ? Loc.T("Only emote rules can react. This rule listens to chat.", "Nur Emote-Regeln können reagieren. Diese Regel hört auf den Chat.")
            : regel.Direction == CountDirection.Given
                ? Loc.T("This rule only counts emotes you give. Set the direction to They emote me or Both.", "Diese Regel zählt nur Emotes, die du selbst gibst. Stell die Richtung auf Sie emoten mich oder Beides.")
            : null;

        Abschnitt(Loc.T("Reaction", "Reaktion"), null, breite =>
        {
            if (grund is not null)
            {
                ImGui.TextColored(Theme.Muted, grund);
                return;
            }

            var an = regel.ReactionEnabled;
            if (Widgets.ToggleRow(Loc.T("React to emotes", "Auf Emotes reagieren"), ref an, breite))
            {
                regel.ReactionEnabled = an;
                save();
            }

            ImGui.TextColored(Theme.Warning, Loc.T("Your character acts without a click from you. Square Enix does not allow automation, so use this at your own risk.",
                "Dein Charakter handelt, ohne dass du klickst. Square Enix erlaubt keine Automatisierung, du nutzt das auf eigenes Risiko."));
            ImGui.TextColored(Theme.Muted, Loc.T("No reaction while counting is paused, in combat, cutscenes or area changes, while busy, mounted, crafting, gathering, casting, performing, unconscious or moving, or when the person is more than 15 yalms away. The reaction itself is not counted.",
                "Keine Reaktion bei Pause, im Kampf, in Zwischensequenzen, beim Gebietswechsel, wenn du beschäftigt, beritten, bewusstlos oder in Bewegung bist, beim Handwerken, Sammeln, Zaubern oder Musizieren und wenn die Person mehr als 15 Yalm entfernt ist. Die Reaktion selbst wird nicht mitgezählt."));
        });

        if (grund is not null || !regel.ReactionEnabled)
            return;

        Abschnitt(Loc.T("Answer with", "Antwortet mit"), null, breite =>
        {
            var art = regel.ReactionKind;
            if (Widgets.Segmented("reaktionsart", Reaktionsarten,
                    a => a == ReactionEmote.Same ? Loc.T("Same emote", "Dasselbe Emote") : Loc.T("My choice", "Eigene Auswahl"),
                    ref art, breite))
            {
                regel.ReactionKind = art;
                save();
            }

            if (regel.ReactionKind == ReactionEmote.Same)
                return;

            ImGui.TextColored(regel.ReactionEmoteIds.Count == 0 ? Theme.Warning : Theme.Muted, regel.ReactionEmoteIds.Count == 0
                ? Loc.T("Pick at least one emote, otherwise the rule does not react.", "Wähle mindestens ein Emote, sonst reagiert die Regel nicht.")
                : Loc.T("With several emotes, one is picked at random.", "Bei mehreren Emotes entscheidet der Zufall."));

            EmoteWahl(regel.ReactionEmoteIds, ref reaktionSuche, breite);
        });

        Abschnitt(Loc.T("Target", "Ziel"), null, breite =>
        {
            var ziel = regel.ReactionTarget;
            if (Widgets.Segmented("reaktionsziel", Reaktionsziele,
                    z => z == ReactionTarget.Person ? Loc.T("At the person", "Auf die Person") : Loc.T("No target", "Ohne Ziel"),
                    ref ziel, breite))
            {
                regel.ReactionTarget = ziel;
                save();
            }
        });

        Abschnitt(Loc.T("Pause", "Pause"), null, breite =>
        {
            var sekunden = regel.ReactionCooldownSeconds;
            if (Sekundenregler(Loc.T("Pause per person", "Pause pro Person"), ref sekunden,
                    ReactionScheduler.MinCooldownSeconds, breite, ReactionScheduler.MaxCooldownSeconds))
            {
                regel.ReactionCooldownSeconds = sekunden;
                save();
            }

            ImGui.TextColored(Theme.Muted, Loc.T($"The same person gets an answer again after {sekunden}s at the earliest.",
                $"Dieselbe Person bekommt frühestens nach {sekunden} s wieder eine Antwort."));
        });
    }

    private enum Zeige { Person, Gesamt }

    private enum Lage { Ueber, Unter }

    private static readonly Zeige[] ZeigeWerte = [Zeige.Person, Zeige.Gesamt];
    private static readonly Lage[] LageWerte = [Lage.Ueber, Lage.Unter];

    private readonly record struct Vorlagenfeld(string Id, Func<string> Lesen, Action<string> Setzen);

    // Die Platzhalter-Knöpfe stehen vor den Feldern und kennen nur das letzte Bild.
    private List<Vorlagenfeld> vorlagenfelder = [];
    private List<Vorlagenfeld> vorlagenfelderVorher = [];
    private string fokusFeld = string.Empty;

    private void DrawVorlagen(Rule regel)
    {
        vorlagenfelderVorher = vorlagenfelder;
        vorlagenfelder = [];

        Abschnitt(Loc.T("Shows", "Zeigt"), null, breite =>
        {
            var zeige = regel.ShowName ? Zeige.Person : Zeige.Gesamt;
            if (Widgets.Segmented("zeige", ZeigeWerte,
                    z => z == Zeige.Person ? Loc.T("One person's count", "Zähler einer Person") : Loc.T("Total across everyone", "Summe über alle"),
                    ref zeige, breite))
            {
                regel.ShowName = zeige == Zeige.Person;
                save();
            }

            ImGui.TextColored(Theme.Muted, regel.ShowName
                ? Loc.T("How often THIS person did it.", "Wie oft DIESE Person es getan hat.")
                : Loc.T("How often ANYONE did it.", "Wie oft IRGENDJEMAND es getan hat."));
        });

        var istEmote = IstEmoteRegel(regel);
        var beideRichtungen = istEmote && regel.Direction == CountDirection.Both;

        var hilfe = Loc.T("[Name] and [Count] are filled in.\n" +
                          "With a name, the title shows this person's count; if the name makes it too long, " +
                          "the template without a name is used instead.",
                          "[Name] und [Count] werden ersetzt.\n" +
                          "Mit Namen zeigt der Titel den Zähler dieser Person; wird er mit dem Namen zu lang, " +
                          "gilt stattdessen die Vorlage ohne Namen.");

        Abschnitt(Loc.T("Templates", "Vorlagen"), hilfe, breite =>
        {
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(Theme.Muted, Loc.T("Insert", "Einfügen"));
            foreach (var platzhalter in new[] { "[Name]", "[Count]" })
            {
                ImGui.SameLine();
                if (Widgets.Button(platzhalter))
                    FuegePlatzhalterEin(platzhalter);
            }

            if (istEmote && regel.Direction == CountDirection.Given)
                ImGui.TextColored(Theme.Warning, Loc.T("[Name] is the person you emoted, not the sender.", "[Name] ist die Person, auf die du das Emote gerichtet hast, nicht der Absender."));

            ImGui.Spacing();

            if (beideRichtungen)
                ImGui.TextUnformatted(Loc.T("When they emote you", "Wenn sie dich emoten"));

            DrawVorlagenpaar(regel,
                () => regel.PersonalTemplate, v => regel.PersonalTemplate = v,
                () => regel.GeneralTemplate, v => regel.GeneralTemplate = v,
                kuerzel: string.Empty, ersatz: null, breite);

            if (!beideRichtungen)
                return;

            ImGui.Spacing();
            ImGui.TextUnformatted(Loc.T("When you emote them", "Wenn du sie emotest"));
            ImGui.TextColored(Theme.Muted, Loc.T("Leave empty to use the templates above.", "Leer lassen, um die Vorlagen oben zu nutzen."));

            DrawVorlagenpaar(regel,
                () => regel.GivenPersonalTemplate, v => regel.GivenPersonalTemplate = v,
                () => regel.GivenGeneralTemplate, v => regel.GivenGeneralTemplate = v,
                kuerzel: "given", ersatz: regel, breite);
        });

        Abschnitt(Loc.T("Display", "Anzeige"), null, breite =>
        {
            var sekunden = regel.DisplaySeconds;
            if (Sekundenregler(Loc.T("Seconds shown", "Sekunden sichtbar"), ref sekunden, 1, breite))
            {
                regel.DisplaySeconds = sekunden;
                save();
            }

            ImGui.Spacing();

            var lage = regel.IsPrefix ? Lage.Ueber : Lage.Unter;
            if (Widgets.Segmented("lage", LageWerte, l => l == Lage.Ueber ? Loc.T("Above the name", "Über dem Namen") : Loc.T("Below the name", "Unter dem Namen"), ref lage, breite))
            {
                regel.IsPrefix = lage == Lage.Ueber;
                save();
            }
        });
    }

    private void FuegePlatzhalterEin(string platzhalter)
    {
        var ziel = vorlagenfelderVorher.FirstOrDefault(f => f.Id == fokusFeld);
        if (ziel.Id is null && vorlagenfelderVorher.Count > 0)
            ziel = vorlagenfelderVorher[0];

        if (ziel.Id is null)
            return;

        var neu = ziel.Lesen() + platzhalter;
        ziel.Setzen(neu.Length > 128 ? neu[..128] : neu);
        save();
    }

    private void DrawVorlagenpaar(Rule regel,
                                  Func<string> mitNamenLesen, Action<string> mitNamenSetzen,
                                  Func<string> ohneNamenLesen, Action<string> ohneNamenSetzen,
                                  string kuerzel, Rule? ersatz, float breite)
    {
        if (regel.ShowName)
        {
            DrawVorlage(Loc.T("With name", "Mit Namen"), $"mit{kuerzel}", mitNamenLesen, TitleTemplate.MaxPersonalFreeText,
                        mitNamenSetzen, mitNamen: true, ersatz: ersatz?.PersonalTemplate, breite);

            ImGui.Spacing();
        }

        DrawVorlage(regel.ShowName
                        ? Loc.T("Without name (fallback if the name makes it too long)", "Ohne Namen (Rückfall, wenn der Name zu lang wird)")
                        : Loc.T("Without name", "Ohne Namen"),
                    $"ohne{kuerzel}", ohneNamenLesen, TitleTemplate.MaxTitleLength,
                    ohneNamenSetzen, mitNamen: false, ersatz: ersatz?.GeneralTemplate, breite);
    }

    private void DrawVorlage(string label, string id, Func<string> lesen, int grenze, Action<string> setzen,
                             bool mitNamen, string? ersatz, float breite)
    {
        vorlagenfelder.Add(new Vorlagenfeld(id, lesen, setzen));

        ImGui.TextColored(Theme.Muted, label);

        var text = lesen();
        ImGui.SetNextItemWidth(breite);
        if (Widgets.TextField($"##vorlage{id}", string.Empty, ref text, 128))
        {
            setzen(text);
            save();
        }

        if (ImGui.IsItemActive())
            fokusFeld = id;

        if (ersatz is not null && string.IsNullOrWhiteSpace(text))
        {
            ImGui.TextColored(Theme.Muted, Loc.T($"uses: {ersatz}", $"nutzt: {ersatz}"));
            return;
        }

        if (TitleTemplate.HasControlCharacters(text))
        {
            ImGui.AlignTextToFramePadding();
            ImGui.TextColored(Theme.Danger, Loc.T("Contains invisible control characters.", "Enthält unsichtbare Steuerzeichen."));
            ImGui.SameLine();

            if (Widgets.Button($"{Loc.T("Clean up", "Bereinigen")}##{id}"))
            {
                setzen(TitleTemplate.Clean(text));
                save();
            }
        }

        var benutzt = TitleTemplate.FreeTextLength(text);

        if (!mitNamen)
        {
            var zuLang = benutzt > grenze;
            ImGui.TextColored(zuLang ? Theme.Danger : Theme.Muted,
                zuLang ? Loc.T($"{benutzt} / {grenze} characters  too long, Honorific will not show it", $"{benutzt} / {grenze} Zeichen  zu lang, Honorific zeigt ihn nicht an")
                       : Loc.T($"{benutzt} / {grenze} characters", $"{benutzt} / {grenze} Zeichen"));
            return;
        }

        var maxName = TitleTemplate.MaxNameLengthFor(text);

        if (maxName >= 15)
        {
            ImGui.TextColored(Theme.Muted, Loc.T($"{benutzt} / {grenze} characters  fits any name", $"{benutzt} / {grenze} Zeichen  passt für jeden Namen"));
        }
        else if (maxName > 0)
        {
            ImGui.TextColored(Theme.Warning,
                Loc.T($"{benutzt} / {grenze} characters  fits names up to {maxName} characters; longer names use the template below",
                      $"{benutzt} / {grenze} Zeichen  passt für Namen bis {maxName} Zeichen; längere Namen nutzen die Vorlage darunter"));
        }
        else
        {
            ImGui.TextColored(Theme.Danger,
                Loc.T($"{benutzt} / {grenze} characters  too long for any name; the template below is always used",
                      $"{benutzt} / {grenze} Zeichen  zu lang für jeden Namen; es gilt immer die Vorlage darunter"));
        }
    }

    private enum Stil { Pulse, Wave, Static }

    private static readonly Stil[] Stile = [Stil.Pulse, Stil.Wave, Stil.Static];

    private static readonly (LocText Name, Vector3 Text, Vector3 Glow)[] Farbvorlagen =
    [
        (new("Rose", "Rose"), new(1.00f, 0.55f, 0.75f), new(0.85f, 0.10f, 0.45f)),
        (new("Sakura", "Sakura"), new(1.00f, 0.85f, 0.90f), new(0.95f, 0.45f, 0.65f)),
        (new("Gold", "Gold"), new(1.00f, 0.85f, 0.35f), new(0.75f, 0.45f, 0.00f)),
        (new("Sky", "Himmel"), new(0.60f, 0.85f, 1.00f), new(0.15f, 0.45f, 0.85f)),
        (new("Mint", "Minze"), new(0.65f, 1.00f, 0.80f), new(0.10f, 0.60f, 0.40f)),
        (new("Lavender", "Lavendel"), new(0.80f, 0.70f, 1.00f), new(0.45f, 0.30f, 0.85f)),
    ];

    private void DrawFarben(Rule regel)
    {
        Abschnitt(Loc.T("Colours", "Farben"), null, breite =>
        {
            var eigene = regel.UseColours;
            if (Widgets.ToggleRow(Loc.T("Use own colours", "Eigene Farben nutzen"), ref eigene, breite,
                    Loc.T("Off: the game's default title styling is used.", "Aus: Es gilt die Standarddarstellung des Spiels für Titel.")))
            {
                regel.UseColours = eigene;
                save();
            }

            if (!regel.UseColours)
                return;

            ImGui.Spacing();

            var farbe = new Vector3(regel.ColourR, regel.ColourG, regel.ColourB);
            if (Farbzeile("Text", ref farbe, breite))
            {
                (regel.ColourR, regel.ColourG, regel.ColourB) = (farbe.X, farbe.Y, farbe.Z);
                save();
            }

            var glow = new Vector3(regel.GlowR, regel.GlowG, regel.GlowB);
            if (Farbzeile("Glow", ref glow, breite))
            {
                (regel.GlowR, regel.GlowG, regel.GlowB) = (glow.X, glow.Y, glow.Z);
                save();
            }

            ImGui.Spacing();

            var verlauf = regel.UseGradient;
            if (Widgets.ToggleRow(Loc.T("Gradient", "Verlauf"), ref verlauf, breite))
            {
                regel.UseGradient = verlauf;
                save();
            }

            if (!regel.UseGradient)
                return;

            ImGui.Spacing();

            var farbe3 = new Vector3(regel.Colour3R, regel.Colour3G, regel.Colour3B);
            if (Farbzeile(Loc.T("Second colour", "Zweite Farbe"), ref farbe3, breite))
            {
                (regel.Colour3R, regel.Colour3G, regel.Colour3B) = (farbe3.X, farbe3.Y, farbe3.Z);
                save();
            }

            ImGui.Spacing();

            var stil = (Stil)Math.Clamp(regel.GradientStyle, 0, 2);
            if (Widgets.Segmented("stil", Stile, s => Verlaufsname((int)s), ref stil, breite))
            {
                regel.GradientStyle = (int)stil;
                save();
            }
        });

        Abschnitt(Loc.T("Presets", "Vorgaben"), null, _ =>
        {
            var durchmesser = Widgets.S(28);
            var erste = true;
            foreach (var (name, text, glow) in Farbvorlagen)
            {
                Widgets.Flow(ref erste, durchmesser, 12f);
                if (Farbfeld(name, text, glow, durchmesser))
                {
                    (regel.ColourR, regel.ColourG, regel.ColourB) = (text.X, text.Y, text.Z);
                    (regel.GlowR, regel.GlowG, regel.GlowB) = (glow.X, glow.Y, glow.Z);
                    regel.UseColours = true;
                    save();
                }
            }

            ImGui.TextColored(Theme.Muted, Loc.T("Sets text and glow colour; the gradient stays as it is.", "Setzt Text- und Glow-Farbe; der Verlauf bleibt, wie er ist."));
        });
    }

    private static bool Farbzeile(string titel, ref Vector3 farbe, float breite)
    {
        var start = ImGui.GetCursorScreenPos();
        var groesse = new Vector2(Widgets.S(56), ImGui.GetFrameHeight());
        var geaendert = false;

        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(titel);

        var pos = start + new Vector2(breite - groesse.X, 0);
        ImGui.SetCursorScreenPos(pos);
        if (ImGui.InvisibleButton($"##feld{titel}", groesse))
            ImGui.OpenPopup($"farbwahl{titel}");

        var hovered = ImGui.IsItemHovered();
        var draw = ImGui.GetWindowDrawList();
        var rund = Bite.Radius(groesse.Y);
        if (hovered)
            Bite.Glow(draw, pos, pos + groesse, rund);
        Bite.Fill(draw, pos, pos + groesse, rund, Theme.U32(new Vector4(farbe, 1f)));
        if (hovered)
            Bite.Neon(draw, pos, pos + groesse, rund);
        else
            Bite.Stroke(draw, pos, pos + groesse, rund, Theme.U32(Theme.Border));

        if (Widgets.BeginPopup($"farbwahl{titel}"))
        {
            ImGui.SetNextItemWidth(Widgets.S(240));
            geaendert = ImGui.ColorPicker3($"##wahl{titel}", ref farbe, ImGuiColorEditFlags.NoSidePreview);
            ImGui.EndPopup();
        }

        return geaendert;
    }

    private static bool Farbfeld(LocText name, Vector3 text, Vector3 glow, float durchmesser)
    {
        var pos = ImGui.GetCursorScreenPos();
        var geklickt = ImGui.InvisibleButton($"##farbe{name.En}", new Vector2(durchmesser, durchmesser));
        var hovered = ImGui.IsItemHovered();
        var ende = pos + new Vector2(durchmesser);
        var rund = Bite.Radius(durchmesser);
        var draw = ImGui.GetWindowDrawList();

        if (hovered)
            Bite.Glow(draw, pos, ende, rund);
        Bite.Fill(draw, pos, ende, rund, Theme.U32(new Vector4(glow, 1f)));
        Bite.Fill(draw, pos + new Vector2(3), ende - new Vector2(3), rund - 3, Theme.U32(new Vector4(text, 1f)));
        if (hovered)
            Bite.Neon(draw, pos, ende, rund);

        if (hovered)
            ImGui.SetTooltip(name.ToString());

        return geklickt;
    }

    // Reihenfolge aus Honorific: 0 Pulse, 1 Wave, 2 Static.
    private static string Verlaufsname(int stil) => stil switch
    {
        0 => Loc.T("Pulse", "Pulsieren"),
        1 => Loc.T("Wave", "Welle"),
        _ => Loc.T("Static", "Statisch"),
    };
}
