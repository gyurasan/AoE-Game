using AoE.Core.Economy;
using AoE.Core.Entities;

namespace AoE.Core.Ai;

/// <summary>
/// Die eingebaute Wirtschaft-KI: ein Regel-Modell, das eine funktionierende
/// AoE-Wirtschaft spielt — Dorfbewohner sammeln, bauen, ausbilden und steigen
/// auf. Dazu: Kasernen, Soldaten, Erkundung und Angriff in Wellen.
/// <see cref="IAi"/> ist die Schnittstelle, an die sich auch eine externe AI
/// (LLM, Skript, Netzwerk) hängt.
///
/// Die Härte steuert ein <see cref="AiProfile"/> (Schwierigkeitsgrad):
/// <b>dasselbe Regelwerk, andere Zahlen</b> — exakt das Prinzip des
/// Originals (gleiche Stellschrauben, je Stufe anders eingestellt). Standard:
/// <see cref="AiProfile.Standard"/>.
///
/// Entscheidungsstrategie (deterministisch, <see cref="ctx"/>.Rng bleibt
/// ungenutzt):
/// <ol>
///   <li>Offene Baustellen füllen — jeder freie Platz (max. 4/Baustelle)
///      bekommt einen freien Dorfbewohner (AssignBuilder).</li>
///   <li>Gebäude planen: Haus mit Polster (vor dem Pop-Lock, beliebig viele),
///      Farm, Lagerräume an der Quelle, Kaserne, Schießstand (Build).</li>
///   <li>Dorfbewohner und Soldaten ausbilden — Soldaten haben Vorrang,
///      solange Pop unter der Grenze und Ressourcen da (TrainVillager,
///      TrainSoldier).</li>
///   <li>Freie Dorfbewohner an Quellen (Gather) — nach der
///      Zeitalter-Soll-Verteilung (Nahrung/Holz/Gold/Stein), nicht in fester
///      Reihenfolge: wer am weitesten unter Soll ist, bekommt den nächsten
///      Arbeiter.</li>
///   <li>Erkundung: Einheiten auf die Front schicken (Move), wenn es eine
///      gibt. Jedes Mal, wenn ein Erkundungsziel wieder frei wird.</li>
///   <li>Angriff in Wellen: ab <see cref="AiProfile.RaidMinSoldiers"/>
///      Soldaten und nach dem Cooldown zieht die Truppe los; ein Rest bleibt
///      als Heimwache. Steht ein Feind im Umkreis des eigenen Dorfes, wird
///      sofort zurückgeschlagen — ohne Mindestgröße und ohne Cooldown.</li>
///   <li>Verteidigung: Soldaten schlagen die Bedrohung sofort zurück; eigene
///      Dorfbewohner werden nicht mehr befohlen zu kämpfen (B2: sie fliehen).</li>
///   <li>Zeitalter aufsteigen, sobald Rohstoffe ausreichen (AdvanceAge).</li>
///   <li>Markt (F8): ab der Feudalzeit baut die KI einen; geht ihr Gold aus, verkauft sie
///      Überschuss, gehen Nahrung oder Holz aus, kauft sie mit übrigem Gold zu (Trade).</li>
///   <li>Forschung: ab der Feudalzeit erst die Wirtschaft, dann was den meisten Soldaten hilft
///      (<see cref="ResearchChoice"/>); dafür baut sie Schmiede und Universität.</li>
/// </ol>
/// </summary>
public sealed class EconomyAi : IAi
{
    /// <summary>So viel Nahrung braucht die KI pro Ausbildung — muss mit
    /// <c>BuildingRules</c> / <c>Player.VillagerCost</c> im Spiel übereinstimmen.</summary>
    public const int VillagerFoodCost = 25;

    /// <summary>So viel Nahrung kostet eine Miliz - muss mit den <c>Products</c> im Spiel
    /// (RTSGameplayScreen) übereinstimmen.</summary>
    public const int MilitiaFoodCost = 60;

    /// <summary>So viel Holz braucht die Kaserne mindestens im Lager, bevor die KI sie plant.</summary>
    public const int BarracksWood = 150;

    /// <summary>Kampfvolk (<see cref="AiProfile.WarriorPeople"/>): erst ab so vielen Dorfbewohnern hat die
    /// Kaserne Vorrang vor dem Stadtzentrum - darunter trüge die Wirtschaft keine Armee (gemessen 2026-11-27:
    /// Vorrang ab dem ersten Dorfbewohner hielt das Dorf bei 6-8, eine Miliz alle zwei Minuten). 16 statt 10 seit
    /// 2026-12-23: verlor die Armee laufend Soldaten, blieb das Dorf teils 30 Minuten bei 10 stehen.</summary>
    public const int WarriorVillagerFloor = 16;

    /// <summary>Kampfvolk: ab so vielen Dorfbewohnern kommt das erste Holzfällerlager vor Farmen und allem
    /// Weiteren (gemessen 2026-12-23: es stand oft erst nach 25-35 min, das Holz fehlte überall).</summary>
    public const int WarriorCampVillagers = 14;

    /// <summary>Kampfvolk: ab dieser Spielsekunde steigt es auch ohne <see cref="AiProfile.AgeUpArmy"/> auf, wenn
    /// nach dem Aufstieg noch <see cref="WarriorAgeUpFood"/> Nahrung bleibt (gemessen 2026-12-23: mit 1750 Nahrung
    /// und ohne Soldaten saß Sparta nach 30 min noch in der Dunklen Zeit).</summary>
    public const double WarriorAgeUpSeconds = 15 * 60;

    /// <summary>Siehe <see cref="WarriorAgeUpSeconds"/>.</summary>
    public const int WarriorAgeUpFood = 200;

    /// <summary>Kampfvolk: so viele Soldaten über <see cref="AiProfile.RaidMinSoldiers"/> (Späher und
    /// Heimwache) braucht eine Welle; solange die Armee darunter liegt, hat die Kaserne Vorrang.</summary>
    public const int WarriorArmyExtra = 2;

    /// <summary>So viel Nahrung muss mindestens im Dorf sein, bevor eine
    /// Farm gebaut wird; darunter wird die Farm vor allem anderen priorisiert
    /// (die Farm kostet Holz, aber liefert Nahrung).</summary>
    public const int FarmMinimumFood = 200;

    /// <summary>Jahreszeiten (JZ5): so viele Sekunden vor dem Winter legt die KI keine Farm mehr
    /// an - der Frost nähme das Getreide, bevor es sich lohnt.</summary>
    public const double FarmWinterCutoffSeconds = 90;

    /// <summary>Jahreszeiten (JZ5): um so viel hebt die KI im Herbst die Nahrungsschwelle für neue
    /// Felder - im Winter wächst nichts, und Beeren tragen nicht.</summary>
    public const int WinterFoodReserve = 300;

    /// <summary>So viele Bauarbeiter pro Baustelle, bevor der Ertrag nicht mehr
    /// steigt (4 = 2× eines Arbeiters laut AoE-II-Regel).</summary>
    public const int MaxWorkersPerSite = 4;

    /// <summary>Warteschlangenlänge, bei der die KI aufhört auszubilden.
    /// Bewusst klein (2 statt 12): jeder Platz in der Schlange bindet seine
    /// Nahrung (25 pro Kopf) schon beim Einreihen — eine lange Schlange
    /// frisst die Nahrung auf, die Miliz (60) und Aufstieg (500) brauchen.</summary>
    public const int MaxQueue = 2;

    /// <summary>So viele freie Dorfbewohner schickt die KI je Takt höchstens an Quellen; die übrigen kommen im
    /// nächsten Takt dran. Der Aufwand von SendToSources wächst mit dem Quadrat ihrer Zahl.</summary>
    public const int MaxGatherersPerTick = 20;

    /// <summary>Radius für die Quellensuche (Kacheln).</summary>
    public const int SourceSearchRadius = 16;

    /// <summary>Umkreis (Kacheln) um das Stadtzentrum, in dem ab IdleVillagersStop Untätigen gesucht wird, wenn
    /// weder bei ihnen noch an einem Lager etwas zu holen ist.</summary>
    public const int WideSearchRadius = 40;

    /// <summary>Heimquadrat des Scouts (Kacheln, Chebyshev um die Mitte des Stadtzentrums): solange
    /// darin noch Nebel liegt und die KI dort kein Holz kennt, erkundet er nur dort (Bugliste
    /// 2026-12-22, Fehler 1: der Start-Palmenhain auf Ägypten liegt knapp außerhalb der Startsicht).</summary>
    public const int ScoutHomeRadius = 16;

    /// <summary>Radius für die Baustellen-Suche (Kacheln).
    /// 12 statt 8: auf Standard-Maps stehen die zwei Basen in den
    /// diagonalen Ecken (z. B. (3,3) und (60,60)) — auf einer 64×64-Karte
    /// gibt es nur 4 Kacheln zwischen (60,60)…(63,63); mit Radius 12
    /// bleibt genug Spielraum, eine 3×3-Kaserne (Barracks, 175 Holz)
    /// an ein nicht-Blockiertes Feld zu setzen, selbst wenn das Dorf
    /// an der Kartenkante sitzt.
    /// 20 statt 12: seit dem Abstand von einer Kachel zu jedem eigenen
    /// Gebäude (<see cref="TryBuildNear"/>) war der Umkreis 12 in der
    /// Kartenecke nach wenigen Häusern voll; gesucht wird weiter von innen
    /// nach außen.</summary>
    public const int BuildSpotRadius = 20;

    /// <summary>Radius (Kacheln), bis zu dem die KI eine Ressource als
    /// Verankerungspunkt fürs passende Lagergebäude akzeptiert. Darin baut die
    /// KI das Lager direkt an die Quelle — nicht am Stadtzentrum. Ist die
    /// Quelle weiter weg, fällt die KI auf das Stadtzentrum zurück (wie vorher),
    /// weil ein Lager 30 Kacheln vom Dorf entfernt nutzlos wäre.</summary>
    public const int AnchorSearchRadius = 20;

    /// <summary>Hat ein fertiges Lager in diesem Umkreis (Kacheln) noch eine Quelle seines Rohstoffs, braucht es
    /// kein weiteres (Bugliste 2026-12-20, Punkt 2).</summary>
    public const int CampReach = 10;

    /// <summary>Bis zu diesem Abstand vom Stadtzentrum sucht die KI die Quelle für ein weiteres Lager; genommen wird die
    /// nächste. Mit 40 ging ihr auf Ägypten das Holz aus, obwohl sie Palmen bei 42 bis 50 Kacheln kannte.</summary>
    public const int FarAnchorRadius = 60;

    /// <summary>Höchstens so viele Lager je Art.</summary>
    public const int MaxCampsPerType = 4;

    /// <summary>Maximale Chebyshev-Distanz, auf die (untätige) Dorfbewohner
    /// einen sichtbaren Feind angreifen, statt tatenlos zu stehen. Kleiner als
    /// die eigene Sichtweite der Bedrohung; große Scharen werden von den
    /// Soldaten (Raid) gedeckt, hier schmeißen nur wenige nahe Arbeiter los.</summary>
    public const int DefenseRadius = 8;

    /// <summary>Sekundenfenster: ein Treffer jünger als das wird als
    /// „unter Angriff" gewertet — bis dahin wehren sich automatisch alle
    /// freien Einheiten, danach kehrt die KI zur Ökonomie zurück.
    /// Groß genug für einen vollen Schlagtakt, klein genug, dass der
    /// Angriffszustand nicht ewig hält.</summary>
    public const double UnderAttackWindowSeconds = 6d;

    /// <summary>Radius (Chebyshev) um die eigene Siedlung, in dem ein
    /// sichtbarer feindlicher Bauer/Soldat/gebäude als „Angriff auf das
    /// Dorf" gilt und alle freien Einheiten sofort zurückschlagen. Groß
    /// genug, um die Dorf-Peripherie (Häuser, Farm, Kaserne) abzudecken,
    /// aber klein genug, dass zwei 30-Kacheln-voneinander-entfernte
    /// Dörfer das gegenseitige Nicht-Näherkommen vertragen, ohne dass die
    /// „unter Angriff"-Klausel permanent zuschlagen bleibt.</summary>
    public const int ThreatRadius = 8;

    /// <summary>Höchstens ein Handel am Markt in so vielen Sekunden (F8): der Kurs soll sich
    /// zwischen zwei Losen nicht gleich ausverkaufen.</summary>
    public const double TradeIntervalSeconds = 5d;

    /// <summary>Unter so viel Gold ist es der KI ausgegangen - dann verkauft sie Überschuss.</summary>
    public const int TradeGoldLow = 150;

    /// <summary>Unter so viel Nahrung bzw. Holz ist es der KI ausgegangen - dann kauft sie zu.</summary>
    public const int TradeStockLow = 100;

    /// <summary>So viel eines Guts behält die KI über den Bedarf des nächsten Zeitalters hinaus,
    /// bevor sie davon verkauft (Häuser, Felder, Ausbildung).</summary>
    public const int TradeKeep = 300;

    /// <summary>So viel Gold muss nach einem Kauf über dem Goldbedarf des nächsten Zeitalters
    /// übrig bleiben - Gold ist der KI wertvoller als Nahrung und Holz.</summary>
    public const int TradeGoldKeep = 200;

    /// <summary>Unter so viel Nahrung bzw. Holz tauscht die KI einen großen Überschuss dagegen (Nutzer 2026-12-23:
    /// 17.000 Nahrung, kein Holz).</summary>
    public const int BarterBelow = 200;

    /// <summary>So viel muss über Bedarf und TradeKeep hinaus übrig sein, damit ein Gut als großer Überschuss gilt.</summary>
    public const int BarterSurplus = 500;

    /// <summary>Höchstens so viele Lose verkauft die KI für ein gekauftes.</summary>
    public const int BarterMaxLots = 8;

    /// <summary>Bei großem Überschuss verkauft die KI, bis so viel Gold da ist (sonst nur bis TradeGoldLow).</summary>
    public const int TradeGoldComfort = 600;

    // ---------------------------------------------------------------------
    // Schwierigkeitsgrad — Stellschrauben, nicht Regelwerk: dieselbe
    // KI, andere Zahlen (siehe <see cref="AiProfile"/>). Die Werte
    // SoldierTarget, RaidMinSoldiers, HomeGuard, RaidCooldownSeconds und
    // DefenseMax sind jetzt hier statt als feste Konstanten, weil sie
    // je Stufe unterschiedlich sind.
    // ---------------------------------------------------------------------
    /// <summary>Der Schwierigkeitsgrad dieser KI (Standard: mittel).</summary>
    public AiProfile Profile { get; }

    public EconomyAi() : this(AiProfile.Standard) { }
    public EconomyAi(AiProfile profile)
    {
        Profile = profile ?? throw new ArgumentNullException(nameof(profile));
        if (Profile.FormationTactics) Army = new ArmyCommander(Profile);
        Monks = new MonkCommander(Profile);
    }

    /// <summary>Führt die Mönche (F16): Reliquien holen, die Armee begleiten.</summary>
    public MonkCommander Monks { get; }

    /// <summary>Die Armeeführung in Aufstellung (Defense, This is Sparta), sonst null — dann
    /// greifen die Soldaten wie bisher einzeln an (<see cref="Raid"/>).</summary>
    public ArmyCommander? Army { get; }

    // ---------------------------------------------------------------------
    // Soll-Verteilung der Sammelarbeit je Zeitalter (Gewichte, nicht
    // Prozentmodelle). Dieselbe Kurve wie im Original: früh viel Nahrung
    // und Holz; ab der Feudalzeit Gold dazu; Stein wächst mit.
    // ---------------------------------------------------------------------
    // Gold schon in der Dunklen Zeit: die Miliz kostet 20 Gold, und ohne
    // Goldsammler bleibt die Kaserne ein leeres Gebäude.
    private static readonly Dictionary<Resource, double> W_DARK = new()
    { [Resource.Food] = 50, [Resource.Wood] = 35, [Resource.Gold] = 15 };
    private static readonly Dictionary<Resource, double> W_FEUDAL = new()
    { [Resource.Food] = 40, [Resource.Wood] = 30, [Resource.Gold] = 20, [Resource.Stone] = 10 };
    private static readonly Dictionary<Resource, double> W_CASTLE = new()
    { [Resource.Food] = 35, [Resource.Wood] = 25, [Resource.Gold] = 25, [Resource.Stone] = 15 };
    private static readonly Dictionary<Resource, double> W_IMPERIAL = new()
    { [Resource.Food] = 30, [Resource.Wood] = 25, [Resource.Gold] = 25, [Resource.Stone] = 20 };
    /// <summary>Kampfvolk in der Dunklen Zeit: Milizen kosten 60 Nahrung und nur 20 Gold, der Aufstieg
    /// nur Nahrung - Gold blieb liegen (gemessen 2026-11-27: 270 Gold nach 15 min, Nahrung nie über 50).</summary>
    private static readonly Dictionary<Resource, double> W_DARK_WARRIOR = new()
    { [Resource.Food] = 65, [Resource.Wood] = 30, [Resource.Gold] = 5 };

