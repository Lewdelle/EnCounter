using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class PersonMatchTests
{
    [Fact]
    public void Vollstaendiger_Eintrag_trifft_die_Person()
    {
        Assert.True(RuleMatcher.Matches("Stella Nordlys@Shiva", "Stella Nordlys", "Shiva"));
    }

    [Fact]
    public void Gleicher_Vorname_anderer_Nachname_trifft_nicht()
    {
        Assert.False(RuleMatcher.Matches("Stella Nordlys@Shiva", "Stella Seefeldt", "Shiva"));
    }

    [Fact]
    public void Andere_Welt_trifft_nicht()
    {
        Assert.False(RuleMatcher.Matches("Stella Nordlys@Shiva", "Stella Nordlys", "Odin"));
    }

    [Fact]
    public void Gross_und_Kleinschreibung_egal()
    {
        Assert.True(RuleMatcher.Matches("stella nordlys@shiva", "Stella Nordlys", "Shiva"));
    }

    [Theory]
    [InlineData("Stella")]
    [InlineData("Stella Nordlys")]
    [InlineData("Stella@Shiva")]
    [InlineData(null)]
    [InlineData("")]
    public void Unvollstaendiges_trifft_nie(string? eintrag)
    {
        Assert.False(RuleMatcher.Matches(eintrag, "Stella Nordlys", "Shiva"));
    }

    [Fact]
    public void Nur_die_genannte_Person_zaehlt()
    {
        (string Name, string Welt, int Anzahl)[] staende =
        [
            ("Stella Nordlys", "Shiva", 12),
            ("Marianne Vogel", "Shiva", 30),
            ("Stella Seefeldt", "Shiva", 5),
        ];

        var summe = staende
            .Where(s => RuleMatcher.Matches("Stella Nordlys@Shiva", s.Name, s.Welt))
            .Sum(s => s.Anzahl);

        Assert.Equal(12, summe);
    }
}
