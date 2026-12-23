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

        Assert.Equal(persoenlich, RulePriority.Winner([allgemein, persoenlich], emote: true));
    }

    [Fact]
    public void Reihenfolge_schlaegt_die_Genauigkeit_nicht()
    {
        var allgemein = Regel("Pet", emotes: [105]);
        var persoenlich = Regel("Pet Mia", ["Marianne"], [105]);

        Assert.Equal(persoenlich, RulePriority.Winner([allgemein, persoenlich], emote: true));
        Assert.Equal(persoenlich, RulePriority.Winner([persoenlich, allgemein], emote: true));
    }

    [Fact]
    public void Emote_Auswahl_ist_genauer_als_alle_Emotes()
    {
        var alle = Regel("Alles");
        var nurDote = Regel("Dote", emotes: [146]);

        Assert.Equal(nurDote, RulePriority.Winner([alle, nurDote], emote: true));
    }

    [Fact]
    public void Namensliste_wiegt_schwerer_als_Emote_Auswahl()
    {
        var nurDote = Regel("Dote", emotes: [146]);
        var nurMia = Regel("Mia", ["Marianne"]);

        Assert.Equal(nurMia, RulePriority.Winner([nurDote, nurMia], emote: true));
    }

    [Fact]
    public void Bei_gleicher_Genauigkeit_gewinnt_die_erste()
    {
        var a = Regel("A", ["Marianne"], [105]);
        var b = Regel("B", ["Vivia"], [105]);

        Assert.Equal(a, RulePriority.Winner([a, b], emote: true));
    }

    [Fact]
    public void Uebrige_Woerter_einer_Emote_Regel_zaehlen_nicht()
    {
        var alle = Regel("Alles");
        var mitResten = Regel("Reste");
        mitResten.TriggerTexts = ["love"];

        Assert.Equal(alle, RulePriority.Winner([alle, mitResten], emote: true));
    }

    [Fact]
    public void Uebrige_Emotes_einer_Chatregel_zaehlen_nicht()
    {
        var chat = Regel("Chat");
        chat.Channels = [ChatChannel.Say];
        var mitResten = Regel("Reste", emotes: [105]);
        mitResten.Channels = [ChatChannel.Say];
        var mitWoertern = Regel("Wörter");
        mitWoertern.Channels = [ChatChannel.Say];
        mitWoertern.TriggerTexts = ["love"];

        Assert.Equal(chat, RulePriority.Winner([chat, mitResten], emote: false));
        Assert.Equal(mitWoertern, RulePriority.Winner([chat, mitResten, mitWoertern], emote: false));
    }

    [Fact]
    public void Gemischte_Regel_zaehlt_je_nach_Ereignis()
    {
        var allgemein = Regel("Alles");
        var gemischt = Regel("Gemischt");
        gemischt.Channels = [ChatChannel.StandardEmote, ChatChannel.Say];
        gemischt.TriggerTexts = ["love"];

        Assert.Equal(gemischt, RulePriority.Winner([allgemein, gemischt], emote: false));
        Assert.Equal(allgemein, RulePriority.Winner([allgemein, gemischt], emote: true));
    }

    [Fact]
    public void Ohne_passende_Regel_gibt_es_keinen_Gewinner()
    {
        Assert.Null(RulePriority.Winner([], emote: true));
    }
}
