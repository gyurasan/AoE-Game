namespace AoE.Core.Ai;

/// <summary>
/// Schwierigkeitsgrad der Regel-KI: ein Satz von Zahlen und Schaltern, die Tempo,
/// Härte und Spielweise steuern. Seit 2026-11-07 drei Stufen (Nutzer: „Defense,
/// Normal und This is Sparta"), die sich nicht nur in Zahlen, sondern im Verhalten
/// unterscheiden:
/// <list type="bullet">
///   <item><see cref="Defense"/>: greift nie von selbst an, bereitet sich aber auf
///         Angriffe vor (Wachtürme, Bogenschützen, Armee in Aufstellung vor dem Dorf)
///         und verteidigt sich.</item>
///   <item><see cref="Standard"/> („Normal"): greift selbst an, in Wellen wie bisher.</item>
///   <item><see cref="Sparta"/> („This is Sparta"): die schwerste Stufe — gemischte
///         Armee, Angriff in Aufstellung (<see cref="ArmyCommander"/>): Nahkämpfer vorn,
///         Bogenschützen dahinter, Reiter an den Flanken, die im Schwall angreifen und
///         sich wieder zurückziehen. Seit 2026-11-27 (Nutzer: „Es scheint keinen Unterschied
///         zu geben zwischen normal und "this is sparta". Hier müsste this is sparta weit
///         agressiver und taktischer vorgehen.") greift sie schon in der Dunklen Zeit an,
///         schickt Nachschub zur laufenden Welle, sucht den Gegner gezielt, zieht dorthin,
///         wo seine Dorfbewohner arbeiten, und weicht klar stärkerer Abwehr aus. Und sie ist
///         ein Kampfvolk (<see cref="WarriorPeople"/>): Kaserne zuerst, Milizen vor
///         Dorfbewohnern - sie entwickelt sich langsamer und greift früher an.</item>
/// </list>
/// Die Profile sind feste Instanzen (Vergleich per <see cref="object.ReferenceEquals"/>).
/// </summary>
public sealed record AiProfile
{
    /// <summary>Bei weniger als dieser Pop-Restplatz (Kapazität minus
    /// Besetzung) baut die KI ein Haus — nicht erst am Limit.</summary>
    public int HouseHeadroom { get; init; }

    /// <summary>Wie viele Soldaten die KI im Bestand hält, bevor sie
    /// aufhört, neue auszubilden (im Feld plus in Produktion).</summary>
    public int SoldierTarget { get; init; }

    /// <summary>So viele Soldaten hält die KI, wenn das Lager voll ist (Nahrung ab <see cref="FullFood"/>, Holz ab
    /// <see cref="FullWood"/>). 0: es bleibt bei <see cref="SoldierTarget"/>. Nur „This is Sparta“ (Nutzer 2026-12-25).</summary>
    public int FullStoreSoldiers { get; init; }

    /// <summary>Ab so viel Nahrung und Holz gilt das Lager als voll.</summary>
    public const int FullFood = 2000, FullWood = 1000;

    /// <summary>Mindestgröße einer Angriffsgruppe: unter dieser Zahl zieht
    /// die KI bei einem <b>fernen</b> Feind nicht los. Ein Angriff auf die
    /// eigene Basis (<see cref="HomeDefenseRadius"/>) ist davon ausgenommen
    /// (Verteidigung braucht keine Gruppe).</summary>
    public int RaidMinSoldiers { get; init; }

    /// <summary>So viele Soldaten bleiben bei einem Angriff im Dorf
    /// (Heimwache).</summary>
    public int HomeGuard { get; init; }

    /// <summary>Sekunden zwischen zwei Angriffswellen.</summary>
    public double RaidCooldownSeconds { get; init; }

    /// <summary>Maximal so viele Dorfbewohner springen als Verteidigung zu.</summary>
    public int DefenseMax { get; init; }

    /// <summary>Feinde innerhalb dieses Radius um das Stadtzentrum gelten als
    /// Angriff auf das Dorf: die Armee verteidigt sofort, auch unter
    /// <see cref="RaidMinSoldiers"/>.</summary>
    public int HomeDefenseRadius { get; init; }

