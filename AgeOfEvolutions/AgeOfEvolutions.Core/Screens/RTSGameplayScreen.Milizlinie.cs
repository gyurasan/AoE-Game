using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using MilitiaLine = AoE.Core.Economy.MilitiaLine;

namespace AgeOfEvolutions.Core.Screens;

// Die Miliz-Linie (F14, Nutzer 2026-12-18) - Krieger, Schwertkämpfer und Langschwertkämpfer
// sind Stufen der Miliz, die Regeln stehen in AoE.Core (MilitiaLine, TechEffects).
public partial class RTSGameplayScreen
{
    /// <summary>Bilder der Stufen 1 bis 3 (Krieger, Schwertkämpfer, Langschwertkämpfer); Stufe 0 steht in SoldierSprites.</summary>
    private static readonly string[] MilitiaUpgradeSprites = { "Einheiten/miliz", "Einheiten/schwertkaempfer", "Einheiten/langschwertkaempfer" };

    /// <summary>Liefert alle Figuren: erst die Einheiten aus SoldierSprites (Stufe 0), dann die Miliz-Stufen 1 bis 3.</summary>
    private static IEnumerable<(UnitType Unit, int Stage, string Asset)> SoldierFigures()
    {
        foreach (var (unit, asset, _) in SoldierSprites)
            yield return (unit, 0, asset);

        for (int i = 0; i < MilitiaUpgradeSprites.Length; i++)
            yield return (UnitType.Militia, i + 1, MilitiaUpgradeSprites[i]);
    }

    /// <summary>Gibt die Stufe der Miliz-Linie zurück; für UnitType.Militia wird MilitiaLine.StageOf(Techs) ausgewertet, sonst 0.</summary>
    private int StageOf(UnitType type, int ownerId)
    {
        if (type == UnitType.Militia)
            return MilitiaLine.StageOf((ownerId == 0 ? player1 : player2).Techs);
        return 0;
    }

    /// <summary>Bildet den Schlüssel für _unitSprites, _unitWalk und _unitAttack aus Typ, Stufe und Besitzer ab.</summary>
    private (UnitType Unit, int Stage, int Owner) FigureOf(Unit unit)
    {
        return (unit.Type, StageOf(unit.Type, unit.OwnerId), unit.OwnerId);
    }

    /// <summary>Liefert den deutschen Namen, wie ihn der Spieler ownerId kennt: für Miliz wird der Stufenname verwendet, sonst CoreUnits.GermanName.</summary>
    private string UnitName(UnitType type, int ownerId)
    {
        if (type == UnitType.Militia)
            return MilitiaLine.NameOf(StageOf(type, ownerId));
        return CoreUnits.GermanName(type);
    }
}