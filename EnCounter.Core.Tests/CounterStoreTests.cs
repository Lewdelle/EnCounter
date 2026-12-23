using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class CounterStoreTests
{
    private static readonly CounterKey Mika = new("Mika", 67);
    private static readonly CounterKey Mara = new("Mara", 67);

    [Fact]
    public void Zaehlt_pro_Person_hoch()
    {
        var s = new CounterStore();

        Assert.Equal(1, s.Increment("streicheln", Mika));
        Assert.Equal(2, s.Increment("streicheln", Mika));
        Assert.Equal(1, s.Increment("streicheln", Mara));
    }

    [Fact]
    public void Summe_zaehlt_alle_Personen()
    {
        var s = new CounterStore();
        s.Increment("streicheln", Mika);
        s.Increment("streicheln", Mika);
        s.Increment("streicheln", Mara);

        Assert.Equal(3, s.GetTotal("streicheln"));
        Assert.Equal(2, s.GetPersonal("streicheln", Mika));
    }

    [Fact]
    public void Regeln_zaehlen_getrennt()
    {
        var s = new CounterStore();
        s.Increment("streicheln", Mika);
        s.Increment("umarmen", Mika);

        Assert.Equal(1, s.GetTotal("streicheln"));
        Assert.Equal(1, s.GetTotal("umarmen"));
    }

    [Fact]
    public void Gleiche_Namen_auf_verschiedenen_Welten_bleiben_getrennt()
    {
        var s = new CounterStore();
        s.Increment("streicheln", new CounterKey("Mika", 67));
        s.Increment("streicheln", new CounterKey("Mika", 40));

        Assert.Equal(1, s.GetPersonal("streicheln", new CounterKey("Mika", 67)));
        Assert.Equal(2, s.GetTotal("streicheln"));
    }

    [Fact]
    public void Unbekannte_Eintraege_liefern_null()
    {
        var s = new CounterStore();

        Assert.Equal(0, s.GetTotal("gibtsnicht"));
        Assert.Equal(0, s.GetPersonal("gibtsnicht", Mika));
    }

    [Fact]
    public void Uebersicht_zeigt_die_hoechsten_Staende_zuerst()
    {
        var s = new CounterStore();
        s.Increment("streicheln", Mara);
        s.Increment("streicheln", Mika);
        s.Increment("streicheln", Mika);

        var liste = s.GetAll("streicheln");

        Assert.Equal(2, liste.Count);
        Assert.Equal(Mika, liste[0].Person);
        Assert.Equal(2, liste[0].Count);
        Assert.Equal(Mara, liste[1].Person);
    }

    [Fact]
    public void Uebersicht_einer_unbekannten_Regel_ist_leer()
    {
        Assert.Empty(new CounterStore().GetAll("gibtsnicht"));
    }

    [Fact]
    public void Stand_laesst_sich_von_Hand_setzen()
    {
        var s = new CounterStore();
        s.Increment("streicheln", Mika);
        s.Set("streicheln", Mika, 42);

        Assert.Equal(42, s.GetPersonal("streicheln", Mika));
    }

    [Fact]
    public void Auf_null_gesetzt_verschwindet_der_Eintrag()
    {
        var s = new CounterStore();
        s.Increment("streicheln", Mika);
        s.Set("streicheln", Mika, 0);

        Assert.Equal(0, s.PersonCount("streicheln"));
    }

    [Fact]
    public void Einzelne_Person_laesst_sich_entfernen()
    {
        var s = new CounterStore();
        s.Increment("streicheln", Mika);
        s.Increment("streicheln", Mara);
        s.Remove("streicheln", Mika);

        Assert.Equal(1, s.GetTotal("streicheln"));
        Assert.Equal(0, s.GetPersonal("streicheln", Mika));
    }

    [Fact]
    public void Ganze_Regel_laesst_sich_zuruecksetzen()
    {
        var s = new CounterStore();
        s.Increment("streicheln", Mika);
        s.Increment("umarmen", Mika);
        s.Reset("streicheln");

        Assert.Equal(0, s.GetTotal("streicheln"));
        Assert.Equal(1, s.GetTotal("umarmen"));
    }

    [Fact]
    public void Rekey_traegt_die_Staende_unter_die_neue_Id()
    {
        var s = new CounterStore();
        s.Increment("Liebe", Mika);
        s.Increment("Liebe", Mika);
        s.Rekey("Liebe", "abc123");

        Assert.Equal(2, s.GetTotal("abc123"));
        Assert.Equal(0, s.GetTotal("Liebe"));
    }

    [Fact]
    public void Rekey_ueberschreibt_vorhandene_Staende_nicht()
    {
        var s = new CounterStore();
        s.Increment("alt", Mika);
        s.Increment("neu", Mara);
        s.Increment("neu", Mara);

        s.Rekey("alt", "neu");

        Assert.Equal(2, s.GetTotal("neu"));
    }
}