    /// <summary>Greift die KI von selbst an (Angriffswellen)? <see cref="Defense"/>:
    /// nein — ihre Soldaten verlassen das Dorf nur, um Eindringlinge im
    /// <see cref="HomeDefenseRadius"/> zu schlagen.</summary>
    public bool Raids { get; init; } = true;

    /// <summary>Die Armee kämpft und marschiert in Aufstellung, geführt vom
    /// <see cref="ArmyCommander"/> (Defense und Sparta). Aus: die alten Wellen
    /// (jeder Soldat läuft einzeln aufs Ziel).</summary>
    public bool FormationTactics { get; init; }

    /// <summary>Nachschub: läuft eine Welle, stoßen neue Soldaten (über der Heimwache) zu ihr, statt am
    /// Sammelpunkt auf die nächste Welle zu warten (This is Sparta, <see cref="ArmyCommander.ReinforceMin"/>).</summary>
    public bool Reinforce { get; init; }

    /// <summary>Wirtschaftsziele: die Welle zieht zu Gebäuden, an denen feindliche Dorfbewohner gesehen
    /// wurden, statt zum nächsten (This is Sparta, <see cref="ArmyCommander.WorkBonus"/>).</summary>
    public bool EconomyTargets { get; init; }

    /// <summary>Gezielte Erkundung: ohne bekanntes Ziel späht schon der erste Soldat, und zwar in Richtung
    /// des gegenüberliegenden Startplatzes statt zur nächsten Nebelkachel (This is Sparta).</summary>
    public bool AimedScouting { get; init; }

    /// <summary>Kräftevergleich: trifft die Welle auf eine klar stärkere Abwehr
    /// (<see cref="ArmyCommander.OutmatchedRatio"/>), weicht sie aus und meidet das Ziel eine Weile
    /// (This is Sparta).</summary>
    public bool ForceCheck { get; init; }

    /// <summary>Kampfvolk (This is Sparta, Nutzer 2026-11-27: „sparta ist eine Kampf Folk“, „Sparta entwickelt
    /// sich langsamer .. dafür sind sie "Agresiver"“): in der Dunklen Zeit baut die KI die Kaserne vor Farm
    /// und Lagern und spart das Holz dafür; ab <see cref="EconomyAi.WarriorVillagerFloor"/> Dorfbewohnern hat
    /// die Kaserne Vorrang vor dem Stadtzentrum, solange die Armee unter Wellenstärke liegt; die Sammler gehen mehr auf
    /// Nahrung, kaum auf Gold.</summary>
    public bool WarriorPeople { get; init; }

    /// <summary>Belagerung durchhalten (This is Sparta, Nutzer 2026-12-23: „mach Sparta stärker“): einzelne Verteidiger
    /// halten nicht mehr die ganze Welle vom Gebäude ab (<see cref="ArmyCommander.SiegeDefenders"/>), und ab
    /// <see cref="ArmyCommander.TownCenterWave"/> Soldaten zieht sie direkt zum Dorfzentrum.</summary>
    public bool SiegeFocus { get; init; }

    /// <summary>Anteil der Bogenschützen an der Armee in Prozent (Schießstand,
    /// ab der Feudalzeit). 0: wie bisher nur Milizen, solange eine Kaserne steht.</summary>
    public int ArcherPercent { get; init; }

    /// <summary>Anteil der Reiter (Späher aus dem Stall, ab der Feudalzeit) an der
    /// Armee in Prozent. Größer 0: die KI baut einen Stall.</summary>
    public int CavalryPercent { get; init; }

    /// <summary>Anteil der Belagerungsgeräte (Katapult aus der Belagerungswerkstatt,
    /// ab der Ritterzeit) an der Armee in Prozent (F15). Größer 0: die KI baut eine
    /// Werkstatt — ohne Geräte kommt eine Wellenarmee gegen Türme und Mauern kaum
    /// durch (gemessen 2026-11-07: Sparta bricht Defense in 30 min nicht).</summary>
    public int SiegePercent { get; init; }

    /// <summary>So viele Wachtürme baut die KI ab der Feudalzeit am Dorf.</summary>
    public int TowerCount { get; init; }

