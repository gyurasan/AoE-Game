using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const float VILLAGER_TRAIN_SECONDS = 25f;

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

    /// <summary>
    /// Bildet im Gebäude <paramref name="b"/> eine Einheit für Spieler 0 aus (P1).
    /// VERTRAG:
    /// - Nur in einem fertigen eigenen Gebäude (OwnerId 0, IsComplete), das laut Products
    ///   diese Einheit ausbildet (Building gleich b.Core.BuildingType, Unit gleich unit),
    ///   und erst ab deren Zeitalter (From kleiner oder gleich player1.Ages.Current); sonst
    ///   false, ohne Meldung.
    /// - Ist die Warteschlange voll (b.Training.Count >= TrainingQueue&lt;UnitType&gt;.MAX_LENGTH):
    ///   ShowHudMessage("Warteschlange voll"), false.
    /// - Sonst b.Training.Enqueue(unit, Cost, Seconds, player1.Resources); scheitert das an den
    ///   Rohstoffen: ShowHudMessage($"Nicht genug Rohstoffe ({CostText(Cost)})"), false.
    ///   Gelingt es: true.
    /// </summary>
    internal bool Train(Data.Building b, UnitType unit)
    {
        // Nur in einem fertigen eigenen Gebäude, das laut Products diese Einheit
        // ausbildet, und erst ab deren Zeitalter - sonst ohne Meldung
        var entry = Products.FirstOrDefault(p => p.Building == b.Core.BuildingType && p.Unit == unit);
        if (b.OwnerId != 0 || !b.IsComplete || entry == default || entry.From > player1.Ages.Current)
            return false;

        if (b.Training.Count >= AoE.Core.Economy.TrainingQueue<UnitType>.MAX_LENGTH)
        {
            ShowHudMessage(Lang.T("Warteschlange voll"));
            return false;
        }

        if (!b.Training.Enqueue(unit, entry.Cost, entry.Seconds, player1.Resources))
        {
            ShowHudMessage(Lang.F("Nicht genug Rohstoffe ({0})", CostText(entry.Cost)));
            return false;
        }
        return true;
    }

    /// <summary>
    /// Bricht im Gebäude <paramref name="b"/> bis zu <paramref name="count"/> eingereihte
    /// Einheiten der Art <paramref name="unit"/> für Spieler 0 ab - Klick auf ein
    /// Warteschlangen-Feld oder Rechtsklick auf die Ausbildungstaste (wie AoE II).
    /// VERTRAG:
    /// - Nur in einem eigenen Gebäude (b nicht null, OwnerId 0); sonst 0, nichts ändert sich.
    /// - Von hinten nach vorn, von der Stelle Math.Min(last, Training.Count - 1) bis zur Stelle
    ///   Math.Max(first, 0): jede Einheit der Art unit nimmt Training.CancelAt heraus und
    ///   erstattet ihre Kosten voll an player1.Resources, bis count abgebrochen sind. Die gerade
    ///   ausgebildete (Stelle 0) kommt so zuletzt an die Reihe; erst ihr Abbruch kostet
    ///   den Fortschritt.
    /// - Rückgabe: die Zahl der abgebrochenen Einheiten.
    /// </summary>
    internal int CancelTraining(Data.Building b, UnitType unit, int count, int first = 0, int last = int.MaxValue)
    {
        if (b == null || b.OwnerId != 0)
            return 0;
        // Von hinten nach vorn: was vor der Stelle i liegt, behält seine Stelle
        var queued = b.Training.Units;
        int cancelled = 0;
        for (int i = Math.Min(last, queued.Count - 1); i >= Math.Max(first, 0) && cancelled < count; i--)
        {
            if (queued[i] == unit && b.Training.CancelAt(i, player1.Resources))
                cancelled++;
        }
        return cancelled;
    }

    /// <summary>
    /// Owner-generic Version der Ausbildung — die KI-Schnittstelle. Der
    /// menschliche Pfad (ohne Parameter) ruft <c>TrainVillager(0)</c>.
    /// </summary>
    internal bool TrainVillager(int ownerId)
    {
        var owner = ownerId == 0 ? player1 : player2;
        var townCenter = TownCenterOf(ownerId);
        if (townCenter is not { IsComplete: true }) return false;
        if (townCenter.Training.Count >= AoE.Core.Economy.TrainingQueue<UnitType>.MAX_LENGTH)
            return false;
        return townCenter.Training.Enqueue(UnitType.Villager, VillagerCost,
                                           VILLAGER_TRAIN_SECONDS, owner.Resources);
    }

    /// <summary>
    /// Owner-generic Version der Soldatenausbildung — die KI-Schnittstelle.
    /// Bildet in <paramref name="b"/> die Einheit <paramref name="unit"/> aus,
    /// wenn das Gebäude laut <see cref="Products"/> diese Einheit ausbildet,
    /// sie fertig ist, das Zeitalter weit genug ist und die Rohstoffe reichen.
    /// false, wenn der Befehl abgelehnt wurde (ohne HUD-Meldung — die gehört
    /// der menschlichen Taste).
    /// </summary>
    internal bool TrainSoldierForOwner(int ownerId, Data.Building b, UnitType unit)
    {
        if (b.OwnerId != ownerId || !b.IsComplete) return false;
        var entry = Products.FirstOrDefault(p => p.Building == b.Core.BuildingType && p.Unit == unit);
        if (entry == default) return false;
        var owner = ownerId == 0 ? player1 : player2;
        if (entry.From > owner.Ages.Current) return false;
        if (b.Research.IsBusy) return false;     // das Gebäude forscht gerade
        if (b.Training.Count >= AoE.Core.Economy.TrainingQueue<UnitType>.MAX_LENGTH)
            return false;
        return b.Training.Enqueue(unit, entry.Cost, entry.Seconds, owner.Resources);
    }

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
