using AoE.Core.Entities;
using MarketPrices = AoE.Core.Economy.MarketPrices;
using Age = AoE.Core.Economy.Age;
using Tech = AoE.Core.Economy.Tech;
using TechEffects = AoE.Core.Economy.TechEffects;
using Season = AoE.Core.World.Season;

namespace AoE.Core.Ai;

/// <summary>
/// Lese-Zugang auf die Spielwelt für eine KI — der Spieler mit <see cref="Owner"/>
/// sieht die Karte aus seiner eigenen Sicht (Nebel, eigene Einheiten, Gebäude).
/// Reine Logik ohne MonoGame: das Spiel implementiert die Schnittstelle über eine
/// Bridge, Tests über ein Fake.
///
/// Alle Kachelkoordinaten sind Ganzzahl-Kacheln (0..Width/Height-1).
/// </summary>
public interface IWorldState
{
    int Owner { get; }
    int Width { get; }
    int Height { get; }

    /// <summary>Aktuelle Ressourcen des Spielers.</summary>
    ResourceVector Resources { get; }

    /// <summary>Das erreichte Zeitalter des Spielers.</summary>
    Age Age { get; }

    /// <summary>Das Jahr, in das der Aufstieg gerade läuft, sonst null.</summary>
    Age? AgeTarget { get; }

    /// <summary>Fortschritt des laufenden Aufstiegs zwischen 0 und 1.</summary>
    float AgeProgress { get; }

    /// <summary>Zahl der Einheiten, die der Spieler führt.</summary>
    int PopulationCount { get; }

    /// <summary>Besetzungsgrenze aus den fertigen Gebäuden.</summary>
    int PopulationCapacity { get; }

    /// <summary>Einheiten, die gerade im Stadtzentrum ausgebildet werden.</summary>
    int VillagerTrainingCount { get; }

    /// <summary>Das Stadtzentrum des Spielers, oder null.</summary>
    BuildingSnapshot? TownCenter { get; }

    /// <summary>Alle Einheiten des Spielers, ohne seine Mönche (<see cref="Monks"/>) und Schiffe.</summary>
    IReadOnlyList<UnitSnapshot> Units { get; }

    /// <summary>Die lebenden Mönche des Spielers an Land (F16).</summary>
    IReadOnlyList<MonkSnapshot> Monks => Array.Empty<MonkSnapshot>();

    /// <summary>Wo der Spieler Reliquien am Boden weiß (F16) - im Nebel, wo er sie zuletzt sah.</summary>
    IReadOnlyList<(int X, int Y)> KnownRelics => Array.Empty<(int X, int Y)>();

    /// <summary>Alle Gebäude des Spielers, Baustellen inklusive
    /// (erkennbar über <see cref="BuildingSnapshot.IsComplete"/>).</summary>
    IReadOnlyList<BuildingSnapshot> Buildings { get; }

    /// <summary>
    /// Ist die Kachel einmal gesehen („erforscht")? Nicht-erforschte Kacheln
    /// kann der Spieler nicht gezielt sammeln oder darauf bauen.
    /// </summary>
    bool IsExplored(int x, int y);

    /// <summary>
    /// Kann der Spieler hier ein Gebäude der Größe <paramref name="size"/>
    /// anlegen? (freie Fläche ohne eigene Einheiten, im Nebel „bekannt".)
    /// </summary>
    bool CanPlace(BuildingType type, int x, int y, int size);

    /// <summary>
    /// Kann eine Einheit auf der Kachel stehen — nach dem Wissen des Spielers? Außerhalb
    /// der Karte false; Wasser, Bäume, Felsen und Gebäude (auch eigene) false; eine noch
    /// nie gesehene Kachel gilt als begehbar (so plant auch die Wegsuche des Spielers).
    /// Die Aufstellung (<see cref="Formation"/>) stellt niemanden auf eine Kachel, für die
    /// das false ist.
    /// </summary>
    bool IsWalkable(int x, int y);

    /// <summary>
    /// Ob man von (<paramref name="ax"/>, <paramref name="ay"/>) nach (<paramref name="bx"/>,
    /// <paramref name="by"/>) zu Fuß kommt: beide liegen auf derselben Landmasse. Auf der
    /// Wiking-Karte trennt das Meer die Inseln (Nutzer 2026-11-07: „man wird nur mit booten von einer
    /// zur nächsten insel kommen“) - eine Einheit an Bord eines Schiffs auf offener See steht auf
    /// keiner Landmasse (false). Ohne Inseln immer true.
    /// </summary>
    bool SameLand(int ax, int ay, int bx, int by) => true;

