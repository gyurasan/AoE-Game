using System;
using AoE.Core.Economy;
using CorePosition = AoE.Core.Entities.Position;
using Resource = AoE.Core.Entities.Resource;
using ResourceDropOff = AoE.Core.Entities.ResourceDropOff;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Die Kachelkarte aus Sicht des Sammelauftrags eines Fischerboots (Nutzer 2026-12-16: „wurden
/// die fischer boote schon realisiert“ → „bitte dann gleich Einbauen“). Wie
/// <see cref="TileMapGatherWorld"/>, nur auf dem Wasser: Quellen sind allein Fischschwärme im
/// selben Gewässer, abgeliefert wird an einer befahrbaren Kachel am Rand eines eigenen fertigen
/// Hafens - das Stadtzentrum und die Lager an Land erreicht kein Boot.
/// </summary>
public sealed class BoatGatherWorld : IGatherWorld
{
    /// <summary>
    /// So weit (Kacheln) sucht ein Boot nach dem nächsten Schwarm, wenn seiner leer ist - weiter als
    /// ein Dorfbewohner (GatherJob.SEARCH_RADIUS 8): die Schwärme liegen verstreut an der Küste, und
    /// über Wasser fährt das Boot ohne Umweg.
    /// </summary>
    public const int SEARCH_RADIUS = 16;

    private readonly TileMap _map;
    private readonly TileMapGatherWorld _land;

    public BoatGatherWorld(TileMap map)
    {
        _map = map;
        _land = new TileMapGatherWorld(map);
    }

    /// <summary>Ob diese Sammelwelt <paramref name="map"/> beschreibt.</summary>
    public bool Covers(TileMap map) => ReferenceEquals(_map, map);

    /// <summary>Ist die Kachel ein Fischschwarm? Nur dort fängt ein Boot.</summary>
    private bool IsFish(CorePosition cell, Resource resource)
        => resource == Resource.Food && _map.GetTile(cell.X, cell.Y) is { Food: FoodSource.Fish };

    /// <summary>Restmenge wie an Land (TileMapGatherWorld.AmountAt), aber nur bei Fisch; sonst 0.</summary>
    public int AmountAt(CorePosition cell, Resource resource)
        => IsFish(cell, resource) ? _land.AmountAt(cell, resource) : 0;

    /// <summary>Entnimmt wie an Land (TileMapGatherWorld.Harvest), aber nur Fisch; sonst 0.</summary>
    public int Harvest(CorePosition cell, Resource resource, int amount)
        => IsFish(cell, resource) ? _land.Harvest(cell, resource, amount) : 0;

    /// <summary>
    /// Der nächste Fischschwarm nach Luftlinie, höchstens max(<paramref name="maxDistance"/>,
    /// <see cref="SEARCH_RADIUS"/>) Kacheln entfernt, mit Restmenge, befahrbar (kein Eis, kein
    /// Hafen darauf) und im selben Gewässer wie <paramref name="from"/> (TileMap.WaterRegion; liegt
    /// from nicht auf Wasser, zählt jedes Gewässer). Sonst null.
    /// </summary>
    public CorePosition? FindNearestSource(CorePosition from, Resource resource, int maxDistance)
    {
        if (resource != Resource.Food)
            return null;
        int radius = Math.Max(maxDistance, SEARCH_RADIUS);
        int region = _map.WaterRegion(from.X, from.Y);
        CorePosition? best = null;
        double bestDistance = (double)radius * radius;
        for (int x = from.X - radius; x <= from.X + radius; x++)
        {
            for (int y = from.Y - radius; y <= from.Y + radius; y++)
            {
                var cell = new CorePosition(x, y);
                double distance = cell.DistanceSquared(from);
                if (distance > bestDistance || (best != null && distance == bestDistance))
                    continue;
                if (AmountAt(cell, resource) <= 0 || !_map.IsNavigable(x, y))
                    continue;
                if (region != 0 && _map.WaterRegion(x, y) != region)
                    continue;
                best = cell;
                bestDistance = distance;
            }
        }
        return best;
    }

    /// <summary>
    /// Die befahrbare Kachel am Rand eines eigenen fertigen Hafens (nimmt Nahrung,
    /// TileMapGatherWorld.Accepts), die <paramref name="from"/> am nächsten liegt - im selben
    /// Gewässer wie from (liegt from nicht auf Wasser, zählt jedes). Nur Nahrung; sonst null.
    /// </summary>
    public CorePosition? FindNearestDropOff(CorePosition from, int ownerId, Resource resource)
    {
        if (resource != Resource.Food)
            return null;
        int region = _map.WaterRegion(from.X, from.Y);
        CorePosition? best = null;
        double bestDistance = double.MaxValue;
        foreach (var building in _map.Buildings)
        {
            if (building.OwnerId != ownerId || !building.IsComplete
                || building.Core.DropOffType != ResourceDropOff.Dock
                || !TileMapGatherWorld.Accepts(building.Core.DropOffType, resource))
                continue;
            for (int x = building.X - 1; x <= building.X + building.Width; x++)
            {
                for (int y = building.Y - 1; y <= building.Y + building.Height; y++)
                {
                    bool onRing = x == building.X - 1 || x == building.X + building.Width
                               || y == building.Y - 1 || y == building.Y + building.Height;
                    if (!onRing || !_map.IsNavigable(x, y))
                        continue;
                    if (region != 0 && _map.WaterRegion(x, y) != region)
                        continue;
                    var cell = new CorePosition(x, y);
                    double distance = cell.DistanceSquared(from);
                    if (distance < bestDistance)
                    {
                        best = cell;
                        bestDistance = distance;
                    }
                }
            }
        }
        return best;
    }
}
