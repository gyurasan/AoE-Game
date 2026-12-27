using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Kommen die Bauaufträge über das Netz? Der Bildschirm des Spielers prüft den Platz dann an seiner eigenen, um
    /// Sekundenbruchteile älteren Welt. Damit der Server nicht ablehnt, was dort frei aussah, lässt er bei Aufträgen von
    /// Menschen eine Kachel Nebelrand durch (die Sicht wird auf beiden Seiten viermal je Sekunde abgetastet, aber nicht im
    /// selben Augenblick) und verscheucht auch ein Tier, das eben erst auf den Platz lief.
    /// </summary>
    internal bool RemoteOrders { get; init; }

    /// <summary>Kennt der Spieler die Kachel? Mit <paramref name="ordered"/> (Auftrag eines Menschen) und
    /// <see cref="RemoteOrders"/> genügt eine bekannte Kachel daneben.</summary>
    internal bool KnowsSite(int ownerId, int x, int y, bool ordered)
    {
        if (tileMap.IsTileExplored(x, y, ownerId))
            return true;
        if (!ordered || !RemoteOrders)
            return false;
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if (tileMap.IsTileExplored(x + dx, y + dy, ownerId))
                    return true;
        return false;
    }

    /// <summary>
    /// Owner-generic Version — die KI-Schnittstelle. Ein Tier, das der Spieler gerade nicht sieht, verhindert nichts: Es
    /// weicht beim Bauen aus (TileMap.ShooAnimals). <paramref name="ordered"/>: siehe <see cref="KnowsSite"/>.
    /// </summary>
    internal bool CanPlace(int ownerId, BuildingType type, Vector2 cell) => CanPlace(ownerId, type, cell, false);

    internal bool CanPlace(int ownerId, BuildingType type, Vector2 cell, bool ordered)
    {
        int x = (int)cell.X, y = (int)cell.Y, size = BuildingRules.SizeOf(type);
        // Der Hafen steht am Strand, halb im Wasser (TileMap.CanPlaceDock), alles andere auf Land
        if (type == BuildingType.Dock ? !DockFits(cell, size) : !tileMap.CanPlaceBuilding(x, y, size,
                t => ordered && RemoteOrders || !tileMap.IsTileVisible(t.X, t.Y, ownerId)))
            return false;
        for (int bx = x; bx < x + size; bx++)
            for (int by = y; by < y + size; by++)
                if (!KnowsSite(ownerId, bx, by, ordered) || tileMap.RelicAt(bx, by) != null)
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
