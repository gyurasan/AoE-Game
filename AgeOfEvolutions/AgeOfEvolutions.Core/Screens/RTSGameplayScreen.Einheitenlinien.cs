using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using UnitLine = AoE.Core.Economy.UnitLine;

namespace AgeOfEvolutions.Core.Screens;

// Die Aufstiegslinien (F14, Nutzer 2026-12-18): aus der Miliz werden Krieger, Schwertkämpfer und
// Langschwertkämpfer, aus dem Bogenschützen der (Schwere) Armbrustschütze, aus dem Plänkler der
// Elite-Plänkler, aus dem Speerkämpfer Pikenier und Hellebardier, aus dem Späher die Leichte
// Kavallerie, aus dem Ritter Kavalier und Paladin. Die Regeln stehen in AoE.Core (UnitLine, TechEffects).
public partial class RTSGameplayScreen
{
    /// <summary>Bilder der Stufen ab 1, Stufe 0 steht in SoldierSprites.</summary>
    private static readonly Dictionary<UnitType, (UnitLine Line, string[] Sprites)> UnitLines = new()
    {
        [UnitType.Militia] = (UnitLine.Militia, new[] { "Einheiten/miliz", "Einheiten/schwertkaempfer", "Einheiten/langschwertkaempfer" }),
        [UnitType.Archer] = (UnitLine.Archer, new[] { "Einheiten/armbrustschuetze", "Einheiten/schwerer_armbrustschuetze" }),
        [UnitType.Skirmisher] = (UnitLine.Skirmisher, new[] { "Einheiten/elite_plaenkler" }),
        [UnitType.SpearMan] = (UnitLine.Spearman, new[] { "Einheiten/pikenier", "Einheiten/hellebardier" }),
        [UnitType.Scout] = (UnitLine.Scout, new[] { "Einheiten/leichte_kavallerie" }),
        [UnitType.Cavalry] = (UnitLine.Knight, new[] { "Einheiten/kavalier", "Einheiten/paladin" }),
    };

    /// <summary>Liefert alle Figuren: erst Stufe 0 aus SoldierSprites, dann die Stufen aus UnitLines.</summary>
    private static IEnumerable<(UnitType Unit, int Stage, string Asset)> SoldierFigures()
    {
        foreach (var (unit, asset, _) in SoldierSprites)
            yield return (unit, 0, asset);

        foreach (var (unit, entry) in UnitLines)
            for (int i = 0; i < entry.Sprites.Length; i++)
                yield return (unit, i + 1, entry.Sprites[i]);
    }

    /// <summary>Gibt die Stufe der Aufstiegslinie für den Besitzer zurück, sonst 0.</summary>
    private int StageOf(UnitType type, int ownerId)
    {
        if (UnitLines.TryGetValue(type, out var line))
            return line.Line.StageOf((ownerId == 0 ? player1 : player2).Techs);
        return 0;
    }

    /// <summary>Der Schlüssel in _unitSprites, _unitWalk und _unitAttack.</summary>
    private (UnitType Unit, int Stage, int Owner) FigureOf(Unit unit)
    {
        return (unit.Type, StageOf(unit.Type, unit.OwnerId), unit.OwnerId);
    }

    /// <summary>Der deutsche Name, wie ihn der Spieler ownerId kennt.</summary>
    private string UnitName(UnitType type, int ownerId)
    {
        if (UnitLines.TryGetValue(type, out var line))
            return line.Line.NameOf(StageOf(type, ownerId));
        return CoreUnits.GermanName(type);
    }
}