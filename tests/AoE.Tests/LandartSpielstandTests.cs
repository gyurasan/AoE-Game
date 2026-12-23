using System.Linq;
using AgeOfEvolutions.Core.Data;
using AoE.Core.World;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Die Landart überlebt das Laden (Nutzer 2026-12-23: „bei laden eines gespeichert spieles (Karte Egypten)
/// war plötzlich Schnee zu sehen“): die geladene Karte war immer Europa, mit Winter und Schnee, und beim
/// nächsten Speichern ging die Landart ganz verloren.
/// </summary>
public class LandartSpielstandTests
{
    private static SaveGame Stand(MapStyle style)
    {
        var map = new TileMap(60, 40, 32, MapSettings.ForStyle(style, MapSize.Test), style);
        map.StartSeasons(SeasonClock.FromMinutes(8), 0);
        return SaveGameMapper.Capture(map, new Player(0, "Spieler", "Briten"), new Player(1, "Gegner", "Azteken"),
                                      MapSize.Test);
    }

    [Theory]
    [InlineData(MapStyle.Europa)]
    [InlineData(MapStyle.Egypten)]
    [InlineData(MapStyle.Wiking)]
    public void Laden_BehaeltDieLandart_AuchBeimNaechstenSpeichern(MapStyle style)
    {
        var (map, p1, p2) = SaveGameMapper.Restore(Stand(style));

        Assert.Equal(style, map.Style);
        Assert.Equal(style, SaveGameMapper.Capture(map, p1, p2, MapSize.Test).MapStyle);
    }

    [Theory]
    [InlineData(MapStyle.Egypten, false)]
    [InlineData(MapStyle.Europa, true)]
    public void GeladeneKarte_SchneeNurOhneWueste(MapStyle style, bool schnee)
    {
        var (map, _, _) = SaveGameMapper.Restore(Stand(style));
        map.StartSeasons(SeasonClock.FromMinutes(8), 0);

        float meist = Enumerable.Range(0, 8 * 60).Max(s => { map.UpdateSeason(s); return map.SnowCover; });

        Assert.Equal(schnee, meist > 0f);
    }
}
