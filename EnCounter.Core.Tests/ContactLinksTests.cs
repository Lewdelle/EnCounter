using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class ContactLinksTests
{
    [Fact]
    public void Formular_bekommt_Vorlage_und_Version()
    {
        Assert.Equal("https://example.test/repo/issues/new?template=bug_report.yml&version=0.2.8",
            ContactLinks.Form("https://example.test/repo", "bug_report.yml", "0.2.8"));
    }

    [Fact]
    public void Betreff_wird_fuer_die_Adresse_maskiert()
    {
        Assert.Equal("mailto:a@example.test?subject=EnCounter%200.2.8%3A%20Fehler%20%26%20mehr",
            ContactLinks.Mail("a@example.test", "EnCounter 0.2.8: Fehler & mehr"));
    }
}
