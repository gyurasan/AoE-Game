using System.Linq;
using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Bugliste 2026-12-23 und 2026-12-23-2 (KI): Armee ohne Platz für die Werkstatt, untätige Dorfbewohner,
/// Speerkämpfer ohne Gold, runter vom tauenden Eis.
/// </summary>
public class BuglisteKiTests
{
    private const string Miliz = "soldier(Barracks,Militia)";
    private const string Speer = "soldier(Barracks,Spearman)";

    // Ritterzeit mit allem außer der Werkstatt; die Armee aus der Partie: 9 Milizen, 10 Schützen, 7 Reiter
    private static FakeWorld Insel(bool platz)
    {
        var w = new FakeWorld { Age = Age.Imperial, PopulationCount = 100, PopulationCapacity = 200,
                                Resources = new ResourceVector(5000, 3000, 2000, 0) };
        w.AddBuilding(BuildingType.TownCenter, 30, 30, complete: true);
        foreach (var t in new[] { BuildingType.Barracks, BuildingType.ArcheryRange, BuildingType.Stable, BuildingType.Market,
                                  BuildingType.Blacksmith, BuildingType.University, BuildingType.Monastery, BuildingType.Dock })
            w.AddBuilding(t, 0, 0, complete: true);
        w.AddVillager(30, 30);
        for (int i = 0; i < 9; i++) w.AddSoldier(30, 30, UnitKind.Militia);
        for (int i = 0; i < 10; i++) w.AddSoldier(30, 30, UnitKind.Archer);
        for (int i = 0; i < 7; i++) w.AddSoldier(30, 30, UnitKind.Cavalry);
        if (!platz)
            for (int x = 0; x < w.Width; x++)
                for (int y = 0; y < w.Height; y++)
                    w.BlockPlace(x, y);
        return w;
    }

    [Fact]
    public void Ohne_Platz_fuer_die_Werkstatt_waechst_die_Armee_mit_Miliz_weiter()
    {
        var w = Insel(platz: false);
        new EconomyAi(AiProfile.Sparta).Tick(w, w, 0.5f, new AiContext(1));
        Assert.Contains(Miliz, w.Log);
    }

    [Fact]
    public void Mit_Platz_entsteht_die_Werkstatt_und_ihr_Anteil_bleibt_frei()
    {
        var w = Insel(platz: true);
        new EconomyAi(AiProfile.Sparta).Tick(w, w, 0.5f, new AiContext(1));
        Assert.Contains(w.Log, l => l.StartsWith("build(SiegeWorkshop"));
        Assert.DoesNotContain(Miliz, w.Log);
    }

