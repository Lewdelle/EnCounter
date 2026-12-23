using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class PersonFilterTests
{
    private static Rule Regel(params string[] namen) => new()
    {
        Name = "Test",
        Id = "test",
        Enabled = true,
        Channels = [ChatChannel.Say],
        TriggerTexts = [],
        OnlyFrom = [.. namen],
    };

    private static IncomingEvent Von(string name, string welt = "Shiva") =>
        new(name, 0, ChatChannel.Say, TargetedAtMe: true, FromSelf: false,
            Text: "hallo", SenderWorld: welt);

    [Fact]
    public void Leere_Liste_laesst_jeden_durch()
    {
        Assert.True(RuleMatcher.Matches(Regel(), Von("Stella Nordlys"), "Mika"));
    }

    [Fact]
    public void Vollstaendiger_Eintrag_trifft()
    {
        Assert.True(RuleMatcher.Matches(
            Regel("Stella Nordlys@Shiva"), Von("Stella Nordlys"), "Mika"));
    }

    [Fact]
    public void Fremde_Person_zaehlt_nicht()
    {
        Assert.False(RuleMatcher.Matches(
            Regel("Stella Nordlys@Shiva"), Von("Marianne Vogel"), "Mika"));
    }

    [Fact]
    public void Gleicher_Vorname_anderer_Nachname_zaehlt_nicht()
    {
        Assert.False(RuleMatcher.Matches(
            Regel("Stella Nordlys@Shiva"), Von("Stella Seefeldt"), "Mika"));
    }

    [Fact]
    public void Andere_Welt_zaehlt_nicht()
    {
        Assert.False(RuleMatcher.Matches(
            Regel("Stella Nordlys@Shiva"), Von("Stella Nordlys", "Odin"), "Mika"));
    }

    [Fact]
    public void Gross_und_Kleinschreibung_egal()
    {
        Assert.True(RuleMatcher.Matches(
            Regel("stella nordlys@shiva"), Von("Stella Nordlys"), "Mika"));
    }

    [Fact]
    public void Leerzeichen_um_das_At_stoeren_nicht()
    {
        Assert.True(RuleMatcher.Matches(
            Regel(" Stella Nordlys @ Shiva "), Von("Stella Nordlys"), "Mika"));
    }

    [Fact]
    public void Mehrere_Namen_sind_ein_Oder()
    {
        var regel = Regel("Stella Nordlys@Shiva", "Marianne Vogel@Odin");

        Assert.True(RuleMatcher.Matches(regel, Von("Marianne Vogel", "Odin"), "Mika"));
        Assert.False(RuleMatcher.Matches(regel, Von("Marianne Vogel", "Shiva"), "Mika"));
    }

    [Theory]
    [InlineData("Stella")]
    [InlineData("Stella Nordlys")]
    [InlineData("Stella@Shiva")]
    [InlineData("@Shiva")]
    [InlineData("Stella Nordlys@")]
    [InlineData("   ")]
    public void Unvollstaendiges_trifft_nie(string eintrag)
    {
        Assert.False(RuleMatcher.IstVollstaendig(eintrag));

        Assert.False(RuleMatcher.Matches(
            Regel(eintrag), Von("Stella Nordlys"), "Mika"));
    }

    [Fact]
    public void Vollstaendig_erkennt_die_richtige_Form()
    {
        Assert.True(RuleMatcher.IstVollstaendig("Stella Nordlys@Shiva"));
        Assert.True(RuleMatcher.IstVollstaendig(" Stella Nordlys @ Shiva "));
    }

    [Fact]
    public void Ein_kaputter_Eintrag_blockiert_die_anderen_nicht()
    {
        var regel = Regel("Stella", "Marianne Vogel@Odin");

        Assert.True(RuleMatcher.Matches(regel, Von("Marianne Vogel", "Odin"), "Mika"));
    }
}
