using AoE.Core.Entities;

namespace AoE.Core.Economy;

/// <summary>
/// Eine Aufstiegslinie (F14) wie in AoE II, etwa Miliz → Krieger → Schwertkämpfer → Langschwertkämpfer;
/// die Einheit bleibt, was sie ist (Militia, Archer, Knight ...), der Forschungsstand ihres Spielers
/// bestimmt Stufe, Name und Werte.
/// </summary>
public sealed class UnitLine
{
    /// <summary>Die Miliz-Linie: Miliz → Krieger → Schwertkämpfer → Langschwertkämpfer.</summary>
    public static readonly UnitLine Militia = new("Miliz", Tech.ManAtArms, Tech.Swordsman, Tech.LongSwordsman);

    /// <summary>Die Bogenschützen-Linie: Bogenschütze → Armbrustschütze → Schwerer Armbrustschütze.</summary>
    public static readonly UnitLine Archer = new("Bogenschütze", Tech.Crossbowman, Tech.HeavyCrossbowman);

    /// <summary>Die Plänkler-Linie: Plänkler → Elite-Plänkler.</summary>
    public static readonly UnitLine Skirmisher = new("Plänkler", Tech.EliteSkirmisher);

    /// <summary>Die Speer-Linie: Speerkämpfer → Pikenier → Hellebardier.</summary>
    public static readonly UnitLine Spearman = new("Speerkämpfer", Tech.Pikeman, Tech.Halberdier);

    /// <summary>Die Späher-Linie: Späher → Leichte Kavallerie.</summary>
    public static readonly UnitLine Scout = new("Späher", Tech.LightCavalry);

    /// <summary>Die Ritter-Linie: Ritter → Kavalier → Paladin.</summary>
    public static readonly UnitLine Knight = new("Ritter", Tech.Cavalier, Tech.Paladin);

    /// <summary>
    /// So viel Rüstung bringt jede Stufe jeder Linie, gegen Hiebe wie Pfeile: weiterentwickelte Soldaten sind
    /// besser gepanzert und fallen langsamer (Nutzer 2026-12-26).
    /// </summary>
    public const int ARMOR_PER_STAGE = 1;

    /// <summary>Der Name der Stufe 0.</summary>
    public string BaseName { get; }

    /// <summary>Die Forschungen der Linie in ihrer Reihenfolge.</summary>
    public IReadOnlyList<Tech> Upgrades { get; }

    private UnitLine(string baseName, params Tech[] upgrades)
    {
        BaseName = baseName;
        Upgrades = upgrades;
    }

    /// <summary>
    /// Wie viele der Upgrades von vorn an lückenlos erforscht sind (techs.IsResearched),
    /// 0 bis Upgrades.Count: zähle mit einer Schleife hoch, solange die nächste erforscht ist,
    /// beim ersten nicht erforschten aufhören. Laufende zählen nicht.
    /// </summary>
    public int StageOf(TechProgress techs)
    {
        int stage = 0;
        while (stage < Upgrades.Count && techs.IsResearched(Upgrades[stage]))
        {
            stage++;
        }
        return stage;
    }

    /// <summary>
    /// 0 → BaseName; 1 bis Upgrades.Count → TechRules.NameOf(Upgrades[stage - 1]);
    /// sonst ArgumentOutOfRangeException(nameof(stage), stage, "Unbekannte Stufe.").
    /// </summary>
    public string NameOf(int stage)
    {
        if (stage == 0)
        {
            return BaseName;
        }
        if (stage >= 1 && stage <= Upgrades.Count)
        {
            return TechRules.NameOf(Upgrades[stage - 1]);
        }
        throw new ArgumentOutOfRangeException(nameof(stage), stage, "Unbekannte Stufe.");
    }

