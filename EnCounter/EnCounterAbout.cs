using Dalamud.Interface;
using EnCounter.Ui;

namespace EnCounter;

public static class EnCounterAbout
{
    private const string Repository = "https://github.com/Lewdelle/EnCounter";

    public static readonly LocText ToggleEffect = new("Opens or closes the EnCounter window.", "Öffnet oder schließt das EnCounter-Fenster.");
    public static readonly LocText DebugEffect = new("Turns diagnostics on or off.",
        "Schaltet die Diagnose ein oder aus.");

    public static AboutInfo Create(string version) => new(
        "EnCounter",
        version,
        new("Counts emotes and chat messages directed at you and briefly displays the tally as your title.",
            "Zählt Emotes und Chat-Nachrichten, die an dich gerichtet sind, und zeigt den Stand kurz als deinen Titel an."),
        [new("/encounter", ToggleEffect), new("/encounter debug", DebugEffect)],
        "AGPL-3.0",
        "EnCounter - Copyright (c) 2026 Lewdelle",
        [new(new("Open GitHub", "GitHub öffnen"), FontAwesomeIcon.ExternalLinkAlt, Repository)],
        [
            new(new("Report a bug", "Fehler melden"),
                new("Something doesn't work as it should.", "Etwas funktioniert nicht so, wie es soll."),
                Repository, "bug_report.yml", "peaches@lewdelle.de"),
            new(new("Ideas and feedback", "Ideen und Feedback"),
                new("Something is missing or could work better.", "Etwas fehlt oder könnte besser sein."),
                Repository, "feature_request.yml", "ideas@lewdelle.de"),
        ],
        new(new("Support on Ko-fi", "Auf Ko-fi unterstützen"), FontAwesomeIcon.Heart, "https://ko-fi.com/lewdelle"),
        new("The plugin is free. A tip on Ko-fi is welcome.",
            "Das Plugin ist kostenlos. Ein Trinkgeld auf Ko-fi ist willkommen."));
}
