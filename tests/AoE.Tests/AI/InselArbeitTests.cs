using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Partie 2026-12-25 auf Wiking: Dorfbewohner auf anderen Inseln standen untätig neben Holz und Gold. Eine offene
/// Baustelle daheim band sie in jedem Takt, obwohl sie zu Fuß nicht hinkommen. Und fehlte das Holz für ein Lager auf
/// einer anderen Insel, kam nie wieder welches herein.
/// </summary>
public class InselArbeitTests
{
    // Heiminsel westlich von x = 40, die andere Insel östlich
    private static FakeWorld ZweiInseln()
    {
        var w = new FakeWorld { Width = 80, Height = 64, SplitLandAt = 40, PopulationCount = 10, PopulationCapacity = 60,
                                Resources = new ResourceVector(5000, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        return w;
    }

    private static List<string> Tick(FakeWorld w)
    {
        new EconomyAi(AiProfile.Sparta).Tick(w, w, 0.5f, new AiContext(1));
        return w.Log;
    }

    [Fact]
    public void Baustelle_daheim_bindet_niemanden_auf_der_anderen_Insel()
    {
        var w = ZweiInseln();
        w.AddBuilding(BuildingType.House, 20, 10, complete: false);
        w.AddVillager(12, 12);                      // der erste wird Erkunder
        int fern = w.AddVillager(60, 12);
        w.AddSource(Resource.Wood, 62, 12);
        var log = Tick(w);
        Assert.DoesNotContain(log, l => l.StartsWith($"assign({fern}@"));
        Assert.Contains($"gather({fern},62,12)", log);
    }

    [Fact]
    public void Baustelle_nimmt_den_naechsten_freien_der_eigenen_Insel()
    {
        var w = ZweiInseln();
        w.AddBuilding(BuildingType.House, 20, 10, complete: false);
        w.AddVillager(12, 12);
        int fern = w.AddVillager(60, 12);
        int daheim = w.AddVillager(13, 12);
        var log = Tick(w);
        Assert.Contains(log, l => l.StartsWith($"assign({daheim}@"));
        Assert.DoesNotContain(log, l => l.StartsWith($"assign({fern}@"));
    }

    [Theory]
    [InlineData(200, 700, 0, "buy(Wood)")]      // unter TradeGoldKeep: sonst kaufte sie nicht
    [InlineData(20, 700, 0, "sell(Food)")]
    [InlineData(20, 100, 400, "sell(Stone)")]
    [InlineData(20, 100, 100, null)]            // nichts übrig
    public void Fehlt_Holz_fuers_Lager_drueben_hilft_der_Markt(int gold, int nahrung, int stein, string? erwartet)
    {
        var w = ZweiInseln();
        w.Age = Age.Imperial;
        w.Resources = new ResourceVector(nahrung, 0, gold, stein);
        w.AddBuilding(BuildingType.Market, 20, 20, complete: true);
        w.CampWoodMissing = true;
        new EconomyAi(AiProfile.Standard).Tick(w, w, 0.5f, new AiContext(1));
        var handel = w.Log.Where(l => l.StartsWith("buy(") || l.StartsWith("sell(")).ToList();
        Assert.Equal(erwartet is null ? new List<string>() : new List<string> { erwartet }, handel);
    }
}
