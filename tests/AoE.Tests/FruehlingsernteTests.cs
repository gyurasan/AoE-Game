using AgeOfEvolutions.Core.Data;
using AoE.Core.World;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Felder tragen nach dem Winter schon 30 s nach Frühlingsbeginn wieder statt nach 100 s (Nutzer 2026-12-25).
/// Danach, im Sommer und im ersten Frühling wächst alles so schnell wie immer.
/// </summary>
public class FruehlingsernteTests
{
    private const int X = 10, Y = 10;

    private static TileMap Karte(double zeit, MapStyle land = MapStyle.Europa)
    {
        var map = new TileMap(60, 40, 32, MapSettings.ForStyle(land, MapSize.Test), land);
        map.StartSeasons(SeasonClock.FromMinutes(20), zeit);   // Winter 960 bis 1200 s
        map.PlantCrop(X, Y, 3);
        return map;
    }

    private static void Laufe(TileMap map, int von, int bis)
    {
        for (int s = von; s < bis; s++)
        {
            map.UpdateSeason(s);
            map.RegrowCrop(1f);
        }
    }

    private static void Ernte(TileMap map)
    {
        map.GetTile(X, Y).ResourceAmount = 0;
        map.GetTile(X, Y).ResourceType = null;
    }

    private static bool Voll(TileMap map) => map.GetTile(X, Y).ResourceAmount == TileMap.FARM_FOOD;

    [Fact]
    public void NachDemWinter_TraegtDasFeldNach30Sekunden()
    {
        var map = Karte(900);
        Laufe(map, 900, 1200);
        Assert.False(Voll(map));   // erfroren
        Laufe(map, 1200, 1225);
        Assert.False(Voll(map));
        Laufe(map, 1225, 1232);
        Assert.True(Voll(map));
    }

    [Theory]
    [InlineData(10, MapStyle.Europa)]      // erster Frühling, davor war kein Winter
    [InlineData(1240, MapStyle.Europa)]    // später im Frühling
    [InlineData(1500, MapStyle.Europa)]    // Frühling vorbei
    [InlineData(1201, MapStyle.Egypten)]   // Ägypten hat keinen Winter
    public void Sonst_DauertEs100Sekunden(int beginn, MapStyle land)
    {
        var map = Karte(beginn, land);
        Ernte(map);
        Laufe(map, beginn, beginn + 95);
        Assert.False(Voll(map));
        Laufe(map, beginn + 95, beginn + 102);
        Assert.True(Voll(map));
    }
}