    /// <summary>Die Jahreszeit (JZ5); ohne Jahreszeiten Sommer.</summary>
    Season Season => Season.Summer;

    /// <summary>Ob gerade gesät werden darf: im Winter des gemäßigten Klimas nicht (JZ3) - eine
    /// Farm ließe sich dann nicht anlegen.</summary>
    bool CanSow => true;

    /// <summary>Sekunden bis zum nächsten Winter mit Frost; unendlich ohne Jahreszeiten und in der
    /// Wüste. Beim Winterbeginn erfriert alles Getreide (JZ3).</summary>
    double SecondsUntilWinter => double.PositiveInfinity;

    /// <summary>Feldkacheln rund ums eigene Stadtzentrum, auch abgeerntete. Eine fertige Farm steht nicht mehr
    /// in <see cref="Buildings"/>, sie ist Boden; je Kachel arbeitet ein Bauer.</summary>
    int FarmTiles => 0;

    /// <summary>Auf allen erkundeten Kacheln liegt weder Holz noch Gold mehr (KI-Spiel 3, 2026-12-26).</summary>
    bool MapSpent => false;

    /// <summary>So viele Transportschiffe fehlen bis LastStand.ShipsFirst auf einer Inselkarte noch; ohne Hafen mindestens 1, an Land 0.</summary>
    int TransportsMissing => 0;

    /// <summary>Das Eis der Seen taut und bricht gleich; wer dann darauf steht, ertrinkt.</summary>
    bool IceThaws => false;

    /// <summary>Die eigenen Einheiten auf tauendem Eis, je mit der nächsten Kachel am Ufer (Bugliste 2026-12-23).
    /// Leer, solange <see cref="IceThaws"/> falsch ist.</summary>
    IReadOnlyList<(int UnitId, int X, int Y)> OnThawingIce => Array.Empty<(int UnitId, int X, int Y)>();

    /// <summary>Die nächste Kachel mit einer offenen Menge von <paramref name="resource"/>,
    /// an der ein Arbeiter arbeiten kann, maximal <paramref name="maxDistance"/>
    /// Kacheln von (<paramref name="fromX"/>, <paramref name="fromY"/>) entfernt —
    /// null, wenn es im Umkreis keine gibt.</summary>
    (int X, int Y)? FindSource(Resource resource, int fromX, int fromY, int maxDistance);

    /// <summary>Wie <see cref="FindSource"/>, aber nur Quellen, an denen ein Dorfbewohner von dort aus wirklich arbeiten
    /// kann: zu Fuß erreichbar und mit eigener Abgabestelle für den Rohstoff auf derselben Insel (Partie 2026-12-25:
    /// bis zu 100 standen untätig, weil ihr Sammelauftrag sofort wieder erlosch).</summary>
    (int X, int Y)? FindWorkSource(Resource resource, int fromX, int fromY, int maxDistance)
        => FindSource(resource, fromX, fromY, maxDistance);

    /// <summary>
    /// Die Front des Spielers: eine Kachel je Hauptrichtung (nord, nordost,
    /// ost, …), am Rand des bereits Erkundeten. Die KI schickt dort
    /// Erkunder hin — <c>Move</c> auf so eine Kachel legt die Karte auf,
    /// weil der Weg nur über bekannte Kacheln geplant wird. Leere Liste,
    /// wenn der Spieler noch nichts (oder in dieser Richtung nichts) gesehen hat.
    /// </summary>
    IReadOnlyList<(int X, int Y)> ExploreTargets();

    /// <summary>
    /// Alle Feinde, die der Spieler gerade mit eigenen Augen sieht (Kachel
    /// aus seiner Sicht sichtbar): feindliche Einheiten und Gebäude.
    /// Leere Liste, wenn nichts sichtbar ist.
    /// </summary>
    IReadOnlyList<EnemyInfo> VisibleEnemies();

    /// <summary>Ist der Spieler <paramref name="owner"/> ausgeschieden? Seine Gebäude sind dann kein Ziel mehr.</summary>
    bool IsDefeated(int owner) => false;

