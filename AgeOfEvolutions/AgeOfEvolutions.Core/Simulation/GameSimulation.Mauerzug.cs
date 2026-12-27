using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    internal const float WALL_WAIT_SECONDS = 60f;   // so lange wartet ein Stück, bis eigene Einheiten und Tiere Platz machen
    internal const float WALL_RETRY_SECONDS = 0.25f;
    internal readonly List<WaitingWall> _waitingWalls = new();
    internal float _wallRetry;

    /// <summary>Ein Mauerstück, auf dessen Kachel noch eine eigene Einheit oder ein Tier steht.</summary>
    internal sealed record WaitingWall(int Owner, BuildingType Type, Vector2 Cell, List<Unit> Builders)
    {
        public float Seconds { get; set; } = WALL_WAIT_SECONDS;
    }

    /// <summary>Ob auf der Kachel eine Mauer stehen kann. Eigene Einheiten und Tiere darauf zählen nicht: das Stück
    /// wartet, bis sie weg sind (UpdateWaitingWalls).</summary>
    internal bool WallFits(int ownerId, Vector2 cell)
    {
        int x = (int)cell.X, y = (int)cell.Y;
        bool animal = tileMap.GetTile(x, y) is { Animal: not null, Walkable: true, Buildable: true, Farm: false } tile
                      && TileMapHelper.CanBuildOn(tile.Type) && string.IsNullOrEmpty(tile.Building);
        return (animal || tileMap.CanPlaceBuilding(x, y, 1)) && KnowsSite(ownerId, x, y, ordered: true)
               && tileMap.RelicAt(x, y) == null;
    }

    /// <summary>Wie viele Stücke dieser Mauer der Spieler bezahlen kann.</summary>
    internal int AffordableWalls(int ownerId, BuildingType type)
        => BuildingRules.CostOf(type).Min(c => PlayerById(ownerId).Resources[c.Key] / c.Value);

    /// <summary>
    /// Setzt die Stücke nach, auf denen beim Ziehen eigene Einheiten oder Tiere standen: Untätige und Wachen gehen beiseite, alle
    /// anderen sind meist ohnehin unterwegs. Wer von den Erbauern nichts mehr zu tun hat, baut das neue Stück.
    /// </summary>
    internal void UpdateWaitingWalls(float dt)
    {
        if (_waitingWalls.Count == 0)
            return;
        foreach (var wall in _waitingWalls)
            wall.Seconds -= dt;
        _wallRetry -= dt;
        if (_wallRetry > 0f)
            return;
        _wallRetry = WALL_RETRY_SECONDS;
        foreach (var wall in _waitingWalls.ToList())
        {
            if (wall.Seconds <= 0f || !WallFits(wall.Owner, wall.Cell) || AffordableWalls(wall.Owner, wall.Type) == 0)
            {
                if (WallFits(wall.Owner, wall.Cell))
                    Notify(wall.Owner, Lang.T("In der Mauer ist eine Lücke geblieben"));
                _waitingWalls.Remove(wall);
                continue;
            }
            if (PlaceBuildingFor(wall.Owner, wall.Type, wall.Cell, new List<Unit>(), ordered: true))
            {
                _waitingWalls.Remove(wall);
                var site = tileMap.Buildings[^1];
                foreach (var u in wall.Builders.Where(u => u.State == UnitState.Idle && u.Job == null && units.Contains(u)))
                    AssignBuilder(u, site);
                continue;
            }
            foreach (var u in units.Where(u => u.OwnerId == wall.Owner && u.State is UnitState.Idle or UnitState.Guarding
                                               && WorldToGrid(u.Position) == wall.Cell))
                StepAside(u);
        }
    }

    /// <summary>Schickt eine Einheit auf die nächste begehbare Kachel, auf der kein Mauerstück wartet.</summary>
    internal void StepAside(Unit unit)
    {
        var at = WorldToGrid(unit.Position);
        var taken = _waitingWalls.Select(w => w.Cell).ToHashSet();
        for (int radius = 1; radius <= 4; radius++)
            for (int dx = -radius; dx <= radius; dx++)
                for (int dy = -radius; dy <= radius; dy++)
                {
                    var cell = at + new Vector2(dx, dy);
                    if (System.Math.Max(System.Math.Abs(dx), System.Math.Abs(dy)) != radius || taken.Contains(cell)
                        || !tileMap.IsWalkable((int)cell.X, (int)cell.Y))
                        continue;
                    var path = tileMap.FindPath(unit.Position, GridToWorld(cell));
                    if (path.Count == 0 || path.Count > 12)
                        continue;
                    unit.TargetPosition = GridToWorld(cell);
                    unit.Path = path;
                    unit.State = UnitState.Moving;
                    return;
                }
    }
}
