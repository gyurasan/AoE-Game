using AoE.Core.Entities;

namespace AoE.Core.Economy;

/// <summary>
/// Die Forschungen (P2, F14, F16): neunzehn aus AoE II, jede in ihrem Gebäude, dazu drei im Kloster. Die Reihenfolge ist die
/// der Tasten in der Leiste.
/// </summary>
public enum Tech
{
    /// <summary>Webstuhl im Stadtzentrum: Dorfbewohner halten mehr aus.</summary>
    Loom,

    /// <summary>Pferdekummet in der Mühle: neue Felder tragen mehr.</summary>
    HorseCollar,

    /// <summary>Doppelaxt im Holzfällerlager: Holz schneller.</summary>
    DoubleBitAxe,

    /// <summary>Goldbergbau im Bergbaulager: Gold schneller.</summary>
    GoldMining,

    /// <summary>Schmiedekunst in der Schmiede: Infanterie und Reiter schlagen härter.</summary>
    Forging,

    /// <summary>Befiederte Pfeile in der Schmiede: Bogenschützen schießen härter und weiter.</summary>
    Fletching,

    /// <summary>Schuppenpanzer in der Schmiede: Infanterie hält mehr aus.</summary>
    ScaleMailArmor,

    /// <summary>Maurerkunst in der Universität: Gebäude halten mehr aus.</summary>
    Masonry,

    /// <summary>Krieger in der Kaserne: erste Stufe der Miliz-Linie (F14, <see cref="UnitLine"/>).</summary>
    ManAtArms,

    /// <summary>Schwertkämpfer in der Kaserne: zweite Stufe, nach dem Krieger.</summary>
    Swordsman,

    /// <summary>Langschwertkämpfer in der Kaserne: dritte Stufe, nach dem Schwertkämpfer.</summary>
    LongSwordsman,

    /// <summary>Armbrustschütze im Schießstand: zweite Stufe der Bogenschützen (F14, <see cref="UnitLine"/>).</summary>
    Crossbowman,

    /// <summary>Elite-Plänkler im Schießstand: zweite Stufe der Plänkler.</summary>
    EliteSkirmisher,

    /// <summary>Schwerer Armbrustschütze im Schießstand: nach dem Armbrustschützen (F14).</summary>
    HeavyCrossbowman,

    /// <summary>Pikenier in der Kaserne: erste Stufe der Speerkämpfer (F14, <see cref="UnitLine"/>).</summary>
    Pikeman,

    /// <summary>Hellebardier in der Kaserne: nach dem Pikenier.</summary>
    Halberdier,

    /// <summary>Leichte Kavallerie im Stall: Stufe der Späher (F14).</summary>
    LightCavalry,

    /// <summary>Kavalier im Stall: erste Stufe der Ritter (F14).</summary>
    Cavalier,

    /// <summary>Paladin im Stall: nach dem Kavalier.</summary>
    Paladin,

    /// <summary>Glaube im Kloster (F16): eigene Einheiten sind schwerer zu bekehren.</summary>
    Faith,

    /// <summary>Heilkunde im Kloster (F16): Mönche heilen schneller.</summary>
    HerbalMedicine,

    /// <summary>Heiligkeit im Kloster (F16): Mönche halten mehr aus.</summary>
    Sanctity,

    /// <summary>Baukunst in der Universität (F17): nach der Maurerkunst, Gebäude halten noch mehr aus.</summary>
    Architecture,

    /// <summary>Tretkran in der Universität (F17): Dorfbewohner bauen schneller.</summary>
    TreadmillCrane,

    /// <summary>Chemie in der Universität (F17): Schützen und schießende Gebäude treffen härter.</summary>
    Chemistry,

    /// <summary>Belagerungsingenieure in der Universität (F17): Belagerungsgeräte schießen weiter, härter gegen Gebäude.</summary>
    SiegeEngineers,

    /// <summary>Wehrpflicht in der Burg (F17): Soldaten sind schneller ausgebildet.</summary>
    Conscription
}

