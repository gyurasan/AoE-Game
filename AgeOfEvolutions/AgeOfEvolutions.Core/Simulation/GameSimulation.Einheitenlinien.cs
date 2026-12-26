using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using UnitLine = AoE.Core.Economy.UnitLine;

namespace AgeOfEvolutions.Core.Simulation;

// Die Aufstiegslinien (F14, Nutzer 2026-12-18): aus der Miliz werden Krieger, Schwertkämpfer und
// Langschwertkämpfer, aus dem Bogenschützen der (Schwere) Armbrustschütze, aus dem Plänkler der
// Elite-Plänkler, aus dem Speerkämpfer Pikenier und Hellebardier, aus dem Späher die Leichte
// Kavallerie, aus dem Ritter Kavalier und Paladin. Die Regeln stehen in AoE.Core (UnitLine, TechEffects).
public sealed partial class GameSimulation
{
    /// <summary>Bilder der Stufen ab 1, Stufe 0 steht in SoldierSprites.</summary>
    internal static readonly Dictionary<UnitType, (UnitLine Line, string[] Sprites)> UnitLines = new()
    {
        [UnitType.Militia] = (UnitLine.Militia, new[] { "Einheiten/miliz", "Einheiten/schwertkaempfer", "Einheiten/langschwertkaempfer" }),
        [UnitType.Archer] = (UnitLine.Archer, new[] { "Einheiten/armbrustschuetze", "Einheiten/schwerer_armbrustschuetze" }),
        [UnitType.Skirmisher] = (UnitLine.Skirmisher, new[] { "Einheiten/elite_plaenkler" }),
        [UnitType.SpearMan] = (UnitLine.Spearman, new[] { "Einheiten/pikenier", "Einheiten/hellebardier" }),
        [UnitType.Scout] = (UnitLine.Scout, new[] { "Einheiten/leichte_kavallerie" }),
        [UnitType.Cavalry] = (UnitLine.Knight, new[] { "Einheiten/kavalier", "Einheiten/paladin" }),
    };

    /// <summary>Gibt die Stufe der Aufstiegslinie für den Besitzer zurück, sonst 0.</summary>
    internal int StageOf(UnitType type, int ownerId)
    {
        if (UnitLines.TryGetValue(type, out var line))
            return line.Line.StageOf(PlayerById(ownerId).Techs);
        return 0;
    }

    /// <summary>Der deutsche Name, wie ihn der Spieler ownerId kennt.</summary>
    internal string UnitName(UnitType type, int ownerId)
    {
        if (UnitLines.TryGetValue(type, out var line))
            return line.Line.NameOf(StageOf(type, ownerId));
        return CoreUnits.GermanName(type);
    }
}
