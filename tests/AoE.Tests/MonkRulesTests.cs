using AoE.Core.Combat;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>Mönche (F16): wen sie bekehren, wie lange das dauert, gleichmäßiger Zufluss, Kloster-Forschungen.
/// Das Heilen prüft <see cref="HealRulesTests"/>.</summary>
public class MonkRulesTests
{
    static readonly Position Ort = new(5, 5);

    static TechProgress Erforscht(params Tech[] techs)
    {
        var stand = new TechProgress();
        foreach (var t in techs)
        {
            stand.Begin(t);
            stand.Complete(t);
        }
        return stand;
    }

    // --- Bekehren ----------------------------------------------------------------------

    public static IEnumerable<object[]> Bekehrbar() => new[]
    {
        new object[] { new Villager(1, Ort) },
        new object[] { new Militia(1, Ort) },
        new object[] { new SpearMan(1, Ort) },
        new object[] { new Archer(1, Ort) },
        new object[] { new Skirmisher(1, Ort) },
        new object[] { new Scout(1, Ort) },
        new object[] { new Knight(1, Ort) },
        new object[] { new CamelRider(1, Ort) },
    };

    public static IEnumerable<object[]> NichtBekehrbar() => new[]
    {
        new object[] { BuildingEntity.Create(BuildingType.House, 1, Ort) },
        new object[] { new Ram(1, Ort) },
        new object[] { new Mangonel(1, Ort) },
        new object[] { new Trebuchet(1, Ort) },
        new object[] { new Monk(1, Ort) },
        new object[] { new TransportShip(1, Ort) },
        new object[] { new WarShip(1, Ort) },
        new object[] { new FishingBoat(1, Ort) },
    };

    [Theory]
    [MemberData(nameof(Bekehrbar))]
    public void Fusstruppen_Reiter_und_Dorfbewohner_sind_bekehrbar(UnitEntity ziel)
        => Assert.True(MonkRules.CanConvert(ziel));

    [Theory]
    [MemberData(nameof(NichtBekehrbar))]
    public void Gebaeude_Belagerung_Schiffe_und_Moenche_sind_nicht_bekehrbar(UnitEntity ziel)
        => Assert.False(MonkRules.CanConvert(ziel));

    [Fact]
    public void Tote_und_null_sind_nicht_bekehrbar()
    {
        var tot = new Militia(1, Ort) { CurrentHp = 0 };
        Assert.False(MonkRules.CanConvert(tot));
        Assert.False(MonkRules.CanConvert(null));
    }

    [Fact]
    public void Besitzer_des_Ziels_prueft_der_Aufrufer()
        => Assert.True(MonkRules.CanConvert(new Militia(0, Ort)));

    [Theory]
    [InlineData(0.0, false, 4f)]
    [InlineData(1.0, false, 10f)]
    [InlineData(0.5, false, 7f)]
    [InlineData(0.25, false, 5.5f)]
    [InlineData(0.0, true, 6f)]
    [InlineData(1.0, true, 15f)]
    [InlineData(0.5, true, 10.5f)]
    [InlineData(-0.3, false, 4f)]
    [InlineData(1.7, false, 10f)]
    [InlineData(1.7, true, 15f)]
    public void Bekehrung_dauert_vier_bis_zehn_Sekunden_mit_Glaube_laenger(double wurf, bool glaube, float soll)
        => Assert.Equal(soll, MonkRules.ConversionSeconds(wurf, glaube), 3);

    [Fact]
    public void Bekehrung_NaN_zaehlt_wie_null()
        => Assert.Equal(MonkRules.CONVERT_MIN_SECONDS, MonkRules.ConversionSeconds(double.NaN, false), 3);

    [Fact]
    public void Bekehrungsdauer_steigt_mit_dem_Wurf()
    {
        float vorher = 0f;
        for (int i = 0; i <= 20; i++)
        {
            float dauer = MonkRules.ConversionSeconds(i / 20.0, false);
            Assert.True(dauer >= vorher, $"Wurf {i / 20.0}: {dauer} < {vorher}");
            vorher = dauer;
        }
    }

