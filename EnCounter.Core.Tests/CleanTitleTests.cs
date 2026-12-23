using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class CleanTitleTests
{
    [Theory]
    [InlineData(" Raphy patted me ", " Raphy patted me ")]
    [InlineData("\t Raphy \t", " Raphy ")]
    [InlineData("Zeile\nUmbruch", "ZeileUmbruch")]
    public void Steuerzeichen_werden_entfernt(string roh, string erwartet)
    {
        Assert.Equal(erwartet, TitleTemplate.Clean(roh));
    }

    [Theory]
    [InlineData("★ Raphy patted me ★")]
    [InlineData("♥ Raphy ♥")]
    [InlineData(" Raphy ")]
    [InlineData("\U0001F49C Raphy \U0001F49C")]
    [InlineData("  Raphy  ")]
    public void Sichtbare_Deko_bleibt(string roh)
    {
        Assert.Equal(roh, TitleTemplate.Clean(roh));
    }

    [Fact]
    public void Sauberer_Text_bleibt_unveraendert()
    {
        const string text = "Raphy patted me [Count]x";
        Assert.Equal(text, TitleTemplate.Clean(text));
        Assert.False(TitleTemplate.HasControlCharacters(text));
    }

    [Fact]
    public void Leeres_bleibt_leer()
    {
        Assert.Equal(string.Empty, TitleTemplate.Clean(null));
        Assert.Equal(string.Empty, TitleTemplate.Clean(""));
    }

    [Fact]
    public void Steuerzeichen_werden_erkannt()
    {
        Assert.True(TitleTemplate.HasControlCharacters(" Raphy"));
        Assert.False(TitleTemplate.HasControlCharacters("★ Raphy"));
    }

    [Fact]
    public void Build_liefert_einen_gueltigen_Titel_trotz_Steuerzeichen()
    {
        var regel = new Rule
        {
            ShowName = true,
            PersonalTemplate = " Raphy patted me ",
            GeneralTemplate = "Pet Counter [Count]",
        };

        var titel = TitleTemplate.Build(regel, "Alexandra Winterly", 5, 12);

        Assert.Equal(" Raphy patted me ", titel);
        Assert.False(TitleTemplate.HasControlCharacters(titel));
    }

    [Fact]
    public void Auch_die_namenlose_Vorlage_wird_gereinigt()
    {
        var regel = new Rule
        {
            ShowName = false,
            GeneralTemplate = "\tPet Counter [Count]",
        };

        Assert.Equal("Pet Counter 12", TitleTemplate.Build(regel, "Wer", 5, 12));
    }
}
