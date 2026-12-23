using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class TitleTemplateTests
{
    [Fact]
    public void Fuellt_Namen_und_Anzahl_ein()
    {
        var t = TitleTemplate.Render("[Name] petted you [Anzahl]x", "Mika", 5);
        Assert.Equal("Mika petted you 5x", t);
    }

    [Fact]
    public void Kommt_ohne_Namen_aus()
    {
        var t = TitleTemplate.Render("petted [Anzahl]x", null, 47);
        Assert.Equal("petted 47x", t);
    }

    [Fact]
    public void Freier_Text_zaehlt_ohne_Platzhalter()
    {
        Assert.Equal(13, TitleTemplate.FreeTextLength("[Name] petted you [Anzahl]x"));
        Assert.Equal(8, TitleTemplate.FreeTextLength("petted [Anzahl]x"));
    }

    [Fact]
    public void Faellt_auf_allgemeine_Vorlage_zurueck_wenn_zu_lang()
    {
        var r = new Rule
        {
            PersonalTemplate = "[Name] hat dich sehr oft gestreichelt [Anzahl]",
            GeneralTemplate = "petted [Anzahl]x",
        };

        var t = TitleTemplate.Build(r, "Ariadne", personal: 12, total: 47);
        Assert.Equal("petted 47x", t);
    }

    [Fact]
    public void Nimmt_die_persoenliche_Vorlage_wenn_sie_passt()
    {
        var r = new Rule
        {
            PersonalTemplate = "[Name] petted you [Anzahl]x",
            GeneralTemplate = "petted [Anzahl]x",
        };

        var t = TitleTemplate.Build(r, "Mika", personal: 5, total: 47);
        Assert.Equal("Mika petted you 5x", t);
    }

    [Fact]
    public void Kuerzt_niemals_sondern_weicht_aus()
    {
        var r = new Rule
        {
            PersonalTemplate = "[Name] petted you [Anzahl]x",
            GeneralTemplate = "petted [Anzahl]x",
        };

        var t = TitleTemplate.Build(r, "Maximiliananna", personal: 5, total: 47);
        Assert.True(t.Length <= TitleTemplate.MaxTitleLength);
        Assert.DoesNotContain("\u2026", t);
    }

    [Fact]
    public void Ohne_Namen_wird_die_Summe_gezeigt()
    {
        var r = new Rule
        {
            ShowName = false,
            PersonalTemplate = "[Name] petted you [Anzahl]x",
            GeneralTemplate = "petted [Anzahl]x",
        };

        var t = TitleTemplate.Build(r, "Mika", personal: 5, total: 47);
        Assert.Equal("petted 47x", t);
    }

    [Fact]
    public void Maximale_Namenslaenge_haengt_an_der_Vorlage()
    {
        Assert.Equal(15, TitleTemplate.MaxNameLengthFor("[Name] petted you [Anzahl]x"));

        Assert.Equal(9, TitleTemplate.MaxNameLengthFor("[Name] hugged you warmly [Anzahl]"));

        Assert.Equal(0, TitleTemplate.MaxNameLengthFor("[Name] hugged you very warmly indeed [Anzahl]"));
    }

    [Fact]
    public void Grenzwerte_stimmen()
    {
        Assert.Equal(32, TitleTemplate.MaxTitleLength);
        Assert.Equal(13, TitleTemplate.MaxPersonalFreeText);
    }

    [Fact]
    public void Count_wird_gefuellt()
    {
        Assert.Equal("Mika petted you 5x",
            TitleTemplate.Render("[Name] petted you [Count]x", "Mika", 5));
    }

    [Fact]
    public void Anzahl_wird_weiterhin_gefuellt()
    {
        Assert.Equal("Mika petted you 5x",
            TitleTemplate.Render("[Name] petted you [Anzahl]x", "Mika", 5));
    }

    [Fact]
    public void Count_zaehlt_nicht_zum_freien_Text()
    {
        Assert.Equal(13, TitleTemplate.FreeTextLength("[Name] petted you [Count]x"));
        Assert.Equal(15, TitleTemplate.MaxNameLengthFor("[Name] petted you [Count]x"));
    }

    [Fact]
    public void Modernise_schreibt_die_alte_Schreibweise_um()
    {
        Assert.Equal("[Name] petted me [Count]x",
            TitleTemplate.Modernise("[Name] petted me [Anzahl]x"));
    }

    [Fact]
    public void Modernise_laesst_neue_Vorlagen_unberuehrt()
    {
        const string vorlage = "[Name] petted me [Count]x";
        Assert.Equal(vorlage, TitleTemplate.Modernise(vorlage));
    }
}