    // --- Gleichmäßiger Zufluss ---------------------------------------------------------

    [Fact]
    public void Zufluss_gibt_ganze_Stuecke_und_behaelt_den_Rest()
    {
        float speicher = 0f;
        Assert.Equal(0, Accrual.Step(ref speicher, 1f, 0.5f));
        Assert.Equal(0.5f, speicher, 4);
        Assert.Equal(1, Accrual.Step(ref speicher, 1f, 0.75f));
        Assert.Equal(0.25f, speicher, 4);
        Assert.Equal(3, Accrual.Step(ref speicher, 2f, 1.5f));
        Assert.Equal(0.25f, speicher, 4);
    }

    [Fact]
    public void Zufluss_in_vielen_kleinen_Schritten_verliert_nichts()
    {
        float speicher = 0f;
        int summe = 0;
        for (int i = 0; i < 600; i++)
            summe += Accrual.Step(ref speicher, 0.5f * 3, 1f / 60f);   // drei Reliquien, 10 s
        Assert.InRange(summe, 14, 15);
        Assert.InRange(summe + speicher, 14.99f, 15.01f);
    }

    [Theory]
    [InlineData(0f, 1f)]
    [InlineData(-1f, 1f)]
    [InlineData(1f, 0f)]
    [InlineData(1f, -0.5f)]
    public void Zufluss_ohne_Rate_oder_Zeit_aendert_nichts(float rate, float dt)
    {
        float speicher = 0.4f;
        Assert.Equal(0, Accrual.Step(ref speicher, rate, dt));
        Assert.Equal(0.4f, speicher);
    }

    // --- Heiligkeit --------------------------------------------------------------------

    [Fact]
    public void Heiligkeit_gibt_Moenchen_15_LP_sonst_niemandem()
    {
        var moench = new Monk(0, Ort);
        int vorher = moench.Stats.HitPoints;
        Assert.True(TechEffects.Apply(Tech.Sanctity, moench));
        Assert.Equal(vorher + 15, moench.Stats.HitPoints);
        Assert.Equal(vorher + 15, moench.CurrentHp);

        var miliz = new Militia(0, Ort);
        Assert.False(TechEffects.Apply(Tech.Sanctity, miliz));
        Assert.Equal(40, miliz.Stats.HitPoints);
        Assert.False(TechEffects.Apply(Tech.Sanctity, new Villager(0, Ort)));
        Assert.False(TechEffects.Apply(Tech.Sanctity, BuildingEntity.Create(BuildingType.Monastery, 0, Ort)));
    }

    [Fact]
    public void Glaube_und_Heilkunde_aendern_keine_Werte()
    {
        var moench = new Monk(0, Ort);
        Assert.False(TechEffects.Apply(Tech.Faith, moench));
        Assert.False(TechEffects.Apply(Tech.HerbalMedicine, moench));
        Assert.False(TechEffects.Apply(Tech.Faith, new Militia(0, Ort)));
        Assert.Equal(30, moench.Stats.HitPoints);
    }

    [Fact]
    public void Neuer_Moench_bekommt_Heiligkeit_ueber_ApplyAll()
    {
        var moench = new Monk(0, Ort);
        Assert.Equal(1, TechEffects.ApplyAll(Erforscht(Tech.Sanctity, Tech.Faith, Tech.HerbalMedicine), moench));
        Assert.Equal(45, moench.Stats.HitPoints);
    }

    [Fact]
    public void Moench_sieht_weiter_als_er_bekehrt()
    {
        var moench = new Monk(0, Ort);
        Assert.Equal(0, moench.Stats.BaseAttack);
        Assert.True(moench.Stats.VisionRange > MonkRules.CONVERT_RANGE_TILES);
    }
}