    /// <summary>Kampfvolk ab der Feudalzeit: Gold begrenzte die Armee (gemessen 2026-12-23: über 1000 Nahrung,
    /// aber unter 60 Gold; Stein lag ungenutzt).</summary>
    private static readonly Dictionary<Resource, double> W_FEUDAL_WARRIOR = new()
    { [Resource.Food] = 30, [Resource.Wood] = 35, [Resource.Gold] = 35 };
    private static readonly Dictionary<Resource, double> W_CASTLE_WARRIOR = new()
    { [Resource.Food] = 30, [Resource.Wood] = 30, [Resource.Gold] = 35, [Resource.Stone] = 5 };

    /// <summary>Die Gewichte des Kampfvolks; in der Imperialzeit die üblichen.</summary>
    private static Dictionary<Resource, double> WarriorWeightsFor(Age age) => age switch
    {
        Age.Dark   => W_DARK_WARRIOR,
        Age.Feudal => W_FEUDAL_WARRIOR,
        Age.Castle => W_CASTLE_WARRIOR,
        _          => WeightsFor(age),
    };

    private static Dictionary<Resource, double> WeightsFor(Age age) => age switch
    {
        Age.Dark     => W_DARK,
        Age.Feudal   => W_FEUDAL,
        Age.Castle   => W_CASTLE,
        Age.Imperial => W_IMPERIAL,
        _            => W_DARK
    };

    /// <summary>Feste Vorrang-Reihenfolge (Nahrung zuerst, dann Holz, Gold,
    /// Stein) als deterministischer Tie-Breaker der Soll-Verteilung.</summary>
    private static readonly Resource[] PriorityOrder =
        { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone };

    /// <summary>Die Ressource, die ein Lager an sich bindet. Mühle → Nahrung,
    /// Holzfällerlager → Holz, Bergbaulager → Stein. null = Gebäude binden an
    /// das Stadtzentrum (Haus, Kaserne, Schießstand, Farm).</summary>
    private static Resource? AnchorResourceFor(BuildingType type) => type switch
    {
        BuildingType.Mill        => Resource.Food,
        BuildingType.LumberCamp  => Resource.Wood,
        BuildingType.MiningCamp  => Resource.Stone,
        _                        => null
    };

    private double _lastRaidTime = -1e9;

    /// <summary>Id des fahrenden Erkunder-Scouts (eigener Dorfbewohner).
    /// Er ist geschützt: <c>FreeWorkers</c> schließt ihn aus, damit er von
    /// Sammeln/Bauen nicht abgezogen wird. Solange <c>VisibleEnemies</c>
    /// leer ist, fährt er zur Kartenmitte Richtung den vermuteten Gegner,
    /// und jeder Schritt deckt neue Kacheln auf. Ist ein Feind sichtbar,
    /// zieht er mit zum Angriff.</summary>
    private int? _scoutId;

    /// <summary>Die Kachel, die der Scout gerade erkunden soll, oder null (K8).</summary>
    private (int X, int Y)? _scoutTarget;

    /// <summary>Ziele, die der Scout nicht erreicht hat: er stand untätig, und sie lagen noch
    /// im Nebel (K8). Bei der Wahl des nächsten Ziels scheiden sie aus.</summary>
    private readonly HashSet<(int X, int Y)> _scoutUnreachable = new();

    /// <summary>So viele Ziele in Folge darf der Scout verfehlen, dann hört das Erkunden auf - auf der
    /// Wiking-Karte probierte er sonst jede Nebelkachel jenseits des Wassers durch (Bugliste 2026-12-22-2).</summary>
    public const int ScoutMaxFails = 60;

    /// <summary>Verfehlte Ziele in Folge; ein erkundetes Ziel setzt zurück auf 0.</summary>
    private int _scoutFails;

    /// <summary>Das Erkunden ist beendet: nichts mehr im Nebel oder nichts mehr erreichbar. Der Scout
    /// arbeitet wieder wie jeder Dorfbewohner, und es wird kein neuer bestimmt.</summary>
    private bool _scoutDone;

    /// <summary>Das zuletzt gesehene gegnerische Heer (F2): danach kontert die Ausbildung
    /// (<see cref="CounterChoice"/>). Sieht die KI gerade keine Soldaten, gilt es weiter.</summary>
    private EnemyPicture _seen;

    /// <summary>Das Lagebild als Spielstand-Wert (SV): lesbar und schreibbar, damit der
    /// Spielbildschirm es im Spielstand mitführen und nach dem Laden in die neue KI-Instanz
    /// zurücksetzen kann — dann kontert die KI sofort weiter, ohne erst wieder Soldaten
    /// sehen zu müssen. Ältere Spielstände ohne das Feld: das leere Standardbild.</summary>
    public EnemyPicture Seen
    {
        get => _seen;
        set => _seen = value;
    }

    public void Tick(IWorldState state, IWorldActions actions, float dt, AiContext ctx)
    {
        ctx.Advance(dt);
        Army?.LastStand.Update(Profile.SiegeFocus && state.Age >= Age.Castle
                               && state.Buildings.Any(b => b.Type == BuildingType.Market && b.IsComplete) && state.MapSpent, ctx.Time);

        // 0) Scout: der Erkunder ist der einzige Dorfbewohner, den die KI
        //    für die Erkundung „fest einplant". Er sitzt nicht im FreeWorkers-
        //    Pool (sonst stiehlt ihn Sammeln/Bauen) und erkundet stattdessen
        //    die nächste Kachel im Nebel - wo der Gegner steht, weiß die KI
        //    nicht (K8). Sieht sie ein feindliches Gebäude, hält er an.
        RunScout(state, actions, ctx);

        var workers = FreeWorkers(state, _scoutId);
        // Wer eben vom tauenden Eis geholt wurde, wartet am Ufer, bis es gebrochen ist
        if (!state.IceThaws) _offIce.Clear();
        else workers.RemoveAll(w => _offIce.Contains(w.Id));

        // 1) Offene Baustellen füllen — die wichtigste erste Aktion,
        //    sonst steht das Dorf an einer halbfertigen Kaserne.
        FillSites(state, actions, workers);

        // 2) Gebäude planen: Haus (Pop-Lock), Farm, Holzlager, dann
        //    Militär (Kaserne, Schießstand) wenn die Wirtschaft trägt.
        PlanBuilding(state, actions, workers, ctx);

        // 3) Soldaten ausbilden — zuerst Armee, dann Dorfbewohner.
        //    Soldaten kosten Pop, aber sind der Grund, warum die KI
        //    aggressiver wirkt.
        //    Bugliste 2026-12-19 (4): lebt kein Dorfbewohner mehr und ist keiner eingereiht, zuerst wieder
        //    einer, vor Kaserne und Kloster - die Nahrung dafür notfalls vom Markt.
        bool noPeople = NoLivingVillagers(state) && state.VillagerTrainingCount == 0;
        if (noPeople)
        {
            BuyFoodForVillager(state, actions, ctx);
            TrainIfPossible(state, actions, ctx);
        }
        TrainSoldiers(state, actions, ctx);
        TrainMonks(state, actions);
        if (!noPeople && !WarriorReserve(state)) TrainIfPossible(state, actions, ctx);

        // 4) Freie Dorfbewohner an Quellen — die Ernte bleibt wichtig.
        int free = workers.Count;
        SendToSources(state, actions, workers.Count > MaxGatherersPerTick
            ? workers.GetRange(0, MaxGatherersPerTick) : workers);
        _withoutWork = _nothingLeft ? free : 0;
        RelieveHunger(state, actions, ctx);

        // 5) Verteidigung zuerst: ist die Siedlung bedroht — ein sichtbarer
        //    Feind im Umkreis der eigenen Gebäude/Einheiten — schlagen alle
        //    ungebundenen SOLDATEN sofort zurück, ohne Mindestgröße, ohne
        //    Cooldown, ohne Radius pro Einheit. Der Feind ist bei uns im Dorf:
        //    Verteidigung geht vor Plünderung. Eigene Dorfbewohner werden
        //    nicht befohlen zu kämpfen (B2: sie fliehen statt befohlen zu
        //    kämpfen) — sie arbeiten weiter oder fliehen von selbst. Ist die
        //    Siedlung in Ruhe, läuft die Angriffswelle (Soldaten, Mindestgröße
        //    + Cooldown).
        //    Mit Aufstellung (Defense, Sparta) führt der ArmyCommander alle
        //    Soldaten - Heimgruppe in Formation am Sammelpunkt, Wellen in
        //    Formation, Kampf nach Rollen; bei Bedrohung weicht er aus.
        bool threatened = SettlementUnderThreat(state, out EnemyInfo threat);
        if (Army is not null)
        {
            // Die Gegenwehr führt die Armeeführung selbst (Army.Tick mit der
            // Bedrohung); Dorfbewohner werden nicht befohlen (B2: Flucht).
            Army.Tick(state, actions, ctx, threatened ? threat : null);
        }
        else if (threatened && ThreatensHome(state, threat))
            CounterAttack(state, actions, threat, ctx);
        else
            Raid(state, actions, ctx);

        // 5b) Mönche (F16): Reliquien holen, sonst hinter der Armee bleiben -
        //     heilen und bekehren tun sie dort von selbst.
        Monks.Tick(state, actions, ctx);

        // 6) Markt (F8): Notlösung, wenn eine Ressource ausgeht - vor dem
        //    Aufstieg, damit verkauftes Gold noch im selben Takt zählt.
        TradeAtMarket(state, actions, ctx);

        // 7) Zeitalter — immer am Ende, damit die Aufstiegs-Kosten
        //    nicht im selben Takt wie die Armee ausgebucht werden.
        AgeUpIfPossible(state, actions, ctx);

        // 8) Forschen - nach dem Aufstieg, damit er Vorrang hat; nicht, solange
        //    der Feind im Dorf steht: ein Gebäude, das forscht, bildet nicht aus.
        if (!threatened) ResearchIfUseful(state, actions, ctx);

        // 9) Runter vom tauenden Eis - zuletzt, damit kein Befehl dieses Takts jemanden zurückschickt
        foreach (var (id, x, y) in state.OnThawingIce)
        {
            _offIce.Add(id);
            actions.Move(id, x, y);
        }
    }

    /// <summary>Fand im letzten Takt mindestens ein freier Dorfbewohner keine Quelle mehr?</summary>
    private bool _nothingLeft;

    /// <summary>So viele freie Dorfbewohner fanden im letzten Takt keine Arbeit (Bugliste 2026-12-25-2).</summary>
    private int _withoutWork;

    /// <summary>Das Land ist leergesammelt: so viele stehen herum, dass es für ein neues Feld reicht.</summary>
    private bool LandIsEmpty => _withoutWork >= IdleVillagersStop;

    /// <summary>Bis zu diesem Vorrat legt die KI auf leergesammeltem Land weitere Felder an - den Überschuss verkauft
    /// sie am Markt, nur so kommen noch Gold und Holz herein.</summary>
    public const int EmptyLandFood = 3000;

    /// <summary>So lange (Sekunden) gilt nach einer erfolglosen Suche, dass für ein Feld kein Platz ist.</summary>
    private const double NoFieldSeconds = 120;

    private double _noFieldUntil;

    /// <summary>Die Karte ist leer, und Dorfbewohner stehen ohne Feld herum: Dann geht das Holz für das nächste Feld vor
    /// neuen Soldaten. Sonst aßen die Soldaten die Nahrung weg, mit der die KI das Holz eintauscht, und 100
    /// Dorfbewohner blieben für immer untätig.</summary>
    private bool FieldsFirst(IWorldState state, AiContext ctx)
        => Army is { LastStand.Active: true } && LandIsEmpty && state.CanSow && ctx.Time >= _noFieldUntil
           && state.SecondsUntilWinter > FarmWinterCutoffSeconds && NeedsFarm(state)
           && !SettlementUnderThreat(state, out _);

    /// <summary>Holz für ein Feld.</summary>
    private const int FarmWood = 60;

    /// <summary>Wen die KI in diesem Frühling vom Eis geholt hat.</summary>
    private readonly HashSet<int> _offIce = new();

