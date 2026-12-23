using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class RepoMoveTests
{
    private const string Old = "https://example.test/old/repo.json";
    private const string New = "https://example.test/new/repo.json";

    private static readonly string[] Offered = ["EnCounter", "EnGlam"];

    private static InstalledPlugin From(string name, string? url, bool dev = false) => new(name, url, dev);

    private static RepoMoveStatus Check(string[] entries, string[]? offered, params InstalledPlugin[] installed) =>
        RepoMove.Evaluate(Old, New, entries, offered, installed);

    [Fact]
    public void Ohne_neue_Adresse_bleibt_alles_verborgen()
    {
        Assert.False(RepoMove.Evaluate(Old, string.Empty, [Old], null, [From("EnCounter", Old)]).Needed);
    }

    [Fact]
    public void Vor_dem_Umzug_ist_das_Loeschen_gesperrt()
    {
        var status = Check([Old], null, From("EnCounter", Old), From("EnGlam", Old));

        Assert.True(status.Needed);
        Assert.False(status.CanRemoveOld);
        Assert.Equal(["EnCounter", "EnGlam"], status.Waiting);
    }

    [Fact]
    public void Neue_Repo_nur_eingetragen_gibt_das_Loeschen_nicht_frei()
    {
        Assert.False(Check([Old, New], Offered, From("EnCounter", New), From("EnGlam", Old)).CanRemoveOld);
        Assert.False(Check([Old, New], null, From("EnCounter", New)).CanRemoveOld);
    }

    [Fact]
    public void Sind_alle_umgezogen_darf_die_alte_weg()
    {
        var status = Check([Old, New], Offered, From("EnCounter", New), From("EnGlam", New), From("Penumbra", "https://example.test/x"));

        Assert.True(status.Needed);
        Assert.True(status.CanRemoveOld);
    }

    [Fact]
    public void Nach_dem_Loeschen_ist_der_Umzug_erledigt()
    {
        Assert.False(Check([New], Offered, From("EnCounter", New)).Needed);
    }

    [Fact]
    public void Von_Hand_geloeschte_alte_Repo_laesst_den_Umzug_offen()
    {
        var status = Check([], null, From("EnCounter", Old));

        Assert.True(status.Needed);
        Assert.False(status.CanRemoveOld);
    }

    [Fact]
    public void Plugin_ohne_Eintrag_in_der_neuen_Repo_sperrt_und_wird_genannt()
    {
        var status = Check([Old, New], Offered, From("EnTyper", Old));

        Assert.False(status.CanRemoveOld);
        Assert.Equal(["EnTyper"], status.NotOffered);
    }

    [Fact]
    public void Entwicklerversionen_zaehlen_nicht()
    {
        Assert.Empty(Check([Old], null, From("EnCounter", Old, dev: true)).Waiting);
    }

    [Fact]
    public void Adressen_gelten_unabhaengig_von_Schreibweise_und_Schlussstrich()
    {
        Assert.True(RepoMove.SameUrl(Old, Old.ToUpperInvariant() + "/ "));
        Assert.False(RepoMove.SameUrl(null, Old));
    }
}
