using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using AgeOfEvolutions.Core.Simulation;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using CoreVillager = AoE.Core.Entities.Villager;

namespace AgeOfEvolutions.Core.Screens;

/// <summary>
/// Mauern ziehen (Nutzer 2026-12-23: „mit den ersten klick und dann halten den Start definieren und dort wo ich die
/// maus los lasse das ende“): im Setzmodus einer Mauer legt die gedrückte linke Taste den Anfang fest, beim Loslassen
/// entsteht bis zum Zeiger eine durchgehende Mauer. Ein Klick ohne Ziehen setzt wie bisher ein Stück.
/// </summary>
public partial class RTSGameplayScreen
{
    private Vector2? _wallStart;                   // Kachel, auf der das Ziehen begann, oder null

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
        var fits = line.Where(sim.WallFits).ToList();
        int affordable = sim.AffordableWalls(type);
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
            if (sim.PlaceBuildingFor(0, type, cell, new List<Unit>()))
                sites.Add(tileMap.Buildings[^1]);
            else
                sim._waitingWalls.Add(new GameSimulation.WaitingWall(type, cell, builders));
        }
        for (int i = 0; i < builders.Count && sites.Count > 0; i++)
            sim.AssignBuilder(builders[i], sites[i * sites.Count / builders.Count]);
        sim._wallRetry = 0f;
    }

    /// <summary>Die geplante Mauer beim Ziehen: grün, wo gebaut wird, gelb, wo die Rohstoffe fehlen, sonst rot.</summary>
    private void DrawWallGhost(SpriteBatch sb, BuildingType type)
    {
        int left = sim.AffordableWalls(type);
        foreach (var cell in WallLine(_wallStart ?? mouseGridCell, mouseGridCell))
        {
            var color = !sim.WallFits(cell) ? new Color(220, 50, 40)
                : left-- > 0 ? new Color(60, 200, 60) : new Color(235, 190, 40);
            sb.Draw(px, TileScreenRect((int)cell.X, (int)cell.Y), color * 0.4f);
        }
    }

    /// <summary>Statuszeile im Setzmodus einer Mauer: Anleitung, beim Ziehen Stückzahl und Kosten.</summary>
    private string WallInfo(BuildingType type)
    {
        string name = Lang.T(GameSimulation.BuildingName(type));
        var cost = BuildingRules.CostOf(type);
        if (_wallStart is not { } from)
            return Lang.F("{0}: gedrückt halten und bis zum Ende ziehen ({1} je Stück)   Abbrechen: Rechtsklick", name, GameSimulation.CostText(cost));
        int count = WallLine(from, mouseGridCell).Count(sim.WallFits);
        return Lang.F("{0}: {1} Stück, {2}   Loslassen: bauen   Abbrechen: Rechtsklick", name, count,
                      GameSimulation.CostText(cost.ToDictionary(c => c.Key, c => c.Value * count)));
    }
}
