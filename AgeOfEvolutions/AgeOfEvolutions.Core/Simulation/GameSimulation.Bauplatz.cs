using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Owner-generic Version — die KI-Schnittstelle.
    /// </summary>
    internal bool CanPlace(int ownerId, BuildingType type, Vector2 cell)
    {
        int x = (int)cell.X, y = (int)cell.Y, size = BuildingRules.SizeOf(type);
        // Der Hafen steht am Strand, halb im Wasser (TileMap.CanPlaceDock), alles andere auf Land
        if (type == BuildingType.Dock ? !DockFits(cell, size) : !tileMap.CanPlaceBuilding(x, y, size))
            return false;
        for (int bx = x; bx < x + size; bx++)
            for (int by = y; by < y + size; by++)
                if (!tileMap.IsTileExplored(bx, by, ownerId) || tileMap.RelicAt(bx, by) != null)
                    return false;   // nie Gesehenes; und auf einer Reliquie (F16) steht nichts
        return !units.Any(u =>
        {
            if (u.OwnerId != ownerId) return false;
            var c = WorldToGrid(u.Position);
            return c.X >= x && c.X < x + size && c.Y >= y && c.Y < y + size;
        });
    }

    /// <summary>
    /// Name eines Gebäudetyps aus dem Baumenü, oder null, falls das Gebäude
    /// (noch) nicht im Menü ist — dann kann die KI es nicht bauen.
    /// </summary>
    internal static string BuildingNameOrNull(BuildingType type) => BuildingNames.GetValueOrDefault(type);

    /// <summary>Name eines Gebäudetyps aus dem Baumenü, etwa „Mühle".</summary>
    internal static string BuildingName(BuildingType type) => BuildingNames[type];
}
