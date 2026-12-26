using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>Liefert alle Figuren: erst Stufe 0 aus SoldierSprites, dann die Stufen aus UnitLines.</summary>
    private static IEnumerable<(UnitType Unit, int Stage, string Asset)> SoldierFigures()
    {
        foreach (var (unit, asset, _) in SoldierSprites)
            yield return (unit, 0, asset);

        foreach (var (unit, entry) in GameSimulation.UnitLines)
            for (int i = 0; i < entry.Sprites.Length; i++)
                yield return (unit, i + 1, entry.Sprites[i]);
    }

    /// <summary>Der Schlüssel in _unitSprites, _unitWalk und _unitAttack.</summary>
    private (UnitType Unit, int Stage, int Owner) FigureOf(Unit unit)
    {
        return (unit.Type, sim.StageOf(unit.Type, unit.OwnerId), unit.OwnerId);
    }
}