    // ---------------------------------------------------------------------
    // Schritt 2: Gebäude planen (Haus, Farm, Lager) und Arbeiter schicken
    // ---------------------------------------------------------------------
    /// <summary>
    /// Gebäude planen (Haus, Farm, Lager, Kaserne, Schießstand).
    /// Nutzt den Kontext (ctx) für Logging und deterministischen Rng.
    /// </summary>
    private void PlanBuilding(IWorldState state, IWorldActions actions,
        List<UnitSnapshot> workers, AiContext ctx)
    {
        if (state.TownCenter is null) return;
        if (state.AgeTarget is not null) return;   // Aufstieg blockiert Bauplanung

        ReserveSpot(state, ctx);

        // 1. Haus — die wichtigste Investition: es hebt die Populationsgrenze
        //    um 5. Die KI baut es, SOBALD das Polster zur Grenze unter
        //    Profile.HouseHeadroom fällt — nicht erst am Limit (dann ist die
        //    Ausbildung schon stillgelegt), und beliebig oft: die Sperre nur
        //    auf offene Baustellen (sonst „höchstens ein Haus“ → Pop-Lock).
        bool housePending = state.Buildings.Any(b => b.Type == BuildingType.House
                                                     && !b.IsComplete);
        if (!housePending
            && (state.PopulationCapacity - state.PopulationCount) <= Profile.HouseHeadroom
            && state.Resources.Wood >= 25)
        {
            if (TryBuildNear(state, actions, workers, BuildingType.House, workersFor: 2, allowPool: true, anchor: null))
                return;
        }

        // 1b. Kampfvolk: die Kaserne vor Farm und Lagern
        if (HoldForBarracks(state, actions, workers)) return;

        // 1c. Kampfvolk: danach das erste Holzfällerlager
        if (HoldForCamp(state, actions, workers)) return;

        // 1d. Auf der Insel: der Markt vor Feldern und weiteren Gebäuden
        if (HoldForMarket(state, actions, workers)) return;

        // 2. Farm — Nahrung ist die knappste Ressource (Ausbildung kostet
        //    25 pro Kopf); sie baut, wenn die Bank unter 200 sinkt. Gleiche
        //    Regel wie Haus: höchstens eine offene Baustelle, sonst mehrere
        //    Farmen, sooft die Nahrung knapp wird.
        //
        // Die Schwelle für ein neues Feld ist das Maximum aus FarmMinimumFood
        // und — solange nicht die Imperialzeit erreicht ist — den Nahrungskosten
        // des nächsten Zeitalters plus 100: die Nahrung muss für den Aufstieg
        // mit Reserve ankommen, sonst friert die Wirtschaft ein, während
        // Beeren und Wild vergriffen sind.
        //
        // Und: sammelt kein Dorfbewohner Nahrung, darf die Farm einen Bauern
        // aus dem Sammelpool ziehen (allowPool: true) — ohne Nahrungssammler
        // gäbe es nie wieder Nahrung und damit keinen neuen Dorfbewohner.
        // Solange jemand Nahrung sammelt, bleibt es bei freien Arbeitern
        // (allowPool: false), damit die Ernte nicht unterbrochen wird.
        bool farmPending = state.Buildings.Any(b => b.Type == BuildingType.Farm
                                                    && !b.IsComplete);
        int farmThreshold = FarmMinimumFood;
        if (state.Age < Age.Imperial)
        {
            var nextCost = AgeRules.CostOf((Age)((int)state.Age + 1));
            if (nextCost.TryGetValue(Resource.Food, out int nextFood))
                farmThreshold = Math.Max(farmThreshold, nextFood + 100);
        }
        bool anyFoodGatherer = state.Units.Any(u => u.Kind == UnitKind.Villager
                                                    && u.Gathering is { Resource: Resource.Food });
        // Jahreszeiten (JZ5): im Winter wird nicht gesät, und kurz davor lohnt kein Feld mehr -
        // der Frost nähme das Getreide. Im Herbst legt die KI dafür mehr Felder für den Vorrat an.
        bool sowingTime = state.CanSow && state.SecondsUntilWinter > FarmWinterCutoffSeconds;
        if (sowingTime && state.Season == AoE.Core.World.Season.Autumn)
            farmThreshold += WinterFoodReserve;
        if (LandIsEmpty)
            farmThreshold = Math.Max(farmThreshold, EmptyLandFood);
        if (sowingTime
            && !farmPending
            && state.Resources.Food < farmThreshold
            && state.Resources.Wood >= 60
            && NeedsFarm(state))
        {
            bool pool = !anyFoodGatherer || HungryWithPlenty(state) is not null;
            // Auf der vollen Insel ist zwischen den Häusern sonst kein Platz mehr: dort darf das Feld an sie grenzen
            bool sown = TryBuildNear(state, actions, workers, BuildingType.Farm, workersFor: 1, allowPool: pool, anchor: null)
                        || LandIsEmpty
                        && TryBuildNear(state, actions, workers, BuildingType.Farm, workersFor: 1, allowPool: pool, anchor: null,
                                        gapOnlyToDropOffs: true);
            _noFieldUntil = sown ? 0 : ctx.Time + NoFieldSeconds;
        }

        // 3. Lagerräume — direkt an die Quelle, nicht am Stadtzentrum.
        //    Ein Holzfällerlager ohne Bäume in der Nähe ist wertlos (der
        //    Arbeiter läuft trotzdem zum Wald und zurück); eine Mühle ohne
        //    Nahrung nebenan ebenso. Deshalb verankert die KI jedes Lager
        //    an seiner Ressource: FindSource liefert die Kachel, dort baut
        //    es. Keine Quelle in Reichweite → das Lager wird übergangen
        //    (es gäbe nichts abzulegen), statt sinnlos am TC zu stehen.
        PlanAnchored(state, actions, workers, BuildingType.LumberCamp, workersFor: 2, allowPool: false);
        PlanAnchored(state, actions, workers, BuildingType.Mill,       workersFor: 1, allowPool: false);
        PlanAnchored(state, actions, workers, BuildingType.MiningCamp, workersFor: 1, allowPool: false);

        // 4. Kaserne — die Basis der Aggressivität. Kosten: 175 Holz
        //    (lt. BuildingRules). Am Stadtzentrum: die Soldaten gehören in
        //    den Kampf, nicht ans Lager.
        if (state.Resources.Wood >= BarracksWood
            && !state.Buildings.Any(b => b.Type == BuildingType.Barracks))
        {
            if (TryBuildNear(state, actions, workers, BuildingType.Barracks,
                             workersFor: 1, allowPool: true, anchor: null))
                return;
        }

        // 5. Schießstand — Bogenschützen; zweite Stufe nach der Kaserne.
        //    Kosten: 175 Holz. Erst ab der Feudalzeit (AgeRules).
        if (AgeRules.IsUnlocked(BuildingType.ArcheryRange, state.Age)
            && state.Resources.Wood >= 175
            && state.Buildings.Any(b => b.Type == BuildingType.Barracks && b.IsComplete)
            && !state.Buildings.Any(b => b.Type == BuildingType.ArcheryRange))
        {
            TryBuildNear(state, actions, workers, BuildingType.ArcheryRange,
                         workersFor: 1, allowPool: true, anchor: null);
            return;
        }

        // 5b. Stall (Reiter, Sparta) und Wachtürme (Defense) — je nach Profil.
        if (PlanArmyBuildings(state, actions, workers))
            return;

        // 6. Markt (F8) — ab der Feudalzeit, nach dem Schießstand: er tauscht,
        //    wenn eine Ressource ausgeht (TradeAtMarket). Kosten: 175 Holz.
        if (AgeRules.IsUnlocked(BuildingType.Market, state.Age)
            && state.Resources.Wood >= 175
            && state.Buildings.Any(b => b.Type == BuildingType.ArcheryRange)
            && !state.Buildings.Any(b => b.Type == BuildingType.Market))
        {
            TryBuildNear(state, actions, workers, BuildingType.Market,
                         workersFor: 1, allowPool: true, anchor: null);
        }

        // 7) Schmiede: erst mit einem fertigen eigenen Markt und reichlich Holz.
        if (AgeRules.IsUnlocked(BuildingType.Blacksmith, state.Age)
            && state.Resources.Wood >= 175
            && state.Buildings.Any(b => b.Type == BuildingType.Market && b.IsComplete)
            && !state.Buildings.Any(b => b.Type == BuildingType.Blacksmith))
        {
            TryBuildNear(state, actions, workers, BuildingType.Blacksmith,
                         workersFor: 1, allowPool: true, anchor: null);
        }

        // 8) Universität: erst mit einer fertigen eigenen Schmiede und reichlich Holz.
        if (AgeRules.IsUnlocked(BuildingType.University, state.Age)
            && state.Resources.Wood >= 500
            && state.Buildings.Any(b => b.Type == BuildingType.Blacksmith && b.IsComplete)
            && !state.Buildings.Any(b => b.Type == BuildingType.University))
        {
            TryBuildNear(state, actions, workers, BuildingType.University,
                         workersFor: 1, allowPool: true, anchor: null);
        }

        // 8b) Burg (F17), höchstens eine. VERTRAG: BuildingType.Castle ist im Zeitalter freigeschaltet,
        //     Resources.Stone >= CastleStone, eine eigene Kaserne ist fertig, es stehen mindestens
        //     Profile.TowerCount fertige Wachtürme (BuildingType.Tower), und es gibt noch keine eigene Burg
        //     (auch keine Baustelle): TryBuildNear mit workersFor 3, allowPool true, anchor null.
        if (AgeRules.IsUnlocked(BuildingType.Castle, state.Age)
            && state.Resources.Stone >= CastleStone
            && state.Buildings.Any(b => b.Type == BuildingType.Barracks && b.IsComplete)
            && state.Buildings.Count(b => b.Type == BuildingType.Tower && b.IsComplete) >= Profile.TowerCount
            && !state.Buildings.Any(b => b.Type == BuildingType.Castle))
        {
            TryBuildNear(state, actions, workers, BuildingType.Castle,
                         workersFor: 3, allowPool: true, anchor: null);
        }

        // 9) Kloster (F16): ab der Ritterzeit, wenn die Armee Kaserne und Schießstand hat.
        if (Profile.MonkTarget > 0
            && AgeRules.IsUnlocked(BuildingType.Monastery, state.Age)
            && state.Resources.Wood >= 175
            && state.Buildings.Any(b => b.Type == BuildingType.ArcheryRange && b.IsComplete)
            && !state.Buildings.Any(b => b.Type == BuildingType.Monastery))
        {
            TryBuildNear(state, actions, workers, BuildingType.Monastery,
                         workersFor: 2, allowPool: true, anchor: null);
        }
    }

    // ---------------------------------------------------------------------
    // Schritt 6: Markt (F8)
    // ---------------------------------------------------------------------
    private double _lastTradeTime = -1e9;

    /// <summary>Ob die KI ein Stadtzentrum hat, aber keinen lebenden Dorfbewohner (eingereihte zählen nicht).</summary>
    private static bool NoLivingVillagers(IWorldState state)
        => state.TownCenter is not null
           && !state.Units.Any(u => u.Kind == UnitKind.Villager && u.State != UnitStateKind.Dead);

    /// <summary>
    /// Notkauf (Bugliste 2026-12-19, 4: ohne Leute, mit Markt, 500 Holz und 500 Gold kaufte die KI keine
    /// Nahrung - die Rücklage für das nächste Zeitalter hielt das Gold fest, und die Partie hing): Nahrung für
    /// den nächsten Dorfbewohner, ohne Rücklage. Aufgerufen nur, wenn kein Dorfbewohner lebt und keiner
    /// eingereiht ist.
    /// VERTRAG: nichts, wenn state.Resources.Food &gt;= VillagerFoodCost, ohne eigenen fertigen Markt oder wenn
    /// seit dem letzten Handel weniger als TradeIntervalSeconds vergangen sind. Reicht das Gold für ein Los
    /// Nahrung (state.MarketBuyCost), kauft sie es. Sonst verkauft sie zuerst vom größeren Vorrat aus Holz und
    /// Stein (bei Gleichstand Holz) needed = ceil((Kaufpreis - Gold) / MarketSellGain) Lose, eines mehr, wenn
    /// der Vorrat reicht, weil der Kurs beim Verkaufen fällt; reicht der Vorrat nicht für needed Lose, handelt
    /// sie nicht. Nach einem Handel gilt ctx.Time als Zeit des letzten Handels.
    /// </summary>
    private void BuyFoodForVillager(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        var res = state.Resources;
        if (res.Food >= VillagerFoodCost) return;
        if (!state.Buildings.Any(b => b.Type == BuildingType.Market && b.IsComplete)) return;
        if (ctx.Time - _lastTradeTime < TradeIntervalSeconds) return;

        int cost = state.MarketBuyCost(Resource.Food);
        int sold = 0;
        var rich = res.Wood >= res.Stone ? Resource.Wood : Resource.Stone;
        if (res.Gold < cost)
        {
            int stock = rich == Resource.Wood ? res.Wood : res.Stone;
            int gain = state.MarketSellGain(rich);
            if (gain <= 0) return;
            int needed = (cost - res.Gold + gain - 1) / gain;
            if (stock < needed * MarketPrices.LOT) return;
            sold = Math.Min(needed + 1, stock / MarketPrices.LOT);
            for (int i = 0; i < sold; i++)
                actions.Trade(rich, buy: false);
        }
        actions.Trade(Resource.Food, buy: true);
        _lastTradeTime = ctx.Time;
        ctx.Log?.Invoke(sold > 0
            ? $"markt: ohne Dorfbewohner - verkauft {sold * MarketPrices.LOT} {rich}, kauft {MarketPrices.LOT} Food"
            : $"markt: ohne Dorfbewohner - kauft {MarketPrices.LOT} Food");
    }

    /// <summary>
    /// Handel am eigenen Markt, wenn eine Ressource ausgeht (F8).
    /// VERTRAG:
    /// - Nichts ohne eigenen fertigen Markt (Buildings, Type Market, IsComplete) und nichts,
    ///   solange seit dem letzten Handel weniger als TradeIntervalSeconds (ctx.Time) vergangen
    ///   sind. Je Aufruf höchstens ein Los (actions.Trade).
    /// - Bedarf(r) = was das nächste Zeitalter von r kostet (AgeRules.CostOf), 0 in der
    ///   Imperialzeit.
    /// - Verkaufen zuerst: ist Gold unter dem Größeren von TradeGoldLow und Bedarf(Gold),
    ///   verkauft die KI das Gut (Nahrung, Holz, Stein), von dem nach dem Verkauf am meisten
    ///   über Bedarf + TradeKeep übrig bleibt - nur, wenn danach noch mindestens so viel da ist
    ///   (Vorrat - 100 &gt;= Bedarf + TradeKeep). Bei Gleichstand gilt die Reihenfolge Nahrung,
    ///   Holz, Stein.
    /// - Tausch, vor allem anderen: ist Nahrung oder Holz unter BarterBelow, von einem anderen Gut mehr als
    ///   BarterSurplus übrig und das Gold für den Kauf nicht frei, verkauft die KI so viele Lose davon, wie der
    ///   Kauf kostet (höchstens BarterMaxLots), und kauft im selben Zug ein Los - das Gold bleibt, wie es war.
    /// - Bei einem Überschuss über BarterSurplus verkauft sie bis TradeGoldComfort statt TradeGoldLow.
    /// - Sonst kaufen: ist Nahrung oder Holz unter TradeStockLow (Nahrung zuerst) und bleibt
    ///   nach dem Kauf (state.MarketBuyCost) mindestens Bedarf(Gold) + TradeGoldKeep Gold, kauft
    ///   sie ein Los davon. Stein kauft sie nicht - sie braucht ihn für nichts.
    /// - Nach einem Handel gilt ctx.Time als Zeit des letzten Handels.
    /// </summary>
    private void TradeAtMarket(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        if (!state.Buildings.Any(b => b.Type == BuildingType.Market && b.IsComplete))
            return;
        if (ctx.Time - _lastTradeTime < TradeIntervalSeconds)
            return;

        if (Army is { LastStand.Active: true })
        {
            TradeOnEmptyMap(state, actions, ctx);
            return;
        }

        var need = state.Age < Age.Imperial
            ? AgeRules.CostOf((Age)((int)state.Age + 1))
            : new Dictionary<Resource, int>();
        int Need(Resource r) => need.TryGetValue(r, out int n) ? n : 0;
        var res = state.Resources;
        int Stock(Resource r) => r switch
        {
            Resource.Food => res.Food,
            Resource.Wood => res.Wood,
            Resource.Gold => res.Gold,
            Resource.Stone => res.Stone,
            _ => 0,
        };

        // Für das Lager auf einer anderen Insel fehlt Holz: kaufen, auch mit dem letzten Gold - ohne das Lager käme
        // nie wieder Holz herein. Reicht das Gold nicht, erst Nahrung oder Stein verkaufen
        if (state.CampWoodMissing)
        {
            bool buy = res.Gold >= state.MarketBuyCost(Resource.Wood);
            var good = buy ? Resource.Wood : res.Food >= res.Stone ? Resource.Food : Resource.Stone;
            if (buy || Stock(good) >= 2 * MarketPrices.LOT)
            {
                actions.Trade(good, buy);
                _lastTradeTime = ctx.Time;
                ctx.Log?.Invoke($"markt: {(buy ? "kauft" : "verkauft")} 100 {good} fürs Lager auf einer anderen Insel");
                return;
            }
        }

        // Leergesammeltes Land: Holz fürs nächste Feld, notfalls mit dem letzten Gold; dafür Nahrung oder Stein hergeben
        if (LandIsEmpty && state.CanSow && res.Wood < FarmWood && NeedsFarm(state) && res.Food < EmptyLandFood)
        {
            bool buy = res.Gold >= state.MarketBuyCost(Resource.Wood);
            var good = buy ? Resource.Wood : res.Food >= res.Stone ? Resource.Food : Resource.Stone;
            if (buy || Stock(good) >= 2 * MarketPrices.LOT)
            {
                actions.Trade(good, buy);
                _lastTradeTime = ctx.Time;
                ctx.Log?.Invoke($"markt: {(buy ? "kauft" : "verkauft")} 100 {good} für ein neues Feld");
                return;
            }
        }

        // Volles Nahrungslager auf leerem Land: Sparta kauft Holz, bis die große Armee erlaubt ist (FullStoreSoldiers)
        if (LandIsEmpty && Profile.FullStoreSoldiers > Profile.SoldierTarget && res.Food >= AiProfile.FullFood + 2 * MarketPrices.LOT
            && res.Wood < AiProfile.FullWood + 2 * MarketPrices.LOT)
        {
            bool buy = res.Gold - state.MarketBuyCost(Resource.Wood) >= Need(Resource.Gold) + TradeGoldKeep;
            actions.Trade(buy ? Resource.Wood : Resource.Food, buy);
            _lastTradeTime = ctx.Time;
            ctx.Log?.Invoke($"markt: {(buy ? "kauft 100 Wood" : "verkauft 100 Food")} für die große Armee");
            return;
        }

        // Großer Überschuss, aber Nahrung oder Holz fehlt: tauschen
        int Surplus(Resource r) => Stock(r) - Need(r) - TradeKeep;
        var rich = MarketPrices.Goods.MaxBy(Surplus);
        bool plenty = Surplus(rich) >= BarterSurplus;
        foreach (var good in new[] { Resource.Food, Resource.Wood })
        {
            if (!plenty || good == rich || Stock(good) >= BarterBelow)
                continue;
            int cost = state.MarketBuyCost(good), gain = state.MarketSellGain(rich);
            if (gain <= 0 || res.Gold - cost >= Need(Resource.Gold) + TradeGoldKeep)
                continue;   // das Gold ist frei: unten wird gekauft
            int lots = (cost + gain - 1) / gain + 1;   // ein Los mehr, weil der Kurs beim Verkaufen fällt
            if (lots > BarterMaxLots || Surplus(rich) < lots * MarketPrices.LOT)
                continue;
            for (int i = 0; i < lots; i++)
                actions.Trade(rich, buy: false);
            actions.Trade(good, buy: true);
            _lastTradeTime = ctx.Time;
            ctx.Log?.Invoke($"markt: tauscht {lots * MarketPrices.LOT} {rich} gegen {MarketPrices.LOT} {good}");
            return;
        }

        // Gold geht aus: das Gut mit dem größten Überschuss verkaufen
        if (res.Gold < Math.Max(plenty ? TradeGoldComfort : TradeGoldLow, Need(Resource.Gold)))
        {
            Resource? best = null;
            int bestLeft = -1;
            foreach (var good in MarketPrices.Goods)
            {
                int left = Stock(good) - MarketPrices.LOT - (Need(good) + TradeKeep);
                if (left >= 0 && left > bestLeft)
                {
                    best = good;
                    bestLeft = left;
                }
            }
            if (best is { } sell)
            {
                actions.Trade(sell, buy: false);
                _lastTradeTime = ctx.Time;
                ctx.Log?.Invoke($"markt: verkauft 100 {sell}");
                return;
            }
        }

        // Nahrung oder Holz gehen aus: mit übrigem Gold zukaufen
        foreach (var good in new[] { Resource.Food, Resource.Wood })
        {
            if (Stock(good) >= TradeStockLow)
                continue;
            if (res.Gold - state.MarketBuyCost(good) < Need(Resource.Gold) + TradeGoldKeep)
                continue;
            actions.Trade(good, buy: true);
            _lastTradeTime = ctx.Time;
            ctx.Log?.Invoke($"markt: gekauft 100 {good}");
            return;
        }
    }