/// <summary>
/// Regeln der Forschungen nach AoE II. Alle Werte stehen in dieser Tabelle:
///
///   Tech            Gebäude      ab Zeitalter  Kosten                 Sekunden  Name
///   Loom            TownCenter   Dark          50 Gold                   25     Webstuhl
///   HorseCollar     Mill         Feudal        75 Nahrung, 75 Holz       20     Pferdekummet
///   DoubleBitAxe    LumberCamp   Feudal        100 Nahrung, 50 Holz      25     Doppelaxt
///   GoldMining      MiningCamp   Feudal        100 Nahrung, 75 Holz      30     Goldbergbau
///   Forging         Blacksmith   Feudal        150 Nahrung               50     Schmiedekunst
///   Fletching       Blacksmith   Feudal        100 Nahrung, 50 Gold      30     Befiederte Pfeile
///   ScaleMailArmor  Blacksmith   Feudal        100 Nahrung               40     Schuppenpanzer
///   Masonry         University   Castle        175 Holz, 150 Stein       50     Maurerkunst
///   ManAtArms       Barracks     Feudal        100 Nahrung, 40 Gold      40     Krieger
///   Swordsman       Barracks     Castle        200 Nahrung, 65 Gold      45     Schwertkämpfer
///   LongSwordsman   Barracks     Imperial      300 Nahrung, 100 Gold     75     Langschwertkämpfer
///   Crossbowman     ArcheryRange Castle        175 Nahrung, 100 Gold     35     Armbrustschütze
///   EliteSkirmisher ArcheryRange Castle        230 Holz, 130 Gold        50     Elite-Plänkler
///   HeavyCrossbowman ArcheryRange Imperial     450 Nahrung, 350 Gold     50     Schwerer Armbrustschütze
///   Pikeman         Barracks     Castle        160 Nahrung, 90 Gold      35     Pikenier
///   Halberdier      Barracks     Imperial      300 Nahrung, 600 Gold     50     Hellebardier
///   LightCavalry    Stable       Castle        150 Nahrung, 50 Gold      45     Leichte Kavallerie
///   Cavalier        Stable       Imperial      300 Nahrung, 300 Gold     80     Kavalier
///   Paladin         Stable       Imperial      1300 Nahrung, 750 Gold   170     Paladin
///   Faith           Monastery    Castle        300 Nahrung, 250 Gold     60     Glaube
///   HerbalMedicine  Monastery    Castle        150 Gold                  35     Heilkunde
///   Sanctity        Monastery    Castle        120 Gold                  60     Heiligkeit
///   Architecture    University   Imperial      300 Nahrung, 200 Holz     70     Baukunst
///   TreadmillCrane  University   Castle        300 Nahrung, 200 Holz     50     Tretkran
///   Chemistry       University   Imperial      300 Nahrung, 200 Gold    100     Chemie
///   SiegeEngineers  University   Imperial      500 Nahrung, 600 Holz     45     Belagerungsingenieure
///   Conscription    Castle       Imperial      150 Nahrung, 150 Gold     60     Wehrpflicht
///
/// Nahrung ist Resource.Food, Holz Resource.Wood, Gold Resource.Gold, Stein Resource.Stone.
/// Jede Methode wirft für einen Wert, der nicht in der Aufzählung steht,
/// ArgumentOutOfRangeException.
/// </summary>
public static class TechRules
{
    /// <summary>
    /// Kosten nach der Tabelle, bei jedem Aufruf ein neues Wörterbuch - nur die genannten
    /// Rohstoffe sind Schlüssel.
    /// </summary>
    public static Dictionary<Resource, int> CostOf(Tech tech) => tech switch
    {
        Tech.Loom => new Dictionary<Resource, int> { [Resource.Gold] = 50 },
        Tech.HorseCollar => new Dictionary<Resource, int> { [Resource.Food] = 75, [Resource.Wood] = 75 },
        Tech.DoubleBitAxe => new Dictionary<Resource, int> { [Resource.Food] = 100, [Resource.Wood] = 50 },
        Tech.GoldMining => new Dictionary<Resource, int> { [Resource.Food] = 100, [Resource.Wood] = 75 },
        Tech.Forging => new Dictionary<Resource, int> { [Resource.Food] = 150 },
        Tech.Fletching => new Dictionary<Resource, int> { [Resource.Food] = 100, [Resource.Gold] = 50 },
        Tech.ScaleMailArmor => new Dictionary<Resource, int> { [Resource.Food] = 100 },
        Tech.Masonry => new Dictionary<Resource, int> { [Resource.Wood] = 175, [Resource.Stone] = 150 },
        Tech.ManAtArms => new Dictionary<Resource, int> { [Resource.Food] = 100, [Resource.Gold] = 40 },
        Tech.Swordsman => new Dictionary<Resource, int> { [Resource.Food] = 200, [Resource.Gold] = 65 },
        Tech.LongSwordsman => new Dictionary<Resource, int> { [Resource.Food] = 300, [Resource.Gold] = 100 },
        Tech.Crossbowman => new Dictionary<Resource, int> { [Resource.Food] = 175, [Resource.Gold] = 100 },
        Tech.EliteSkirmisher => new Dictionary<Resource, int> { [Resource.Wood] = 230, [Resource.Gold] = 130 },
        Tech.HeavyCrossbowman => new Dictionary<Resource, int> { [Resource.Food] = 450, [Resource.Gold] = 350 },
        Tech.Pikeman => new Dictionary<Resource, int> { [Resource.Food] = 160, [Resource.Gold] = 90 },
        Tech.Halberdier => new Dictionary<Resource, int> { [Resource.Food] = 300, [Resource.Gold] = 600 },
        Tech.LightCavalry => new Dictionary<Resource, int> { [Resource.Food] = 150, [Resource.Gold] = 50 },
        Tech.Cavalier => new Dictionary<Resource, int> { [Resource.Food] = 300, [Resource.Gold] = 300 },
        Tech.Paladin => new Dictionary<Resource, int> { [Resource.Food] = 1300, [Resource.Gold] = 750 },
        Tech.Faith => new Dictionary<Resource, int> { [Resource.Food] = 300, [Resource.Gold] = 250 },
        Tech.HerbalMedicine => new Dictionary<Resource, int> { [Resource.Gold] = 150 },
        Tech.Sanctity => new Dictionary<Resource, int> { [Resource.Gold] = 120 },
        Tech.Architecture => new Dictionary<Resource, int> { [Resource.Food] = 300, [Resource.Wood] = 200 },
        Tech.TreadmillCrane => new Dictionary<Resource, int> { [Resource.Food] = 300, [Resource.Wood] = 200 },
        Tech.Chemistry => new Dictionary<Resource, int> { [Resource.Food] = 300, [Resource.Gold] = 200 },
        Tech.SiegeEngineers => new Dictionary<Resource, int> { [Resource.Food] = 500, [Resource.Wood] = 600 },
        Tech.Conscription => new Dictionary<Resource, int> { [Resource.Food] = 150, [Resource.Gold] = 150 },
        _ => throw new ArgumentOutOfRangeException(nameof(tech), tech, "Unbekannte Forschung.")
    };

    /// <summary>Forschungsdauer in Sekunden nach der Tabelle.</summary>
    public static float SecondsOf(Tech tech) => tech switch
    {
        Tech.Loom => 25f,
        Tech.HorseCollar => 20f,
        Tech.DoubleBitAxe => 25f,
        Tech.GoldMining => 30f,
        Tech.Forging => 50f,
        Tech.Fletching => 30f,
        Tech.ScaleMailArmor => 40f,
        Tech.Masonry => 50f,
        Tech.ManAtArms => 40f,
        Tech.Swordsman => 45f,
        Tech.LongSwordsman => 75f,
        Tech.Crossbowman => 35f,
        Tech.EliteSkirmisher => 50f,
        Tech.HeavyCrossbowman => 50f,
        Tech.Pikeman => 35f,
        Tech.Halberdier => 50f,
        Tech.LightCavalry => 45f,
        Tech.Cavalier => 80f,
        Tech.Paladin => 170f,
        Tech.Faith => 60f,
        Tech.HerbalMedicine => 35f,
        Tech.Sanctity => 60f,
        Tech.Architecture => 70f,
        Tech.TreadmillCrane => 50f,
        Tech.Chemistry => 100f,
        Tech.SiegeEngineers => 45f,
        Tech.Conscription => 60f,
        _ => throw new ArgumentOutOfRangeException(nameof(tech), tech, "Unbekannte Forschung.")
    };

