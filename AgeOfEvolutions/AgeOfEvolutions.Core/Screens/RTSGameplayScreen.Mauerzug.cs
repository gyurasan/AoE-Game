using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using CoreVillager = AoE.Core.Entities.Villager;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

/// <summary>
/// Mauern ziehen (Nutzer 2026-12-23: „mit den ersten klick und dann halten den Start definieren und dort wo ich die
/// maus los lasse das ende“): im Setzmodus einer Mauer legt die gedrückte linke Taste den Anfang fest, beim Loslassen
/// entsteht bis zum Zeiger eine durchgehende Mauer. Ein Klick ohne Ziehen setzt wie bisher ein Stück.
/// </summary>
public partial class RTSGameplayScreen
{
    private const float WALL_WAIT_SECONDS = 60f;   // so lange wartet ein Stück, bis eigene Einheiten und Tiere Platz machen
    private const float WALL_RETRY_SECONDS = 0.25f;

    private Vector2? _wallStart;                   // Kachel, auf der das Ziehen begann, oder null
    private readonly List<WaitingWall> _waitingWalls = new();
    private float _wallRetry;

    /// <summary>Ein Mauerstück, auf dessen Kachel noch eine eigene Einheit oder ein Tier steht.</summary>
    private sealed record WaitingWall(BuildingType Type, Vector2 Cell, List<Unit> Builders)
    {
        public float Seconds { get; set; } = WALL_WAIT_SECONDS;
    }

    private static bool IsWallType(BuildingType? type) => type is BuildingType.PalisadeWall or BuildingType.StoneWall;

    /// <summary>
    /// Die Kacheln von <paramref name="from"/> bis <paramref name="to"/>, beide eingeschlossen, möglichst nah an der
    /// geraden Linie. Zwei aufeinanderfolgende teilen immer eine ganze Seite - schräge Mauern haben so keine Lücke.
    /// </summary>
    internal static List<Vector2> WallLine(Vector2 from, Vector2 to)
    {
        int x = (int)from.X, y = (int)from.Y;
        int nx = System.Math.Abs((int)to.X - x), ny = System.Math.Abs((int)to.Y - y);
        int sx = to.X < from.X ? -1 : 1, sy = to.Y < from.Y ? -1 : 1;
        var line = new List<Vector2> { new(x, y) };
        for (int ix = 0, iy = 0; ix < nx || iy < ny;)
        {
            if ((1 + 2 * ix) * ny < (1 + 2 * iy) * nx)
            {
                x += sx;
                ix++;
            }
            else
            {
                y += sy;
                iy++;
            }
            line.Add(new Vector2(x, y));
        }
        return line;
    }

    /// <summary>Ob auf der Kachel eine Mauer stehen kann. Eigene Einheiten und Tiere darauf zählen nicht: das Stück
    /// wartet, bis sie weg sind (UpdateWaitingWalls).</summary>
    private bool WallFits(Vector2 cell)
    {
        int x = (int)cell.X, y = (int)cell.Y;
        bool animal = tileMap.GetTile(x, y) is { Animal: not null, Walkable: true, Buildable: true, Farm: false } tile
                      && TileMapHelper.CanBuildOn(tile.Type) && string.IsNullOrEmpty(tile.Building);
        return (animal || tileMap.CanPlaceBuilding(x, y, 1)) && tileMap.IsTileExplored(x, y, 0)
               && tileMap.RelicAt(x, y) == null;
    }

    /// <summary>Wie viele Stücke dieser Mauer der Spieler bezahlen kann.</summary>
    private int AffordableWalls(BuildingType type)
        => BuildingRules.CostOf(type).Min(c => player1.Resources[c.Key] / c.Value);

