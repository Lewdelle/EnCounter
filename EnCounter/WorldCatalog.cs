using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace EnCounter;

public static class WorldCatalog
{
    private static readonly Dictionary<uint, string> zwischenspeicher = [];

    public static string NameOf(IDataManager data, uint id)
    {
        if (id == 0)
            return string.Empty;

        if (zwischenspeicher.TryGetValue(id, out var bekannt))
            return bekannt;

        var welt = data.GetExcelSheet<World>()?.GetRowOrDefault(id);
        var name = welt?.Name.ExtractText() ?? string.Empty;

        return zwischenspeicher[id] = name;
    }
}
