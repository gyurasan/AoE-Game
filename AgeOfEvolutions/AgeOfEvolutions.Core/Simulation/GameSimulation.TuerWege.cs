using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Der Türweg eines Gebäudes (T16): dort läuft die Straße unter dem Gebäude bis zur
    /// Tür. Null, wenn es nichts zu verlängern gibt.
    /// VERTRAG:
    /// - null, wenn b null ist, !b.IsComplete gilt, b.Core.BuildingType
    ///   BuildingType.PalisadeWall oder BuildingType.StoneWall ist,
    ///   TileMap.LevelOfAge(AgeOf(b.OwnerId)) &lt; 1 (Dunkle Zeit: noch keine Wege),
    ///   tileMap.CurrentRoadLevel &lt; 1 oder auf der Türkachel kein Weg gezeichnet wird
    ///   (RoadDrawnAt).
    /// - Türkachel wie in DropOffStand: doorX = (b.X + DoorFraction(b) * b.Width) * TileSize,
    ///   Spalte Math.Clamp((int)(doorX / TileSize), b.X, b.X + b.Width - 1), Zeile
    ///   b.Y + b.Height.
    /// - Rückgabe (Türkachel, Tiefe = DoorDepthOf(b) * b.Height * TileSize).
    /// </summary>
    internal (Vector2 DoorTile, float Depth)? DoorRoadOf(Data.Building b)
    {
        if (b == null || !b.IsComplete)
            return null;
        if (b.Core.BuildingType == BuildingType.PalisadeWall
            || b.Core.BuildingType == BuildingType.StoneWall
            || b.Core.BuildingType == BuildingType.Dock)
            return null;
        if (TileMap.LevelOfAge(AgeOf(b.OwnerId)) < 1 || tileMap.CurrentRoadLevel < 1)
            return null;
        int ts = tileMap.TileSize;
        int doorCol = DoorColumnOf(b);
        int doorRow = b.Y + b.Height;
        if (!RoadDrawnAt(doorCol, doorRow))
            return null;
        return (new Vector2(doorCol, doorRow), DoorDepthOf(b) * b.Height * ts);
    }

    /// <summary>
    /// Wie weit (in Kacheln) ein Weg höchstens von der Tür entfernt liegen darf, um noch
    /// „vor der Tür zu liegen" und von der Türweite eingezogen zu werden (T16).
    /// </summary>
    internal const int DOOR_ROAD_MAX = 12;

    /// <summary>
    /// Die Türweite eines Gebäudes ausbauen (T16):Der Weg in der Reihe direkt vor dem Gebäude
    /// (Zeile b.Y + b.Height) führt bis an die Tür - die Lücke zwischen bestehendem Wegenetz
    /// und der Tür wird als Weg ausgeglichen. Rückgabe: wie viele Kacheln neu Wege geworden
    /// sind.
    /// VERTRAG:
    /// - 0, wenn b null ist, !b.IsComplete, b.Core.BuildingType PalisadeWall oder StoneWall
    ///   ist, TileMap.LevelOfAge(AgeOf(b.OwnerId)) &lt; 1 (Dunkle Zeit: noch keine Wege),
    ///   tileMap.CurrentRoadLevel &lt; 1 oder auf der Türkachel schon ein Weg gezeichnet wird
    ///   (DoorRoadOf nicht null).
    /// - doorRow = b.Y + b.Height, doorCol = DoorColumnOf(b),
    ///   level = Math.Max(tileMap.CurrentRoadLevel, TileMap.LevelOfAge(AgeOf(b.OwnerId))).
    /// - Start = das dem Türbereich nach Spaltenabstand nächste Kachel (x, doorRow) mit
    ///   RoadDrawnAt(x, doorRow) und |x - doorCol| &lt;= DOOR_ROAD_MAX; keine, dann 0.
    /// - Vom Start aus Kachel für Kachel zur Tür hin: solange die Kachel noch kein Weg ist und
    ///   tileMap.CanCarryRoad(x, doorRow) gilt, tile.RoadLevel =
    ///   Math.Max(tile.RoadLevel, level) setzen und zählen. Bei der ersten Kachel, die schon
    ///   Weg ist oder keinen Weg lässt, aufhören; die gezählte Zahl zurückgeben.
    /// </summary>
    internal int ConnectDoorRoad(Data.Building b)
    {
        // In der Dunklen Zeit gibt es noch keine Wege, und Mauern haben keine Tür
        if (b == null || !b.IsComplete
            || b.Core.BuildingType == BuildingType.PalisadeWall
            || b.Core.BuildingType == BuildingType.StoneWall
            || TileMap.LevelOfAge(AgeOf(b.OwnerId)) < 1
            || tileMap.CurrentRoadLevel < 1)
            return 0;
        if (DoorRoadOf(b) is not null)   // der Weg führt schon bis an die Tür
            return 0;

        int doorRow = b.Y + b.Height;
        int doorCol = DoorColumnOf(b);
        int level = Math.Max(tileMap.CurrentRoadLevel, TileMap.LevelOfAge(AgeOf(b.OwnerId)));

        // Der nächste Weg in der Tür-Reihe, höchstens DOOR_ROAD_MAX Spalten von der Tür
        int nearest = -1, best = int.MaxValue;
        for (int x = 0; x < tileMap.Width; x++)
        {
            if (!RoadDrawnAt(x, doorRow))
                continue;
            int d = Math.Abs(x - doorCol);
            if (d <= DOOR_ROAD_MAX && d < best)
            {
                best = d;
                nearest = x;
            }
        }
        if (nearest < 0)
            return 0;

        // Von dort aus Kachel für Kachel bis zur Tür, nur über Kacheln, die Wege tragen
        int count = 0;
        while (nearest != doorCol)
        {
            int x = nearest + Math.Sign(doorCol - nearest);
            if (!tileMap.CanCarryRoad(x, doorRow))
                break;
            var tile = tileMap.GetTile(x, doorRow);
            tile.RoadLevel = Math.Max(tile.RoadLevel, level);
            count++;
            nearest = x;
        }
        return count;
    }

    /// <summary>
    /// Wege von Gebäuden (C16, C16c): ab der Feudalzeit seines Besitzers bekommt ein fertiges
    /// Gebäude einen Weg bis ans Stadtzentrum (TileMap.ConnectBuilding) - in der Dunklen
    /// Zeit noch nicht. Mauern bleiben ohne Weg.
    /// VERTRAG: nichts, wenn !b.IsComplete, wenn TileMap.LevelOfAge(AgeOf(b.OwnerId)) &lt; 1
    /// oder wenn b.Core.BuildingType PalisadeWall oder StoneWall ist; sonst
    /// tileMap.ConnectBuilding(b, Math.Max(tileMap.CurrentRoadLevel, TileMap.LevelOfAge(AgeOf(b.OwnerId))));
    /// danach ConnectDoorRoad(b), falls die Türweite noch offen steht (T16).
    /// </summary>
    internal void ConnectToRoads(Building b)
    {
        // In der Dunklen Zeit (Stufe 0) gibt es noch keine Wege, und Mauern
        // bleiben ohne Weg
        if (!b.IsComplete || TileMap.LevelOfAge(AgeOf(b.OwnerId)) < 1
            || b.Core.BuildingType == BuildingType.PalisadeWall
            || b.Core.BuildingType == BuildingType.StoneWall
            || b.Core.BuildingType == BuildingType.Dock)   // auf dem Wasser kein Weg
            return;
        tileMap.ConnectBuilding(b, Math.Max(tileMap.CurrentRoadLevel, TileMap.LevelOfAge(AgeOf(b.OwnerId))));
        // T16: die Straße endet nicht vor der Tür, sondern führt noch unter das Gebäude
        ConnectDoorRoad(b);
    }

    /// <summary>
    /// Beim Zeitaufstieg (C16): alle Gebäude des Spielers bekommen ihren Weg, die dem
    /// Stadtzentrum nächsten zuerst - so docken die weiter entfernten an die Wege der
    /// näheren an, statt jedes für sich zum Stadtzentrum zu laufen.
    /// VERTRAG: tc = TownCenterOf(ownerId); alle Gebäude aus tileMap.Buildings mit OwnerId ==
    /// ownerId als eigene Liste (ToList), sortiert aufsteigend nach dem Quadrat des Abstands
    /// ihrer Mitte (X + Width / 2f, Y + Height / 2f) zur Mitte von tc (ohne Stadtzentrum: in der
    /// Reihenfolge von tileMap.Buildings); für jedes ConnectToRoads(b) - das prüft Zeitalter,
    /// Fertigstellung und Mauern selbst.
    /// </summary>
    internal void ConnectAllToRoads(int ownerId)
    {
        // Die dem Stadtzentrum nächsten Gebäude zuerst: die weiter entfernten
        // docken an die Wege der näheren an, statt jedes für sich zum
        // Stadtzentrum zu laufen
        var tc = TownCenterOf(ownerId);
        var buildings = tileMap.Buildings.Where(b => b.OwnerId == ownerId).ToList();
        if (tc != null)
        {
            var tcCenter = new Vector2(tc.X + tc.Width / 2f, tc.Y + tc.Height / 2f);
            buildings = buildings.OrderBy(b =>
            {
                var center = new Vector2(b.X + b.Width / 2f, b.Y + b.Height / 2f);
                return Vector2.DistanceSquared(center, tcCenter);
            }).ToList();
        }
        foreach (var b in buildings)
            ConnectToRoads(b);
    }
}
