using System;
using AoE.Core.Economy;
using CorePosition = AoE.Core.Entities.Position;
using Resource = AoE.Core.Entities.Resource;
using ResourceDropOff = AoE.Core.Entities.ResourceDropOff;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Die Kachelkarte aus Sicht eines <see cref="GatherJob"/>. Übersetzt dessen
/// Fragen in Kachelzugriffe — die Logik des Kreislaufs steckt in AoE.Core.
/// </summary>
public sealed class TileMapGatherWorld : IGatherWorld
{
    private readonly TileMap _map;

    public TileMapGatherWorld(TileMap map) => _map = map;

    public int AmountAt(CorePosition cell, Resource resource)
    {
        var tile = _map.GetTile(cell.X, cell.Y);
        if (tile == null || tile.ResourceType != resource)
            return 0;
        // F11: Reh und Wildschwein tragen ihre Nahrung lebend nicht - erst das Aas
        // (Slaughtered) kann geerntet werden. FindNearestSource findet lebendes Wild
        // damit nicht mehr als Sammelziel.
        if (tile.Food.MustBeKilled() && tile.Animal is not { Slaughtered: true })
            return 0;
        // JZ3: Beerenbüsche tragen im Winter nicht - der Vorrat bleibt bis zum Frühling
        if (tile.Food == FoodSource.Berries && !_map.BerriesBear)
            return 0;
        return tile.ResourceAmount;
    }

    public int Harvest(CorePosition cell, Resource resource, int amount)
    {
        var tile = _map.GetTile(cell.X, cell.Y);
        if (tile == null || tile.ResourceType != resource || tile.ResourceAmount <= 0)
            return 0;
        if (tile.Food.MustBeKilled() && tile.Animal is not { Slaughtered: true })
            return 0;   // F11: lebendes Wild lässt sich nicht ernten
        if (tile.Food == FoodSource.Berries && !_map.BerriesBear)
            return 0;   // JZ3: im Winter keine Beeren

        int taken = Math.Min(amount, tile.ResourceAmount);
        tile.ResourceAmount -= taken;
        if (tile.ResourceAmount == 0)
            _map.ClearResourceAndRemoveSheep(tile);
        return taken;
    }

    /// <summary>
    /// Kann ein Dorfbewohner an dieser Kachel arbeiten? Ja, wenn er sie betreten
    /// kann oder wenn eine Nachbarkachel begehbar ist – Fisch wird vom Ufer aus
    /// gefangen. Kacheln unter Gebäuden zählen nie.
    /// </summary>
    private bool IsWorkable(int x, int y)
    {
        var tile = _map.GetTile(x, y);
        if (tile == null || !string.IsNullOrEmpty(tile.Building))
            return false;
        if (_map.IsWalkable(x, y))
            return true;

        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if ((dx != 0 || dy != 0) && _map.IsWalkable(x + dx, y + dy))
                    return true;
        return false;
    }

    /// <summary>
    /// Liegt die Kachel auf der Landmasse <paramref name="region"/> - oder, bei Wasser (Fisch),
    /// grenzt sie an eine begehbare Kachel dieser Landmasse? Region 0 (der Dorfbewohner steht nicht
    /// auf Land) prüft nichts.
    /// </summary>
    private bool OnLand(int x, int y, int region)
    {
        if (region == 0)
            return true;
        if (_map.GetTile(x, y) is { Type: not TileType.Water })
            return _map.LandRegion(x, y) == region;
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if ((dx != 0 || dy != 0) && _map.IsWalkable(x + dx, y + dy) && _map.LandRegion(x + dx, y + dy) == region)
                    return true;
        return false;
    }

    /// <summary>
    /// Nächste Kachel mit dieser Ressource nach Luftlinie, an der ein
    /// Dorfbewohner arbeiten kann (<see cref="IsWorkable"/>). Reserviertes
    /// Wild (Schaf oder Reh — ein anderer Dörfler erntet bzw. jagt es gerade)
    /// wird übersprungen — sonst laufen zwei Dörfler auf dasselbe Tier. Ebenso
    /// Feldkacheln, die schon jemand bearbeitet (TileMap.IsFarmTaken): je
    /// Feldkachel ein Bauer. Und Kacheln in der Gefahrenzone eines Raubtiers
    /// (TileMap.InPredatorDanger, Nutzer 2026-11-13) - dort würde der
    /// Dorfbewohner gebissen und flöhe wieder.
    /// </summary>
    public CorePosition? FindNearestSource(CorePosition from, Resource resource, int maxDistance)
        => FindNearestSource(from, resource, maxDistance, null);