    /// <summary>So viele Mönche hält die KI ab der Ritterzeit (F16): sie baut dafür ein Kloster, holt
    /// Reliquien und lässt die Mönche die Armee begleiten (<see cref="MonkCommander"/>). Sie zählen nicht
    /// zum <see cref="SoldierTarget"/>. 0: kein Kloster.</summary>
    public int MonkTarget { get; init; }

    /// <summary>So viele Soldaten müssen im Feld stehen, bevor die KI ins nächste Zeitalter
    /// aufsteigt (dazu eine fertige Kaserne). Bis 2026-11-07 war das
    /// <see cref="RaidMinSoldiers"/> - Defense greift nie an und käme so nie aus der Dunklen Zeit.</summary>
    public int AgeUpArmy { get; init; } = 5;

    /// <summary>Höchstens so viele Dorfbewohner (lebende plus eingereihte); 0: keine Grenze. Bugliste
    /// 2026-12-20: die KI füllte sonst die ganze Bevölkerung mit Dorfbewohnern, und nur „This is Sparta“
    /// darf so stark sein.</summary>
    public int MaxVillagers { get; init; }

    /// <summary>Frühestens ab dieser Spielminute steigt die KI in die Feudalzeit auf; 0: sofort.</summary>
    public int FeudalMinute { get; init; }

    /// <summary>Frühestens ab dieser Spielminute in die Ritterzeit; 0: sofort.</summary>
    public int CastleMinute { get; init; }

    /// <summary>Frühestens ab dieser Spielminute in die Imperialzeit; 0: sofort.</summary>
    public int ImperialMinute { get; init; }

    /// <summary>Spielsekunde, ab der der Aufstieg in <paramref name="next"/> erlaubt ist: Feudal
    /// FeudalMinute * 60, Castle CastleMinute * 60, Imperial ImperialMinute * 60, sonst 0.</summary>
    public int EarliestAgeUpSeconds(AoE.Core.Economy.Age next) => next switch
    {
        AoE.Core.Economy.Age.Feudal => FeudalMinute * 60,
        AoE.Core.Economy.Age.Castle => CastleMinute * 60,
        AoE.Core.Economy.Age.Imperial => ImperialMinute * 60,
        _ => 0,
    };

    // -------------------------------------------------------------------
    // Die drei Stufen des Menüs, dazu das Testprofil.
    // -------------------------------------------------------------------

    /// <summary>Defense: greift nie an; viele Bogenschützen, zwei Wachtürme, die
    /// Armee wartet in Aufstellung vor dem Dorf und schlägt Eindringlinge zurück.</summary>
    public static AiProfile Defense { get; } = new()
    {
        HouseHeadroom     = 3,
        SoldierTarget     = 8,    // Nutzer 2026-12-28: Normal soll Defense in 80 % der Partien schlagen (bis dahin 12)
        RaidMinSoldiers   = int.MaxValue,   // greift nie an (Raids = false)
        AgeUpArmy         = 6,
        HomeGuard         = 0,
        RaidCooldownSeconds = 8,
        DefenseMax        = 5,
        HomeDefenseRadius = 14,
        Raids             = false,
        FormationTactics  = true,
        ArcherPercent     = 40,
        CavalryPercent    = 0,
        TowerCount        = 2,
        MonkTarget        = 2,
        MaxVillagers      = 40,
        FeudalMinute      = 14,
        CastleMinute      = 38,
        ImperialMinute    = 50,
    };

    /// <summary>Normal: ausbalanciert — Angriffswellen wie bisher (die Default-KI).</summary>
    public static AiProfile Standard { get; } = new()
    {
        HouseHeadroom     = 3,
        SoldierTarget     = 8,
        RaidMinSoldiers   = 5,
        HomeGuard         = 1,
        RaidCooldownSeconds = 120,   // Nutzer 2026-12-28: Normal etwas schwächer, Luft zwischen den Wellen
        DefenseMax        = 4,
        HomeDefenseRadius = 10,
        MonkTarget        = 2,
        MaxVillagers      = 50,
        FeudalMinute      = 12,
        CastleMinute      = 34,   // ab da zielt Normal aufs Dorfzentrum; mit 22 fiel Sparta zu oft (Nutzer 2026-12-28: Sparta gewinnt 90 %)
        ImperialMinute    = 46,
    };