    /// <summary>Das Gebäude, in dem geforscht wird, nach der Tabelle.</summary>
    public static BuildingType BuildingOf(Tech tech) => tech switch
    {
        Tech.Loom => BuildingType.TownCenter,
        Tech.HorseCollar => BuildingType.Mill,
        Tech.DoubleBitAxe => BuildingType.LumberCamp,
        Tech.GoldMining => BuildingType.MiningCamp,
        Tech.Forging or Tech.Fletching or Tech.ScaleMailArmor => BuildingType.Blacksmith,
        Tech.Masonry => BuildingType.University,
        Tech.Architecture or Tech.TreadmillCrane or Tech.Chemistry or Tech.SiegeEngineers => BuildingType.University,
        Tech.Conscription => BuildingType.Castle,
        Tech.ManAtArms or Tech.Swordsman or Tech.LongSwordsman
            or Tech.Pikeman or Tech.Halberdier => BuildingType.Barracks,
        Tech.Crossbowman or Tech.EliteSkirmisher or Tech.HeavyCrossbowman => BuildingType.ArcheryRange,
        Tech.LightCavalry or Tech.Cavalier or Tech.Paladin => BuildingType.Stable,
        Tech.Faith or Tech.HerbalMedicine or Tech.Sanctity => BuildingType.Monastery,
        _ => throw new ArgumentOutOfRangeException(nameof(tech), tech, "Unbekannte Forschung.")
    };

    /// <summary>Das Zeitalter, ab dem geforscht werden darf, nach der Tabelle.</summary>
    public static Age RequiredAgeOf(Tech tech) => tech switch
    {
        Tech.Loom => Age.Dark,
        Tech.HorseCollar or Tech.DoubleBitAxe or Tech.GoldMining
            or Tech.Forging or Tech.Fletching or Tech.ScaleMailArmor => Age.Feudal,
        Tech.Masonry => Age.Castle,
        Tech.TreadmillCrane => Age.Castle,
        Tech.Architecture or Tech.Chemistry or Tech.SiegeEngineers or Tech.Conscription => Age.Imperial,
        Tech.ManAtArms => Age.Feudal,
        Tech.Swordsman => Age.Castle,
        Tech.LongSwordsman => Age.Imperial,
        Tech.Crossbowman or Tech.EliteSkirmisher or Tech.Pikeman or Tech.LightCavalry => Age.Castle,
        Tech.HeavyCrossbowman or Tech.Halberdier or Tech.Cavalier or Tech.Paladin => Age.Imperial,
        Tech.Faith or Tech.HerbalMedicine or Tech.Sanctity => Age.Castle,
        _ => throw new ArgumentOutOfRangeException(nameof(tech), tech, "Unbekannte Forschung.")
    };

    /// <summary>Der Anzeigename nach der Tabelle.</summary>
    public static string NameOf(Tech tech) => tech switch
    {
        Tech.Loom => "Webstuhl",
        Tech.HorseCollar => "Pferdekummet",
        Tech.DoubleBitAxe => "Doppelaxt",
        Tech.GoldMining => "Goldbergbau",
        Tech.Forging => "Schmiedekunst",
        Tech.Fletching => "Befiederte Pfeile",
        Tech.ScaleMailArmor => "Schuppenpanzer",
        Tech.Masonry => "Maurerkunst",
        Tech.ManAtArms => "Krieger",
        Tech.Swordsman => "Schwertkämpfer",
        Tech.LongSwordsman => "Langschwertkämpfer",
        Tech.Crossbowman => "Armbrustschütze",
        Tech.EliteSkirmisher => "Elite-Plänkler",
        Tech.HeavyCrossbowman => "Schwerer Armbrustschütze",
        Tech.Pikeman => "Pikenier",
        Tech.Halberdier => "Hellebardier",
        Tech.LightCavalry => "Leichte Kavallerie",
        Tech.Cavalier => "Kavalier",
        Tech.Paladin => "Paladin",
        Tech.Faith => "Glaube",
        Tech.HerbalMedicine => "Heilkunde",
        Tech.Sanctity => "Heiligkeit",
        Tech.Architecture => "Baukunst",
        Tech.TreadmillCrane => "Tretkran",
        Tech.Chemistry => "Chemie",
        Tech.SiegeEngineers => "Belagerungsingenieure",
        Tech.Conscription => "Wehrpflicht",
        _ => throw new ArgumentOutOfRangeException(nameof(tech), tech, "Unbekannte Forschung.")
    };

