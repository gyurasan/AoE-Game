using System;
using System.Collections.Generic;

namespace AoE.Core.Entities;

/// <summary>
/// Lauftempo nach Fortbewegung (Nutzer 2026-11-13: „keinen Unterschied zwischen
/// Dorfbewohner, Miliz und Bogenschützen was das Tempo angeht. Nur die Reiter sind
/// schneller“). Alle Fußeinheiten - Dorfbewohner, Miliz, Speerkämpfer, Bogenschütze,
/// Plänkler, Mönch - laufen gleich schnell; Reiter sind schneller, Belagerungsgeräte
/// langsamer, Schiffe haben ihr eigenes Tempo auf dem Wasser.
/// </summary>
public static class UnitSpeeds
{
    /// <summary>
    /// Tempo jeder Fußeinheit. Gleich dem bisherigen Dorfbewohner-Tempo, damit die
    /// Wirtschaft (Sammelwege, Bauzeiten) unverändert bleibt; vorher liefen Miliz 0,8,
    /// Speerkämpfer und Plänkler 0,75, Bogenschütze 0,7 und Mönch 0,85 - ein fliehender
    /// Dorfbewohner war damit für jede Fußtruppe uneinholbar.
    /// </summary>
    public const float Foot = 0.9f;
}

/// <summary>
/// Spezifische Einheiten-Typen
/// </summary>
public sealed class Villager : UnitEntity
{
    public override string Type => "Villager";
    
    private const int BASE_HP = 25;
    private const int BASE_ATTACK = 3;
    
    public Villager(int ownerId, Position position)
        : base(ownerId, position, CreateStats())
    {
        // Ein neuer Dorfbewohner ist untätig. Zum Sammeln schickt ihn erst
        // ein Auftrag (GatherJob) — vorher begann jeder im Zustand Gathering.
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 0,
            Speed = UnitSpeeds.Foot,
            VisionRange = 3
        };
        return stats;
    }
}

/// <summary>
/// Späher (Reiter)
/// </summary>
public sealed class Scout : UnitEntity
{
    public override string Type => "Scout";
    
    private const int BASE_HP = 45;
    private const int BASE_ATTACK = 3;
    
    public Scout(int ownerId, Position position) 
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 0,
            Speed = 2.7f,
            VisionRange = 7
        };
        return stats;
    }
}

/// <summary>
/// Infanterie - Miliz
/// </summary>
public sealed class Militia : UnitEntity
{
    public override string Type => "Militia";
    
    private const int BASE_HP = 40;
    private const int BASE_ATTACK = 4;
    
    public Militia(int ownerId, Position position) 
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 0,
            Speed = UnitSpeeds.Foot,
            VisionRange = 4
        };
        // Bonus gegen Kavallerie (Nutzer 2026-10-18: Reiter sollen die
        // stärkere Nahkämpfter sein — der Miliz-Bonus bleibt als leichter
        // Konter, dreht das Duell aber nicht).
        stats.AddAttackBonus(UnitClass.Cavalry, 6);
        return stats;
    }
}

/// <summary>
/// Speerkämpfer
/// </summary>
public sealed class SpearMan : UnitEntity
{
    public override string Type => "Spearman";
    
    private const int BASE_HP = 45;
    private const int BASE_ATTACK = 3;
    
    public SpearMan(int ownerId, Position position) 
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 0,
            Speed = UnitSpeeds.Foot,
            VisionRange = 4
        };
        // Spezial: Bonus gegen Kavallerie (Nutzer 2026-10-18: Reiter sollen
        // die stärkere Nahkämpfter sein — der Speer-Bonus bleibt als
        // Klassikonter, dreht den 1-zu-1 aber nicht: Ritter 4 Schläge bis
        // der Speer stirbt, Ritter fallen erst im 8.).
        stats.AddAttackBonus(UnitClass.Cavalry, 10);
        // (Frühere Rüstung gegen Kavallerie: +1 — ohne Wirkung, denn der
        // Schaden-Berechner liest Rüstung nur pro Verteidiger-Klasse;
        // entfernt 2026-10-18.)
        return stats;
    }
}

/// <summary>
/// Bogenschütze
/// </summary>
public sealed class Archer : UnitEntity
{
    public override string Type => "Archer";
    
    private const int BASE_HP = 30;
    private const int BASE_ATTACK = 4;
    
    public Archer(int ownerId, Position position) 
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 4,
            Speed = UnitSpeeds.Foot,
            VisionRange = 5
        };
        return stats;
    }
}

