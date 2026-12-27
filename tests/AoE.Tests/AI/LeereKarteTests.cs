using System.Linq;
using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>Nutzer 2026-12-27: KI-Spiel 3 lief über neun Stunden, weil die Karte leer war und beide nur kleine Trupps schickten.</summary>
public class LeereKarteTests
{
    [Fact]
    public void Die_Armee_sammelt_gross_nach_langem_Warten_kleiner_und_stoesst_nach_einer_Landung_nach()
    {
        var l = new LastStand();
        l.Update(true, 100);
        Assert.Equal(LastStand.BigWave, l.RequiredWave(100));
        Assert.Equal(LastStand.SmallWave, l.RequiredWave(100 + LastStand.PatienceSeconds));
        l.Update(true, 5000);                       // die Lage gilt schon: die Geduld läuft weiter
        Assert.Equal(LastStand.SmallWave, l.RequiredWave(5000));
        l.WaveEnded(5000);
        Assert.Equal(LastStand.BigWave, l.RequiredWave(5001));
        l.Intruders(LastStand.BigLanding - 1, 5001);
        Assert.Equal(LastStand.BigWave, l.RequiredWave(5002));
        l.Intruders(LastStand.BigLanding, 5002);
        Assert.Equal(LastStand.CounterWave, l.RequiredWave(5003));
        Assert.Equal(LastStand.BigWave, l.RequiredWave(5003 + LastStand.CounterSeconds));
    }

    [Theory, InlineData(true, 5, 20, true), InlineData(true, 11, 20, false), InlineData(false, 1, 20, false), InlineData(true, 0, 0, false)]
    public void Wenige_Gegner_im_Dorf_rufen_die_Welle_nur_auf_voller_Karte_zurueck(bool leer, int gegner, int welle, bool bleibt)
    {
        var l = new LastStand();
        l.Update(leer, 0);
        Assert.Equal(bleibt, l.HoldsCourse(gegner, welle));
    }

    private static FakeWorld Dorf(ResourceVector vorrat, bool leer = true, int soldaten = 14, int dorf = 5)
    {
        var w = new FakeWorld { Resources = vorrat, Age = Age.Imperial, PopulationCapacity = 200, PopulationCount = 100, MapSpent = leer, FarmTiles = 500 };
        foreach (var (t, x) in new[] { (BuildingType.TownCenter, 20), (BuildingType.Barracks, 26), (BuildingType.Market, 32) })
            w.AddBuilding(t, x, 20, complete: true);
        for (int i = 0; i < dorf; i++) w.AddVillager(18, 24, UnitStateKind.Gathering, (18, 24, Resource.Food));
        for (int i = 0; i < soldaten; i++) w.AddSoldier(22, 26);
        return w;
    }

    private static EconomyAi Takt(FakeWorld w, AiProfile profil)
    {
        var ai = new EconomyAi(profil);
        ai.Tick(w, w, 0.5f, new AiContext(1));
        return ai;
    }

    [Fact]
    public void Nur_Sparta_mit_Markt_ab_der_Ritterzeit_erkennt_die_leere_Karte()
    {
        var voll = new ResourceVector(1000, 0, 0, 0);
        Assert.True(Takt(Dorf(voll), AiProfile.Sparta).Army!.LastStand.Active);
        Assert.False(Takt(Dorf(voll, leer: false), AiProfile.Sparta).Army!.LastStand.Active);
        Assert.False(Takt(Dorf(voll), AiProfile.Defense).Army!.LastStand.Active);
        Assert.Null(Takt(Dorf(voll), AiProfile.Standard).Army);
        var frueh = Dorf(voll);
        frueh.Age = Age.Feudal;
        Assert.False(Takt(frueh, AiProfile.Sparta).Army!.LastStand.Active);
    }

    [Fact]
    public void Sie_verkauft_viel_Nahrung_auf_einmal_und_kauft_Holz()
    {
        var w = Dorf(new ResourceVector(5000, 0, 0, 0));
        Takt(w, AiProfile.Sparta);
        Assert.Equal(LastStand.MaxLots, w.Log.Count(l => l == "sell(Food)"));

        var reich = Dorf(new ResourceVector(5000, 0, 1000, 0));
        Takt(reich, AiProfile.Sparta);
        Assert.Contains("buy(Wood)", reich.Log);

        var hungrig = Dorf(new ResourceVector(LastStand.FoodKeep, 0, 0, 0));
        Takt(hungrig, AiProfile.Sparta);
        Assert.DoesNotContain("sell(Food)", hungrig.Log);
    }

    [Theory, InlineData(14, 2, false), InlineData(5, 2, true), InlineData(14, 0, true)]
    public void Fehlende_Schiffe_gehen_vor_Soldaten_ausser_der_Heimwache(int soldaten, int schiffe, bool bildetAus)
    {
        var w = Dorf(new ResourceVector(1000, 0, 200, 0), soldaten: soldaten);
        w.TransportsMissing = schiffe;
        Takt(w, AiProfile.Sparta);
        Assert.Equal(bildetAus, w.Log.Any(l => l.StartsWith("soldier(")));
    }

    [Theory, InlineData(true, 60, false), InlineData(true, 59, true), InlineData(false, 60, true)]
    public void Gefallene_Dorfbewohner_ersetzt_sie_nur_noch_bis_60(bool leer, int dorf, bool bildetAus)
    {
        var w = Dorf(new ResourceVector(1000, 500, 200, 0), leer, dorf: dorf);
        Takt(w, AiProfile.Sparta);
        Assert.Equal(bildetAus, w.Log.Contains("train()"));
    }
}
