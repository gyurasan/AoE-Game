using System.Linq;
using Xunit;
using DataMap = AgeOfEvolutions.Core.Data.TileMap;
using MapSettings = AgeOfEvolutions.Core.Data.MapSettings;
using MapSize = AgeOfEvolutions.Core.Data.MapSize;
using MapSizes = AgeOfEvolutions.Core.Data.MapSizes;
using MapStyle = AgeOfEvolutions.Core.Data.MapStyle;
using TileType = AgeOfEvolutions.Core.Data.TileType;

namespace AoE.Tests;

/// <summary>
/// Palmen an jeder Oase (Nutzer 2026-12-25: „und da sollten dann auch immer ein paar Palmen sein in der Wasser nähe“):
/// jede Oase der Ägypten-Karte (ab OASIS_TILES_MIN Wasserkacheln) hat höchstens drei Kacheln vom Ufer mindestens OASIS_PALMS_MIN Palmen.
/// </summary>
public class OasenPalmenTests
{
    [Theory]
    [InlineData(MapSize.Test, 2)]
    [InlineData(MapSize.Standard, 2)]
    [InlineData(MapSize.Standard, 4)]
    [InlineData(MapSize.Continent, 8)]
    public void Jede_Oase_Hat_Palmen(MapSize groesse, int spieler)
    {
        var (breite, hoehe) = MapSizes.Dimensions(groesse, 16f / 9f);
        for (int lauf = 0; lauf < 8; lauf++)
        {
            var karte = new DataMap(breite, hoehe, 32, MapSettings.ForStyle(MapStyle.Egypten, groesse), MapStyle.Egypten, spieler);
            var wasser = (from x in Enumerable.Range(0, breite)
                          from y in Enumerable.Range(0, hoehe)
                          where karte.GetTile(x, y).Type == TileType.Water
                          select (x, y)).ToList();
            if (groesse != MapSize.Test) Assert.NotEmpty(wasser);   // auf der winzigen Testkarte passt selten einmal keine
            foreach (var see in wasser.GroupBy(k => karte.WaterRegion(k.x, k.y)).Where(g => g.Count() >= DataMap.OASIS_TILES_MIN))
            {
                int r = DataMap.PALM_WATER_RANGE;
                int palmen = (from k in see
                              from dx in Enumerable.Range(-r, 2 * r + 1)
                              from dy in Enumerable.Range(-r, 2 * r + 1)
                              where karte.GetTile(k.x + dx, k.y + dy)?.Type == TileType.Forest
                              select (k.x + dx, k.y + dy)).Distinct().Count();
                Assert.True(palmen >= DataMap.OASIS_PALMS_MIN, $"{groesse}, Lauf {lauf}: See bei {see.First()} mit {see.Count()} Kacheln hat nur {palmen} Palmen");
            }
        }
    }
}