    /// <summary>So viele Soldaten der Art <paramref name="kind"/> warten in den Ausbildungs-Warteschlangen
    /// der eigenen Gebäude (Miliz-Linie, Speer, Bogen, Reiter, Belagerung - wie
    /// <see cref="UnitSnapshot.Kind"/>). Die gemischte Armee zählt sie mit, sonst reiht die KI jede
    /// halbe Sekunde weiter ein, bis die ersten fertig sind.</summary>
    int QueuedSoldiers(UnitKind kind);

    /// <summary>Kann der Spieler <paramref name="tech"/> gerade in Auftrag geben? Zeitalter und Vorgänger
    /// passen, sie läuft noch nicht, und ein eigenes fertiges Gebäude dafür ist frei. Die Rohstoffe zählen
    /// hier nicht.</summary>
    bool CanResearch(Tech tech) => false;

    /// <summary>So viele eigene lebende Einheiten machte <paramref name="tech"/> stärker
    /// (<see cref="TechEffects.Affects"/>).</summary>
    int SoldiersImprovedBy(Tech tech) => 0;

    /// <summary>
    /// Aktuelle Weltzeit in Sekunden (gleiche Skala wie
    /// <see cref="LastDamageAt"/>). Die KI vergleicht beide Größen,
    /// um zu wissen, wie frisch die eigene Siedlung getroffen wurde.
    /// </summary>
    double WorldTime { get; }

    /// <summary>
    /// Wann (KI-Zeit, Sekunden) hat die eigene Siedlung das letzte
    /// Mal Schaden genommen? „Schaden" = eine eigene Einheit oder
    /// ein Gebäude hat einen Treffer kassiert. 0 = noch nie getroffen,
    /// -1 (oder null-ähnlich) = Information nicht verfügbar.
    ///
    /// Die KI nutzt diese Uhr, um „unter Angriff" zu erkennen: ein
    /// sichtbarer Feind ist noch keine Attacke, ein Treffer schon.
    /// Der Abstand (Sekunden) dieser Uhr und <c>ctx.Time</c> sagt der
    /// KI, wie frisch sie selbst getroffen wurde — jünger als
    /// eine kleine Schwelle = Alarm, alle freien Einheiten schlagen
    /// sofort zurück.
    /// </summary>
    double LastDamageAt { get; }

    /// <summary>Was ein Los (100 Stück) von <paramref name="good"/> am Markt gerade
    /// kostet, in Gold (<see cref="MarketPrices.BuyCost"/>, F8).</summary>
    int MarketBuyCost(Resource good);

    /// <summary>Was ein Los (100 Stück) von <paramref name="good"/> am Markt gerade
    /// einbringt, in Gold (<see cref="MarketPrices.SellGain"/>, F8).</summary>
    int MarketSellGain(Resource good);

    /// <summary>Für ein fälliges Lager auf einer anderen Insel fehlt Holz (AiOutpost.WoodHold). Was dafür zurückgelegt
    /// ist, fehlt schon in <see cref="Resources"/>.</summary>
    bool CampWoodMissing => false;
}

/// <summary>Ein sichtbarer Feind aus Sicht der KI: Kachelkoordinaten,
/// ob es ein Gebäude ist, sein aktueller Zustand und — bei Gebäuden —
/// ob es ein Dorfzentrum ist (das primäre Raubziel, siehe
/// <see cref="EconomyAi"/>). <see cref="IsAttackingUs"/>: die feindliche
/// Einheit greift gerade eine eigene Einheit oder ein eigenes Gebäude an
/// oder bekehrt eine eigene Einheit (F16) —
/// egal wie weit vom Stadtzentrum. <see cref="IsArmed"/> (F1): das fertige
/// Gebäude schießt selbst zurück — Wachturm, Stadtzentrum, Burg. <see cref="Kind"/>:
/// die Art der feindlichen Einheit (Dorfbewohner, Nahkämpfer, Schütze, Reiter, …) —
/// danach wählt die Aufstellung ihre Ziele (Reiter jagen Schützen, Schützen weichen
/// Nahkämpfern aus); bei Gebäuden null. <see cref="Owner"/>: der Spieler, dem es gehört —
/// unter mehreren Gegnern greift die KI einen nach dem anderen an.</summary>
public readonly record struct EnemyInfo(int X, int Y, bool IsBuilding, int Health, bool IsTownCenter = false,
                                        bool IsAttackingUs = false, bool IsArmed = false, UnitKind? Kind = null, int Owner = 1);