    /// <summary>
    /// Handel auf der leeren Karte: Gold und Holz gibt es nur noch gegen Nahrung und Stein, und der Kurs liegt am Boden.
    /// Deshalb mehrere Lose auf einmal (höchstens LastStand.MaxLots): Holz, bis es für ein Schiff reicht, sonst Gold bis
    /// TradeGoldComfort. LastStand.FoodKeep Nahrung bleibt für die Ausbildung.
    /// </summary>
    private void TradeOnEmptyMap(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        int bought = 0, sold = 0;
        for (int i = 0; i < LastStand.MaxLots; i++)
        {
            var res = state.Resources;
            int price = state.MarketBuyCost(Resource.Wood);
            if (res.Wood < LastStand.ShipWood && res.Gold >= price)
            {
                actions.Trade(Resource.Wood, buy: true);
                bought++;
                continue;
            }
            if (res.Gold >= TradeGoldComfort) break;
            var good = res.Stone >= MarketPrices.LOT ? Resource.Stone : Resource.Food;
            if (good == Resource.Food && res.Food < LastStand.FoodKeep + MarketPrices.LOT) break;
            actions.Trade(good, buy: false);
            sold++;
        }
        if (bought + sold == 0) return;
        _lastTradeTime = ctx.Time;
        ctx.Log?.Invoke($"markt: leere Karte - verkauft {sold}, kauft {bought} Lose Holz");
    }

    /// <summary>
    /// Ein Lager (Mühle, Holzfäller- oder Bergbaulager) an seiner Ressource
    /// ausrichten: zuerst die Quelle suchen (Nahrung/Holz/Stein), dann rund
    /// um sie bauen. Gibt es keine Quelle in <see cref="AnchorSearchRadius"/>
    /// oder ist das Lager schon da/im Bau, passiert nichts — ein Lager ohne
    /// zu speichernde Quelle wäre verschenktes Holz.
    /// </summary>
    private void PlanAnchored(IWorldState state, IWorldActions actions,
        List<UnitSnapshot> workers, BuildingType type, int workersFor, bool allowPool)
    {
        // Bugliste 2026-12-20 (2): nicht nur ein Lager je Art - ein weiteres, wenn keines mehr eine Quelle hat
        var own = state.Buildings.Where(b => b.Type == type).ToList();
        if (own.Any(b => !b.IsComplete)) return;               // eines ist im Bau
        if (own.Count >= MaxCampsPerType) return;
        Resource? res = AnchorResourceFor(type);
        if (res is null) return;
        if (state.Resources.Wood < 100) return;                 // Kosten des Lagers
        foreach (var camp in own)
            if (state.FindSource(res.Value, camp.X + camp.Width / 2, camp.Y + camp.Height / 2, CampReach) is not null)
                return;                                         // ein Lager hat noch eine Quelle

        var tc = state.TownCenter!;
        int radius = own.Count == 0 ? AnchorSearchRadius : FarAnchorRadius;
        (int X, int Y)? anchor = state.FindSource(res.Value, tc.X + tc.Width / 2, tc.Y + tc.Height / 2, radius);
        if (anchor is null) return;   // nichts in der Nähe abzulegen → kein Lager
        if (!state.IsExplored(anchor.Value.X, anchor.Value.Y)) return;

        TryBuildNear(state, actions, workers, type, workersFor: workersFor, allowPool: allowPool,
                     anchor: (anchor.Value.X, anchor.Value.Y));
    }

    /// <summary>
    /// Der anhaltende Erkundungs-Scout: die KI plant genau einen
    /// Dorfbewohner als fahrenden Erkunder ein. Er sitzt nicht im
    /// FreeWorkers-Pool (sonst würde ihn Sammeln/Bauen abziehen). Der Weg
    /// wird nur über bekannte Kacheln geplant (FindPathKnown), jeder Schritt
    /// durch den Nebel deckt neue Kacheln auf (Explored).
    /// VERTRAG ab der Prüfung, ob der Scout noch lebt (K8, Nutzer 2026-10-11: "Aktuell scheint
    /// der Gegner zu wissen, wo ich bin, das darf so nicht sein") - die KI kennt die Lage des
    /// Gegners nicht und leitet sie auch nicht aus der Kartenform ab; bis K8 fuhr der Scout
    /// geradewegs in die gegenüberliegende Ecke, wohin der Kartengenerator das andere
    /// Stadtzentrum setzt:
    /// - Lebt der Scout nicht mehr, sind _scoutId und _scoutTarget null, und im nächsten Takt
    ///   wird ein neuer bestimmt.
    /// - Sieht die KI ein feindliches Gebäude (VisibleEnemies, IsBuilding), hält der Scout an,
    ///   wo er ist (kein Befehl) - die Soldaten übernehmen (Raid).
    /// - Hat er ein Ziel (_scoutTarget), das noch im Nebel liegt (state.IsExplored false), und
    ///   steht er nicht Idle, ist er unterwegs: kein Befehl.
    /// - Steht er Idle, obwohl sein Ziel noch im Nebel liegt, kommt er nicht hin: das Ziel kommt
    ///   in _scoutUnreachable.
    /// - Sonst (kein Ziel, Ziel erkundet oder unerreichbar) wählt er ein neues:
    ///   _scoutTarget = NextScoutTarget(state, scout); ist es nicht null,
    ///   actions.Move(scout.Id, X, Y). Ist es null, ist alles erkundet: kein Befehl.
    /// - Ist es null oder hat er ScoutMaxFails Ziele in Folge verfehlt (_scoutFails), ist das Erkunden
    ///   beendet: _scoutDone true, _scoutId und _scoutTarget null - er sammelt und baut wieder.
    /// </summary>
    private void RunScout(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        var tc = state.TownCenter;
        if (tc is null || _scoutDone) return;

        if (_scoutId is null)
        {
            // Der Scout verlässt seine Aufgabe (Sammeln/Bauen) und hält sich
            // dauerhaft in der Ferne. Um ein kleines Dorf nicht auszuhebeln
            // (der einzige freie Bauer bräuchte zum Bauen), reserviert die KI
            // nur einen, wenn es einen ÜBERSCHUSS an freien Bauern gibt.
            int freeCount = state.Units.Count(u =>
                u.Kind == UnitKind.Villager
                && u.State == UnitStateKind.Idle
                && u.Gathering is null
                && u.BuildingId is null);
            if (freeCount < 2) return;

            var candidate = state.Units.FirstOrDefault(u =>
                u.Kind == UnitKind.Villager
                && u.State == UnitStateKind.Idle
                && u.Gathering is null
                && u.BuildingId is null);
            if (candidate is null) return;
            _scoutId = candidate.Id;
        }

        // Scout existiert noch?
        var scout = state.Units.FirstOrDefault(u => u.Id == _scoutId
                                                    && u.State != UnitStateKind.Dead);
        if (scout is null)
        {
            // Der Scout ist tot: Ziel und Id vergessen, im nächsten Takt
            // wird ein neuer bestimmt.
            _scoutId = null;
            _scoutTarget = null;
            return;
        }

        // Sieht die KI ein feindliches Gebäude, hält der Scout an, wo er
        // ist — die Soldaten übernehmen ab hier (Raid).
        if (state.VisibleEnemies().Any(e => e.IsBuilding))
            return;

        // Hat er ein Ziel, das noch im Nebel liegt, und steht er nicht
        // untätig, ist er unterwegs: kein Befehl.
        if (_scoutTarget is { } target
            && !state.IsExplored(target.X, target.Y)
            && scout.State != UnitStateKind.Idle)
            return;

        // Steht er untätig, obwohl sein Ziel noch im Nebel liegt, kommt er
        // nicht hin: das Ziel kommt in die Liste der unerreichbaren.
        if (_scoutTarget is { } stuck
            && !state.IsExplored(stuck.X, stuck.Y)
            && scout.State == UnitStateKind.Idle)
        {
            _scoutUnreachable.Add(stuck);
            _scoutTarget = null;
            _scoutFails++;
        }
        else if (_scoutTarget is not null)
            _scoutFails = 0;   // das letzte Ziel ist erkundet

        // Sonst (kein Ziel, Ziel erkundet oder unerreichbar) wählt er ein
        // neues: die nächste Kachel im Nebel — die Lage des Gegners spielt
        // keine Rolle. Gibt es keine oder kommt er nirgends mehr hin, ist das
        // Erkunden beendet, und der Scout arbeitet wieder mit.
        _scoutTarget = _scoutFails >= ScoutMaxFails ? null : NextScoutTarget(state, scout);
        if (_scoutTarget is { } next)
        {
            actions.Move(scout.Id, next.X, next.Y);
            return;
        }
        _scoutDone = true;
        _scoutId = null;
    }

    /// <summary>
    /// Das nächste Erkundungsziel des Scouts (K8).
    /// VERTRAG: gibt NearestFog im Heimquadrat - x von max(0, cx - ScoutHomeRadius) bis
    /// min(state.Width - 1, cx + ScoutHomeRadius), y ebenso mit cy und state.Height, um die Mitte
    /// des Stadtzentrums (cx = tc.X + tc.Width / 2, cy = tc.Y + tc.Height / 2) - eine Kachel, ist
    /// sie das Ziel; sonst, oder ohne Stadtzentrum, NearestFog auf der ganzen Karte. Erst das
    /// eigene Dorf, dann die Fremde (Bugliste 2026-12-22, Fehler 1). Das Heimquadrat gilt nur, solange
    /// state.FindSource(Resource.Wood, cx, cy, ScoutHomeRadius) null oder eine Kachel im Nebel liefert;
    /// ist sie erkundet, kennt die KI dort Holz: gleich NearestFog auf der ganzen Karte.
    /// </summary>
    private (int X, int Y)? NextScoutTarget(IWorldState state, UnitSnapshot scout)
    {
        if (state.TownCenter is { } tc)
        {
            int cx = tc.X + tc.Width / 2, cy = tc.Y + tc.Height / 2;
            // Nur solange beim Dorf kein Holz bekannt ist - sonst fände der Scout das feindliche Dorf
            // später, und Spartas erste Welle käme rund zwei Minuten später (Messung 2026-12-22)
            if (state.FindSource(Resource.Wood, cx, cy, ScoutHomeRadius) is { } wood
                && state.IsExplored(wood.X, wood.Y))
                return NearestFog(state, scout, 0, 0, state.Width - 1, state.Height - 1);
            var home = NearestFog(state, scout,
                Math.Max(0, cx - ScoutHomeRadius), Math.Max(0, cy - ScoutHomeRadius),
                Math.Min(state.Width - 1, cx + ScoutHomeRadius), Math.Min(state.Height - 1, cy + ScoutHomeRadius));
            if (home is not null) return home;
        }
        return NearestFog(state, scout, 0, 0, state.Width - 1, state.Height - 1);
    }

    /// <summary>
    /// Die nächste Nebelkachel im Rechteck x0 bis x1, y0 bis y1 (je einschließlich).
    /// VERTRAG: unter allen Kacheln des Rechtecks, die noch im Nebel liegen (state.IsExplored
    /// false) und nicht in _scoutUnreachable stehen, die dem Scout am nächsten: kleinstes
    /// (x - scout.X)² + (y - scout.Y)², bei Gleichstand die mit dem kleineren y, dann dem
    /// kleineren x. Null, wenn es keine gibt. Die Lage des Gegners spielt keine Rolle - so
    /// erkundet der Scout vom Dorf aus nach außen.
    /// </summary>
    private (int X, int Y)? NearestFog(IWorldState state, UnitSnapshot scout, int x0, int y0, int x1, int y1)
    {
        (int X, int Y)? best = null;
        long bestDist = long.MaxValue;
        // Alle Kacheln des Rechtecks durchgehen: äußere Schleife über y, innere
        // über x. Nur ein echt kleinerer Abstand ersetzt das bisher Beste —
        // bei Gleichstand bleibt die zuerst gefundene Kachel (kleineres y,
        // dann kleineres x).
        for (int y = y0; y <= y1; y++)
        {
            for (int x = x0; x <= x1; x++)
            {
                // Erst der Abstand: Fast jede Kachel ist weiter weg als die bisher beste
                long dx = x - scout.X;
                long dy = y - scout.Y;
                long dist = dx * dx + dy * dy;
                if (dist >= bestDist) continue;
                if (state.IsExplored(x, y)) continue;          // nur Nebel
                if (_scoutUnreachable.Contains((x, y))) continue; // schon gescheitert
                bestDist = dist;
                best = (x, y);
            }
        }
        return best;
    }

    /// <summary>
    /// Angriff in Wellen (statt Einzeln-hinrennen):
    /// <list type="bullet">
    ///   <item><b>Dorfverteidigung:</b> stehen Eindringlinge (feindliche
    ///         Einheiten, sonst Gebäude) in
    ///         <see cref="AiProfile.HomeDefenseRadius"/> um das eigene
    ///         Stadtzentrum, greifen ALLE Soldaten den der Mitte am nächsten
    ///         stehenden an — sofort, ohne Heimwache, ohne Mindestgröße und
    ///         ohne Cooldown, und nie ein Ziel außerhalb des Umkreises. Das
    ///         Dorf darf nicht brennen, während die Truppe auf die
    ///         Mindestgröße wartet.</item>
    ///   <item><b>Angriffswelle:</b> ist der Feind in der Fremde, zieht die
    ///         Truppe erst los, wenn <see cref="AiProfile.RaidMinSoldiers"/>
    ///         Soldaten bereit sind UND der Cooldown abgelaufen ist.
    ///         <see cref="AiProfile.HomeGuard"/> Einheiten bleiben als
    ///         Heimwache, die nächste Welle sammelt sich währenddessen neu.</item>
    /// </list>
    /// VERTRAG Ziel der Angriffswelle (K9, Nutzer 2026-10-11: "eventuell sollte der Gegner
    /// nicht direkt das Dorfzentrum angreifen, sondern das erste Gebäude, das er sieht"): das
    /// sichtbare feindliche Gebäude (IsBuilding), das der Truppe am nächsten steht -
    /// Chebyshev-Abstand zu soldiers[soldiers.Count / 2], bei Gleichstand das erste in
    /// visible -, ohne Vorrang für das Stadtzentrum (IsTownCenter spielt keine Rolle).
    /// Seit F1 meidet die Welle bewehrte Gebäude (IsArmed - Wachturm, Stadtzentrum, Burg):
    /// sie zieht auf das nächste unbewehrte; erst wenn nur bewehrte sichtbar sind, auf das
    /// nächste bewehrte. Nur wenn gar kein Gebäude sichtbar ist, die nächste sichtbare
    /// Einheit, ebenso gemessen. Bis K9 ging die Welle geradewegs auf ein sichtbares
    /// Stadtzentrum - und ohne eins auf (0, 0), weil FirstOrDefault auf dem Struct EnemyInfo
    /// default statt null liefert: in die Ecke, wo das Stadtzentrum des Spielers steht.
    /// Das alles gilt bis zur Feudalzeit. Ab der Ritterzeit zieht die Welle auf das nächste schon gesehene Stadtzentrum
    /// (<see cref="FoeMemory.NearestTownCenter"/>); ohne ein bekanntes bleibt es bei der Regel oben.
    /// </summary>
    private void Raid(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        var visible = state.VisibleEnemies().ToList();
        _foes.Update(state, visible);

        // Soldaten ohne laufenden Auftrag; wer schon sammelt oder baut, bleibt.
        // Wer schon kämpft (HasAttack) bleibt außen vor: die KI befiehlt alle
        // 0,5 s neu, und jeder Befehl setzt den Schlagtakt (2 s Nachladezeit)
        // zurück — so würde ein Soldat nie treffen.
        var soldiers = state.Units
            .Where(u => u.Kind != UnitKind.Villager
                        && u.State != UnitStateKind.Dead
                        && u.Gathering is null
                        && u.BuildingId is null
                        && !u.HasAttack)
            .ToList();
        if (soldiers.Count == 0) return;

        // Dorfverteidigung: Eindringlinge im Umkreis des eigenen Stadtzentrums
        // (Profile.HomeDefenseRadius, Chebyshev) — zuerst feindliche Einheiten,
        // sonst die Gebäude in diesem Umkreis. Gibt es welche, greifen ALLE
        // Soldaten den der Mitte am nächsten stehenden an — ohne Heimwache und
        // nie ein Ziel außerhalb des Umkreises. Das Dorf geht vor der Welle.
        var tc = state.TownCenter;
        if (tc is not null)
        {
            int cx = tc.X + tc.Width / 2, cy = tc.Y + tc.Height / 2;
            var intruders = visible
                .Where(e => !e.IsBuilding
                    && Math.Max(Math.Abs(e.X - cx), Math.Abs(e.Y - cy)) <= Profile.HomeDefenseRadius)
                .ToList();
            if (intruders.Count == 0)
                intruders = visible.Where(e => e.IsBuilding
                    && Math.Max(Math.Abs(e.X - cx), Math.Abs(e.Y - cy)) <= Profile.HomeDefenseRadius)
                    .ToList();
            if (intruders.Count > 0)
            {
                EnemyInfo nearest = intruders[0];
                int bestDist = int.MaxValue;
                foreach (var e in intruders)
                {
                    int d = Math.Max(Math.Abs(e.X - cx), Math.Abs(e.Y - cy));
                    if (d < bestDist) { bestDist = d; nearest = e; }
                }
                foreach (var s in soldiers)
                    actions.Attack(s.Id, nearest.X, nearest.Y);
                _lastRaidTime = ctx.Time;   // Welle neu zählt
                return;
            }
        }

        // Ziel der Angriffswelle (K9): das sichtbare feindliche Gebäude
        // (IsBuilding), das der Truppe am nächsten steht — Chebyshev-Abstand
        // zu soldiers[soldiers.Count / 2], bei Gleichstand das erste in
        // visible. Ohne Vorrang für das Stadtzentrum (IsTownCenter spielt
        // keine Rolle). Seit F1 weicht die Welle schießenden Gebäuden aus
        // (IsArmed — Wachturm, Stadtzentrum, Burg): erst, wenn sonst kein
        // Gebäude sichtbar ist, zieht sie auf das nächste bewehrte. Nur wenn
        // kein Gebäude sichtbar ist, die nächste sichtbare Einheit, ebenso
        // gemessen.
        EnemyInfo? found = null;
        int raidBestDist = int.MaxValue;
        var raidBase = soldiers[soldiers.Count / 2];
        foreach (var e in visible)
        {
            if (!e.IsBuilding || e.IsArmed) continue;
            int d = Math.Max(Math.Abs(e.X - raidBase.X), Math.Abs(e.Y - raidBase.Y));
            if (d < raidBestDist) { raidBestDist = d; found = e; }
        }
        if (found is null)
        {
            // nur noch bewehrte Gebäude sichtbar (F1): das nächste davon
            foreach (var e in visible)
            {
                if (!e.IsBuilding) continue;
                int d = Math.Max(Math.Abs(e.X - raidBase.X), Math.Abs(e.Y - raidBase.Y));
                if (d < raidBestDist) { raidBestDist = d; found = e; }
            }
        }
        if (found is null)
        {
            raidBestDist = int.MaxValue;
            foreach (var e in visible)
            {
                if (e.IsBuilding) continue;
                int d = Math.Max(Math.Abs(e.X - raidBase.X), Math.Abs(e.Y - raidBase.Y));
                if (d < raidBestDist) { raidBestDist = d; found = e; }
            }
        }
        // Nichts in Sicht: Die Welle zieht auf das nächste Gebäude, das die KI schon gesehen hat. Bis 2026-12-26 griff
        // Normal nur Sichtbares an und stand nach der ersten verlorenen Welle für immer still (KI-Spiel 2).
        found ??= _foes.Nearest(raidBase.X, raidBase.Y);
        // Ab der Ritterzeit geht ein bekanntes Dorfzentrum vor: Sonst reißen die kleinen Wellen ewig Häuser in seinem
        // Schussfeld ab, die der Gegner nachbaut (KI-Spiel 2, 2026-12-27: Partien von acht bis neun Stunden)
        if (state.Age >= Age.Castle)
            found = _foes.NearestTownCenter(raidBase.X, raidBase.Y) ?? found;
        if (found is not { } target)
        {
            SearchFoe(state, actions, ctx, soldiers);
            return;
        }

        // Angriffswelle in der Fremde: Cooldown und Mindestgröße.
        // Über Wasser kommt ohnehin nur eine Schiffsladung nach der anderen an: Mit der langen Pause stünden die Gelandeten
        // allein da, und auf Inseln gewänne Normal nie
        bool overseas = tc is not null && !state.SameLand(tc.X, tc.Y, target.X, target.Y);
        double pause = overseas ? Math.Min(OverseasPauseSeconds, Profile.RaidCooldownSeconds) : Profile.RaidCooldownSeconds;
        if (ctx.Time - _lastRaidTime < pause) return;
        if (soldiers.Count < Profile.RaidMinSoldiers) return;
        int toRaid = Math.Max(1, soldiers.Count - Profile.HomeGuard);

        for (int i = 0; i < toRaid; i++)
            actions.Attack(soldiers[i].Id, target.X, target.Y);
        _lastRaidTime = ctx.Time;
    }