    /// <summary>
    /// Die Wirkung in einer Zeile für die Leiste, genau so:
    ///
    ///   Loom            "Dorfbewohner +15 LP, Rüstung +1"
    ///   HorseCollar     "neue Felder +75 Nahrung"
    ///   DoubleBitAxe    "Holz 20 % schneller"
    ///   GoldMining      "Gold 15 % schneller"
    ///   Forging         "Infanterie und Reiter Angriff +1"
    ///   Fletching       "Bogenschützen Angriff +1, Reichweite +1"
    ///   ScaleMailArmor  "Infanterie Rüstung +1"
    ///   Masonry         "Gebäude +10 % LP, Rüstung +1"
    ///   ManAtArms       "Miliz wird Krieger: +5 LP, Angriff +2, Rüstung +1"
    ///   Swordsman       "Krieger werden Schwertkämpfer: +10 LP, Angriff +3, Rüstung +1"
    ///   LongSwordsman   "Schwertkämpfer werden Langschwertkämpfer: +5 LP, Angriff +2, Rüstung +1"
    ///   Crossbowman     "Bogenschützen werden Armbrustschützen: +10 LP, Angriff +1, Reichweite +1, Rüstung +1"
    ///   EliteSkirmisher "Plänkler werden Elite-Plänkler: +10 LP, Angriff +1, Reichweite +1, Rüstung +1"
    ///   HeavyCrossbowman "Armbrustschützen werden Schwere Armbrustschützen: +10 LP, Angriff +1, Rüstung +1"
    ///   Pikeman         "Speerkämpfer werden Pikeniere: +10 LP, Angriff +1, gegen Reiter +7, Rüstung +1"
    ///   Halberdier      "Pikeniere werden Hellebardiere: +5 LP, Angriff +2, gegen Reiter +4, Rüstung +1"
    ///   LightCavalry    "Späher werden Leichte Kavallerie: +15 LP, Angriff +4, Rüstung +1"
    ///   Cavalier        "Ritter werden Kavaliere: +20 LP, Angriff +2, Rüstung +1"
    ///   Paladin         "Kavaliere werden Paladine: +40 LP, Angriff +2, Rüstung +1, gegen Pfeile +2"
    ///   Faith           "eigene Einheiten 50 % schwerer zu bekehren"
    ///   HerbalMedicine  "Mönche heilen doppelt so schnell"
    ///   Sanctity        "Mönche +15 LP"
    ///   Architecture    "Gebäude +10 % LP, Rüstung +1"
    ///   TreadmillCrane  "Dorfbewohner bauen 20 % schneller"
    ///   Chemistry       "Schützen Angriff +1, schießende Gebäude Angriff +2"
    ///   SiegeEngineers  "Katapult und Tribok Reichweite +1, Belagerung gegen Gebäude +20 %"
    ///   Conscription    "Soldaten 33 % schneller ausgebildet"
    /// </summary>
    public static string EffectOf(Tech tech) => tech switch
    {
        Tech.Loom => "Dorfbewohner +15 LP, Rüstung +1",
        Tech.HorseCollar => "neue Felder +75 Nahrung",
        Tech.DoubleBitAxe => "Holz 20 % schneller",
        Tech.GoldMining => "Gold 15 % schneller",
        Tech.Forging => "Infanterie und Reiter Angriff +1",
        Tech.Fletching => "Bogenschützen Angriff +1, Reichweite +1",
        Tech.ScaleMailArmor => "Infanterie Rüstung +1",
        Tech.Masonry => "Gebäude +10 % LP, Rüstung +1",
        Tech.ManAtArms => "Miliz wird Krieger: +5 LP, Angriff +2, Rüstung +1",
        Tech.Swordsman => "Krieger werden Schwertkämpfer: +10 LP, Angriff +3, Rüstung +1",
        Tech.LongSwordsman => "Schwertkämpfer werden Langschwertkämpfer: +5 LP, Angriff +2, Rüstung +1",
        Tech.Crossbowman => "Bogenschützen werden Armbrustschützen: +10 LP, Angriff +1, Reichweite +1, Rüstung +1",
        Tech.EliteSkirmisher => "Plänkler werden Elite-Plänkler: +10 LP, Angriff +1, Reichweite +1, Rüstung +1",
        Tech.HeavyCrossbowman => "Armbrustschützen werden Schwere Armbrustschützen: +10 LP, Angriff +1, Rüstung +1",
        Tech.Pikeman => "Speerkämpfer werden Pikeniere: +10 LP, Angriff +1, gegen Reiter +7, Rüstung +1",
        Tech.Halberdier => "Pikeniere werden Hellebardiere: +5 LP, Angriff +2, gegen Reiter +4, Rüstung +1",
        Tech.LightCavalry => "Späher werden Leichte Kavallerie: +15 LP, Angriff +4, Rüstung +1",
        Tech.Cavalier => "Ritter werden Kavaliere: +20 LP, Angriff +2, Rüstung +1",
        Tech.Paladin => "Kavaliere werden Paladine: +40 LP, Angriff +2, Rüstung +1, gegen Pfeile +2",
        Tech.Faith => "eigene Einheiten 50 % schwerer zu bekehren",
        Tech.HerbalMedicine => "Mönche heilen doppelt so schnell",
        Tech.Sanctity => "Mönche +15 LP",
        Tech.Architecture => "Gebäude +10 % LP, Rüstung +1",
        Tech.TreadmillCrane => "Dorfbewohner bauen 20 % schneller",
        Tech.Chemistry => "Schützen Angriff +1, schießende Gebäude Angriff +2",
        Tech.SiegeEngineers => "Katapult und Tribok Reichweite +1, Belagerung gegen Gebäude +20 %",
        Tech.Conscription => "Soldaten 33 % schneller ausgebildet",
        _ => throw new ArgumentOutOfRangeException(nameof(tech), tech, "Unbekannte Forschung.")
    };

    /// <summary>
    /// Die Forschung, die vorher erforscht sein muss: Swordsman braucht ManAtArms, LongSwordsman
    /// braucht Swordsman, HeavyCrossbowman Crossbowman, Halberdier Pikeman und Paladin Cavalier (F14);
    /// Architecture braucht Masonry (F17);
    /// alle anderen null.
    /// </summary>
    public static Tech? PrerequisiteOf(Tech tech) => tech switch
    {
        Tech.Swordsman => Tech.ManAtArms,
        Tech.LongSwordsman => Tech.Swordsman,
        Tech.HeavyCrossbowman => Tech.Crossbowman,
        Tech.Halberdier => Tech.Pikeman,
        Tech.Paladin => Tech.Cavalier,
        Tech.Architecture => Tech.Masonry,
        _ when Enum.IsDefined(tech) => null,
        _ => throw new ArgumentOutOfRangeException(nameof(tech), tech, "Unbekannte Forschung.")
    };

    /// <summary>
    /// Die Forschungen, die im Gebäudetyp <paramref name="type"/> erforscht werden
    /// (<see cref="BuildingOf"/> gleich type), in der Reihenfolge der Aufzählung
    /// <see cref="Tech"/>; für Gebäude ohne Forschung eine leere Liste. Wirft nicht.
    /// </summary>
    public static IReadOnlyList<Tech> In(BuildingType type)
        => Enum.GetValues<Tech>().Where(t => BuildingOf(t) == type).ToList();
}

/// <summary>
/// Forschungsstand eines Spielers - reine Logik ohne MonoGame. Jede Forschung gibt es je
/// Spieler einmal: sie ist offen, läuft gerade in einem Gebäude (<see cref="IsPending"/>)
/// oder ist erforscht (<see cref="IsResearched"/>). Den Ablauf in einem Gebäude regelt
/// <see cref="ResearchSlot"/>.
/// </summary>
public sealed class TechProgress
{
    private readonly HashSet<Tech> _researched = new();
    private readonly HashSet<Tech> _pending = new();

    /// <summary>
    /// Zählt die Änderungen des Stands: jeder Aufruf von <see cref="Begin"/>,
    /// <see cref="Complete"/> und <see cref="Release"/>, der true zurückgibt, erhöht ihn um 1;
    /// zu Beginn 0. Die Leiste baut ihre Tasten neu, wenn er sich ändert.
    /// </summary>
    public int Version { get; private set; }

    /// <summary>true, wenn <paramref name="tech"/> erforscht ist.</summary>
    public bool IsResearched(Tech tech) => _researched.Contains(tech);