    [Theory]
    [InlineData(9, true)]
    [InlineData(10, false)]
    public void Viele_Untaetige_stoppen_die_Ausbildung(int untaetig, bool bildetAus)
    {
        var w = new FakeWorld { PopulationCount = 20, PopulationCapacity = 60, Resources = new ResourceVector(5000, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 30, 30, complete: true);
        for (int i = 0; i < untaetig; i++) w.AddVillager(30, 30);
        new EconomyAi(AiProfile.Sparta).Tick(w, w, 0.5f, new AiContext(1));
        Assert.Equal(bildetAus, w.Log.Contains("train()"));
    }

    [Theory]
    [InlineData(19, 100, Age.Feudal, UnitKind.Spearman)]
    [InlineData(20, 100, Age.Feudal, UnitKind.Militia)]
    [InlineData(19, 99, Age.Feudal, UnitKind.Militia)]
    [InlineData(0, 500, Age.Dark, UnitKind.Militia)]
    public void Ohne_Gold_Speerkaempfer(int gold, int holz, Age zeit, UnitKind erwartet)
        => Assert.Equal(expected: erwartet,
                        CounterChoice.For(UnitKind.Militia, zeit, default, new ResourceVector(500, holz, gold, 0)));

    [Fact]
    public void Ohne_Gold_bestellt_die_KI_Speerkaempfer_in_der_Kaserne()
    {
        var w = new FakeWorld { Age = Age.Feudal, PopulationCount = 10, PopulationCapacity = 60,
                                Resources = new ResourceVector(500, 500, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddBuilding(BuildingType.Barracks, 20, 10, complete: true);
        new EconomyAi(AiProfile.Sparta).Tick(w, w, 0.5f, new AiContext(1));
        Assert.Contains(Speer, w.Log);
    }

    private static FakeWorld LeeresLand(ResourceVector vorrat, int felder = 27)
    {
        var w = new FakeWorld { Age = Age.Imperial, PopulationCount = 60, PopulationCapacity = 60, Resources = vorrat, FarmTiles = felder };
        w.AddBuilding(BuildingType.TownCenter, 30, 30, complete: true);
        w.AddBuilding(BuildingType.Market, 40, 30, complete: true);
        w.AddBuilding(BuildingType.Barracks, 40, 40, complete: true);
        w.AddBuilding(BuildingType.ArcheryRange, 20, 40, complete: true);
        for (int i = 0; i < 60; i++) w.AddVillager(30, 36);
        return w;
    }

    /// <summary>Bugliste 2026-12-25-2: das Land war leer, 70 von 100 standen herum, und bei mehr als 200 Nahrung
    /// kam kein Feld dazu.</summary>
    [Theory]
    [InlineData(27, 500, false, true)]
    [InlineData(27, 500, true, false)]    // es gibt noch Holz zu hacken
    [InlineData(54, 500, false, false)]   // für 60 Leute sind 54 Feldkacheln genug
    [InlineData(27, EconomyAi.EmptyLandFood, false, false)]
    public void Leeres_Land_bekommt_mehr_Felder(int felder, int nahrung, bool baeume, bool baut)
    {
        var w = LeeresLand(new ResourceVector(nahrung, 100, 0, 0), felder);
        if (baeume) w.AddSource(Resource.Wood, 32, 36);
        var ki = new EconomyAi(AiProfile.Standard);
        var ctx = new AiContext(1);
        for (int i = 0; i < 3; i++) ki.Tick(w, w, 0.5f, ctx);
        Assert.Equal(baut, w.Log.Any(l => l.StartsWith("build(Farm")));
    }

    [Theory]
    [InlineData(500, 130, "buy(Wood)")]    // auch mit dem letzten Gold
    [InlineData(500, 129, "sell(Food)")]
    [InlineData(150, 129, null)]
    public void Leeres_Land_kauft_Holz_fuers_Feld(int nahrung, int gold, string? handel)
    {
        var w = LeeresLand(new ResourceVector(nahrung, 0, gold, 0));
        var ki = new EconomyAi(AiProfile.Standard);
        var ctx = new AiContext(1);
        for (int i = 0; i < 12; i++) ki.Tick(w, w, 0.5f, ctx);
        Assert.Equal(handel, w.Log.LastOrDefault(l => l.StartsWith("buy(") || l.StartsWith("sell(")));
    }

    [Fact]
    public void Tauendes_Eis_wird_verlassen_und_nicht_wieder_betreten()
    {
        var w = new FakeWorld { PopulationCount = 5, PopulationCapacity = 5, Resources = new ResourceVector(0, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddVillager(10, 10);   // der Erkunder
        int v = w.AddVillager(20, 20);
        w.AddSource(Resource.Wood, 22, 20);
        w.AddSource(Resource.Food, 22, 20);
        var ki = new EconomyAi(AiProfile.Standard);
        var ctx = new AiContext(1);
        w.IceThaws = true;
        w.OnThawingIce = new[] { (v, 18, 20) };
        ki.Tick(w, w, 0.5f, ctx);
        Assert.Equal($"move({v},18,20)", w.Log.Last(l => l.Contains($"({v},")));

        // am Ufer angekommen, das Eis hält noch: kein neuer Auftrag
        w.Log.Clear();
        w.OnThawingIce = System.Array.Empty<(int, int, int)>();
        ki.Tick(w, w, 0.5f, ctx);
        Assert.DoesNotContain(w.Log, l => l.Contains($"({v},"));

        // gebrochen: wieder an die Arbeit
        w.IceThaws = false;
        ki.Tick(w, w, 0.5f, ctx);
        Assert.Contains(w.Log, l => l.StartsWith($"gather({v},"));
    }

    /// <summary>Bugliste 2026-12-19, Punkt 9: der Schießstand kam schon in der Dunklen Zeit, wo er nichts ausbildet.</summary>
    [Theory]
    [InlineData(Age.Dark, false)]
    [InlineData(Age.Feudal, true)]
    public void Schiessstand_erst_ab_der_Feudalzeit(Age zeitalter, bool baut)
    {
        var w = new FakeWorld { Resources = new ResourceVector(5000, 400, 0, 0), Age = zeitalter, PopulationCount = 10, PopulationCapacity = 60 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddBuilding(BuildingType.Barracks, 26, 20, complete: true);
        for (int i = 0; i < 3; i++) w.AddVillager(18 + i, 24);
        new EconomyAi(AiProfile.Standard).Tick(w, w, 0.1f, new AiContext(1));
        Assert.Equal(baut, w.Log.Any(l => l.StartsWith("build(ArcheryRange")));
    }

    // Sparta-Partie 2026-12-24 (Saat 1707): Nahrung 0, Holz bis 1960, und alle hackten weiter Holz
    private static FakeWorld Hungerdorf(int nahrung, int holz, params Resource[] sammler)
    {
        var w = new FakeWorld { Resources = new ResourceVector(nahrung, holz, 0, 0), PopulationCount = 10, PopulationCapacity = 60 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddBuilding(BuildingType.Barracks, 26, 20, complete: true);
        w.AddVillager(18, 22);   // der Späher
        foreach (var r in sammler)
            w.AddVillager(22, 26, UnitStateKind.Gathering, gathering: (30, 30, r));
        w.AddSource(Resource.Food, 24, 26);
        return w;
    }

    private static int Wechsel(FakeWorld w) => w.Log.Count(l => l.StartsWith("gather(") && l.EndsWith(",24,26)"));

    [Fact]
    public void Bei_Hunger_und_vollem_Holzlager_wechselt_alle_zehn_Sekunden_einer_zur_Nahrung()
    {
        var w = Hungerdorf(0, 600, Resource.Wood, Resource.Wood, Resource.Wood, Resource.Wood);
        var ki = new EconomyAi(AiProfile.Sparta);
        var ctx = new AiContext(1);
        ki.Tick(w, w, 0.5f, ctx);
        int einer = Wechsel(w);
        Assert.InRange(einer, 1, 2);          // dazu darf der freie Dorfbewohner kommen
        ki.Tick(w, w, 0.5f, ctx);
        Assert.Equal(einer, Wechsel(w));
        ki.Tick(w, w, 10f, ctx);
        Assert.True(Wechsel(w) > einer);
    }

    [Theory]
    [InlineData(25, 600)]    // ein Dorfbewohner lässt sich noch ausbilden
    [InlineData(0, 299)]     // nichts im Überfluss
    public void Ohne_Hunger_oder_ohne_volles_Lager_bleibt_jeder_bei_seiner_Arbeit(int nahrung, int holz)
    {
        var w = Hungerdorf(nahrung, holz, Resource.Wood, Resource.Wood, Resource.Wood, Resource.Wood);
        var holzer = w.Units.Where(u => u.Gathering is not null).Select(u => u.Id).ToList();
        new EconomyAi(AiProfile.Sparta).Tick(w, w, 0.5f, new AiContext(1));
        Assert.DoesNotContain(w.Log, l => holzer.Any(id => l.StartsWith($"gather({id},")));
    }

    [Fact]
    public void Hoechstens_drei_Viertel_der_Sammler_holen_wegen_Hunger_Nahrung()
    {
        var w = Hungerdorf(0, 600, Resource.Food, Resource.Food, Resource.Food, Resource.Wood);
        var holzer = w.Units.Single(u => u.Gathering is { Resource: Resource.Wood }).Id;
        new EconomyAi(AiProfile.Sparta).Tick(w, w, 0.5f, new AiContext(1));
        Assert.DoesNotContain(w.Log, l => l.StartsWith($"gather({holzer},"));
    }

    [Fact]
    public void Standard_verteilt_bei_Hunger_nicht_um()   // nur Sparta soll stark sein
    {
        var w = Hungerdorf(0, 600, Resource.Wood, Resource.Wood, Resource.Wood, Resource.Wood);
        var holzer = w.Units.Where(u => u.Gathering is not null).Select(u => u.Id).ToList();
        new EconomyAi(AiProfile.Standard).Tick(w, w, 0.5f, new AiContext(1));
        Assert.DoesNotContain(w.Log, l => holzer.Any(id => l.StartsWith($"gather({id},")));
    }
}