    /// <summary>Höchstens so viele Sekunden liegen zwischen zwei Wellen, wenn das Ziel auf einer anderen Insel steht.</summary>
    private const double OverseasPauseSeconds = 8;

    /// <summary>Die gesehenen Gebäude der Gegner, für <see cref="Raid"/>.</summary>
    private readonly FoeMemory _foes = new();

    /// <summary>So oft (Sekunden) bekommt der Späher der Stufe Normal höchstens ein neues Ziel.</summary>
    private const double SearchSeconds = 20;

    private double _searchAt = -SearchSeconds;
    private int _searchStep;

    /// <summary>
    /// Kein Gegner bekannt, aber genug Soldaten für eine Welle: Einer sucht. Er geht zur nächsten Kachel im Nebel; ist
    /// alles erkundet (etwa nach dem Laden, dann fehlt das Gedächtnis), der Reihe nach über ein Raster der Karte.
    /// </summary>
    private void SearchFoe(IWorldState state, IWorldActions actions, AiContext ctx, List<UnitSnapshot> soldiers)
    {
        if (soldiers.Count < Profile.RaidMinSoldiers || ctx.Time - _searchAt < SearchSeconds) return;
        _searchAt = ctx.Time;
        var scout = soldiers.FirstOrDefault(u => u.Id == _searcher) ?? soldiers[^1];
        // Steht er noch da, obwohl er losgeschickt wurde, kommt er dort nicht hin
        if (_searchGoal is { } old && _searcher == scout.Id && !state.IsExplored(old.X, old.Y) && scout.State == UnitStateKind.Idle)
            _scoutUnreachable.Add(old);
        _searcher = scout.Id;
        _searchGoal = NearestFog(state, scout, 0, 0, state.Width - 1, state.Height - 1);
        var goal = _searchGoal ?? GridPoint(state, _searchStep++);
        actions.Move(scout.Id, goal.X, goal.Y);
    }

    private int _searcher = -1;
    private (int X, int Y)? _searchGoal;

    /// <summary>Punkt <paramref name="step"/> eines Rasters von 4 x 3 Punkten über der Karte.</summary>
    private static (int X, int Y) GridPoint(IWorldState state, int step)
        => ((2 * (step % 4) + 1) * state.Width / 8, (2 * (step / 4 % 3) + 1) * state.Height / 6);

    // ---------------------------------------------------------------------
    // Verteidigung: „unter Angriff" erkennen und sofort zurückschlagen
    // ---------------------------------------------------------------------
    /// <summary>
    /// Steht die Siedlung unter Feuer? Maßgabe: entweder
    ///   a) ein sichtbarer Feind in Sichtweite des Dorfzentrums
    ///      (ThreatRadius), ODER
    ///   b) die eigene Siedlung hat binnen
    ///      <see cref="UnderAttackWindowSeconds"/> einen Treffer
    ///      kassiert (Einheit oder Gebäude) und es ist ein sichtbarer
    ///      Feind in Reichweite.
    ///
    /// Vor beiden gilt: greift ein sichtbarer feindlicher Soldat (kein
    /// Gebäude) gerade etwas des Owners an (IsAttackingUs), ist die
    /// Siedlung bedroht — egal wie weit er vom Stadtzentrum entfernt
    /// steht; der nächstgelegene davon wird als Bedrohung gemeldet.
    ///
    /// <paramref name="threat"/> ist dann der sichtbare Feind, der
    /// zum Schaden kam; die Methode liefert true.
    ///
    /// Ein nur sichtbarer Feind in der Ferne reicht NICHT — dafür gibt
    /// es Defense (kleine lokale Beule) und Raid (Angriffswelle).
    /// </summary>
    private static bool SettlementUnderThreat(IWorldState state, out EnemyInfo threat)
    {
        threat = default;
        var enemies = state.VisibleEnemies();
        if (enemies.Count == 0) return false;

        int cx, cy;
        if (state.TownCenter is { } tc) { cx = tc.X + tc.Width / 2; cy = tc.Y + tc.Height / 2; }
        else if (state.Units.FirstOrDefault() is { } u0) { cx = u0.X; cy = u0.Y; }
        else return false;   // ohne Stadtzentrum und Einheiten gibt es nichts zu verteidigen

        // Vor allen anderen Bedingungen: ein sichtbarer feindlicher Soldat
        // (kein Gebäude), der gerade etwas des Owners angreift (IsAttackingUs),
        // macht die Siedlung bedroht — egal wie weit er vom Stadtzentrum
        // entfernt steht (z. B. ein Haus oder Lager weiter draußen).
        EnemyInfo? attacker = null;
        int attackerDist = int.MaxValue;
        foreach (var e in enemies)
        {
            if (e.IsBuilding || !e.IsAttackingUs) continue;
            int d = Math.Max(Math.Abs(e.X - cx), Math.Abs(e.Y - cy));
            if (d < attackerDist) { attackerDist = d; attacker = e; }
        }
        if (attacker is { } a)
        {
            threat = a;
            return true;
        }

        EnemyInfo closest = enemies[0];
        int closestDist = int.MaxValue;
        foreach (var e in enemies)
        {
            int d = Math.Max(Math.Abs(e.X - cx), Math.Abs(e.Y - cy));
            if (d < closestDist) { closestDist = d; closest = e; }
        }

        // Bedingung a: naher sichtbarer Feind — Alarm auch ohne eigenen Treffer,
        // denn "Feind 5 Kacheln vom TC" ist eine Bedrohung, ein Angriff im
        /// Sinne von "ich muss sofort zurückschlagen" — nicht der
        /// "unter Feuer"-Zustand, den man nur über Treffer kennt.
        if (closestDist <= ThreatRadius)
        {
            threat = closest;
            return true;
        }

        // Bedingung b: frischer Schaden + sichtbarer Feind in Reichweite.
        bool freshHit = state.LastDamageAt > 0d
            && state.WorldTime - state.LastDamageAt <= UnderAttackWindowSeconds;
        if (freshHit && closestDist <= Math.Max(ThreatRadius, 6))
        {
            threat = closest;
            return true;
        }

        return false;
    }

    /// <summary>
    /// Ob die Bedrohung dem eigenen Dorf gilt. Nein nur, wenn höchstens Profile.HomeDefenseRadius von ihr eigene Soldaten
    /// stehen, aber kein eigenes Gebäude und kein Dorfbewohner: dann kämpft bloß die Welle in der Fremde. Als Gegenwehr
    /// liefe sonst jeder frische Soldat einzeln hinterher, ohne Pause und Mindestgröße (Nutzer 2026-12-28: „der KI normal
    /// mode ist etwas zu stark“).
    /// </summary>
    private bool ThreatensHome(IWorldState state, EnemyInfo threat)
    {
        int reach = Profile.HomeDefenseRadius;
        if (state.Buildings.Any(b => threat.X >= b.X - reach && threat.X < b.X + b.Width + reach
                                     && threat.Y >= b.Y - reach && threat.Y < b.Y + b.Height + reach))
            return true;
        var near = state.Units.Where(u => u.State != UnitStateKind.Dead
                                          && Math.Max(Math.Abs(threat.X - u.X), Math.Abs(threat.Y - u.Y)) <= reach).ToList();
        return near.Count == 0 || near.Any(u => u.Kind == UnitKind.Villager);
    }

    /// <summary>
    /// Sofortige Gegenwehr: alle ungebundenen eigenen <b>Soldaten</b> greifen die
    /// Bedrohung an, ohne Mindestgröße und ohne Cooldown. Einheiten, die gerade
    /// laufen, zuschlagen oder sammeln (Moving, Returning, Gathering), bleiben
    /// ihrem Ziel treu: ein erneutes Befeehlen würde den Schlagtakt zurücksetzen.
    ///
    /// Eigene Dorfbewohner werden <b>nicht</b> mehr befohlen zu kämpfen (B2: sie
    /// fliehen statt befohlen zu kämpfen — ein Befehl würde ihre Flucht zunichte
    /// machen); sie arbeiten weiter oder fliehen von selbst. Der
    /// <c>villagersOnly</c>-Schalter ist damit leer laufend erhalten: er heißt
    /// „nur Dorfbewohner", und die sind ausgeschlossen.
    /// </summary>
    private void CounterAttack(IWorldState state, IWorldActions actions, EnemyInfo threat, AiContext ctx,
                               bool villagersOnly = false)
    {
        ctx.Log?.Invoke($"VERTEIDIGUNG: Feind bei ({threat.X},{threat.Y}) — "
            + (threat.IsBuilding ? "Gebäude" : "Einheit") + " zurückschlagen");

        // Soldaten (kein Dorfbewohner) kommen in jedem Zustand außer Dead mit —
        // auch wenn sie gerade laufen (Moving): sie sind die eigentliche
        // Gegenwehr. Dorfbewohner werden nicht mehr befohlen (B2: Flucht). Für
        // alle gilt: nicht sammeln, nicht bauen und nicht schon im Kampf
        // (HasAttack) — ein neuer Befehl würde den Schlagtakt (2 s) zurücksetzen
        // und den laufenden Angriff zerschlagen. villagersOnly heißt: nur Dorfbewohner
        // — die sind jetzt ausgeschlossen, also bleibt leer (die Soldaten führen
        // bei Aufstellung Army.Tick).
        var free = state.Units.Where(u =>
            u.State != UnitStateKind.Dead
            && u.Kind != UnitKind.Villager
            && !villagersOnly
            && u.Gathering is null
            && u.BuildingId is null
            && !u.HasAttack).ToList();
        foreach (var u in free)
            actions.Attack(u.Id, threat.X, threat.Y);
    }

    /// <summary>
    /// Soldaten ausbilden: die Kaserne bildet Milizen, der Schießstand
    /// Bogenschützen. Die KI reihst ein, solange <see cref="SoldierTarget"/>
    /// (im Feld plus in Produktion) noch nicht erreicht sind und die
    /// Bevölkerungsgrenze Platz lässt. Dorfbewohnerbildung bleibt die
    /// Rücklage — Soldaten nur, wenn Pop und Rohstoffe übrig sind. F2: zuerst wird das Lagebild
    /// (_seen) aus den sichtbaren Feinden aufgefrischt, und jeder Wunsch geht über CounterChoice.For -
    /// gegen gesehene Reiter Speerkämpfer, gegen Schützen Plänkler, ab der Ritterzeit Ritter.
    /// F17: ohne gemischte Armee (Standard) bestellt er vor der Kaserne zusätzlich einen Schützen in der
    /// fertigen eigenen Burg (ab Age.Castle), solange seine Schützen (Kind Archer, lebend und eingereiht)
    /// weniger als Profile.SoldierTarget / 4 sind; danach geht es mit der Kaserne weiter wie bisher.
    /// </summary>
    private void TrainSoldiers(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        // F2: das Lagebild auffrischen, sobald gegnerische Soldaten zu sehen sind
        var sight = EnemyPicture.Of(state.VisibleEnemies());
        if (sight.Soldiers > 0)
            _seen = sight;
        if (state.TownCenter is null) return;
        if (state.AgeTarget is not null) return;              // Aufstieg blockiert
        if (state.PopulationCount >= state.PopulationCapacity) return;
        if (FieldsFirst(state, ctx)) return;
        // Ohne Schiffe käme die Armee nie hinüber: Bei leerer Karte bleiben Holz und Plätze zuerst für sie frei
        if (Army is { LastStand.Active: true } && state.TransportsMissing is > 0 and var ships
            && (state.PopulationCount + ships >= state.PopulationCapacity || state.Resources.Wood < LastStand.ShipWood)
            && !SettlementUnderThreat(state, out _))
        {
            // Mehr als eine Heimwache nicht: Jede Miliz kostet das Gold, das für das Holz des Schiffs fehlt
            if (state.PopulationCount + ships < state.PopulationCapacity
                && state.Units.Count(u => u.Kind != UnitKind.Villager && u.State != UnitStateKind.Dead) + QueuedArmy(state) < LastStand.Guard)
                actions.TrainSoldier(BuildingType.Barracks, UnitKind.Militia);
            return;
        }

        // Wie viele Soldaten stehen im Feld (alive, nicht Dorfbewohner)?
        int inField = state.Units.Count(u => u.Kind != UnitKind.Villager
                                             && u.State != UnitStateKind.Dead);
        // Bugliste 2026-12-20 (4): das Soll zählt die Warteschlange mit, sonst reiht die KI jede halbe
        // Sekunde weiter ein, bis die ersten fertig sind (gemessen: 19 Milizen bei Soll 8)
        int goal = SoldierGoal(state);
        if (inField + QueuedArmy(state) >= goal) return;

        // Gemischte Armee nach Anteilen (Defense, Sparta); sonst wie bisher. Die gemischte Armee
        // zählt die Warteschlangen mit: sonst reiht die KI jede halbe Sekunde weiter Milizen ein,
        // bis die ersten fertig sind, und das Soll ist voll, bevor die Feudalzeit Schießstand und
        // Stall freigibt (gemessen 2026-11-07: Defense mit 21 Milizen, 0 Bogenschützen).
        if (Profile.ArcherPercent > 0 || Profile.CavalryPercent > 0 || Profile.SiegePercent > 0)
        {
            int queued = QueuedArmy(state);
            if (inField + queued >= goal) return;
            TrainMixedArmy(state, actions);
            // Leere Karte: Holz kommt nur noch vom Markt, Nahrung gibt es genug - Milizen füllen die Armee auf
            if (Army is { LastStand.Active: true })
                actions.TrainSoldier(BuildingType.Barracks, UnitKind.Militia);
            return;
        }

        // F17: ohne gemischte Armee bildet die fertige eigene Burg zusätzlich Schützen aus,
        // solange deren Bestand (im Feld plus eingereiht) unter einem Viertel des Solls liegt.
        int archers = state.Units.Count(u => u.Kind == UnitKind.Archer
                                             && u.State != UnitStateKind.Dead)
                      + state.QueuedSoldiers(UnitKind.Archer);
        if (archers < Profile.SoldierTarget / 4
            && TrainingPlace(state, BuildingType.ArcheryRange, UnitKind.Archer) == BuildingType.Castle)
            actions.TrainSoldier(BuildingType.Castle, UnitKind.Archer);

        // Kaserne zuerst (Milizen), dann Schießstand (Bogenschützen).
        var barracks = state.Buildings.FirstOrDefault(b =>
            b.Type == BuildingType.Barracks && b.IsComplete);
        if (barracks is not null)
        {
            actions.TrainSoldier(BuildingType.Barracks, CounterChoice.For(UnitKind.Militia, state.Age, _seen, state.Resources));
            return;
        }
        var range = state.Buildings.FirstOrDefault(b =>
            b.Type == BuildingType.ArcheryRange && b.IsComplete);
        if (range is not null)
        {
            var kind = CounterChoice.For(UnitKind.Archer, state.Age, _seen, state.Resources);
            actions.TrainSoldier(TrainingPlace(state, BuildingType.ArcheryRange, kind), kind);
        }
    }