    /// <summary>true, solange <paramref name="tech"/> in einem Gebäude läuft.</summary>
    public bool IsPending(Tech tech) => _pending.Contains(tech);

    /// <summary>
    /// true, wenn <paramref name="tech"/> weder erforscht ist noch läuft und
    /// <paramref name="current"/> mindestens <see cref="TechRules.RequiredAgeOf"/> ist - und der
    /// Vorgänger (<see cref="TechRules.PrerequisiteOf"/>), falls es einen gibt, schon erforscht.
    /// </summary>
    public bool CanStart(Tech tech, Age current)
        => !IsResearched(tech) && !IsPending(tech) && current >= TechRules.RequiredAgeOf(tech)
           && (TechRules.PrerequisiteOf(tech) is not { } before || IsResearched(before));

    /// <summary>
    /// <paramref name="tech"/> läuft ab jetzt. false und keine Änderung, wenn sie schon
    /// erforscht ist oder schon läuft. Das Zeitalter prüft hier niemand - das tut
    /// <see cref="CanStart"/>.
    /// </summary>
    public bool Begin(Tech tech)
    {
        if (IsResearched(tech) || IsPending(tech))
            return false;
        _pending.Add(tech);
        Version++;
        return true;
    }

    /// <summary>
    /// Die laufende Forschung <paramref name="tech"/> ist fertig: sie läuft nicht mehr und ist
    /// erforscht. false und keine Änderung, wenn sie nicht läuft.
    /// </summary>
    public bool Complete(Tech tech)
    {
        if (!_pending.Remove(tech))
            return false;
        _researched.Add(tech);
        Version++;
        return true;
    }

    /// <summary>
    /// Die laufende Forschung <paramref name="tech"/> fällt weg, etwa weil ihr Gebäude zerstört
    /// ist: sie läuft nicht mehr und ist wieder offen. false und keine Änderung, wenn sie
    /// nicht läuft.
    /// </summary>
    public bool Release(Tech tech)
    {
        if (!_pending.Remove(tech))
            return false;
        Version++;
        return true;
    }

    /// <summary>
    /// Der Forschungsstand für einen Spielstand.
    /// VERTRAG: ein neuer <see cref="TechProgressState"/>: Researched sind die erforschten,
    /// Pending die laufenden Forschungen, je als neue Liste aufsteigend nach dem Wert der
    /// Aufzählung <see cref="Tech"/> sortiert; Version ist <see cref="Version"/>. Ändert nichts.
    /// </summary>
    public TechProgressState ToState()
        => new(_researched.OrderBy(t => t).ToList(), _pending.OrderBy(t => t).ToList(), Version);

    /// <summary>
    /// Ersetzt den ganzen Stand durch einen gespeicherten (Spielstand laden).
    /// VERTRAG: Erst prüfen, dann ändern - steht eine Forschung sowohl in state.Researched als
    /// auch in state.Pending, wirft die Methode eine <see cref="ArgumentException"/> und ändert
    /// nichts. Sonst: erforscht sind genau die Forschungen aus state.Researched, laufend genau die
    /// aus state.Pending (doppelte Einträge zählen einmal), <see cref="Version"/> wird
    /// state.Version.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="state"/> ist null.</exception>
    public void Restore(TechProgressState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        if (state.Researched.Intersect(state.Pending).Any())
            throw new ArgumentException("Eine Forschung ist gleichzeitig erforscht und laufend.");
        _researched.Clear();
        _researched.UnionWith(state.Researched);
        _pending.Clear();
        _pending.UnionWith(state.Pending);
        Version = state.Version;
    }
}

/// <summary>
/// Die Forschung in einem Gebäude - reine Logik ohne MonoGame. Ein Gebäude forscht
/// höchstens eine Forschung zur Zeit. Bezahlt wird beim Start; für den Spieler gilt die
/// Forschung erst, wenn ihre volle Dauer erforscht ist (<see cref="TechProgress.Complete"/>).
/// </summary>
public sealed class ResearchSlot
{
    private float _elapsed;   // bisherige Forschungszeit der laufenden Forschung

    /// <summary>Die laufende Forschung, sonst null.</summary>
    public Tech? Current { get; private set; }

    /// <summary>true, solange eine Forschung läuft.</summary>
    public bool IsBusy => Current != null;

    /// <summary>
    /// Anteil der bisherigen Forschungszeit an <see cref="TechRules.SecondsOf"/> der laufenden
    /// Forschung, von 0 bis höchstens 1. Ohne laufende Forschung 0.
    /// </summary>
    public float Progress => Current is { } tech
        ? Math.Min(1f, _elapsed / TechRules.SecondsOf(tech))
        : 0f;

    /// <summary>
    /// Beginnt <paramref name="tech"/> in diesem Gebäude.
    ///
    /// Gibt false zurück und ändert nichts - auch nicht am Guthaben -, wenn das Gebäude schon
    /// forscht (<see cref="IsBusy"/>), <paramref name="techs"/>.CanStart(tech, current) false
    /// ist oder <paramref name="pool"/> die Kosten (<see cref="TechRules.CostOf"/>) nicht hat.
    ///
    /// Sonst: die Kosten von pool abbuchen (pool.PayCost), techs.Begin(tech),
    /// <see cref="Current"/> wird tech, <see cref="Progress"/> 0; Rückgabe true.
    /// </summary>
    public bool TryStart(Tech tech, Age current, TechProgress techs, ResourcePool pool)
    {
        // Schon beschäftigt oder die Forschung geht gerade nicht: nichts ändern.
        if (IsBusy || !techs.CanStart(tech, current))
            return false;

        // Kosten abbuchen; reicht das Guthaben nicht, bleibt alles wie es ist.
        if (!pool.PayCost(TechRules.CostOf(tech)))
            return false;

        techs.Begin(tech);
        Current = tech;
        _elapsed = 0f;
        return true;
    }

