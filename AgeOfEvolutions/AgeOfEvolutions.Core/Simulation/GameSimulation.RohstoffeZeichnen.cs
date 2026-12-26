using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Die Weizendeckkraft und der Weizenton einer Feldkachel. Das stehende
    /// Getreide folgt dem Vorrat: mit jeder geernteten Einheit wird es lichter,
    /// bleibt aber sichtbar, bis die Kachel leer ist. Nach der Ernte wächst es
    /// nach - erst dünn und grün, zuletzt dicht und im Ton des Feldbilds -,
    /// sichtbar über FarmRegrow, bis bei FARM_FOOD wieder voller Weizen steht.
    /// </summary>
    internal (float Growth, Color Tint) WheatLook(Data.Tile tile)
    {
        if (tile.ResourceType == Resource.Food && tile.ResourceAmount > 0)
            // Den Weizen am Vorrat der Kachel messen (P2): mit Pferdekummet ist
            // er größer als der Standard, sonst FARM_FOOD
            return (MathHelper.Clamp(0.3f + 0.7f * tile.ResourceAmount / (tile.FarmFood > 0 ? tile.FarmFood : TileMap.FARM_FOOD), 0f, 1f), Color.White);
        float nach = 1f - MathHelper.Clamp(tile.FarmRegrow / TileMap.FARM_REGROW_SECONDS, 0f, 1f);
        if (nach <= 0f) return (0f, Color.White);
        return (nach, Color.Lerp(new Color(150, 200, 90), Color.White, nach));
    }
}