/// <summary>Der vierstellige Ressourcenvektor (Nahrung, Holz, Gold, Stein).</summary>
public readonly record struct ResourceVector(int Food, int Wood, int Gold, int Stone)
{
    public static readonly ResourceVector Empty = new(0, 0, 0, 0);

    public bool CanAfford(ResourceVector cost) =>
        Food >= cost.Food && Wood >= cost.Wood && Gold >= cost.Gold && Stone >= cost.Stone;

    public ResourceVector Subtract(ResourceVector o) =>
        new(Food - o.Food, Wood - o.Wood, Gold - o.Gold, Stone - o.Stone);
}

/// <summary>Einheitentyp der KI — bewusst unabhängig vom spiel-specific
/// <c>UnitType</c>. Die Bridge übersetzt auf den Spieltyp.</summary>
public enum UnitKind
{
    Villager,
    Militia,
    Spearman,
    Archer,
    Cavalry,
    Catapult,
    // F2 (2026-12-17): nur als Ausbildungswunsch der KI (CounterChoice) - im Lagebild zählt ein
    // Plänkler als Archer und ein Ritter als Cavalry (AiBridge.KindOf)
    Skirmisher,
    Knight,
    /// <summary>Mönch (F16): als Ausbildungswunsch und bei gesehenen Feinden; die eigenen stehen in
    /// <see cref="IWorldState.Monks"/>.</summary>
    Monk,
}

/// <summary>Zustand einer Einheit aus Sicht der KI — nur die für die Wirtschaft
/// relevanten Zustände.</summary>
public enum UnitStateKind
{
    Idle,
    Gathering,
    Building,
    Moving,
    Returning,
    Dead,
}

/// <summary>Snapshot einer Einheit; die Identität ist die <see cref="Id"/>, die
/// das Spiel an die echte Unit zurückbindet.</summary>
public sealed class UnitSnapshot
{
    public int Id { get; init; }
    public int Owner { get; init; }
    public UnitKind Kind { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public UnitStateKind State { get; init; }

    /// <summary>Gültig: der Arbeiter ist an (X, Y) beim Sammeln — sonst null.</summary>
    public (int X, int Y, Resource Resource)? Gathering { get; init; }

    /// <summary>Die Einheit ist gerade an Baustelle <see cref="BuildingId"/></summary>
    public int? BuildingId { get; init; }

    public int Health { get; init; }
    public int MaxHealth { get; init; }

    /// <summary>Die Einheit führt gerade einen Angriff (Einheiten- oder
    /// Gebäude-Ziel) — das Spiel bestätigt das, damit die KI nicht bei
    /// jedem Takt "Angegriffen auf (x,y)" für dieselbe Einheit ausgeben und
    /// damit den Schlag-Timer zurücksetzen muss.</summary>
    public bool HasAttack { get; init; }

    /// <summary>Der laufende Angriff gilt einem Gebäude und keiner Einheit (dann ist auch
    /// <see cref="HasAttack"/> gesetzt). Daran erkennt die Armeeführung Gebäudeschläger, die sich
    /// wehren sollen, wenn ein Feindsoldat sie bedrängt (<see cref="ArmyCommander.DefendsItself"/>).</summary>
    public bool AttacksBuilding { get; init; }
}

/// <summary>Snapshot eines Gebäudes des Spielers.</summary>
public sealed class BuildingSnapshot
{
    public int Id { get; init; }
    public int Owner { get; init; }
    public BuildingType Type { get; init; }
    public int X { get; init; }
    public int Y { get; init; }
    public int Width { get; init; }
    public int Height { get; init; }

    /// <summary>Fertig gebaut — keine offene Baustelle.</summary>
    public bool IsComplete { get; init; }

    /// <summary>Fortschritt der Baustelle zwischen 0 und 1 (0,5 = 50 %).</summary>
    public float ConstructionProgress { get; set; }

    /// <summary>Anzahl der Arbeiter, die daran gerade bauen.</summary>
    public int ActiveBuilders { get; set; }

    public int Health { get; init; }
    public int MaxHealth { get; init; }
}
