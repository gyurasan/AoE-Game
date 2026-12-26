using AgeOfEvolutions.Core.Data;
using CoreVillager = AoE.Core.Entities.Villager;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Welches Geräusch macht ein Treffer von <paramref name="attacker"/> auf
    /// <paramref name="target"/>?
    /// VERTRAG: "bogen", wenn attacker ein Fernkämpfer ist (attacker.AttackType ==
    /// AttackType.Ranged). Sonst "schwert", wenn beide bewaffnete Nahkämpfer sind - kein
    /// Dorfbewohner (Core is not CoreVillager), AttackPower &gt; 0 und AttackType ==
    /// AttackType.Melee -, da klirren die Klingen; in jedem anderen Fall "treffer".
    /// </summary>
    internal static string UnitHitSound(Unit attacker, Unit target)
    {
        // Bewaffneter Nahkämpfer: kein Dorfbewohner, AttackPower > 0 und AttackType Melee
        static bool Armed(Unit u)
            => u.Core is not CoreVillager && u.AttackPower > 0 && u.AttackType == AttackType.Melee;

        // Fernkämpfer: der Bogen
        if (attacker.AttackType == AttackType.Ranged)
            return "bogen";
        // Beide bewaffnete Nahkämpfer: da klirren die Klingen
        if (Armed(attacker) && Armed(target))
            return "schwert";
        // In jedem anderen Fall
        return "treffer";
    }
}
