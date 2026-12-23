using EnCounter.Core;
using Xunit;

namespace EnCounter.Core.Tests;

public class CooldownGateTests
{
    private static readonly CounterKey Mika = new("Mika", 67);
    private static readonly CounterKey Mara = new("Mara", 67);
    private static readonly DateTime Start = new(2026, 8, 28, 20, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Erster_Treffer_geht_immer_durch()
    {
        var g = new CooldownGate();
        Assert.True(g.Allow("regel", Mika, 3, Start));
    }

    [Fact]
    public void Zweiter_Treffer_innerhalb_der_Sperre_wird_gebremst()
    {
        var g = new CooldownGate();
        g.Allow("regel", Mika, 3, Start);

        Assert.False(g.Allow("regel", Mika, 3, Start.AddSeconds(1)));
    }

    [Fact]
    public void Nach_Ablauf_geht_es_wieder()
    {
        var g = new CooldownGate();
        g.Allow("regel", Mika, 3, Start);

        Assert.True(g.Allow("regel", Mika, 3, Start.AddSeconds(3)));
    }

    [Fact]
    public void Verschiedene_Personen_bremsen_sich_nicht_gegenseitig()
    {
        var g = new CooldownGate();
        g.Allow("regel", Mika, 30, Start);

        Assert.True(g.Allow("regel", Mara, 30, Start));
    }

    [Fact]
    public void Verschiedene_Regeln_bremsen_sich_nicht_gegenseitig()
    {
        var g = new CooldownGate();
        g.Allow("hug", Mika, 30, Start);

        Assert.True(g.Allow("pet", Mika, 30, Start));
    }

    [Fact]
    public void Null_Sekunden_schaltet_die_Bremse_ab()
    {
        var g = new CooldownGate();

        Assert.True(g.Allow("regel", Mika, 0, Start));
        Assert.True(g.Allow("regel", Mika, 0, Start));
        Assert.True(g.Allow("regel", Mika, 0, Start));
    }

    [Fact]
    public void Abgewiesene_Versuche_verschieben_die_Sperre_nicht()
    {
        var g = new CooldownGate();
        g.Allow("regel", Mika, 3, Start);

        Assert.False(g.Allow("regel", Mika, 3, Start.AddSeconds(1)));
        Assert.False(g.Allow("regel", Mika, 3, Start.AddSeconds(2)));
        Assert.True(g.Allow("regel", Mika, 3, Start.AddSeconds(3)));
    }

    [Fact]
    public void Zuruecksetzen_hebt_die_Sperre_auf()
    {
        var g = new CooldownGate();
        g.Allow("e:274", Mika, 3, Start);

        g.Clear("e:274");

        Assert.True(g.Allow("e:274", Mika, 3, Start.AddSeconds(1)));
    }

    [Fact]
    public void Zuruecksetzen_trifft_alle_Personen_des_Raums()
    {
        var g = new CooldownGate();
        g.Allow("e:274", Mika, 30, Start);
        g.Allow("e:274", Mara, 30, Start);

        g.Clear("e:274");

        Assert.True(g.Allow("e:274", Mika, 30, Start.AddSeconds(1)));
        Assert.True(g.Allow("e:274", Mara, 30, Start.AddSeconds(1)));
    }

    [Fact]
    public void Zuruecksetzen_laesst_andere_Raeume_in_Ruhe()
    {
        var g = new CooldownGate();
        g.Allow("e:274", Mika, 30, Start);
        g.Allow("e:146", Mika, 30, Start);

        g.Clear("e:274");

        Assert.False(g.Allow("e:146", Mika, 30, Start.AddSeconds(1)));
    }

    [Fact]
    public void Einzelne_Person_laesst_sich_freigeben()
    {
        var g = new CooldownGate();
        g.Allow("e:274", Mika, 30, Start);
        g.Allow("e:274", Mara, 30, Start);

        g.Clear("e:274", Mika);

        Assert.True(g.Allow("e:274", Mika, 30, Start.AddSeconds(1)));
        Assert.False(g.Allow("e:274", Mara, 30, Start.AddSeconds(1)));
    }
}
