using Dalamud.Plugin.Services;
using Lumina.Excel.Sheets;

namespace EnCounter;

// Je nach Größe des Ziels kommt ein Emote unter anderer Nummer an, erkennbar nur am Animationspfad.
public static class EmoteVariants
{
    private static Dictionary<uint, uint>? abbildung;

    public static uint Normalise(IDataManager data, uint emoteId)
    {
        abbildung ??= Baue(data);

        return abbildung.GetValueOrDefault(emoteId, emoteId);
    }

    public static int Count(IDataManager data)
    {
        abbildung ??= Baue(data);

        return abbildung.Count;
    }

    private static Dictionary<uint, uint> Baue(IDataManager data)
    {
        var karte = new Dictionary<uint, uint>();
        var blatt = data.GetExcelSheet<Emote>();

        if (blatt is null)
            return karte;

        var haupt = new List<(uint Id, string Key)>();

        foreach (var e in blatt)
        {
            var befehl = e.TextCommand.ValueNullable?.Command.ExtractText() ?? string.Empty;
            if (string.IsNullOrWhiteSpace(befehl))
                continue;

            var key = ErsterKey(e);
            if (key.Length > 0)
                haupt.Add((e.RowId, key));
        }

        foreach (var e in blatt)
        {
            var befehl = e.TextCommand.ValueNullable?.Command.ExtractText() ?? string.Empty;
            if (!string.IsNullOrWhiteSpace(befehl))
                continue;

            var key = ErsterKey(e);
            if (key.Length == 0)
                continue;

            // Der längste passende Stamm gewinnt, sonst schluckt ein kurzer Pfad fremde Varianten.
            uint besteId = 0;
            var besteLaenge = 0;

            foreach (var (id, hauptKey) in haupt)
            {
                if (key.Length <= hauptKey.Length)
                    continue;

                if (!key.StartsWith(hauptKey, StringComparison.Ordinal))
                    continue;

                if (hauptKey.Length <= besteLaenge)
                    continue;

                besteId = id;
                besteLaenge = hauptKey.Length;
            }

            if (besteId != 0)
                karte[e.RowId] = besteId;
        }

        return karte;
    }

    private static string ErsterKey(Emote e)
    {
        foreach (var timeline in e.ActionTimeline)
        {
            var key = timeline.ValueNullable?.Key.ExtractText();

            if (!string.IsNullOrWhiteSpace(key))
                return key;
        }

        return string.Empty;
    }
}