    /// <summary>This is Sparta: große gemischte Armee (25 % Nahkampf, 35 % Bogen,
    /// 25 % Reiter, 15 % Belagerung — F15), Angriff in Aufstellung, Reiter im
    /// Schwall. Die Geräte gehören zur Welle: erst mit ihnen bricht die Welle
    /// bewachte Dörfer. Seit 2026-11-27 die erste Welle schon ab 6 Soldaten (in der
    /// Dunklen Zeit: Milizen), Heimwache 1, Soll 30, dazu Nachschub, Wirtschaftsziele,
    /// gezielte Erkundung und Kräftevergleich (gemessen auf je 32 festen Karten,
    /// tools/ai-pruefung stufen … seed: Druck auf Defense 119 → 299 s, auf Normal
    /// 111 → 226 s, erster Angriff 23 → 17 min). Danach Kampfvolk und erste Welle ab 4
    /// (Nutzer: „bei this is sparta kann der erste angriff bereits in unter 10min statt
    /// finden“): erste Welle im Median nach 7 statt 17 min, erster Angriff im feindlichen
    /// Gebiet im Median nach 9–10 statt 18 min, Feudalzeit 23 statt 19 min.</summary>
    public static AiProfile Sparta { get; } = new()
    {
        HouseHeadroom     = 5,
        SoldierTarget     = 30,
        FullStoreSoldiers = 50,
        RaidMinSoldiers   = 4,   // Kampfvolk: die erste Welle überfällt den Gegner in der Dunklen Zeit
        AgeUpArmy         = 6,
        HomeGuard         = 1,   // das Dorf bleibt nie leer; bei Gefahr ruft HomeRecall die Welle
        RaidCooldownSeconds = 10,
        DefenseMax        = 6,
        HomeDefenseRadius = 14,
        FormationTactics  = true,
        ArcherPercent     = 35,
        CavalryPercent    = 25,
        SiegePercent      = 15,
        Reinforce         = true,
        EconomyTargets    = true,
        AimedScouting     = true,
        ForceCheck        = true,
        WarriorPeople     = true,
        SiegeFocus        = true,
        MonkTarget        = 3,
        MaxVillagers      = 100,
    };

    /// <summary>
    /// Testprofil (tools/ai-pruefung): sehr aggressive, schnelle Wellen,
    /// damit auf der halben Testkarte innerhalb kurzer Echtzeit ein
    /// Dorfzentrum fällt und ein eindeutiger Sieg feststeht. Nur andere
    /// Zahlen, kein zweites Regelwerk.
    /// </summary>
    public static AiProfile Aggressive { get; } = new()
    {
        HouseHeadroom     = 2,
        SoldierTarget     = 14,
        RaidMinSoldiers   = 4,
        AgeUpArmy         = 4,
        HomeGuard         = 1,
        RaidCooldownSeconds = 3,
        DefenseMax        = 4,
        HomeDefenseRadius = 12,
    };

    /// <summary>Zahl der Stufen im Menü (0 Defense, 1 Normal, 2 This is Sparta).</summary>
    public const int LevelCount = 3;

    /// <summary>
    /// Das Profil der Menüstufe <paramref name="level"/>: 0 <see cref="Defense"/>,
    /// 1 <see cref="Standard"/>, ab 2 <see cref="Sparta"/> — ältere Einstellungen und
    /// Spielstände kannten noch 3 (Extrem), das wird ebenfalls Sparta. Alles darunter
    /// (ungültig) wird <see cref="Standard"/>.
    /// </summary>
    public static AiProfile ForLevel(int level) => level switch
    {
        0 => Defense,
        1 => Standard,
        >= 2 => Sparta,
        _ => Standard,
    };

    /// <summary>Die Menüstufe eines Profils, rückwärts zu <see cref="ForLevel"/>:
    /// Defense 0, Sparta 2, jedes andere 1.</summary>
    public static int LevelOf(AiProfile profile)
        => ReferenceEquals(profile, Defense) ? 0
         : ReferenceEquals(profile, Sparta) ? 2
         : 1;
}
