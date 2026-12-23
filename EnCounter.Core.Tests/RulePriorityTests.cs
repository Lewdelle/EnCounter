using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class RulePriorityTests
{
    private static Rule Regel(string name, string[]? nur = null, uint[]? emotes = null)
    {
        var r = new Rule
        {
            Name = name,
            Channels = [ChatChannel.StandardEmote],
            OnlyFrom = [.. nur ?? []],
            EmoteIds = [.. emotes ?? []],
        };

        r.EnsureId();
        return r;
    }

    [Fact]
    public void Persoenliche_Regel_gewinnt_gegen_allgemeine()
    {
        var allgemein = Regel("Pet", emotes: [105]);
        var persoenlich = Regel("Pet Mia", ["Marianne@Shiva"], [105]);

        Assert.Equal(persoenlich, RulePriority.Winner([allgemein, persoenlich]));
    }

    [Fact]
    public void Reihenfolge_schlaegt_die_Genauigkeit_nicht()
    {
        var allgemein = Regel("Pet", emotes: [105]);
        var persoenlich = Regel("Pet Mia", ["Marianne"], [105]);

        Assert.Equal(persoenlich, RulePriority.Winner([allgemein, persoenlich]));
        Assert.Equal(persoenlich, RulePriority.Winner([persoenlich, allgemein]));
    }

    [Fact]
    public void Emote_Auswahl_ist_genauer_als_alle_Emotes()
    {
        var alle = Regel("Alles");
        var nurDote = Regel("Dote", emotes: [146]);

        Assert.Equal(nurDote, RulePriority.Winner([alle, nurDote]));
    }

    [Fact]
    public void Namensliste_wiegt_schwerer_als_Emote_Auswahl()
    {
        var nurDote = Regel("Dote", emotes: [146]);
        var nurMia = Regel("Mia", ["Marianne"]);

        Assert.Equal(nurMia, RulePriority.Winner([nurDote, nurMia]));
    }

    [Fact]
    public void Bei_gleicher_Genauigkeit_gewinnt_die_erste()
    {
        var a = Regel("A", ["Marianne"], [105]);
        var b = Regel("B", ["Vivia"], [105]);

        Assert.Equal(a, RulePriority.Winner([a, b]));
    }

    [Fact]
    public void Ohne_passende_Regel_gibt_es_keinen_Gewinner()
    {
        Assert.Null(RulePriority.Winner([]));
    }
}
