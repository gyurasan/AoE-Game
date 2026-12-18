using AoE.Core.Entities;

namespace AoE.Core.Economy;

/// <summary>
/// Die Miliz-Linie (F14) wie in AoE II: Miliz → Krieger → Schwertkämpfer → Langschwertkämpfer;
/// die Einheit bleibt eine Militia, der Forschungsstand ihres Spielers bestimmt Stufe, Name und Werte.
/// </summary>
public static class MilitiaLine
{
    /// <summary>Die Forschungen der Miliz-Linie in ihrer Reihenfolge.</summary>
    public static IReadOnlyList<Tech> Upgrades { get; } = new[] { Tech.ManAtArms, Tech.Swordsman, Tech.LongSwordsman };

    /// <summary>
    /// Gibt zurück, wie viele der Upgrades von vorn an lückenlos erforscht sind (0 bis 3).
    /// Laufende Forschungen zählen nicht.
    /// </summary>
    public static int StageOf(TechProgress techs)
    {
        int stage = 0;
        while (stage < Upgrades.Count && techs.IsResearched(Upgrades[stage]))
        {
            stage++;
        }
        return stage;
    }

    /// <summary>Liefert den Namen der Einheit für die angegebene Stufe (0 = Miliz).</summary>
    public static string NameOf(int stage)
    {
        if (stage == 0)
        {
            return "Miliz";
        }

        if (stage >= 1 && stage <= Upgrades.Count)
        {
            return TechRules.NameOf(Upgrades[stage - 1]);
        }

        throw new ArgumentOutOfRangeException(nameof(stage), stage, "Unbekannte Stufe.");
    }

    /// <summary>
    /// Macht eine Militia stärker: Lebenspunkte und Angriff werden erhöht.
    /// </summary>
    /// <param name="entity">Die Einheit, die verstärkt wird.</param>
    /// <param name="hitPoints">Die zusätzlichen Lebenspunkte.</param>
    /// <param name="attack">Der zusätzliche Angriffswert.</param>
    /// <returns>True, wenn die Einheit eine Militia war und verstärkt wurde, sonst false.</returns>
    public static bool Strengthen(UnitEntity entity, int hitPoints, int attack)
    {
        if (entity is not Militia)
        {
            return false;
        }

        entity.Stats.HitPoints += hitPoints;
        entity.CurrentHp += hitPoints;

        // Der Schadensrechner zählt den Grundangriff gegen Reiter doppelt; ohne den Abzug
        // träfe schon der Krieger Reiter härter als der Speerkämpfer, der ihr Konter bleiben
        // soll (Nutzer 2026-10-18).
        int cavalryBonus = entity.Stats.GetTotalAttack(UnitClass.Cavalry) - entity.Stats.BaseAttack;
        entity.Stats.BaseAttack += attack;
        entity.Stats.AddAttackBonus(UnitClass.Cavalry, cavalryBonus - 2 * attack);

        return true;
    }
}