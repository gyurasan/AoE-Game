using AgeOfEvolutions.Core.Data;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Ob auf Kachel (x, y) ein Weg gezeichnet wird (C16).
    /// VERTRAG: true genau dann, wenn tileMap.GetTile(x, y) nicht null ist, RoadLevel &gt;= 1, Type
    /// TileType.Grassland oder TileType.Sand, kein Gebäude (string.IsNullOrEmpty(Building)), kein
    /// Feld (Farm false) und kein fester Rohstoff: ResourceType null oder Food.IsWild() - ein
    /// wanderndes Tier unterbricht den Weg nicht.
    /// </summary>
    internal bool RoadDrawnAt(int x, int y)
    {
        // Kachel außerhalb der Karte: kein Weg
        var tile = tileMap.GetTile(x, y);
        if (tile == null)
            return false;
        // Wegkachel: Stufe 1 oder höher, Gras oder Sand, ohne Gebäude, Feld und
        // festen Rohstoff - ein wanderndes Tier unterbricht den Weg nicht
        return tile.RoadLevel >= 1
               && (tile.Type == TileType.Grassland || tile.Type == TileType.Sand)
               && string.IsNullOrEmpty(tile.Building)
               && !tile.Farm
               && (tile.ResourceType == null || tile.Food.IsWild());
    }
}