    /// <summary>Ab so viel Stein baut der Computergegner seine Burg (F17); sie kostet 650.</summary>
    public const int CastleStone = 650;

    /// <summary>
    /// Wo Schützen ausgebildet werden (F17).
    /// VERTRAG: BuildingType.Castle, wenn kind UnitKind.Archer ist, state.Age mindestens Age.Castle und eine eigene
    /// fertige Burg steht - dort heißt der Schütze Langbogenschütze. Sonst building unverändert (Plänkler
    /// kommen immer aus dem Schießstand). Jeder TrainSoldier-Aufruf für den Schießstand geht hierdurch,
    /// mit der Art, die CounterChoice.For schon gewählt hat.
    /// </summary>
    public static BuildingType TrainingPlace(IWorldState state, BuildingType building, UnitKind kind)
        => kind == UnitKind.Archer
           && state.Age >= Age.Castle
           && state.Buildings.Any(b => b.Type == BuildingType.Castle && b.IsComplete)
            ? BuildingType.Castle
            : building;

    /// <summary>So viel Gold muss für einen Mönch da sein: 100 kostet er, der Rest bleibt für den
    /// nächsten Soldaten.</summary>
    public const int MonkGold = 140;

    /// <summary>
    /// Mönche (F16): im fertigen Kloster, bis Profile.MonkTarget erreicht ist (lebende und eingereihte).
    /// Die Armee geht vor: unter Profile.AgeUpArmy Soldaten, während eines Aufstiegs, an der
    /// Bevölkerungsgrenze und unter <see cref="MonkGold"/> Gold keiner.
    /// </summary>
    private void TrainMonks(IWorldState state, IWorldActions actions)
    {
        if (state.Monks.Count + state.QueuedSoldiers(UnitKind.Monk) >= Profile.MonkTarget
            || state.AgeTarget is not null || state.PopulationCount >= state.PopulationCapacity
            || state.Resources.Gold < MonkGold
            || !state.Buildings.Any(b => b.Type == BuildingType.Monastery && b.IsComplete)
            || state.Units.Count(u => u.Kind != UnitKind.Villager && u.State != UnitStateKind.Dead) < Profile.AgeUpArmy)
            return;
        actions.TrainSoldier(BuildingType.Monastery, UnitKind.Monk);
    }

    /// <summary>
    /// Gemischte Ausbildung nach den Anteilen des Profils (Defense, Sparta; Nutzer 2026-11-07:
    /// „Hier werden die Fähigkeiten der Soldaten berücksichtigt"): Nahkämpfer aus der Kaserne,
    /// Bogenschützen aus dem Schießstand, Reiter aus dem Stall - wer am weitesten unter seinem
    /// Anteil liegt, wird zuerst ausgebildet.
    /// VERTRAG:
    /// - Gezählt werden die lebenden eigenen Soldaten (state.Units mit Kind nicht Villager und State
    ///   nicht Dead) nach Art: melee = Kind Militia oder Spearman, archers = Kind Archer, cavalry =
    ///   Kind Cavalry; total = alle diese Soldaten (auch Catapult). Dazu kommen jeweils die
    ///   eingereihten (state.QueuedSoldiers je Art; total auch Catapult).
    /// - Kandidaten in dieser Reihenfolge: (BuildingType.Barracks, UnitKind.Militia, Anteil
    ///   100 - Profile.ArcherPercent - Profile.CavalryPercent, Bestand melee),
    ///   (BuildingType.ArcheryRange, UnitKind.Archer, Profile.ArcherPercent, archers),
    ///   (BuildingType.Stable, UnitKind.Cavalry, Profile.CavalryPercent, cavalry).
    ///   Ein Kandidat zählt nur, wenn sein Anteil größer 0 ist, ein eigenes FERTIGES Gebäude dieses
    ///   Typs steht (state.Buildings, IsComplete) und - nur für ArcheryRange und Stable -
    ///   state.Age mindestens Age.Feudal ist.
    /// - Fehlbetrag eines Kandidaten (double): Anteil * (total + 1) / 100.0 - Bestand.
    /// - Jeder Kandidat mit Fehlbetrag größer 0 bekommt actions.TrainSoldier(Gebäude, Art), absteigend
    ///   nach Fehlbetrag, bei Gleichstand in der Kandidatenreihenfolge (stabil sortieren).
    /// - F2: jeder Ausbildungswunsch geht als CounterChoice.For(Art, state.Age, _seen, state.Resources)
    ///   hinaus - Speerkämpfer gegen Reiter, Plänkler gegen Schützen, ab der Ritterzeit Ritter.
    /// - Hat kein Kandidat einen Fehlbetrag größer 0, steht aber eine fertige eigene Kaserne, bildet
    ///   sie eine Miliz aus (actions.TrainSoldier(BuildingType.Barracks, UnitKind.Militia)) - aber nur,
    ///   solange melee unter dem Nahkampf-Anteil des Solls liegt: Aufrunden von
    ///   (100 - ArcherPercent - CavalryPercent) * SoldierTarget / 100. Sonst füllten in der Dunklen
    ///   Zeit (Schießstand und Stall bilden noch nicht aus) Milizen das ganze Soll, und ab der
    ///   Feudalzeit bliebe kein Platz für Bogenschützen und Reiter (gemessen 2026-11-07: Sparta
    ///   nach 30 min mit 23 Milizen, 1 Bogenschützen, 0 Reitern).
    /// </summary>
    private void TrainMixedArmy(IWorldState state, IWorldActions actions)
    {
        int melee = state.Units.Count(u => (u.Kind == UnitKind.Militia || u.Kind == UnitKind.Spearman)
                                          && u.State != UnitStateKind.Dead)
                    + state.QueuedSoldiers(UnitKind.Militia) + state.QueuedSoldiers(UnitKind.Spearman);
        int archers = state.Units.Count(u => u.Kind == UnitKind.Archer
                                             && u.State != UnitStateKind.Dead)
                      + state.QueuedSoldiers(UnitKind.Archer);
        int cavalry = state.Units.Count(u => u.Kind == UnitKind.Cavalry
                                             && u.State != UnitStateKind.Dead)
                      + state.QueuedSoldiers(UnitKind.Cavalry);
        int siege = state.Units.Count(u => u.Kind == UnitKind.Catapult
                                             && u.State != UnitStateKind.Dead)
                    + state.QueuedSoldiers(UnitKind.Catapult);
        int total = state.Units.Count(u => u.Kind != UnitKind.Villager
                                          && u.State != UnitStateKind.Dead)
                    + QueuedArmy(state);

        // Kein Platz für die Werkstatt: der Anteil der Geräte geht an die Nahkämpfer
        int siegeShare = _noSiegeSpot && !state.Buildings.Any(b => b.Type == BuildingType.SiegeWorkshop)
            ? 0 : Profile.SiegePercent;
        int meleeShare = 100 - Profile.ArcherPercent - Profile.CavalryPercent - siegeShare;
        var candidates = new List<(BuildingType Building, UnitKind Kind, int Share, int Have)>
        {
            (BuildingType.Barracks,    UnitKind.Militia, meleeShare, melee),
            (BuildingType.ArcheryRange, UnitKind.Archer, Profile.ArcherPercent, archers),
            (BuildingType.Stable,      UnitKind.Cavalry, Profile.CavalryPercent, cavalry),
            // F15: Belagerungsgeräte (Sparta) — Katapulte aus der Werkstatt, ab der Ritterzeit
            (BuildingType.SiegeWorkshop, UnitKind.Catapult, siegeShare, siege),
        };
        candidates = candidates
            .Where(c => c.Share > 0
                        && state.Buildings.Any(b => b.Type == c.Building && b.IsComplete)
                        && (c.Building != BuildingType.ArcheryRange
                            || state.Age >= Age.Feudal)
                        && (c.Building != BuildingType.Stable
                            || state.Age >= Age.Feudal)
                        && (c.Building != BuildingType.SiegeWorkshop
                            || state.Age >= Age.Castle))
            .ToList();

        var ordered = candidates
            .Select(c => (c, Shortfall: c.Share * (total + 1) / 100.0 - c.Have))
            .Where(x => x.Shortfall > 0)
            .OrderByDescending(x => x.Shortfall)
            .ToList();

        if (ordered.Count > 0)
        {
            foreach (var x in ordered)
            {
                var kind = CounterChoice.For(x.c.Kind, state.Age, _seen, state.Resources);
                actions.TrainSoldier(TrainingPlace(state, x.c.Building, kind), kind);
            }
            return;
        }

        // Miliz-Rückfallregel: die Armee wächst weiter, bis TrainSoldiers
        // am Soll (SoldierTarget) aufhört - Milizen aber nur bis zu ihrem Anteil am Soll.
        // Der Deckel bleibt nie unter der Aufstieg-Mindestarmee: in der Dunklen Zeit
        // bilden Schießstand und Stall noch nicht aus, und bliebe der Deckel unter
        // AgeUpArmy, wartete die Armee für immer unterhalb der Mindestruppe, statt
        // aufzusteigen (gemessen 2026-11-15: Sparta mit 25 % Nahkampf-Anteil = Deckel 5
        // < AgeUpArmy 6 - steckte 30 min in der Dunklen Zeit fest).
        int meleeCap = Math.Max(Profile.AgeUpArmy,
                        (meleeShare * (total >= Profile.SoldierTarget ? SoldierGoal(state) : Profile.SoldierTarget) + 99) / 100);
        if (melee < meleeCap
            && state.Buildings.Any(b => b.Type == BuildingType.Barracks && b.IsComplete))
            actions.TrainSoldier(BuildingType.Barracks, CounterChoice.For(UnitKind.Militia, state.Age, _seen, state.Resources));
    }

    /// <summary>
    /// Militärgebäude nach dem Profil (Teil von PlanBuilding, nach dem Schießstand): ein Stall für
    /// die Reiter (Sparta) und Wachtürme am Dorf (Defense, „bereitet sich auf Attacken vor").
    /// VERTRAG:
    /// - Stall: Profile.CavalryPercent größer 0, AgeRules.IsUnlocked(BuildingType.Stable, state.Age),
    ///   state.Resources.Wood mindestens 175, eine FERTIGE eigene Kaserne steht (Type Barracks,
    ///   IsComplete) und es gibt noch keinen eigenen Stall (Type Stable, auch keine Baustelle) →
    ///   TryBuildNear(state, actions, workers, BuildingType.Stable, workersFor: 1, allowPool: true,
    ///   anchor: null); gelingt das, sofort true.
    /// - Wachturm: Profile.TowerCount größer 0, AgeRules.IsUnlocked(BuildingType.Tower, state.Age),
    ///   weniger als Profile.TowerCount eigene Türme (Type Tower, fertig oder Baustelle), keine
    ///   Turm-Baustelle offen (Type Tower mit IsComplete false), state.Resources.Stone mindestens 125
    ///   und state.Resources.Wood mindestens 50 → TryBuildNear(state, actions, workers,
    ///   BuildingType.Tower, workersFor: 2, allowPool: true, anchor: null); gelingt das, true.
    /// - Erst der Stall, dann der Turm; sonst false.
    /// </summary>
    /// <summary>Das Soll an Soldaten: SoldierTarget, bei vollem Lager FullStoreSoldiers, wenn das mehr ist.</summary>
    private int SoldierGoal(IWorldState state)
        => Army is { LastStand.Active: true } ? LastStand.Army : state.Resources.Food >= AiProfile.FullFood && state.Resources.Wood >= AiProfile.FullWood
            ? Math.Max(Profile.SoldierTarget, Profile.FullStoreSoldiers) : Profile.SoldierTarget;

    /// <summary>Alle eingereihten Soldaten (ohne Dorfbewohner).</summary>
    private static int QueuedArmy(IWorldState state)
        => state.QueuedSoldiers(UnitKind.Militia) + state.QueuedSoldiers(UnitKind.Spearman)
           + state.QueuedSoldiers(UnitKind.Archer) + state.QueuedSoldiers(UnitKind.Cavalry)
           + state.QueuedSoldiers(UnitKind.Catapult);

    /// <summary>Für die Belagerungswerkstatt war beim letzten Versuch kein Platz (Bugliste 2026-12-23-2): dann bekommen
    /// die Nahkämpfer den Anteil der Geräte, sonst bliebe die Armee für immer unter ihrem Soll.</summary>
    private bool _noSiegeSpot;