/// <summary>
/// Langbogenschütze (F17), nur aus der Burg: schießt weiter als jeder andere Schütze.
/// VERTRAG: 35 Lebenspunkte, Angriff 6, Reichweite 6, Sicht 7, Speed UnitSpeeds.Foot; State nach dem
/// Erzeugen UnitState.Guarding. Im Konter-System (DamageCalculator) zählt "Longbowman" als
/// UnitClass.Archer. Er gehört nicht zur Aufstiegslinie der Bogenschützen (Crossbowman, HeavyCrossbowman).
/// </summary>
public sealed class Longbowman : UnitEntity
{
    public override string Type => "Longbowman";

    public Longbowman(int ownerId, Position position)
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }

    private const int BASE_HP = 35;
    private const int BASE_ATTACK = 6;
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 6,
            Speed = UnitSpeeds.Foot,
            VisionRange = 7
        };
        return stats;
    }
}

/// <summary>
/// Skirmisher
/// </summary>
public sealed class Skirmisher : UnitEntity
{
    public override string Type => "Skirmisher";
    
    private const int BASE_HP = 30;
    private const int BASE_ATTACK = 2;
    
    public Skirmisher(int ownerId, Position position) 
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 4,
            Speed = UnitSpeeds.Foot,
            VisionRange = 5
        };
        // Spezial: Bonus gegen Bogenschützen
        // 4 statt 3, seit Armbrustschützen Rüstung tragen: er bleibt auch gegen sie der Konter (2026-12-26)
        stats.AddAttackBonus(UnitClass.Archer, 4);
        stats.AddArmorBonus(UnitClass.Archer, 3);
        return stats;
    }
}

/// <summary>
/// Ritter (Kavallerie)
/// </summary>
public sealed class Knight : UnitEntity
{
    public override string Type => "Knight";
    
    // Nutzer 2026-10-18: „die berittenen Soldaten nicht stark genug —
    // normalerweise sollten sie stärker als die Soldaten zu Fuß sein".
    // Der Ritter ist damit der stärkste Nahkämpfer: gegen Miliz,
    // Speerkämpfer, Bogenschützen und Kamelreiter in weniger Schlägen
    // durch (45/12 vs. 120/14, 45/12 vs. 120/16, 30/29 vs. 120/8, 100/24 vs. 120/19).
    private const int BASE_HP = 120;
    private const int BASE_ATTACK = 12;
    
    public Knight(int ownerId, Position position) 
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 0,
            Speed = 2.25f,
            VisionRange = 5
        };
        // Bonus gegen Bogenschützen
        stats.AddAttackBonus(UnitClass.Archer, 5);
        return stats;
    }
}

/// <summary>
/// Kamelreiter
/// </summary>
public sealed class CamelRider : UnitEntity
{
    public override string Type => "CamelRider";
    
    private const int BASE_HP = 100;
    private const int BASE_ATTACK = 5;
    
    public CamelRider(int ownerId, Position position) 
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 0,
            Speed = 2.25f,
            VisionRange = 5
        };
        // Spezial: Bonus gegen Kavallerie
        stats.AddAttackBonus(UnitClass.Cavalry, 9);
        return stats;
    }
}

/// <summary>
/// Rammböcker
/// </summary>
public sealed class Ram : UnitEntity
{
    public override string Type => "Ram";
    
    private const int BASE_HP = 175;
    private const int BASE_ATTACK = 2;
    
    public Ram(int ownerId, Position position) 
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 0,
            Speed = 0.6f,
            VisionRange = 3
        };
        // Spezial: riesiger Bonus gegen Gebäude
        stats.AddAttackBonus(UnitClass.Building, 125);
        // F15: hohe Fernkampf-Rüstung — der Archer-Wert zählt bei Fernangriffen
        // (UnitStats.GetTotalArmor), Pfeile prallen am Panzer der Bockleiter ab.
        stats.AddArmorBonus(UnitClass.Archer, 15);
        return stats;
    }
}

/// <summary>
/// Mangonel (Belagerung)
/// </summary>
public sealed class Mangonel : UnitEntity
{
    public override string Type => "Mangonel";
    
    private const int BASE_HP = 50;
    private const int BASE_ATTACK = 40;
    
    public Mangonel(int ownerId, Position position) 
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 7,
            Speed = 0.5f,
            VisionRange = 4
        };
        return stats;
    }
}

/// <summary>
/// Trebuchet (Großes Belagerungsgerät)
/// </summary>
public sealed class Trebuchet : UnitEntity
{
    public override string Type => "Trebuchet";
    
    private const int BASE_HP = 150;
    private const int BASE_ATTACK = 200;
    
