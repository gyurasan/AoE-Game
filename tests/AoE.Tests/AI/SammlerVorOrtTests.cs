using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Plan Inselerweiterung (docs/Plan-Inselerweiterung.md, 2026-12-20), Auftrag IE6. Untätige suchen seit der
/// Bugliste vom 2026-12-20 auch rund um die eigenen Lager. Auf der Wiking-Karte liegt ein Lager oft auf einer
/// anderen Insel, der Weg dorthin geht über die Fähre. Bei gleichem Rohstoff soll deshalb zuerst der
/// Dorfbewohner gehen, der die Quelle in seiner Nähe hat. Sonst fährt einer vom Außenposten zum Nahrungsholen
/// nach Hause, und ein anderer fährt zum Außenposten.
/// </summary>
public class SammlerVorOrtTests
{
    private static List<string> Tick(FakeWorld w)
    {
        new EconomyAi(AiProfile.Standard).Tick(w, w, 0.1f, new AiContext(1));
        return w.Log;
    }

    // Daheim: Stadtzentrum (10,10), Mühle mit Beeren (15,14). Drüben: Holzfällerlager (46,10) mit Holz (50,12),
    // 38 Kacheln weit - weiter als EconomyAi.SourceSearchRadius. Kein Holz zum Bauen, also nur Sammeln.
    private static FakeWorld Zwei_Orte()
    {
        var w = new FakeWorld { Width = 80, Height = 64, PopulationCount = 10, PopulationCapacity = 60,
                                Resources = new ResourceVector(5000, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddBuilding(BuildingType.Mill, 16, 10, complete: true);
        w.AddSource(Resource.Food, 15, 14);
        w.AddBuilding(BuildingType.LumberCamp, 46, 10, complete: true);
        w.AddSource(Resource.Wood, 50, 12);
        return w;
    }

    [Fact]
    public void Wer_drueben_steht_bleibt_drueben_wer_daheim_steht_bleibt_daheim()
    {
        var w = Zwei_Orte();
        w.AddVillager(12, 12);                 // wird Späher: bei zwei Untätigen erkundet der erste (RunScout)
        int drueben = w.AddVillager(49, 14);   // dann zuerst in der Liste
        int daheim = w.AddVillager(12, 12);
        var log = Tick(w);
        Assert.Contains($"gather({daheim},15,14)", log);
        Assert.Contains($"gather({drueben},50,12)", log);
    }

    [Fact]
    public void Ohne_Quelle_in_der_Naehe_weiter_ueber_das_Lager()
    {
        // nur einer, und der steht drüben: Nahrung kommt zuerst, also fährt er heim (wie bisher)
        var w = Zwei_Orte();
        int drueben = w.AddVillager(49, 14);
        Assert.Contains($"gather({drueben},15,14)", Tick(w));
    }
}