    private bool PlanArmyBuildings(IWorldState state, IWorldActions actions, List<UnitSnapshot> workers)
    {
        // Stall (Reiter, Sparta)
        if (Profile.CavalryPercent > 0
            && AgeRules.IsUnlocked(BuildingType.Stable, state.Age)
            && state.Resources.Wood >= 175
            && state.Buildings.Any(b => b.Type == BuildingType.Barracks && b.IsComplete)
            && !state.Buildings.Any(b => b.Type == BuildingType.Stable))
        {
            if (TryBuildNear(state, actions, workers, BuildingType.Stable, workersFor: 1, allowPool: true, anchor: null))
                return true;
        }

        // F15: Belagerungswerkstatt (Sparta) ab der Ritterzeit — 200 Holz kosten sie und
        // die Katapulte dahinter 160 Holz + 135 Gold; beides zusammen will die Reserve
        // 320 Holz, damit nicht Werkstatt und Goldausbildung um denselben Batzen streiten.
        if (Profile.SiegePercent > 0
            && AgeRules.IsUnlocked(BuildingType.SiegeWorkshop, state.Age)
            && state.Resources.Wood >= 320
            && state.Buildings.Any(b => b.Type == BuildingType.Barracks && b.IsComplete)
            && !state.Buildings.Any(b => b.Type == BuildingType.SiegeWorkshop))
        {
            // Wie beim Markt: ohne Platz mit Abstand darf sie an Häuser und Kasernen grenzen
            _noSiegeSpot = !TryBuildNear(state, actions, workers, BuildingType.SiegeWorkshop, workersFor: 2, allowPool: true, anchor: null)
                && !TryBuildNear(state, actions, workers, BuildingType.SiegeWorkshop, workersFor: 2, allowPool: true, anchor: null,
                                 gapOnlyToDropOffs: true);
            if (!_noSiegeSpot)
                return true;
        }

        // Wachtürme (Defense)
        if (Profile.TowerCount > 0
            && AgeRules.IsUnlocked(BuildingType.Tower, state.Age)
            && state.Buildings.Count(b => b.Type == BuildingType.Tower) < Profile.TowerCount
            && !state.Buildings.Any(b => b.Type == BuildingType.Tower && !b.IsComplete)
            && state.Resources.Stone >= 125
            && state.Resources.Wood >= 50)
        {
            if (TryBuildNear(state, actions, workers, BuildingType.Tower, workersFor: 2, allowPool: true, anchor: null))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Ein Bauplatz im Ring um einen Anker suchen (nahe → weit), die
    /// Baustelle anlegen und <paramref name="workersFor"/> Arbeiter dazu
    /// schicken — freie zuerst, bei Bedarf aufgefüllt aus dem Sammelpool
    /// (nur wenn <paramref name="allowPool"/>). <paramref name="anchor"/>
    /// ist die Quell-Kachel (z. B. der Wald für das Lagelager); ist sie
    /// null, wird um das Stadtzentrum gebaut (Haus, Kaserne, Farm). True,
    /// wenn die Baustelle stand.
    /// </summary>
    /// <summary>Braucht die KI ein weiteres Feld? Nur so viele, wie ihre Bauern füllen (Nutzer 2026-12-23: „nur soviel
    /// Farmen wie nötig“): auf jeder Feldkachel arbeitet einer, auf 3×3 Kacheln also neun. Die Zahl der Bauern ist der
    /// Nahrungsanteil des Zeitalters an allen lebenden und eingereihten Dorfbewohnern, mindestens ein Feld.</summary>
    private bool NeedsFarm(IWorldState state)
    {
        var weights = Profile.WarriorPeople ? WarriorWeightsFor(state.Age) : WeightsFor(state.Age);
        int villagers = state.Units.Count(u => u.Kind == UnitKind.Villager && u.State != UnitStateKind.Dead)
                        + state.VillagerTrainingCount;
        double farmers = villagers * weights[Resource.Food] / weights.Values.Sum();
        int size = BuildingRules.SizeOf(BuildingType.Farm);
        int perFarm = size * size;
        int farms = Math.Max(1, (int)Math.Ceiling(farmers / perFarm));
        // Auf leergesammeltem Land gibt es nur noch Feldarbeit: Platz für alle
        if (LandIsEmpty)
            farms = Math.Max(farms, villagers / perFarm);
        return state.FarmTiles < farms * perFarm;
    }

    /// <summary>Der freigehaltene Bauplatz (linke obere Kachel) für _spotFor, solange das Gebäude nicht steht.</summary>
    private (int X, int Y)? _spot;

    private BuildingType _spotFor = BuildingType.Market;
    private double _nextSpotSearch;

    /// <summary>Wofür ein Platz freizuhalten ist: zuerst der Markt, danach auf Inseln (eigener Hafen) die
    /// Belagerungswerkstatt (Bugliste 2026-12-23-2); sonst null.</summary>
    private BuildingType? NextReserved(IWorldState state)
    {
        if (!state.Buildings.Any(b => b.Type == BuildingType.Market))
            return BuildingType.Market;
        return Profile.SiegePercent > 0
               && state.Buildings.Any(b => b.Type == BuildingType.Dock)
               && !state.Buildings.Any(b => b.Type == BuildingType.SiegeWorkshop)
            ? BuildingType.SiegeWorkshop : null;
    }

    /// <summary>Hält früh einen Platz für das nächste große Gebäude frei (NextReserved; Nutzer 2026-12-23): auf der Insel füllten Häuser und Felder
    /// das Land, für 4×4 Kacheln war keiner mehr da. Steht dort nur gerade jemand, bleibt der Platz reserviert; erst ein
    /// eigenes Gebäude darauf hebt ihn auf. Gesucht wird höchstens alle 10 s.</summary>
    private void ReserveSpot(IWorldState state, AiContext ctx)
    {
        if (NextReserved(state) is not { } type)
        {
            _spot = null;
            return;
        }
        if (type != _spotFor)
        {
            _spotFor = type;
            _spot = null;
            _nextSpotSearch = 0d;
        }
        int size = BuildingRules.SizeOf(type);
        if (_spot is { } old)
        {
            if (!state.Buildings.Any(b => Overlaps(b, old.X, old.Y, size, 0)))
                return;
            _spot = null;
        }
        if (ctx.Time < _nextSpotSearch)
            return;
        _nextSpotSearch = ctx.Time + 10d;
        var tc = state.TownCenter!;
        int cx = tc.X + tc.Width / 2, cy = tc.Y + tc.Height / 2;
        // Erst mit etwas Abstand zum Stadtzentrum, dort sollen Häuser und Felder hin
        foreach (int r in Enumerable.Range(6, BuildSpotRadius - 5).Concat(new[] { 5, 4, 3 }))
            for (int x = cx - r; x <= cx + r; x++)
                for (int y = cy - r; y <= cy + r; y++)
                {
                    if (Math.Max(Math.Abs(x - cx), Math.Abs(y - cy)) != r
                        || x < 0 || y < 0 || x + size > state.Width || y + size > state.Height
                        || !state.IsExplored(x, y) || !state.CanPlace(type, x, y, size)
                        || state.Buildings.Any(b => Overlaps(b, x, y, size, 1)))
                        continue;
                    _spot = (x, y);
                    return;
                }
    }

    /// <summary>Berührt das Gebäude die Fläche von size × size Kacheln ab (x, y), um gap Kacheln vergrößert?</summary>
    private static bool Overlaps(BuildingSnapshot b, int x, int y, int size, int gap)
        => x - gap < b.X + b.Width && x + size + gap > b.X
           && y - gap < b.Y + b.Height && y + size + gap > b.Y;

    /// <summary>Auf der Insel (eigener Hafen) kommt der Markt vor allem anderen: ohne ihn gibt es dort bald kein Gold
    /// mehr. True = der Markt ist begonnen, oder die KI spart das Holz dafür. Findet sich kein Platz mit Abstand, darf
    /// er an Häuser und Kasernen grenzen, nicht aber ans Stadtzentrum, an Lager oder den Hafen.</summary>
    private bool HoldForMarket(IWorldState state, IWorldActions actions, List<UnitSnapshot> workers)
    {
        if (!AgeRules.IsUnlocked(BuildingType.Market, state.Age)
            || !state.Buildings.Any(b => b.Type == BuildingType.Dock)
            || state.Buildings.Any(b => b.Type == BuildingType.Market))
            return false;
        if (state.Resources.Wood < 175)
            return true;
        return TryBuildNear(state, actions, workers, BuildingType.Market, workersFor: 2, allowPool: true, anchor: null)
            || TryBuildNear(state, actions, workers, BuildingType.Market, workersFor: 2, allowPool: true, anchor: null,
                            gapOnlyToDropOffs: true);
    }

    private static bool IsDropOff(BuildingType type)
        => type is BuildingType.TownCenter or BuildingType.Mill or BuildingType.LumberCamp
            or BuildingType.MiningCamp or BuildingType.Dock;

    private bool TryBuildNear(IWorldState state, IWorldActions actions,
        List<UnitSnapshot> workers, BuildingType type,
        int workersFor, bool allowPool, (int X, int Y)? anchor, bool gapOnlyToDropOffs = false)
    {
        int size = BuildingRules.SizeOf(type);
        var tc = state.TownCenter!;
        // Einmal je Suche: jeder Zugriff auf state.Buildings baut alle Schnappschüsse neu
        var buildings = state.Buildings;

        // Anker: die Quell-Kachel selbst (Gebäude 3×3 groß → der Ring
        // beginnt bei der Kachel direkt daneben) oder die Dorfmitte.
        int cx, cy;
        if (anchor is { } a)
        {
            cx = a.X; cy = a.Y;
        }
        else
        {
            cx = tc.X + tc.Width / 2;
            cy = tc.Y + tc.Height / 2;
        }

        var b0 = BuildSpotRadius;
        int x0 = Math.Max(0, cx - b0);
        int y0 = Math.Max(0, cy - b0);
        int x1 = Math.Min(state.Width - 1, cx + b0);
        int y1 = Math.Min(state.Height - 1, cy + b0);

        // Eine Kachel Abstand zu jedem eigenen Gebäude (auch Baustellen): die Grundfläche um eine Kachel vergrößert darf
        // kein eigenes Gebäude berühren — sonst mauern Haus und Kaserne das Stadtzentrum ein, und die Sammler mit
        // voller Last finden keinen Weg zur Abgabestelle. Einmal je Suche gemerkt, welche Ecken (x, y) zu nah liegen.
        var tooClose = new bool[x1 - x0 + 1, y1 - y0 + 1];
        foreach (var b in buildings)
        {
            if (gapOnlyToDropOffs && !IsDropOff(b.Type)) continue;
            for (int x = Math.Max(x0, b.X - size); x <= Math.Min(x1, b.X + b.Width); x++)
                for (int y = Math.Max(y0, b.Y - size); y <= Math.Min(y1, b.Y + b.Height); y++)
                    tooClose[x - x0, y - y0] = true;
        }

        for (int r = 1; r <= BuildSpotRadius; r++)
        {
            for (int x = Math.Max(x0, cx - r); x <= Math.Min(x1, cx + r); x++)
            {
                // Chebyshev-Ring um den Anker: an den Seiten jede Kachel, dazwischen nur die obere und die untere
                int step = Math.Abs(x - cx) == r ? 1 : 2 * r;
                for (int y = cy - r; y <= cy + r; y += step)
                {
                    if (y < y0 || y > y1) continue;

                    if (x + size > state.Width || y + size > state.Height)
                        continue;
                    // Ein Lager soll NEBEN der Quelle stehen, nicht auf ihr:
                    // eine Kachel der Grundfläche über der Quelle wäre nicht
                    // mehr abbaubar. Alle Positionen, die die Anker-Kachel
                    // überdecken, überspringen.
                    if (anchor is { } aa
                        && aa.X >= x && aa.X < x + size
                        && aa.Y >= y && aa.Y < y + size)
                        continue;
                    if (!state.IsExplored(x, y)) continue;

                    // Den freigehaltenen Platz nicht zubauen, auch hier eine Kachel Abstand
                    int kept = BuildingRules.SizeOf(_spotFor);
                    if (type != _spotFor && _spot is { } spot
                        && x - 1 < spot.X + kept && x + size + 1 > spot.X
                        && y - 1 < spot.Y + kept && y + size + 1 > spot.Y)
                        continue;

                    if (tooClose[x - x0, y - y0]) continue;

                    // Zuletzt, weil am teuersten: Findet sich nirgends Platz, fragt die KI jede halbe Sekunde den
                    // ganzen Umkreis ab
                    if (!state.CanPlace(type, x, y, size)) continue;

                    // Arbeiter: zuerst die freien (in workers), dann — falls
                    // nicht genug und erlaubt — sammelnde aus dem Pool.
                    int n = workersFor;
                    var ids = new List<int>();
                    foreach (var w in workers.Where(w => OnSiteLand(state, w, x, y, size, size)).Take(n))
                        ids.Add(w.Id);
                    if (ids.Count < n && allowPool)
                    {
                        var freeIds = new HashSet<int>(ids);
                        foreach (var u in state.Units
                                   .Where(u => u.Kind == UnitKind.Villager
                                               && u.Gathering is not null
                                               && !freeIds.Contains(u.Id)
                                               && OnSiteLand(state, u, x, y, size, size))
                                   .OrderBy(u => u.Id))
                        {
                            if (ids.Count >= n) break;
                            ids.Add(u.Id);
                        }
                    }
                    if (ids.Count == 0) continue;

                    workers.RemoveAll(w => ids.Contains(w.Id));

                    if (actions.Build(type, x, y, ids.ToArray()) is not null)
                        return true;
                    // abgelehnt (Rohstoffe, CanPlace-Spiel-Checks etc.) — weitersuchen
                }
            }
        }
        return false;
    }

    // ---------------------------------------------------------------------
    // Schritt 1: Baustellen füllen
    // ---------------------------------------------------------------------
    /// <summary>Steht der Dorfbewohner auf der Insel der Baustelle? Es genügt eine Ecke oder die Mitte - ein Hafen
    /// steht halb im Wasser.</summary>
    private static bool OnSiteLand(IWorldState state, UnitSnapshot u, int x, int y, int width, int height)
        => state.SameLand(u.X, u.Y, x + width / 2, y + height / 2)
           || state.SameLand(u.X, u.Y, x, y) || state.SameLand(u.X, u.Y, x + width - 1, y)
           || state.SameLand(u.X, u.Y, x, y + height - 1) || state.SameLand(u.X, u.Y, x + width - 1, y + height - 1);

    private static void FillSites(IWorldState state, IWorldActions actions, List<UnitSnapshot> workers)
    {
        foreach (var site in state.Buildings.Where(b => !b.IsComplete).OrderBy(b => b.Id))
        {
            // Wie viele weitere Arbeiter verträgt die Baustelle?
            int room = MaxWorkersPerSite - Math.Max(1, site.ActiveBuilders);
            if (room <= 0) continue;

            while (room-- > 0)
            {
                // Nur wer zu Fuß hinkommt: ein Haus daheim band sonst in jedem Takt die Leute auf den anderen Inseln,
                // die dort untätig stehen blieben (Partie 2026-12-25)
                int i = workers.FindIndex(w => OnSiteLand(state, w, site.X, site.Y, site.Width, site.Height));
                if (i < 0) break;
                actions.AssignBuilder(workers[i].Id, site.Id);
                workers.RemoveAt(i);   // die Einheit ist nicht mehr „frei"
            }
        }
    }

    // ---------------------------------------------------------------------
    // Schritt 2: Ausbilden
    // ---------------------------------------------------------------------
    /// <summary>
    /// Kampfvolk (Nutzer 2026-11-27: „Die Kaserne bleibt leer, weil der billigere Dorfbewohner (25 Nahrung)
    /// jedes Mal vor der Miliz (60) gebaut wird ... das muss natürlich berücksichtigt werden.“): hält die
    /// Nahrung für die nächste Miliz zurück - true heißt, das Stadtzentrum bildet in diesem Takt keinen
    /// Dorfbewohner aus.
    /// VERTRAG: false, wenn !Profile.WarriorPeople oder state.Age != Age.Dark; false, wenn keine eigene FERTIGE
    /// Kaserne steht (state.Buildings mit Type BuildingType.Barracks und IsComplete); army = Zahl der lebenden
    /// Soldaten (state.Units mit Kind != UnitKind.Villager und State != UnitStateKind.Dead) + QueuedArmy(state) -
    /// false, wenn army &gt;= Profile.RaidMinSoldiers + WarriorArmyExtra; false, wenn weniger als
    /// WarriorVillagerFloor lebende Dorfbewohner (Kind Villager, State nicht Dead) da sind. Sonst true genau
    /// dann, wenn state.Resources.Food &lt; VillagerFoodCost + MilitiaFoodCost (reicht die Nahrung für beide,
    /// darf auch das Stadtzentrum).
    /// </summary>
    private bool WarriorReserve(IWorldState state)
    {
        if (!Profile.WarriorPeople || state.Age != Age.Dark) return false;
        if (!state.Buildings.Any(b => b.Type == BuildingType.Barracks && b.IsComplete)) return false;
        int army = state.Units.Count(u => u.Kind != UnitKind.Villager && u.State != UnitStateKind.Dead)
                   + QueuedArmy(state);
        if (army >= Profile.RaidMinSoldiers + WarriorArmyExtra) return false;
        int villagers = state.Units.Count(u => u.Kind == UnitKind.Villager && u.State != UnitStateKind.Dead);
        if (villagers < WarriorVillagerFloor) return false;
        return state.Resources.Food < VillagerFoodCost + MilitiaFoodCost;
    }

    /// <summary>
    /// Kampfvolk: die Kaserne vor Farm und Lagern (gemessen 2026-11-27: Farmen und Lager zogen das Holz ab,
    /// auf manchen Karten stand nach 12 min keine Kaserne). true heißt, PlanBuilding plant in diesem Takt
    /// nichts weiter.
    /// VERTRAG: false, wenn !Profile.WarriorPeople oder state.Age != Age.Dark oder schon eine eigene Kaserne
    /// steht (state.Buildings mit Type BuildingType.Barracks, fertig oder im Bau). Ist
    /// state.Resources.Wood &gt;= BarracksWood: Ergebnis von TryBuildNear(state, actions, workers,
    /// BuildingType.Barracks, workersFor: 1, allowPool: true, anchor: null) - true, wenn die Baustelle steht;
    /// findet sich kein Platz (false), plant PlanBuilding normal weiter. Sonst true (das Holz wird für die
    /// Kaserne gespart).
    /// </summary>
    private bool HoldForBarracks(IWorldState state, IWorldActions actions, List<UnitSnapshot> workers)
    {
        if (!Profile.WarriorPeople || state.Age != Age.Dark) return false;
        if (state.Buildings.Any(b => b.Type == BuildingType.Barracks)) return false;
        if (state.Resources.Wood >= BarracksWood)
            return TryBuildNear(state, actions, workers, BuildingType.Barracks, workersFor: 1, allowPool: true, anchor: null);
        return true;   // Holz für die Kaserne sparen
    }

    /// <summary>
    /// Kampfvolk: das erste Holzfällerlager vor Farmen und allem Weiteren. true heißt, das Holz wird dafür gespart
    /// und PlanBuilding plant in diesem Takt nichts weiter.
    /// VERTRAG: false, wenn !Profile.WarriorPeople, schon ein Lager steht oder im Bau ist, weniger als
    /// WarriorCampVillagers Dorfbewohner da sind oder kein Holz in AnchorSearchRadius bekannt ist. Sonst
    /// PlanAnchored mit zwei Arbeitern (auch aus dem Sammelpool) und true genau dann, wenn das Holz nicht reicht.
    /// </summary>
    private bool HoldForCamp(IWorldState state, IWorldActions actions, List<UnitSnapshot> workers)
    {
        if (!Profile.WarriorPeople || state.TownCenter is not { } tc) return false;
        if (state.Buildings.Any(b => b.Type == BuildingType.LumberCamp)) return false;
        if (state.Units.Count(u => u.Kind == UnitKind.Villager && u.State != UnitStateKind.Dead) < WarriorCampVillagers)
            return false;
        if (state.FindSource(Resource.Wood, tc.X + tc.Width / 2, tc.Y + tc.Height / 2, AnchorSearchRadius) is not { } wood
            || !state.IsExplored(wood.X, wood.Y))
            return false;
        PlanAnchored(state, actions, workers, BuildingType.LumberCamp, workersFor: 2, allowPool: true);
        return state.Resources.Wood < 100;
    }

    /// <summary>Stehen so viele Dorfbewohner untätig herum, bildet die KI keine weiteren aus (Bugliste 2026-12-23-2: auf
    /// der leergesammelten Insel standen 100 herum, und jeder brauchte Platz in einem Haus).</summary>
    public const int IdleVillagersStop = 10;

    private void TrainIfPossible(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        if (FreeWorkers(state, _scoutId).Count >= IdleVillagersStop) return;
        if (state.TownCenter is null) return;
        if (state.AgeTarget is not null) return;           // Aufstieg blockiert Ausbildung
        if (state.PopulationCount >= state.PopulationCapacity) return;
        if (state.VillagerTrainingCount >= MaxQueue) return;
        if (state.Resources.Food < VillagerFoodCost) return;
        // Bugliste 2026-12-20 (0, 3): höchstens Profile.MaxVillagers Dorfbewohner, lebende und eingereihte
        if (Profile.MaxVillagers > 0
            && state.Units.Count(u => u.Kind == UnitKind.Villager && u.State != UnitStateKind.Dead)
               + state.VillagerTrainingCount >= Profile.MaxVillagers)
            return;
        // Leere Karte: Nahrung und Plätze gehören den Soldaten, gefallene Dorfbewohner ersetzt sie nur noch bis zu dieser Zahl
        if (Army is { LastStand.Active: true }
            && state.Units.Count(u => u.Kind == UnitKind.Villager && u.State != UnitStateKind.Dead)
               + state.VillagerTrainingCount >= LastStand.Villagers)
            return;
        actions.TrainVillager();
    }

    // ---------------------------------------------------------------------
    // Hunger bei vollen Lagern
    // ---------------------------------------------------------------------
    /// <summary>Ab diesem Vorrat gibt ein Rohstoff bei Hunger Sammler an die Nahrung ab.</summary>
    public const int HungerSurplus = 300;

    /// <summary>So viele Sekunden liegen mindestens zwischen zwei Wechseln.</summary>
    public const double HungerIntervalSeconds = 10d;

    private double _nextHungerMove;

    /// <summary>Reicht die Nahrung nicht einmal für einen Dorfbewohner, liegt aber von einem anderen Rohstoff mindestens
    /// <see cref="HungerSurplus"/> da: der mit dem größten Vorrat, sonst null. Nur beim Kampfvolk (Sparta): Standard
    /// würde davon spürbar stärker, und nur Sparta darf stark sein.</summary>
    private Resource? HungryWithPlenty(IWorldState state)
    {
        if (!Profile.WarriorPeople) return null;
        var res = state.Resources;
        if (res.Food >= VillagerFoodCost) return null;
        int most = Math.Max(res.Wood, Math.Max(res.Gold, res.Stone));
        if (most < HungerSurplus) return null;
        return res.Wood == most ? Resource.Wood : res.Gold == most ? Resource.Gold : Resource.Stone;
    }

    /// <summary>
    /// Wer einmal sammelt, bleibt dabei - so hackten alle weiter Holz, während die Nahrung auf 0 stand und nichts mehr
    /// ausgebildet wurde. Bei Hunger mit vollem Lager (<see cref="HungryWithPlenty"/>) wechselt deshalb höchstens alle
    /// <see cref="HungerIntervalSeconds"/> ein Sammler zur Nahrung: zuerst einer vom reichlichsten Rohstoff, sonst von
    /// einem anderen, bis drei Viertel aller Sammler Nahrung holen.
    /// </summary>
    private void RelieveHunger(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        if (ctx.Time < _nextHungerMove || HungryWithPlenty(state) is not { } rich) return;
        var gatherers = state.Units.Where(u => u.Kind == UnitKind.Villager && u.Id != _scoutId && u.Gathering is not null).ToList();
        int farmers = gatherers.Count(u => u.Gathering!.Value.Resource == Resource.Food);
        if (farmers * 4 >= gatherers.Count * 3) return;
        foreach (var worker in gatherers.Where(u => u.Gathering!.Value.Resource != Resource.Food)
                                        .OrderBy(u => u.Gathering!.Value.Resource == rich ? 0 : 1))
        {
            if (state.FindWorkSource(Resource.Food, worker.X, worker.Y, SourceSearchRadius) is not { } food
                || !state.IsExplored(food.X, food.Y))
                continue;
            actions.Gather(worker.Id, food.X, food.Y);
            _nextHungerMove = ctx.Time + HungerIntervalSeconds;
            ctx.Log?.Invoke("hunger: ein Sammler wechselt zur Nahrung");
            return;
        }
    }

    // ---------------------------------------------------------------------
    // Schritt 4: Freie Dorfbewohner an Quellen schicken
    // ---------------------------------------------------------------------
    /// <summary>
    /// Freie Dorfbewohner an Quellen verteilen — nach der
    /// <b>Zeitalter-Soll-Verteilung</b> (<see cref="WeightsFor"/>), nicht in
    /// fester Reihenfolge. Für jeden freien Arbeiter wird die Ressource
    /// gewählt, bei der die Quote „bereits zugewiesen / Soll-Gewicht"
    /// am kleinsten ist: das ergibt eine proportional verflochtene Belegung
    /// (bei 60/40: Nahrung, Holz, Nahrung, Holz, …) und verhindert, dass
    /// die KI Gold und Stein erst bearbeitet, wenn Nahrung und Holz alle
    /// sind. Ressourcen ohne erreichbare (erforschte) Quelle fallen aus
    /// der Betrachtung heraus — ihre Gewichte werden faktisch auf die
    /// übrigen verteilt. Kein erreichbare Quelle? Der Arbeiter bleibt
    /// untätig.
    /// </summary>
    private void SendToSources(IWorldState state, IWorldActions actions, List<UnitSnapshot> workers)
    {
        _nothingLeft = false;
        if (workers.Count == 0) return;

        // Kampfvolk: in der Dunklen Zeit mehr Nahrung, kaum Gold - danach mehr Gold
        var weights = Profile.WarriorPeople ? WarriorWeightsFor(state.Age) : WeightsFor(state.Age);
        var order = PriorityOrder.Where(r => weights.ContainsKey(r)).ToList();
        if (order.Count == 0) return;

        // Wie viele Arbeiter je Ressource auf diesem Tick schon zugeteilt
        // wurden — dafür wird die Soll-Quote gemessen.
        var assigned = new Dictionary<Resource, int>();
        foreach (var r in order) assigned[r] = 0;

        // Jeder Dorfbewohner, der schon sammelt, zählt bei der Ressource
        // seines Gathering mit — sonst zählte nur, wer in diesem Takt neu
        // zugeteilt wurde: bei einem einzelnen freien Arbeiter hatte jede
        // Ressource die Quote 0, und Nahrung (Vorrang) gewann immer.
        foreach (var u in state.Units)
        {
            if (u.Kind != UnitKind.Villager || u.Gathering is null) continue;
            if (assigned.TryGetValue(u.Gathering.Value.Resource, out int n))
                assigned[u.Gathering.Value.Resource] = n + 1;
        }

        // Bugliste 2026-12-20 (2): Wer in seiner Nähe nichts findet, sucht rund um die eigenen fertigen Lager
        // (Mühle: Nahrung, Holzfällerlager: Holz, Bergbaulager: Gold und Stein) - je Takt und Rohstoff nur einmal.
        var amLager = new Dictionary<Resource, (int X, int Y)?>();
        bool viele = workers.Count >= IdleVillagersStop;
        (int X, int Y)? AmLager(Resource r)
        {
            if (amLager.TryGetValue(r, out var bekannt)) return bekannt;
            var lager = r switch
            {
                Resource.Food => BuildingType.Mill,
                Resource.Wood => BuildingType.LumberCamp,
                _ => BuildingType.MiningCamp,
            };
            (int X, int Y)? gefunden = null;
            foreach (var b in state.Buildings)
            {
                if (b.Type != lager || !b.IsComplete) continue;
                gefunden = state.FindWorkSource(r, b.X + b.Width / 2, b.Y + b.Height / 2, SourceSearchRadius);
                if (gefunden is not null) break;
            }
            if (gefunden is null && viele && state.TownCenter is { } tc)
                gefunden = state.FindWorkSource(r, tc.X + tc.Width / 2, tc.Y + tc.Height / 2, WideSearchRadius);
            amLager[r] = gefunden;
            return gefunden;
        }

        // Die Quellen bei jedem Arbeiter - je Kachel und Takt nur einmal gesucht
        var naehe = new Dictionary<(int X, int Y), Dictionary<Resource, (int X, int Y)?>>();
        Dictionary<Resource, (int X, int Y)?> InDerNaehe(UnitSnapshot u)
        {
            if (!naehe.TryGetValue((u.X, u.Y), out var quellen))
                naehe[(u.X, u.Y)] = quellen = order.ToDictionary(r => r, r => state.FindWorkSource(r, u.X, u.Y, SourceSearchRadius));
            return quellen;
        }

        while (workers.Count > 0)
        {
            // Für jeden freien Arbeiter die günstigste Option suchen
            // (kleinste Quote; bei Gleichstand die höhere Vorrang-Ressource —
            // deterministisch, ohne Zufall).
            UnitSnapshot? bestWorker = null;
            Resource bestRes = order[0];
            (int X, int Y) bestSrc = (0, 0);
            double bestRatio = double.MaxValue;
            int bestOrder = int.MaxValue;
            bool bestLocal = false;

            foreach (var worker in workers)
            {
                var quellen = InDerNaehe(worker);
                // Wer auf einem Außenposten Arbeit hat, fährt nicht für einen anderen Rohstoff heim
                bool bleibt = quellen.Values.Any(q => q is not null) && state.TownCenter is { } home
                              && !state.SameLand(worker.X, worker.Y, home.X + home.Width / 2, home.Y + home.Height / 2);
                foreach (var r in order)
                {
                    var near = quellen[r];
                    var src = near ?? (bleibt ? null : AmLager(r));
                    if (src is null) continue;
                    bool local = near is not null;
                    // Die KI darf nur an Quellen arbeiten, die ihr Besitzer
                    // kennt — eine unerforschte Kachel ist für sie nicht
                    // gezielt nutzbar.
                    if (!state.IsExplored(src.Value.X, src.Value.Y)) continue;

                    double ratio = assigned[r] / weights[r];
                    int ordinal = order.IndexOf(r);
                    // Plan Inselerweiterung: bei gleichem Rohstoff zuerst, wer die Quelle in seiner Nähe hat -
                    // sonst fährt einer vom Außenposten zum Nahrungsholen heim und ein anderer hinüber
                    if (ratio < bestRatio - 1e-9
                        || (Math.Abs(ratio - bestRatio) <= 1e-9 && ordinal < bestOrder)
                        || (Math.Abs(ratio - bestRatio) <= 1e-9 && ordinal == bestOrder && local && !bestLocal))
                    {
                        bestRatio = ratio;
                        bestOrder = ordinal;
                        bestLocal = local;
                        bestWorker = worker;
                        bestRes = r;
                        bestSrc = (src.Value.X, src.Value.Y);
                    }
                }
            }

            if (bestWorker is null)   // nichts erreichbar — Rest bleibt untätig
            {
                _nothingLeft = true;
                break;
            }

            assigned[bestRes]++;
            actions.Gather(bestWorker.Id, bestSrc.X, bestSrc.Y);
            workers.Remove(bestWorker);
            if (bestRes == Resource.Food) naehe.Clear();   // eine Feldkachel ist jetzt vergeben
        }
    }

    // ---------------------------------------------------------------------
    // Schritt 4: Zeitalter aufsteigen
    // ---------------------------------------------------------------------
    /// <summary>
    /// Zeitalter aufsteigen — aber nur <b>spät</b> und nur auf militärischer
    /// Basis. Im Original stellt sich die KI zuerst wehrbereit auf
    /// (Kaserne + Armee) und kauft das Zeitalter erst, wenn die Wirtschaft
    /// den Sprung verschmerzt. Ein früher Aufstieg friert dagegen die
    /// Wirtschaft für Minuten ein — während <c>AgeTarget</c> sind Planung,
    /// Ausbildung und Häuser blockiert, und die 500 Nahrung fehlen dann
    /// für die Miliz: genau dieser Fehler starb die KI früher an ihrer
    /// eigenen Armee (Kaserne fertig, 0 Soldaten, food 15).
    /// <list type="number">
    ///   <item>Kaserne steht (militärische Basis vorhanden);</item>
    ///   <item>mindestens <see cref="AiProfile.RaidMinSoldiers"/> Soldaten
    ///         stehen im Feld — die volle Soll-Armee
    ///         (<see cref="AiProfile.SoldierTarget"/>) muss NICHT stehen,
    ///         denn ohne Gold wächst sie nie, und der Aufstieg würde ewig
    ///         warten;</item>
    ///   <item>die Kosten sind aufführbar UND nach dem Kauf bleiben
    ///         mind. 100 Nahrung (Puffer für weitere Milizen).</item>
    /// </list>
    /// </summary>
    private void AgeUpIfPossible(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        if (state.AgeTarget is not null) return;     // Aufstieg läuft schon
        if (state.Age >= Age.Imperial) return;       // letztes Zeitalter
        if (state.TownCenter is null) return;

        // Militärische Basis: Kaserne fertig + Mindestarmee im Feld (AgeUpArmy).
        if (!state.Buildings.Any(b => b.Type == BuildingType.Barracks && b.IsComplete))
            return;
        int inField = state.Units.Count(u => u.Kind != UnitKind.Villager
                                             && u.State != UnitStateKind.Dead);
        // Partie auf Ägypten (2026-12-20): Seit das Soll die Warteschlange mitzählt, stehen oft nur wenige
        // Soldaten im Feld und der Rest bezahlt in der Kaserne - die zählen für den Aufstieg mit, sonst
        // bleibt die KI unter Druck für immer in ihrem Zeitalter.
        Age next = (Age)((int)state.Age + 1);
        // Kampfvolk: mit reichlich Nahrung auch ohne Mindestarmee, sonst sitzt es unter Druck fest
        bool rich = Profile.WarriorPeople && ctx.Time >= WarriorAgeUpSeconds
                    && state.Resources.Food >= AgeRules.CostOf(next).GetValueOrDefault(Resource.Food) + WarriorAgeUpFood;
        if (!rich && inField + QueuedArmy(state) < Profile.AgeUpArmy)
            return;
        // Bugliste 2026-12-20 (0): Defense und Standard frühestens ab der Minute ihrer Stufe
        if (ctx.Time < Profile.EarliestAgeUpSeconds(next)) return;
        var cost = AgeRules.CostOf(next);
        if (!state.Resources.CanAfford(CostOf(cost))) return;
        // Nahrungspuffer: nach dem Kauf mindestens 100 übrig.
        int foodCost = 0;
        foreach (var (res, amt) in cost)
            if (res == Resource.Food) foodCost = amt;
        if (state.Resources.Food < foodCost + 100) return;

        actions.AdvanceAge();
    }

    /// <summary>
    /// Gibt höchstens eine Forschung je Takt in Auftrag: <see cref="ResearchChoice.Next"/>, wenn es eine gibt,
    /// mit actions.Research; dazu eine Zeile im Protokoll (ctx.Log).
    /// </summary>
    private static void ResearchIfUseful(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        var tech = ResearchChoice.Next(state);
        if (tech is null) return;

        actions.Research(tech.Value);
        ctx.Log?.Invoke($"forscht: {tech}");
    }

    /// <summary>Kosten eines Aufstiegs aus dem AoE.Ressourcenvektor.</summary>
    private static ResourceVector CostOf(Dictionary<Resource, int> cost)
    {
        int Food = 0, Wood = 0, Gold = 0, Stone = 0;
        foreach (var (res, amt) in cost)
        {
            switch (res)
            {
                case Resource.Food: Food = amt; break;
                case Resource.Wood: Wood = amt; break;
                case Resource.Gold: Gold = amt; break;
                case Resource.Stone: Stone = amt; break;
            }
        }
        return new ResourceVector(Food, Wood, Gold, Stone);
    }

    // ---------------------------------------------------------------------
    // Helfer
    // ---------------------------------------------------------------------
    static List<UnitSnapshot> FreeWorkers(IWorldState state, int? scoutId)
        => state.Units
            .Where(u => u.Kind == UnitKind.Villager
                        && u.State == UnitStateKind.Idle
                        && u.Gathering is null
                        && u.BuildingId is null
                        && u.Id != scoutId)
            .OrderBy(u => u.Id)
            .ToList();
}
