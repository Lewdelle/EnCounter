using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace EnCounter;

public sealed record EmoteEntry(uint Id, string Name, string Command, uint Icon);

public static class EmoteCatalog
{
    private static IReadOnlyList<EmoteEntry>? zwischenspeicher;
    private static Dictionary<uint, EmoteEntry>? nachNummer;

    public static IReadOnlyList<EmoteEntry> All(IDataManager data)
    {
        if (zwischenspeicher is not null)
            return zwischenspeicher;

        var blatt = data.GetExcelSheet<Emote>();
        if (blatt is null)
            return zwischenspeicher = [];

        var liste = new List<EmoteEntry>();

        foreach (var emote in blatt)
        {
            var name = emote.Name.ExtractText();
            if (string.IsNullOrWhiteSpace(name))
                continue;

            // Ohne Textbefehl sind es interne Einträge, die niemand auslösen kann.
            var befehl = emote.TextCommand.ValueNullable?.Command.ExtractText() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(befehl))
                continue;

            liste.Add(new EmoteEntry(emote.RowId, name, befehl, emote.Icon));
        }

        liste.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCulture));
        return zwischenspeicher = liste;
    }

    public static EmoteEntry? Find(IDataManager data, uint id) =>
        (nachNummer ??= All(data).ToDictionary(e => e.Id)).GetValueOrDefault(id);

    public static uint IconOf(IDataManager data, uint id) => Find(data, id)?.Icon ?? 0;

    public static string NameOf(IDataManager data, uint id) => id == 0
        ? Loc.T("Custom emote (/em)", "Eigenes Emote (/em)")
        : Find(data, id)?.Name ?? $"#{id}";
}