    public Trebuchet(int ownerId, Position position) 
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Guarding;
    }
    
    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            Range = 16,
            Speed = 0.4f,
            VisionRange = 6
        };
        // Spezial: massiver Bonus gegen Gebäude
        stats.AddAttackBonus(UnitClass.Building, 400);
        return stats;
    }
}

/// <summary>
/// Mönch (F16): ohne Angriff - er heilt (<see cref="AoE.Core.Combat.HealRules"/>), bekehrt
/// (<see cref="AoE.Core.Combat.MonkRules"/>) und trägt Reliquien. Er sieht weiter als er bekehrt
/// (10 gegen 9 Kacheln), damit er sein Ziel sieht, bevor es in Reichweite ist.
/// </summary>
public sealed class Monk : UnitEntity
{
    public override string Type => "Monk";

    private const int BASE_HP = 30;

    public Monk(int ownerId, Position position)
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Idle;
    }

    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            Range = 0,
            Speed = UnitSpeeds.Foot,
            VisionRange = 10
        };
        return stats;
    }
}

/// <summary>
/// Transportschiff (Hafen, Wiking-Karte): fährt nur auf Wasser und trägt bis zu
/// <see cref="CAPACITY"/> Landeinheiten von Insel zu Insel. Kein Angriff; Werte nach
/// AoE II (100 Lebenspunkte, Rüstung 4, etwa doppelt so schnell wie ein Dorfbewohner).
/// </summary>
public sealed class TransportShip : UnitEntity
{
    public override string Type => "TransportShip";

    /// <summary>So viele Einheiten fasst ein Transportschiff (AoE II: 5).</summary>
    public const int CAPACITY = 5;

    private const int BASE_HP = 100;

    public TransportShip(int ownerId, Position position)
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Idle;
    }

    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = 0,
            BaseArmor = 4,
            Range = 0,
            Speed = 1.6f,
            VisionRange = 5
        };
        return stats;
    }
}

/// <summary>
/// Kriegsschiff (Hafen, ab der Feudalzeit): fährt nur auf Wasser und schießt Pfeile auf
/// Schiffe, Einheiten und Gebäude in Reichweite - auch an Land, solange sie nah am Ufer
/// stehen. Werte nach der Galeere aus AoE II (120 Lebenspunkte, Angriff 6, Reichweite 5).
/// </summary>
public sealed class WarShip : UnitEntity
{
    public override string Type => "WarShip";

    private const int BASE_HP = 120;
    private const int BASE_ATTACK = 6;

    public WarShip(int ownerId, Position position)
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Idle;
    }

    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = BASE_ATTACK,
            BaseArmor = 0,
            Range = 5,
            Speed = 1.5f,
            VisionRange = 7
        };
        // Schiffe versenken Schiffe: Bonus gegen Schiffe wie die Galeere gegen Boote
        stats.AddAttackBonus(UnitClass.Ship, 4);
        return stats;
    }
}

/// <summary>
/// Fischerboot (Hafen, ab der Dunklen Zeit; Nutzer 2026-12-16: „wurden die fischer boote schon
/// realisiert“ → „bitte dann gleich Einbauen“): fährt nur auf Wasser zu einem Fischschwarm, fängt
/// dort und bringt den Fang zum eigenen Hafen. Kein Angriff. Werte nach dem Fischerboot aus AoE II
/// (60 Lebenspunkte, Traglast 15, rund 0,5 Nahrung je Sekunde, etwas langsamer als die Fähre).
/// </summary>
public sealed class FishingBoat : UnitEntity
{
    public override string Type => "FishingBoat";

    /// <summary>So viel Fisch trägt das Boot, bevor es zum Hafen fährt (AoE II: 15).</summary>
    public const int CARRY_CAPACITY = 15;

    /// <summary>
    /// Fangtempo im Verhältnis zum Dorfbewohner (GatherJob.RateOf(Food) = 0,33 je Sekunde):
    /// 1,5-mal so schnell, also rund 0,5 Nahrung je Sekunde wie in AoE II.
    /// </summary>
    public const float GATHER_FACTOR = 1.5f;

    private const int BASE_HP = 60;

    public FishingBoat(int ownerId, Position position)
        : base(ownerId, position, CreateStats())
    {
        State = UnitState.Idle;
    }

    private static UnitStats CreateStats()
    {
        var stats = new UnitStats
        {
            HitPoints = BASE_HP,
            BaseAttack = 0,
            BaseArmor = 0,
            Range = 0,
            Speed = 1.4f,
            VisionRange = 5
        };
        return stats;
    }
}
