using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using CorePosition = AoE.Core.Entities.Position;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Der Lauf-Standplatz für <paramref name="unit"/> bei einem Mehrheits-
    /// Laufbefehl: ein fächerförmiger (Fibonacci/Sonnenblumen-Spirale)
    /// Posten im Umkreis des angeklickten Punkts — gleichverteilte Ringe,
    /// sodass sich mehrere Einheiten sichtbar um den Punkt verteilen statt
    /// sich darin zu überlagern (Nutzer 2026-10-11: „sie verteilen sich
    /// ein wenig um den angegebenen Punkt herum … eine einzelne läuft
    /// exakt auf den Punkt").
    ///
    /// Regeln:
    /// - Einzelne Einheit (spread=false) oder erster in der Liste → exakt
    ///   der Klickpunkt.
    /// - Mindest-Abstand COMBAT_SPACING_TILES Kacheln zu jeder anderen
    ///   schon vergebenen Einheit aus <paramref name="taken"/>.
    /// - Die Posten wachsen in Abständen von
    ///   COMBAT_SPACING_TILES Kacheln von der Mitte weg (goldener Winkel
    ///   2.3999… rad pro Schritt).
    /// - Wenn die Kachel am Posten nicht begehbar ist, rückt die Einheit
    ///   in einem kleinen Schritt auf einen begehbar Punkt im Nachbar-
    ///   umkreis (Radius 2,5 Kacheln).
    /// </summary>
    internal Vector2 MoveStandPoint(Vector2 gridTarget, int index, List<Vector2> assigned)
    {
        // index 0 = auf genau den angeklickten Punkt (Nutzer 2026-10-11:
        // eine einzelne läuft exakt auf den Punkt); jeder weitere bekommt
        // einen eigenen Posten im Umkreis, damit alle sichtbar bleiben.
        var center = GridToWorld(gridTarget);
        if (index == 0)
            return center;

        float spacing = _combatSpacingTiles * tileMap.TileSize;   // ~0.5 Kachel
        float gold = 2.39996323f;    // goldener Winkel (137.5°)
        // radius = sqrt(index) * spacing * 1.4  ->  Sonnenblumen-Spirale
        float radius = MathF.Sqrt(index) * spacing * 1.4f;

        var ideal = center + new Vector2(MathF.Cos(index * gold), MathF.Sin(index * gold)) * radius;

        // Mindest-Abstand zu allen schon vergebenen Standpunkten halten (2 Runden).
        var stand = ideal;
        for (int i = 0; i < 2; i++)
        {
            bool moved = false;
            foreach (var pt in assigned)
            {
                var d = stand - pt;
                float dist = d.Length();
                if (dist < spacing && dist > 0.01f)
                {
                    stand += d / dist * (spacing - dist);
                    moved = true;
                    break;
                }
            }
            if (!moved) break;
        }

        // Begehbare Kachel suchen (2.5 Kacheln Umkreis, kleiner Schritt)
        var cell = tileMap.WorldToGrid(stand);
        int cx = (int)cell.X, cy = (int)cell.Y;
        if (tileMap.IsWalkable(cx, cy) && string.IsNullOrEmpty(tileMap.GetTile(cx, cy).Building))
            return stand;

        // Nachbar-Scan: 8 Nachbar-Kacheln im Ring, dann 3er-Ring
        Vector2[] deltas = {
            new( 1, 0), new(-1, 0), new( 0, 1), new( 0,-1),
            new( 1, 1), new( 1,-1), new(-1, 1), new(-1,-1),
            new( 2, 0), new(-2, 0), new( 0, 2), new( 0,-2),
            new( 2, 2), new( 2,-2), new(-2, 2), new(-2,-2),
        };
        foreach (var d in deltas)
        {
            int nx = cx + (int)d.X, ny = cy + (int)d.Y;
            if (nx < 0 || ny < 0 || nx >= tileMap.Width || ny >= tileMap.Height) continue;
            if (tileMap.IsWalkable(nx, ny) && string.IsNullOrEmpty(tileMap.GetTile(nx, ny).Building))
                return tileMap.GridToWorld(new Vector2(nx, ny));
        }

        // Fallback: der Originalpunkt (FindPathKnown liefert leer → Idle
        // statt ewig Moving), besser als ein nicht begehbarer Punkt.
        return GridToWorld(gridTarget);
    }

    /// <summary>
    /// Der Punkt, an den ein Dorfbewohner zum Abliefern läuft: direkt vor die Tür.
    /// <paramref name="dropOff"/> ist die Kachel, die sein Sammelauftrag gewählt hat
    /// (GatherJob.DropOff, eine begehbare Kachel im Ring um die Abgabestelle).
    /// VERTRAG:
    /// - Das Gebäude: ein fertiges (IsComplete) Gebäude des Besitzers der Einheit, das die
    ///   Ressource ihres Auftrags annimmt (TileMapGatherWorld.Accepts mit
    ///   Core.DropOffType) und dessen Ring dropOff enthält, also b.X - 1 &lt;= dropOff.X
    ///   &lt;= b.X + b.Width und b.Y - 1 &lt;= dropOff.Y &lt;= b.Y + b.Height. Gibt es keins: die
    ///   Mitte von dropOff (GridToWorld).
    /// - Die Tür liegt auf der Unterkante der Grundfläche: in Weltkoordinaten
    ///   doorX = (b.X + DoorFraction(b) * b.Width) * TileSize, doorY = (b.Y + b.Height) *
    ///   TileSize. Die Türkachel ist die Kachel direkt darunter, Spalte (int)(doorX /
    ///   TileSize), begrenzt auf b.X bis b.X + b.Width - 1, Zeile b.Y + b.Height.
    /// - Ist die Türkachel begehbar (tileMap.IsWalkable), steht der Dorfbewohner in ihr.
    ///   Sonst in der begehbaren Kachel des Rings um das Gebäude, deren Mitte (GridToWorld)
    ///   der Tür (doorX, doorY) am nächsten liegt; ist keine begehbar, in dropOff.
    /// - Zurück kommt der Punkt dieser Kachel, der (doorX, doorY) am nächsten liegt, mit
    ///   2 Pixeln Abstand zu jedem Kachelrand: vor der Tür also die Füße an der Gebäudekante,
    ///   in einer Ersatzkachel am Gebäude so nah an der Tür wie möglich.
    /// - Damit mehrere Dorfbewohner vor der Tür nicht auf einem Punkt stehen: in der
    ///   Türkachel liegt der Punkt um (units.IndexOf(unit) % 5 - 2) * 0.08 * TileSize
    ///   waagrecht versetzt, bevor er auf die Kachel begrenzt wird.
    /// </summary>
    internal Vector2 DropOffStand(CorePosition dropOff, Unit unit)
    {
        int ts = tileMap.TileSize;

        var building = DropOffBuilding(dropOff, unit);
        if (building == null)
            return GridToWorld(new Vector2(dropOff.X, dropOff.Y));

        // Tür auf der Unterkante der Grundfläche, in Weltkoordinaten
        float doorX = (building.X + DoorFraction(building) * building.Width) * ts;
        float doorY = (building.Y + building.Height) * ts;

        // Türkachel: direkt unter der Tür, Spalte begrenzt auf die Grundfläche
        int doorCol = MathHelper.Clamp((int)(doorX / ts), building.X, building.X + building.Width - 1);
        int doorRow = building.Y + building.Height;

        // Kachel, in der der Dorfbewohner steht: die Türkachel, wenn begehbar,
        // sonst die begehbare Ringkachel mit der Mitte am nächsten an der Tür
        Vector2 standCell;
        if (tileMap.IsWalkable(doorCol, doorRow))
        {
            standCell = new Vector2(doorCol, doorRow);
        }
        else
        {
            standCell = new Vector2(dropOff.X, dropOff.Y);
            float bestDistance = float.MaxValue;
            for (int x = building.X - 1; x <= building.X + building.Width; x++)
            {
                for (int y = building.Y - 1; y <= building.Y + building.Height; y++)
                {
                    bool onRing = x == building.X - 1 || x == building.X + building.Width
                                || y == building.Y - 1 || y == building.Y + building.Height;
                    if (!onRing || !tileMap.IsWalkable(x, y))
                        continue;
                    var cell = new Vector2(x, y);
                    float distance = Vector2.DistanceSquared(GridToWorld(cell), new Vector2(doorX, doorY));
                    if (distance < bestDistance)
                    {
                        bestDistance = distance;
                        standCell = cell;
                    }
                }
            }
        }

        // Punkt in der Kachel, der der Tür am nächsten liegt, 2 Pixel Abstand
        // zu jedem Kachelrand
        float left = standCell.X * ts + 2f;
        float right = (standCell.X + 1) * ts - 2f;
        float top = standCell.Y * ts + 2f;
        float bottom = (standCell.Y + 1) * ts - 2f;
        float px = MathHelper.Clamp(doorX, left, right);
        float py = MathHelper.Clamp(doorY, top, bottom);

        // Mehrere Dorfbewohner vor der Tür: waagrechter Versatz, bevor der
        // Punkt auf die Kachel begrenzt wird
        if (tileMap.IsWalkable(doorCol, doorRow))
            px += (units.IndexOf(unit) % 5 - 2) * 0.08f * ts;
        px = MathHelper.Clamp(px, left, right);

        return new Vector2(px, py);
    }

    /// <summary>Was die Erbauer eines Lagers danach sammeln; leer bei anderen Gebäuden.</summary>
    internal static Resource[] ResourcesFor(BuildingType type) => type switch
    {
        BuildingType.LumberCamp => new[] { Resource.Wood },
        BuildingType.MiningCamp => new[] { Resource.Gold, Resource.Stone },
        BuildingType.Mill => new[] { Resource.Food },
        _ => Array.Empty<Resource>()
    };

    /// <summary>
    /// Das Gebäude, bei dem <paramref name="unit"/> auf der Kachel <paramref name="dropOff"/> abliefert: fertig, des
    /// Besitzers, nimmt die Ressource an und enthält dropOff im Ring um seine Grundfläche; null, wenn es keins gibt.
    /// </summary>
    internal Data.Building DropOffBuilding(CorePosition dropOff, Unit unit)
    {
        foreach (var b in tileMap.Buildings)
        {
            if (b.OwnerId != unit.OwnerId || !b.IsComplete)
                continue;
            if (!TileMapGatherWorld.Accepts(b.Core.DropOffType, unit.Job.Resource))
                continue;
            if (dropOff.X < b.X - 1 || dropOff.X > b.X + b.Width
                || dropOff.Y < b.Y - 1 || dropOff.Y > b.Y + b.Height)
                continue;
            return b;
        }
        return null;
    }

    /// <summary>
    /// Zählt eine Ablieferung für die Arbeitswege (TileMap.NoteDelivery), kurz bevor der Dorfbewohner sie abgibt. Wild
    /// zählt nicht: das liegt überall und nur einmal.
    /// </summary>
    internal void NoteDelivery(Unit unit)
    {
        var job = unit.Job;
        if (unit.Type != UnitType.Villager || job is not { Phase: GatherPhase.ToDropOff, Carrying: > 0, DropOff: { } dropOff })
            return;
        if (tileMap.GetTile(job.Source.X, job.Source.Y) is not { } source
            || (job.Resource == Resource.Food && !source.Farm && source.Food is not (FoodSource.Berries or FoodSource.Fish)))
            return;
        if (DropOffBuilding(dropOff, unit) is { } building)
            tileMap.NoteDelivery(building, job.Source.X, job.Source.Y,
                                 Math.Max(tileMap.CurrentRoadLevel, TileMap.LevelOfAge(AgeOf(unit.OwnerId))));
    }
}
