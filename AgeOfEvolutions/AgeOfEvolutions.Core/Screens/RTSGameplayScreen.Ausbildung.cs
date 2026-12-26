using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using AgeOfEvolutions.Core.Simulation;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Reiht im Stadtzentrum von Spieler 0 einen Dorfbewohner ein. Bezahlt
    /// wird sofort; ist die Warteschlange voll oder reicht die Nahrung nicht,
    /// erscheint ein kurzer Hinweis.
    /// </summary>
    private void TrainVillager()
    {
        // Ausgebildet wird im ausgewählten Stadtzentrum, nicht immer im ersten
        var townCenter = SelectedOwnTownCenter();
        if (townCenter == null)
        {
            ShowHudMessage(Lang.T("Erst das Stadtzentrum auswählen"));
            return;
        }

        // Die Prüfungen (Warteschlange, Rohstoffe) stecken jetzt in Train
        Train(townCenter, UnitType.Villager);
    }

    /// <summary>Bildet im Gebäude <paramref name="b"/> eine Einheit aus (Command.Train).</summary>
    internal bool Train(Data.Building b, UnitType unit) => sim.Apply(new Command.Train(0, b.NetId, unit)) > 0;

    /// <summary>
    /// Bricht im Gebäude <paramref name="b"/> eingereihte Einheiten ab - Klick auf ein Warteschlangen-Feld oder
    /// Rechtsklick auf die Ausbildungstaste (Command.CancelTraining).
    /// </summary>
    internal int CancelTraining(Data.Building b, UnitType unit, int count, int first = 0, int last = int.MaxValue)
        => sim.Apply(new Command.CancelTraining(0, b.NetId, unit, count, first, last));

    /// <summary>
    /// Liegt <paramref name="cursor"/> auf einem Warteschlangen-Feld (QueueSlots), bricht
    /// CancelTraining im ausgewählten Gebäude eine Einheit des Felds ab, mit
    /// <paramref name="shift"/> CANCEL_BATCH - von hinten, nur innerhalb des Laufs. Rückgabe:
    /// ob ein Feld getroffen war (auch wenn nichts mehr abzubrechen war).
    /// </summary>
    private bool CancelAtQueueSlot(Point cursor, bool shift)
    {
        foreach (var slot in QueueSlots())
        {
            if (!slot.Rect.Contains(cursor))
                continue;
            CancelTraining(selectedBuilding, slot.Unit, shift ? CANCEL_BATCH : 1, slot.First, slot.Last);
            return true;
        }
        return false;
    }
}