    /// <summary>
    /// Baut die Mauer von <paramref name="from"/> bis <paramref name="to"/>. Wald, Wasser, Gebäude und vorhandene Mauern
    /// auf der Linie bleiben stehen; reichen die Rohstoffe nicht, entstehen so viele Stücke ab dem Anfang, wie bezahlbar
    /// sind. Die ausgewählten Dorfbewohner verteilen sich über die Mauer. Der Setzmodus bleibt an.
    /// </summary>
    private void PlaceWall(BuildingType type, Vector2 from, Vector2 to)
    {
        var line = WallLine(from, to);
        if (line.Count == 1)
        {
            PlaceBuilding(type, from);
            return;
        }
        var fits = line.Where(WallFits).ToList();
        int affordable = AffordableWalls(type);
        if (fits.Count == 0 || affordable == 0)
        {
            // PlaceBuilding nennt den Grund: kein Platz oder welche Rohstoffe fehlen
            PlaceBuilding(type, fits.Count == 0 ? from : fits[0]);
            return;
        }
        if (fits.Count > affordable)
            ShowHudMessage(Lang.F("Die Rohstoffe reichen nur für {0} von {1} Mauerstücken", affordable, fits.Count));

        var builders = selectedUnits.Where(u => u.OwnerId == 0 && u.Core is CoreVillager).ToList();
        var sites = new List<Building>();
        foreach (var cell in fits.Take(affordable))
        {
            if (PlaceBuildingFor(0, type, cell, new List<Unit>()))
                sites.Add(tileMap.Buildings[^1]);
            else
                _waitingWalls.Add(new WaitingWall(type, cell, builders));
        }
        for (int i = 0; i < builders.Count && sites.Count > 0; i++)
            AssignBuilder(builders[i], sites[i * sites.Count / builders.Count]);
        _wallRetry = 0f;
    }

    /// <summary>
    /// Setzt die Stücke nach, auf denen beim Ziehen eigene Einheiten oder Tiere standen: Untätige und Wachen gehen beiseite, alle
    /// anderen sind meist ohnehin unterwegs. Wer von den Erbauern nichts mehr zu tun hat, baut das neue Stück.
    /// </summary>
    private void UpdateWaitingWalls(float dt)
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
            if (wall.Seconds <= 0f || !WallFits(wall.Cell) || AffordableWalls(wall.Type) == 0)
            {
                if (WallFits(wall.Cell))
                    ShowHudMessage(Lang.T("In der Mauer ist eine Lücke geblieben"));
                _waitingWalls.Remove(wall);
                continue;
            }
            if (PlaceBuildingFor(0, wall.Type, wall.Cell, new List<Unit>()))
            {
                _waitingWalls.Remove(wall);
                var site = tileMap.Buildings[^1];
                foreach (var u in wall.Builders.Where(u => u.State == UnitState.Idle && u.Job == null && units.Contains(u)))
                    AssignBuilder(u, site);
                continue;
            }
            foreach (var u in units.Where(u => u is { OwnerId: 0, State: UnitState.Idle or UnitState.Guarding }
                                               && WorldToGrid(u.Position) == wall.Cell))
                StepAside(u);
        }
    }

    /// <summary>Schickt eine Einheit auf die nächste begehbare Kachel, auf der kein Mauerstück wartet.</summary>
    private void StepAside(Unit unit)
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

    /// <summary>Die geplante Mauer beim Ziehen: grün, wo gebaut wird, gelb, wo die Rohstoffe fehlen, sonst rot.</summary>
    private void DrawWallGhost(SpriteBatch sb, BuildingType type)
    {
        int left = AffordableWalls(type);
        foreach (var cell in WallLine(_wallStart ?? mouseGridCell, mouseGridCell))
        {
            var color = !WallFits(cell) ? new Color(220, 50, 40)
                : left-- > 0 ? new Color(60, 200, 60) : new Color(235, 190, 40);
            sb.Draw(px, TileScreenRect((int)cell.X, (int)cell.Y), color * 0.4f);
        }
    }

    /// <summary>Statuszeile im Setzmodus einer Mauer: Anleitung, beim Ziehen Stückzahl und Kosten.</summary>
    private string WallInfo(BuildingType type)
    {
        string name = Lang.T(BuildingName(type));
        var cost = BuildingRules.CostOf(type);
        if (_wallStart is not { } from)
            return Lang.F("{0}: gedrückt halten und bis zum Ende ziehen ({1} je Stück)   Abbrechen: Rechtsklick", name, CostText(cost));
        int count = WallLine(from, mouseGridCell).Count(WallFits);
        return Lang.F("{0}: {1} Stück, {2}   Loslassen: bauen   Abbrechen: Rechtsklick", name, count,
                      CostText(cost.ToDictionary(c => c.Key, c => c.Value * count)));
    }
}
