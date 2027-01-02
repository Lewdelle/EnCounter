namespace EnCounter;

public static class EnCounterChangelog
{
    public static readonly IReadOnlyList<ChangelogEntry> Entries =
    [
        new("1.1.0", "2027-01-02")
        {
            Features =
            [
                new("A Support on Ko-fi button lets you support Lewdelle.",
                    "Mit dem Knopf „Auf Ko-fi unterstützen“ kannst du Lewdelle unterstützen."),
            ],
        },
        new("1.0.1", "2026-12-31")
        {
            Fixes =
            [
                new("The About tab showed outdated email addresses for bug reports and ideas.",
                    "Im Info-Tab standen veraltete E-Mail-Adressen für Fehler und Ideen."),
            ],
        },
        new("1.0.0.1", "2026-12-23")
        {
            Fixes =
            [
                new("Rules for all emotes counted some emotes twice.",
                    "Regeln für alle Emotes zählten manche Emotes doppelt."),
                new("Hidden leftovers in a rule could decide which rule shows its title.",
                    "Ausgeblendete Reste in einer Regel konnten bestimmen, welche Regel ihren Titel zeigt."),
                new("Custom emotes (/em) showed up as #0 in the counts.",
                    "Eigene Emotes (/em) standen in den Zählern als #0."),
                new("Tooltip for duplicating a rule was wrong: the count is shared.",
                    "Hinweis beim Duplizieren war falsch: Der Stand wird geteilt."),
            ],
        },
        new("1.0.0.0", "2026-12-23")
        {
            Infos =
            [
                new("EnCounter is out of its early stage and reaches version 1.0.",
                    "EnCounter ist aus der Anfangsphase raus und erreicht Version 1.0."),
                new("My plugins move to a new repository. A window helps you switch in two clicks.",
                    "Meine Plugins ziehen in eine neue Repo um. Ein Fenster hilft dir, in zwei Klicks zu wechseln."),
            ],
            Features =
            [
                new("The New rule menu has an emote search.",
                    "Im Menü Neue Regel kannst du nach einem Emote suchen."),
                new("Emote rules can answer with an emote on their own. Off by default, use at your own risk.",
                    "Emote-Regeln können von selbst mit einem Emote antworten. Standardmäßig aus, auf eigenes Risiko."),
                new("Report bugs and send feedback from the About tab, by GitHub form or email.",
                    "Fehler melden und Feedback schicken im Info-Tab, per GitHub-Formular oder E-Mail."),
                new("Show in game: try out a rule's title without counting anything.",
                    "Im Spiel zeigen: Titel einer Regel ausprobieren, ohne dass etwas gezählt wird."),
                new("New rules start from a preset: hug, pet, dote, words in chat or empty.",
                    "Neue Regeln starten mit einer Vorlage: Umarmen, Streicheln, Kussregen, Wörter im Chat oder leer."),
                new("Counts open up to show who they come from and can be sorted.",
                    "Zähler zeigen beim Aufklappen, von wem sie kommen, und lassen sich sortieren."),
            ],
            Changes =
            [
                new("New look for all windows.",
                    "Neues Design für alle Fenster."),
                new("Counts by event or by person, received and given side by side.",
                    "Zähler nach Event oder nach Person, empfangen und gegeben nebeneinander."),
                new("The title preview stays visible while editing a rule.",
                    "Die Titelvorschau bleibt beim Bearbeiten einer Regel sichtbar."),
                new("Settings, Dependencies and About are now icons.",
                    "Einstellungen, Abhängigkeiten und Info sind jetzt Icons."),
                new("Header and tabs stay in place while scrolling.",
                    "Kopf und Tabs bleiben beim Scrollen stehen."),
                new("Patch notes are shorter and grouped into info, features, changes and fixes.",
                    "Patchnotes sind kürzer und in Infos, Features, Änderungen und Fixes unterteilt."),
                new("New plugin icon.",
                    "Neues Plugin-Icon."),
            ],
        },
        new("0.4.3.2", "2026-11-12")
        {
            Fixes =
            [
                new("Switching rules while editing copied the typed text into the other rule.",
                    "Beim Wechsel der Regel während der Eingabe landete der Text in der anderen Regel."),
            ],
        },
        new("0.4.3.1", "2026-10-28")
        {
            Fixes =
            [
                new("Description in the About tab wraps correctly.",
                    "Beschreibung im Info-Tab bricht richtig um."),
            ],
        },
        new("0.4.3.0", "2026-10-28")
        {
            Features =
            [
                new("Welcome window after installing, with first steps and PatMe import.",
                    "Willkommensfenster nach der Installation, mit ersten Schritten und PatMe-Import."),
                new("Changelog window after every update.",
                    "Changelog-Fenster nach jedem Update."),
                new("Both can be reopened from the About tab.",
                    "Beide lassen sich im Info-Tab erneut öffnen."),
            ],
            Changes =
            [
                new("Language switch moved to the header.",
                    "Sprachschalter in den Kopf verschoben."),
            ],
        },
        new("0.4.2.0", "2026-10-28")
        {
            Features =
            [
                new("German and English, with a language switch.",
                    "Deutsch und Englisch, mit Sprachschalter."),
                new("Starts in Dalamud's language.",
                    "Startet in der Sprache von Dalamud."),
            ],
            Changes =
            [
                new("Tabs switch to icons in narrow windows.",
                    "Tabs werden in schmalen Fenstern zu Icons."),
            ],
        },
        new("0.4.1.0", "2026-10-28")
        {
            Features =
            [
                new("New Dependencies tab: Honorific status and install button.",
                    "Neuer Abhängigkeiten-Tab: Honorific-Status und Installieren-Knopf."),
                new("New About tab: description, commands and license.",
                    "Neuer Info-Tab: Beschreibung, Befehle und Lizenz."),
                new("Diagnostics also shows the draw time.",
                    "Diagnose zeigt auch die Zeichenzeit."),
            ],
            Changes =
            [
                new("Nothing is drawn during loading screens.",
                    "In Ladebildschirmen wird nichts gezeichnet."),
            ],
        },
        new("0.4.0.0", "2026-10-27")
        {
            Features =
            [
                new("Header shows Honorific status, current title, pause and the last counted event.",
                    "Kopfzeile zeigt Honorific-Status, aktuellen Titel, Pause und das zuletzt gezählte Ereignis."),
                new("Rules have an on/off switch and a warning if they can never count.",
                    "Regeln haben einen Ein/Aus-Schalter und eine Warnung, wenn sie nie zählen können."),
                new("Live title preview, placeholder and colour shortcuts in the editor.",
                    "Live-Vorschau des Titels, Abkürzungen für Platzhalter und Farben im Editor."),
                new("Search in the counts.",
                    "Suche in den Zählern."),
            ],
            Changes =
            [
                new("New look for the whole window.",
                    "Neues Design für das ganze Fenster."),
            ],
        },
        new("0.3.4.6", "2026-08-30")
        {
            Changes =
            [
                new("Rules show one number per counted direction.",
                    "Regeln zeigen je gezählter Richtung eine Zahl."),
                new("Counts tab uses sub-tabs.",
                    "Zähler-Tab nutzt Unter-Tabs."),
            ],
        },
        new("0.3.4.5", "2026-08-30")
        {
            Fixes =
            [
                new("Duplicated rules kept using a hidden second template after switching to one direction.",
                    "Duplizierte Regeln nutzten nach dem Wechsel auf eine Richtung weiter eine versteckte zweite Vorlage."),
            ],
        },
        new("0.3.4.4", "2026-08-30")
        {
            Fixes =
            [
                new("Some emotes weren't counted, depending on the other player's size.",
                    "Manche Emotes wurden je nach Größe des anderen Spielers nicht gezählt."),
            ],
        },
        new("0.3.4.3", "2026-08-30")
        {
            Features =
            [
                new("/encounter debug logs every step of emote processing.",
                    "/encounter debug protokolliert jeden Schritt der Emote-Verarbeitung."),
            ],
        },
        new("0.3.4.2", "2026-08-30")
        {
            Fixes =
            [
                new("Rules for certain people showed everyone's count.",
                    "Regeln für bestimmte Personen zeigten den Stand aller."),
            ],
        },
        new("0.3.4.1", "2026-08-29")
        {
            Fixes =
            [
                new("Emote rules duplicated from a chat rule never counted.",
                    "Emote-Regeln, die aus einer Chat-Regel dupliziert wurden, zählten nie."),
                new("Resetting a count also clears the anti-spam delay.",
                    "Zurücksetzen räumt auch die Spam-Bremse weg."),
            ],
        },
        new("0.3.4.0", "2026-08-29")
        {
            Changes =
            [
                new("Removed the \"Last recognised\" display.",
                    "Anzeige „Last recognised“ entfernt."),
            ],
        },
        new("0.3.3.0", "2026-08-29")
        {
            Features =
            [
                new("\"Only from\" shows who was recognised last.",
                    "„Only from“ zeigt, wer zuletzt erkannt wurde."),
            ],
            Fixes =
            [
                new("Titles with invisible control characters never appeared.",
                    "Titel mit unsichtbaren Steuerzeichen erschienen nie."),
            ],
        },
        new("0.3.2.0", "2026-08-29")
        {
            Features =
            [
                new("Reorder rules with up and down.",
                    "Regeln mit Auf und Ab umsortieren."),
                new("Button adds your current target to \"Only from\".",
                    "Knopf trägt dein aktuelles Ziel in „Only from“ ein."),
            ],
            Changes =
            [
                new("\"Only from\" needs the full form First Last@World.",
                    "„Only from“ verlangt die volle Form Vorname Nachname@Welt."),
                new("The more specific rule provides the title.",
                    "Die genauere Regel stellt den Titel."),
                new("Delete and reset need Shift.",
                    "Löschen und Zurücksetzen brauchen Shift."),
            ],
            Fixes =
            [
                new("Players with the same first name on one world shared a count.",
                    "Spieler mit gleichem Vornamen auf einer Welt teilten sich einen Zähler."),
                new("Duplicating a rule copies every field.",
                    "Duplizieren kopiert jedes Feld einer Regel."),
            ],
        },
        new("0.3.1.0", "2026-08-29")
        {
            Features =
            [
                new("PatMe import also reads PatMe Honorific; the higher number counts.",
                    "PatMe-Import liest auch PatMe Honorific; die höhere Zahl gilt."),
            ],
            Changes =
            [
                new("PatMe import no longer creates rules.",
                    "PatMe-Import legt keine Regeln mehr an."),
                new("Counts tab starts with totals per event.",
                    "Zähler-Tab beginnt mit den Gesamtzahlen je Ereignis."),
            ],
            Fixes =
            [
                new("PatMe import left raw IDs in the counts.",
                    "PatMe-Import hinterließ rohe IDs in den Zählern."),
            ],
        },
        new("0.3.0.0", "2026-08-29")
        {
            Features =
            [
                new("Import from PatMe and PatMe Honorific.",
                    "Import aus PatMe und PatMe Honorific."),
                new("Limit rules to certain people.",
                    "Regeln auf bestimmte Personen einschränken."),
                new("Title above or below the name, own template per direction.",
                    "Titel über oder unter dem Namen, eigene Vorlage je Richtung."),
            ],
            Changes =
            [
                new("Counts belong to the event, so new rules know earlier counts.",
                    "Zähler gehören dem Ereignis, neue Regeln kennen also frühere Stände."),
                new("Counts have their own tab.",
                    "Zähler haben einen eigenen Tab."),
                new("Hug includes /embrace.",
                    "Umarmen umfasst auch /embrace."),
            ],
        },
        new("0.2.0.0", "2026-08-28")
        {
            Features =
            [
                new("See who emoted how often, with world names.",
                    "Sehen, wer wie oft geemotet hat, mit Weltnamen."),
                new("Anti-spam delay per rule and person.",
                    "Spam-Bremse je Regel und Person."),
                new("Duplicate rules.",
                    "Regeln duplizieren."),
                new("Count what you do to others.",
                    "Zählen, was du bei anderen machst."),
                new("Pick channels one by one, including Alliance, Novice Network and PvP team.",
                    "Kanäle einzeln wählen, auch Allianz, Neulingskanal und PvP-Team."),
            ],
            Changes =
            [
                new("Renaming a rule keeps its count.",
                    "Umbenennen einer Regel behält ihren Stand."),
                new("The placeholder is now [Count]; old templates are converted.",
                    "Der Platzhalter heißt jetzt [Count]; alte Vorlagen werden umgeschrieben."),
            ],
        },
        new("0.1.3.0", "2026-08-28")
        {
            Fixes =
            [
                new("Plugin installer warned about a missing main window.",
                    "Plugin-Installer mahnte ein fehlendes Hauptfenster an."),
            ],
        },
        new("0.1.2.0", "2026-08-28")
        {
            Fixes =
            [
                new("Colour hint was wrong: without own colours the game's default applies.",
                    "Farbhinweis war falsch: Ohne eigene Farben gilt die Vorgabe des Spiels."),
            ],
        },
        new("0.1.1.0", "2026-08-28")
        {
            Changes =
            [
                new("Templates show up to which name length they fit.",
                    "Vorlagen zeigen, bis zu welcher Namenslänge sie passen."),
            ],
        },
        new("0.1.0.0", "2026-08-28")
        {
            Features =
            [
                new("First version: counts emotes and chat messages by rules and shows the tally as your title.",
                    "Erste Version: zählt Emotes und Chat-Nachrichten nach Regeln und zeigt den Stand als Titel."),
            ],
        },
    ];
}
