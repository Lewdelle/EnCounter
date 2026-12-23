using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class GivenTemplateTests
{
    private static Rule Regel() => new()
    {
        Name = "Hug",
        Id = "hug",
        ShowName = true,
        Direction = CountDirection.Both,
        PersonalTemplate = "[Name] hugged me [Count]x",
        GeneralTemplate = "hugged [Count]x",
        GivenPersonalTemplate = "hugged [Name] [Count]x",
        GivenGeneralTemplate = "hugged others [Count]x",
    };

    [Fact]
    public void Empfangen_nimmt_die_normale_Vorlage()
    {
        Assert.Equal("Mika hugged me 3x",
            TitleTemplate.Build(Regel(), "Mika", 3, 9, outgoing: false));
    }

    [Fact]
    public void Gegeben_nimmt_die_Gegenvorlage()
    {
        Assert.Equal("hugged Mika 3x",
            TitleTemplate.Build(Regel(), "Mika", 3, 9, outgoing: true));
    }

    [Fact]
    public void Ohne_Namen_gilt_dasselbe_getrennt()
    {
        var regel = Regel();
        regel.ShowName = false;

        Assert.Equal("hugged 9x", TitleTemplate.Build(regel, "Mika", 3, 9, outgoing: false));
        Assert.Equal("hugged others 9x", TitleTemplate.Build(regel, "Mika", 3, 9, outgoing: true));
    }

    [Fact]
    public void Leere_Gegenvorlage_faellt_auf_die_normale_zurueck()
    {
        var regel = Regel();
        regel.GivenPersonalTemplate = string.Empty;
        regel.GivenGeneralTemplate = string.Empty;

        Assert.Equal("Mika hugged me 3x",
            TitleTemplate.Build(regel, "Mika", 3, 9, outgoing: true));
    }

    [Fact]
    public void Nur_Leerzeichen_zaehlt_als_leer()
    {
        var regel = Regel();
        regel.GivenPersonalTemplate = "   ";

        Assert.Equal("Mika hugged me 3x",
            TitleTemplate.Build(regel, "Mika", 3, 9, outgoing: true));
    }

    [Fact]
    public void Rueckfall_bei_Ueberlaenge_bleibt_in_der_Richtung()
    {
        var regel = Regel();
        regel.GivenPersonalTemplate = "hugged [Name] very warmly indeed [Count]x";

        Assert.Equal("hugged others 9x",
            TitleTemplate.Build(regel, "Wilhelmina", 3, 9, outgoing: true));
    }

    [Fact]
    public void Bei_nur_Given_gilt_die_normale_Vorlage()
    {
        var regel = Regel();
        regel.Direction = CountDirection.Given;
        regel.PersonalTemplate = "das hier soll erscheinen";

        Assert.Equal("das hier soll erscheinen",
            TitleTemplate.Build(regel, "Mika", 3, 9, outgoing: true));
    }

    [Fact]
    public void Bei_nur_Received_ebenso()
    {
        var regel = Regel();
        regel.Direction = CountDirection.Received;
        regel.PersonalTemplate = "das hier soll erscheinen";

        Assert.Equal("das hier soll erscheinen",
            TitleTemplate.Build(regel, "Mika", 3, 9, outgoing: false));
    }

    [Fact]
    public void Zurueck_auf_Both_bringt_die_Gegenvorlage_wieder()
    {
        var regel = Regel();

        regel.Direction = CountDirection.Given;
        Assert.Equal("Mika hugged me 3x", TitleTemplate.Build(regel, "Mika", 3, 9, outgoing: true));

        regel.Direction = CountDirection.Both;
        Assert.Equal("hugged Mika 3x", TitleTemplate.Build(regel, "Mika", 3, 9, outgoing: true));
    }
}
