using System.Linq;
using AgeOfEvolutions.Core.Data;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    internal const float VILLAGER_TRAIN_SECONDS = 25f;

    /// <summary>
    /// Owner-generic Version der Ausbildung — die KI-Schnittstelle. Der
    /// menschliche Pfad (ohne Parameter) ruft <c>TrainVillager(0)</c>.
    /// </summary>
    internal bool TrainVillager(int ownerId)
    {
        var owner = PlayerById(ownerId);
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
        var owner = PlayerById(ownerId);
        if (entry.From > owner.Ages.Current) return false;
        if (b.Research.IsBusy) return false;     // das Gebäude forscht gerade
        if (b.Training.Count >= AoE.Core.Economy.TrainingQueue<UnitType>.MAX_LENGTH)
            return false;
        return b.Training.Enqueue(unit, entry.Cost, entry.Seconds, owner.Resources);
    }
}
