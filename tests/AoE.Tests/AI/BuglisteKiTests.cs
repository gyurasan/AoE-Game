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
}
