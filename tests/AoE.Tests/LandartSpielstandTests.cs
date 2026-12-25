using System;
using System.IO;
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

    /// <summary>
    /// Nutzer 2026-12-25: „Der Speicher Eintrag zeigt karte Europa ist aber Viking“. Stände, die vor dem
    /// 2026-12-23 geladen und neu gespeichert wurden, tragen die falsche Landart Europa. Liste und Laden
    /// erkennen sie am Boden; eine echte Europa-Karte bleibt Europa.
    /// </summary>
    [Theory]
    [InlineData(MapStyle.Europa, MapSize.Standard)]
    [InlineData(MapStyle.Egypten, MapSize.Standard)]
    [InlineData(MapStyle.Wiking, MapSize.Standard)]
    [InlineData(MapStyle.Wiking, MapSize.World)]
    public void VerloreneLandart_WirdAmBodenErkannt(MapStyle style, MapSize size)
    {
        int seite = MapSizes.Side(size);
        var map = new TileMap(seite * 4 / 3, seite * 3 / 4, 32, MapSettings.ForStyle(style, size), style);
        var save = SaveGameMapper.Capture(map, new Player(0, "Spieler", "Briten"), new Player(1, "Gegner", "Azteken"), size);
        save.SavedAt = new DateTime(2026, 12, 17, 23, 28, 0);
        save.MapStyle = MapStyle.Europa;   // so schrieb es der alte Fehler

        string pfad = Path.Combine(Path.GetTempPath(), "aoe_landart_" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            new SaveGameStore(pfad).Save(save);

            Assert.Equal(style, SaveGameStore.ReadHeader(pfad).Style);
            var geladen = new SaveGameStore(pfad).Load();
            Assert.Equal(style, geladen.MapStyle);
            Assert.Equal(style, SaveGameMapper.Restore(geladen).Map.Style);
        }
        finally
        {
            File.Delete(pfad);
        }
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