    /// <summary>
    /// Ist entity keine Militia: false, nichts geändert.
    /// Sonst wird die Militia verstärkt.
    /// </summary>
    public static bool StrengthenMilitia(UnitEntity entity, int hitPoints, int attack)
    {
        if (entity is not AoE.Core.Entities.Militia)
        {
            return false;
        }

        entity.Stats.HitPoints += hitPoints;
        entity.CurrentHp += hitPoints;
        entity.Stats.BaseArmor += ARMOR_PER_STAGE;

        // Der Schadensrechner zählt den Grundangriff gegen Reiter doppelt;
        // ohne den Abzug träfe schon der Krieger Reiter härter als der Speerkämpfer,
        // der ihr Konter bleiben soll (Nutzer 2026-10-18).
        int cavalryBonus = entity.Stats.GetTotalAttack(UnitClass.Cavalry) - entity.Stats.BaseAttack;
        entity.Stats.BaseAttack += attack;
        entity.Stats.AddAttackBonus(UnitClass.Cavalry, cavalryBonus - 2 * attack);

        return true;
    }

    /// <summary>
    /// Ist entity kein SpearMan: false, nichts geändert. Sonst steigen Lebenspunkte (auch CurrentHp),
    /// Grundangriff und der Bonus gegen Reiter (cavalryBonus kommt zum bisherigen dazu).
    /// </summary>
    public static bool StrengthenSpearman(UnitEntity entity, int hitPoints, int attack, int cavalryBonus)
    {
        if (entity is not SpearMan)
        {
            return false;
        }

        entity.Stats.HitPoints += hitPoints;
        entity.CurrentHp += hitPoints;
        entity.Stats.BaseArmor += ARMOR_PER_STAGE;
        int bonus = entity.Stats.GetTotalAttack(UnitClass.Cavalry) - entity.Stats.BaseAttack;
        entity.Stats.BaseAttack += attack;
        entity.Stats.AddAttackBonus(UnitClass.Cavalry, bonus + cavalryBonus);

        return true;
    }

    /// <summary>
    /// Ist entity weder AoE.Core.Entities.Scout noch AoE.Core.Entities.Knight: false, nichts geändert.
    /// Sonst steigen Lebenspunkte (auch CurrentHp) und Grundangriff.
    /// </summary>
    public static bool StrengthenRider(UnitEntity entity, int hitPoints, int attack)
    {
        if (entity is not (AoE.Core.Entities.Scout or AoE.Core.Entities.Knight))
        {
            return false;
        }

        entity.Stats.HitPoints += hitPoints;
        entity.CurrentHp += hitPoints;
        entity.Stats.BaseArmor += ARMOR_PER_STAGE;
        entity.Stats.BaseAttack += attack;

        return true;
    }

    /// <summary>
    /// Ist entity weder AoE.Core.Entities.Archer noch AoE.Core.Entities.Skirmisher: false, nichts geändert.
    /// Sonst wird der Schütze verstärkt; farther: er schießt und sieht auch eine Kachel weiter (der
    /// Schwere Armbrustschütze nicht, AoE II).
    /// </summary>
    public static bool StrengthenShooter(UnitEntity entity, bool farther = true)
    {
        if (entity is not (AoE.Core.Entities.Archer or AoE.Core.Entities.Skirmisher))
        {
            return false;
        }

        // 40 Lebenspunkte statt der 35 aus AoE II (Nutzer 2026-12-18)
        entity.Stats.HitPoints += 10;
        entity.CurrentHp += 10;
        entity.Stats.BaseArmor += ARMOR_PER_STAGE;
        if (farther)
        {
            entity.Stats.VisionRange += 1;
            entity.Stats.Range += 1;
        }

        // Der Elite-Plänkler bleibt der Konter gegen Bogenschützen (Nutzer 2026-10-18).
        if (entity is AoE.Core.Entities.Skirmisher)
        {
            int archerAttack = entity.Stats.GetTotalAttack(UnitClass.Archer) - entity.Stats.BaseAttack;
            int pierceArmor = entity.Stats.GetTotalArmor(UnitClass.Archer, false) - entity.Stats.BaseArmor;
            entity.Stats.AddAttackBonus(UnitClass.Archer, archerAttack + 1);
            entity.Stats.AddArmorBonus(UnitClass.Archer, pierceArmor + 1);
        }

        entity.Stats.BaseAttack += 1;

        return true;
    }
}