    /// <summary>
    /// Forscht <paramref name="dt"/> Sekunden lang. Ohne laufende Forschung geschieht nichts,
    /// Rückgabe false.
    ///
    /// Erreicht die bisherige Forschungszeit <see cref="TechRules.SecondsOf"/> der laufenden
    /// Forschung, ist sie fertig: techs.Complete(sie), <paramref name="finished"/> ist sie,
    /// <see cref="Current"/> wird null, <see cref="Progress"/> 0, und die Rückgabe ist true -
    /// genau in diesem einen Aufruf. Überzählige Zeit verfällt. Sonst Rückgabe false;
    /// finished hat dann keine Bedeutung.
    /// </summary>
    public bool Update(float dt, TechProgress techs, out Tech finished)
    {
        finished = default;
        if (Current is not { } tech)
            return false;

        _elapsed += dt;
        if (_elapsed < TechRules.SecondsOf(tech))
            return false;

        // Die volle Dauer ist erreicht: die Forschung ist fertig.
        techs.Complete(tech);
        finished = tech;
        Current = null;
        _elapsed = 0f;
        return true;
    }

    /// <summary>
    /// Bricht die laufende Forschung ab, etwa wenn das Gebäude zerstört ist:
    /// techs.Release(sie), ihre vollen Kosten (<see cref="TechRules.CostOf"/>) gehen an
    /// <paramref name="pool"/> zurück (pool.Add je Rohstoff), <see cref="Current"/> wird null,
    /// <see cref="Progress"/> 0; Rückgabe true. Ohne laufende Forschung: false, nichts geändert.
    /// </summary>
    public bool Cancel(TechProgress techs, ResourcePool pool)
    {
        if (Current is not { } tech)
            return false;

        techs.Release(tech);
        foreach (var (resource, amount) in TechRules.CostOf(tech))
            pool.Add(resource, amount);
        Current = null;
        _elapsed = 0f;
        return true;
    }

    /// <summary>
    /// Der Stand des Gebäudes für einen Spielstand.
    /// VERTRAG: ein neuer <see cref="ResearchSlotState"/> mit <see cref="Current"/> und der
    /// bisherigen Forschungszeit (_elapsed) als Elapsed. Ändert nichts.
    /// </summary>
    public ResearchSlotState ToState() => new(Current, _elapsed);

    /// <summary>
    /// Übernimmt einen gespeicherten Stand (Spielstand laden).
    /// VERTRAG: <see cref="Current"/> wird state.Current; _elapsed wird state.Elapsed, aber 0, wenn
    /// state.Current null ist, und nie negativ. Bucht nichts ab und meldet nichts an
    /// <see cref="TechProgress"/> - der Forschungsstand des Spielers kommt mit
    /// <see cref="TechProgress.Restore"/> getrennt zurück.
    /// </summary>
    /// <exception cref="ArgumentNullException"><paramref name="state"/> ist null.</exception>
    public void Restore(ResearchSlotState state)
    {
        ArgumentNullException.ThrowIfNull(state);
        Current = state.Current;
        _elapsed = state.Current is null ? 0f : Math.Max(0f, state.Elapsed);
    }
}

/// <summary>Gespeicherter Stand eines <see cref="ResearchSlot"/> (Spielstand).</summary>
public sealed record ResearchSlotState(Tech? Current, float Elapsed);

/// <summary>Gespeicherter Forschungsstand eines Spielers (<see cref="TechProgress"/>, Spielstand).</summary>
public sealed record TechProgressState(List<Tech> Researched, List<Tech> Pending, int Version);

/// <summary>
/// Was eine Forschung bewirkt - reine Logik ohne MonoGame. Werte nach AoE II, vereinfacht
/// auf das, was das Spiel kennt: eine Rüstung (Stats.BaseArmor) statt Nah- und
/// Fernkampfrüstung. Das Spiel wendet eine fertige Forschung einmal auf alles an, was der
/// Spieler schon hat (<see cref="Apply"/>), und alle erforschten auf alles, was danach
/// entsteht (<see cref="ApplyAll"/>).
/// </summary>
public static class TechEffects
{
    /// <summary>Mehr Lebenspunkte je Dorfbewohner durch den Webstuhl.</summary>
    public const int LOOM_HP = 15;

    /// <summary>Mehr Nahrung je neuer Feldkachel durch das Pferdekummet.</summary>
    public const int HORSE_COLLAR_FOOD = 75;

