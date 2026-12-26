using System.Linq;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using AgeOfEvolutions.Core.Simulation;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;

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
    /// Baut die Mauer von <paramref name="from"/> bis <paramref name="to"/> mit den ausgewählten Dorfbewohnern
    /// (Command.BuildWall). Der Setzmodus bleibt an.
    /// </summary>
    private void PlaceWall(BuildingType type, Vector2 from, Vector2 to)
        => sim.Apply(new Command.BuildWall(0, type, (int)from.X, (int)from.Y, (int)to.X, (int)to.Y, SelectedIds()));

    /// <summary>Die geplante Mauer beim Ziehen: grün, wo gebaut wird, gelb, wo die Rohstoffe fehlen, sonst rot.</summary>
    private void DrawWallGhost(SpriteBatch sb, BuildingType type)
    {
        int left = sim.AffordableWalls(0, type);
        foreach (var cell in GameSimulation.WallLine(_wallStart ?? mouseGridCell, mouseGridCell))
        {
            var color = !sim.WallFits(0, cell) ? new Color(220, 50, 40)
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
        int count = GameSimulation.WallLine(from, mouseGridCell).Count(c => sim.WallFits(0, c));
        return Lang.F("{0}: {1} Stück, {2}   Loslassen: bauen   Abbrechen: Rechtsklick", name, count,
                      GameSimulation.CostText(cost.ToDictionary(c => c.Key, c => c.Value * count)));
    }
}