    /// <summary>Wie oben, nur Kacheln, die <paramref name="accept"/> zulässt (null: alle).</summary>
    public CorePosition? FindNearestSource(CorePosition from, Resource resource, int maxDistance, System.Func<int, int, bool> accept)
    {
        CorePosition? best = null;
        double bestDistance = (double)maxDistance * maxDistance;
        // Nur auf der eigenen Insel: über Wasser führt kein Weg (Wiking-Karte)
        int region = _map.LandRegion(from.X, from.Y);

        for (int x = from.X - maxDistance; x <= from.X + maxDistance; x++)
        {
            for (int y = from.Y - maxDistance; y <= from.Y + maxDistance; y++)
            {
                var cell = new CorePosition(x, y);
                double distance = cell.DistanceSquared(from);
                if (distance > bestDistance || (best != null && distance == bestDistance))
                    continue;
                if (AmountAt(cell, resource) <= 0 || !IsWorkable(x, y) || !OnLand(x, y, region))
                    continue;
                // Reserviertes Wild überspringen — es gehört bereits jemandem
                var food = _map.GetTile(x, y)?.Food;
                if (resource == Resource.Food && food is { } wild && wild.IsWild()
                    && _map.IsClaimed(x, y))
                    continue;
                // Bearbeitete Feldkachel überspringen — je Kachel ein Bauer
                if (resource == Resource.Food && _map.GetTile(x, y) is { Farm: true }
                    && _map.IsFarmTaken(x, y))
                    continue;
                // In Bissweite eines Raubtiers arbeitet niemand
                if (_map.InPredatorDanger(x, y))
                    continue;
                if (accept != null && !accept(x, y))
                    continue;

                best = cell;
                bestDistance = distance;
            }
        }
        return best;
    }

    /// <summary>
    /// Die begehbare Kachel direkt am Rand einer passenden eigenen
    /// Abgabestelle, die <paramref name="from"/> am nächsten liegt. Gebäude
    /// sind nicht begehbar, abgeliefert wird von der Nachbarkachel aus.
    /// </summary>
    public CorePosition? FindNearestDropOff(CorePosition from, int ownerId, Resource resource)
    {
        CorePosition? best = null;
        double bestDistance = double.MaxValue;
        // Nur Lager auf der eigenen Insel (Wiking-Karte)
        int region = _map.LandRegion(from.X, from.Y);

        foreach (var building in _map.Buildings)
        {
            // Lager zählen erst, wenn sie fertig gebaut sind
            if (building.OwnerId != ownerId || !building.IsComplete
                || !Accepts(building.Core.DropOffType, resource))
                continue;

            for (int x = building.X - 1; x <= building.X + building.Width; x++)
            {
                for (int y = building.Y - 1; y <= building.Y + building.Height; y++)
                {
                    bool onRing = x == building.X - 1 || x == building.X + building.Width
                               || y == building.Y - 1 || y == building.Y + building.Height;
                    if (!onRing || !_map.IsWalkable(x, y) || !OnLand(x, y, region))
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

    /// <summary>
    /// Abgabestellen laut Spezifikation: das Stadtzentrum nimmt alles, die
    /// Lager je ihre Ressource. Welche Abgabestelle ein Gebäude ist, weiß sein
    /// Core-Gebäude; Lager baut der Spieler seit C5 selbst.
    /// </summary>
    internal static bool Accepts(ResourceDropOff dropOff, Resource resource) => dropOff switch
    {
        ResourceDropOff.TownCenter => true,
        ResourceDropOff.Mill => resource == Resource.Food,
        ResourceDropOff.LumberCamp => resource == Resource.Wood,
        ResourceDropOff.MiningCamp => resource is Resource.Gold or Resource.Stone,
        ResourceDropOff.Dock => resource == Resource.Food,   // Fisch vom Ufer
        _ => false,
    };
}