    /// <summary>
    /// Wendet <paramref name="tech"/> einmal auf <paramref name="entity"/> an. Rückgabe true,
    /// wenn entity betroffen ist und sich geändert hat; sonst false, nichts geändert:
    ///
    /// - Loom, Dorfbewohner (Villager): Stats.HitPoints und CurrentHp je +LOOM_HP,
    ///   Stats.BaseArmor +1.
    /// - Forging, Infanterie und Reiter (Militia, SpearMan, Scout, Knight, CamelRider):
    ///   Stats.BaseAttack +1.
    /// - Fletching, Bogenschützen (Archer, Skirmisher, seit F17 auch Longbowman): Stats.BaseAttack +1, Stats.Range +1.
    ///   Seit F1 auch schießende Gebäude (BuildingEntity mit Stats.Range größer 0 —
    ///   Wachturm, Stadtzentrum, Burg): dieselben je +1. Häuser, Mauern und Werkstätten
    ///   (Range 0) bleiben unberührt.
    /// - ScaleMailArmor, Infanterie (Militia, SpearMan): Stats.BaseArmor +1.
    /// - Masonry, Gebäude (BuildingEntity): Stats.HitPoints um ein Zehntel mehr, ganzzahlig
    ///   (HitPoints / 10 dazu, also 400 auf 440), CurrentHp um denselben Zuwachs,
    ///   Stats.BaseArmor +1.
    /// - ManAtArms, Swordsman, LongSwordsman (F14), Miliz (Militia): Lebenspunkte und Angriff
    ///   +5/+2, +10/+3, +5/+2 (<see cref="UnitLine.StrengthenMilitia"/>).
    /// - Crossbowman (F14), Bogenschützen (Archer), und EliteSkirmisher, Plänkler (Skirmisher):
    ///   Lebenspunkte +10, Angriff, Reichweite und Sicht je +1; der Elite-Plänkler dazu Angriff gegen
    ///   Schützen und Rüstung gegen Pfeile je +1 (<see cref="UnitLine.StrengthenShooter"/>).
    ///   HeavyCrossbowman, Bogenschützen: Lebenspunkte +10, Angriff +1.
    /// - Pikeman, Halberdier (F14), Speerkämpfer (SpearMan): Lebenspunkte und Angriff +10/+1, +5/+2, der
    ///   Bonus gegen Reiter beim Pikenier +5 (<see cref="UnitLine.StrengthenSpearman"/>).
    /// - LightCavalry, Späher (Scout), und Cavalier, Paladin, Ritter (Knight): Lebenspunkte und Angriff
    ///   +15/+4, +20/+2, +40/+2 (<see cref="UnitLine.StrengthenRider"/>); der Paladin dazu Sicht und
    ///   Rüstung gegen Pfeile je +1.
    ///   Jede Stufe jeder dieser Linien bringt dazu Rüstung +1 (<see cref="UnitLine.ARMOR_PER_STAGE"/>).
    /// - Sanctity (F16), Mönche (Monk): Stats.HitPoints und CurrentHp je
    ///   +<see cref="AoE.Core.Combat.MonkRules.SANCTITY_HP"/>.
    /// - Architecture (F17), Gebäude (BuildingEntity): genau dasselbe wie Masonry, gerechnet von den
    ///   Lebenspunkten, die das Gebäude gerade hat (440 auf 484).
    /// - Chemistry (F17), Schützen (Archer, Skirmisher, Longbowman): Stats.BaseAttack +1; schießende Gebäude
    ///   (BuildingEntity mit Stats.Range größer 0): Stats.BaseAttack +2. Alles andere: false.
    /// - SiegeEngineers (F17), Belagerungsgeräte: Mangonel und Trebuchet Stats.Range +1. Ram, Mangonel und
    ///   Trebuchet treffen Gebäude um ein Fünftel härter, ganzzahlig: gesamt =
    ///   Stats.GetTotalAttack(UnitClass.Building); der Bonus gegen UnitClass.Building (gesamt minus
    ///   Stats.BaseAttack) wächst mit Stats.AddAttackBonus um gesamt / 5. Stats.BaseAttack bleibt.
    /// - TreadmillCrane und Conscription (F17) wirken auf keine Einheit und kein Gebäude (siehe
    ///   <see cref="BuildFactor"/> und <see cref="TrainingFactor"/>): false.
    /// - HorseCollar, DoubleBitAxe und GoldMining wirken auf keine Einheit und kein Gebäude
    ///   (siehe <see cref="FarmFood"/> und <see cref="GatherFactor"/>), Faith und HerbalMedicine
    ///   ebenso (siehe <see cref="AoE.Core.Combat.MonkRules"/> und <see cref="AoE.Core.Combat.HealRules.HpPerSecond"/>): false.
    /// </summary>
    public static bool Apply(Tech tech, UnitEntity entity)
    {
        switch (tech)
        {
            case Tech.Loom:
                // Webstuhl: nur Dorfbewohner werden stärker.
                if (entity is not Villager)
                    return false;
                entity.Stats.HitPoints += LOOM_HP;
                entity.CurrentHp += LOOM_HP;
                entity.Stats.BaseArmor += 1;
                return true;

            case Tech.Forging:
                // Schmiedekunst: Infanterie und Reiter schlagen härter.
                if (entity is not (Militia or SpearMan or Scout or Knight or CamelRider))
                    return false;
                entity.Stats.BaseAttack += 1;
                return true;

            case Tech.Fletching:
                // Befiederte Pfeile: Bogenschützen schießen härter und weiter -
                // seit F1 auch die schießenden Gebäude (Wachturm, Stadtzentrum,
                // Burg), Häuser und Mauern mit Range 0 bleiben unberührt.
                if (entity is not (Archer or Skirmisher or Longbowman)
                    && entity is not BuildingEntity { Stats.Range: > 0 })
                    return false;
                entity.Stats.BaseAttack += 1;
                entity.Stats.Range += 1;
                return true;

            case Tech.ScaleMailArmor:
                // Schuppenpanzer: nur Infanterie hält mehr aus.
                if (entity is not (Militia or SpearMan))
                    return false;
                entity.Stats.BaseArmor += 1;
                return true;

            case Tech.Architecture:
            case Tech.Masonry:
                // Baukunst und Maurerkunst: nur Gebäude werden stärker.
                if (entity is not BuildingEntity)
                    return false;
                int hpBonus = entity.Stats.HitPoints / 10;
                entity.Stats.HitPoints += hpBonus;
                entity.CurrentHp += hpBonus;
                entity.Stats.BaseArmor += 1;
                return true;

            // Miliz-Linie (F14): Werte nach AoE II - 45/6, 55/9, 60/11 Lebenspunkte/Angriff.
            case Tech.ManAtArms:
                return UnitLine.StrengthenMilitia(entity, 5, 2);

            case Tech.Swordsman:
                return UnitLine.StrengthenMilitia(entity, 10, 3);

            case Tech.LongSwordsman:
                return UnitLine.StrengthenMilitia(entity, 5, 2);

            // Schützen-Linien (F14): Armbrustschütze 40/5, Elite-Plänkler 40/3, Reichweite 5.
            case Tech.Crossbowman:
                return entity is Archer && UnitLine.StrengthenShooter(entity);

            case Tech.EliteSkirmisher:
                return entity is Skirmisher && UnitLine.StrengthenShooter(entity);

            // Schwerer Armbrustschütze 50/6: noch einmal +10 LP, Reichweite und Sicht bleiben.
            case Tech.HeavyCrossbowman:
                return entity is Archer && UnitLine.StrengthenShooter(entity, farther: false);

            // Speer-Linie (F14): 55/4 und 60/6. Gegen Reiter 23 und 27 statt 16 - so schlägt der gleich
            // weit entwickelte Reiter den Speer noch im Zweikampf (Nutzer 2026-10-18).
            case Tech.Pikeman:
                return UnitLine.StrengthenSpearman(entity, 10, 1, 5);

            case Tech.Halberdier:
                return UnitLine.StrengthenSpearman(entity, 5, 2, 0);

            // Reiter-Linien (F14): Leichte Kavallerie 60/7, Kavalier 140/14, Paladin 180/16.
            case Tech.LightCavalry:
                return entity is Scout && UnitLine.StrengthenRider(entity, 15, 4);

            case Tech.Cavalier:
                return entity is Knight && UnitLine.StrengthenRider(entity, 20, 2);

            case Tech.Paladin:
                if (entity is not Knight || !UnitLine.StrengthenRider(entity, 40, 2))
                    return false;
                entity.Stats.VisionRange += 1;
                entity.Stats.AddArmorBonus(UnitClass.Archer, 1);
                return true;

            case Tech.Chemistry:
                // Chemie: Schützen und schießende Gebäude treffen härter.
                if (entity is BuildingEntity { Stats.Range: > 0 })
                {
                    entity.Stats.BaseAttack += 2;
                    return true;
                }
                if (entity is Archer or Skirmisher or Longbowman)
                {
                    entity.Stats.BaseAttack += 1;
                    return true;
                }
                return false;

            case Tech.SiegeEngineers:
                // Belagerungsingenieure: Belagerungsgeräte schießen weiter, härter gegen Gebäude.
                if (entity is not (Ram or Mangonel or Trebuchet))
                    return false;
                int gesamt = entity.Stats.GetTotalAttack(UnitClass.Building);
                entity.Stats.AddAttackBonus(UnitClass.Building, gesamt - entity.Stats.BaseAttack + gesamt / 5);
                if (entity is not Ram)
                    entity.Stats.Range += 1;
                return true;

            case Tech.Sanctity:
                // Heiligkeit: nur Mönche halten mehr aus.
                if (entity is not Monk)
                    return false;
                entity.Stats.HitPoints += AoE.Core.Combat.MonkRules.SANCTITY_HP;
                entity.CurrentHp += AoE.Core.Combat.MonkRules.SANCTITY_HP;
                return true;

            default:
                // Pferdekummet, Doppelaxt und Goldbergbau wirken auf keine Einheit.
                return false;
        }
    }

    /// <summary>
    /// Ob <see cref="Apply"/> die Einheit <paramref name="unit"/> mit <paramref name="tech"/> stärker machte - ohne etwas
    /// zu ändern. Der Computergegner zählt damit, wie vielen Soldaten eine Forschung hilft.
    /// VERTRAG: Loom: Villager. Forging: Militia, SpearMan, Scout, Knight, CamelRider. Fletching: Archer, Skirmisher, Longbowman.
    /// ScaleMailArmor: Militia, SpearMan. ManAtArms, Swordsman, LongSwordsman: Militia. Crossbowman,
    /// HeavyCrossbowman: Archer. EliteSkirmisher: Skirmisher. Pikeman, Halberdier: SpearMan. LightCavalry: Scout.
    /// Cavalier, Paladin: Knight. Sanctity (F16): Monk. F17: Chemistry: Archer, Skirmisher, Longbowman.
    /// SiegeEngineers: Ram, Mangonel, Trebuchet. Alles andere: false.
    /// </summary>
    public static bool Affects(Tech tech, UnitEntity unit) => tech switch
    {
        Tech.Loom => unit is Villager,
        Tech.Forging => unit is Militia or SpearMan or Scout or Knight or CamelRider,
        Tech.Fletching or Tech.Chemistry => unit is Archer or Skirmisher or Longbowman,
        Tech.SiegeEngineers => unit is Ram or Mangonel or Trebuchet,
        Tech.ScaleMailArmor => unit is Militia or SpearMan,
        Tech.ManAtArms or Tech.Swordsman or Tech.LongSwordsman => unit is Militia,
        Tech.Crossbowman or Tech.HeavyCrossbowman => unit is Archer,
        Tech.EliteSkirmisher => unit is Skirmisher,
        Tech.Pikeman or Tech.Halberdier => unit is SpearMan,
        Tech.LightCavalry => unit is Scout,
        Tech.Cavalier or Tech.Paladin => unit is Knight,
        Tech.Sanctity => unit is Monk,
        _ => false
    };

    /// <summary>
    /// Wendet jede erforschte Forschung von <paramref name="techs"/> (IsResearched) einmal mit
    /// <see cref="Apply"/> auf <paramref name="entity"/> an, in der Reihenfolge der Aufzählung
    /// <see cref="Tech"/> - für Einheiten und Gebäude, die nach der Forschung entstehen.
    /// Laufende Forschungen zählen nicht. Rückgabe: wie oft Apply true war.
    /// </summary>
    public static int ApplyAll(TechProgress techs, UnitEntity entity)
    {
        int anzahl = 0;
        foreach (var tech in Enum.GetValues<Tech>())
        {
            if (techs.IsResearched(tech) && Apply(tech, entity))
                anzahl++;
        }
        return anzahl;
    }

    /// <summary>
    /// Faktor auf die Sammelrate (<see cref="GatherJob.RateOf"/>) eines Spielers: Holz 1,2
    /// mit erforschter DoubleBitAxe, Gold 1,15 mit erforschtem GoldMining, sonst 1.
    /// </summary>
    public static float GatherFactor(TechProgress techs, Resource resource)
    {
        if (resource == Resource.Wood && techs.IsResearched(Tech.DoubleBitAxe))
            return 1.2f;
        if (resource == Resource.Gold && techs.IsResearched(Tech.GoldMining))
            return 1.15f;
        return 1f;
    }

    /// <summary>
    /// Faktor auf die Bauzeit (F17): so viel schneller wächst eine Baustelle des Spielers.
    /// VERTRAG: 1.2f mit erforschtem TreadmillCrane, sonst 1f. Eine laufende Forschung zählt nicht.
    /// </summary>
    public static float BuildFactor(TechProgress techs)
        => techs.IsResearched(Tech.TreadmillCrane) ? 1.2f : 1f;

    /// <summary>
    /// Faktor auf die Ausbildung im Gebäude <paramref name="building"/> (F17): so viel schneller läuft sie.
    /// VERTRAG: 1.33f mit erforschter Conscription in Barracks, ArcheryRange, Stable und Castle; in jedem
    /// anderen Gebäude und ohne die Forschung 1f. Eine laufende Forschung zählt nicht.
    /// </summary>
    public static float TrainingFactor(TechProgress techs, BuildingType building)
        => techs.IsResearched(Tech.Conscription)
           && building is BuildingType.Barracks or BuildingType.ArcheryRange or BuildingType.Stable or BuildingType.Castle
            ? 1.33f
            : 1f;

    /// <summary>
    /// Vorrat einer neu angelegten Feldkachel: <paramref name="baseFood"/>, mit erforschtem
    /// HorseCollar baseFood + <see cref="HORSE_COLLAR_FOOD"/>.
    /// </summary>
    public static int FarmFood(TechProgress techs, int baseFood)
        => techs.IsResearched(Tech.HorseCollar) ? baseFood + HORSE_COLLAR_FOOD : baseFood;
}
