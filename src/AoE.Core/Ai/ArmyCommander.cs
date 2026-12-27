namespace AoE.Core.Ai;

/// <summary>Abschnitt der Angriffswelle des <see cref="ArmyCommander"/>.</summary>
public enum ArmyPhase
{
    /// <summary>Keine Welle unterwegs: alle Soldaten stehen in Aufstellung am Sammelpunkt vor dem Dorf.</summary>
    Gather,
    /// <summary>Die Welle marschiert in Aufstellung auf ihr Ziel, Schritt für Schritt.</summary>
    March,
    /// <summary>Feinde in der Nähe der Welle: Kampf nach Rollen.</summary>
    Engage,
    /// <summary>Die Welle steht vor ihrem Zielgebäude und reißt es ein.</summary>
    Siege,
    /// <summary>Zu viele Verluste: die Welle zieht sich zum Sammelpunkt zurück.</summary>
    Retreat,
    /// <summary>Das Ziel liegt auf einer anderen Insel (Wiking-Karte): die Welle setzt per Schiff über
    /// und sammelt sich drüben am Brückenkopf, bevor sie in Aufstellung weitermarschiert.</summary>
    Cross,
}

/// <summary>Abschnitt im Kreislauf der Reiter: angreifen, zurückziehen, sammeln.</summary>
public enum CavalryMode
{
    /// <summary>Bereit für den nächsten Schwall.</summary>
    Ready,
    /// <summary>Im Angriff („im Schwall").</summary>
    Charging,
    /// <summary>Zurückgezogen hinter die eigene Aufstellung, sammeln sich für den nächsten Schwall.</summary>
    Returning,
}

/// <summary>
/// Führt die Armee in Aufstellung (KI-Stufen Defense und This is Sparta, Nutzer 2026-11-07:
/// „Soldaten greifen in Formation an. Bogenschützen hinten, Soldaten vorne mit 1 Kachel Abstand
/// zueinander. Hier werden die Fähigkeiten der Soldaten berücksichtigt, weshalb die Bogenschützen
/// hinten sind und die Fußsoldaten von hinten verteidigen. Berittene Soldaten greifen im Schwall
/// an und ziehen sich wieder zurück. Und nicht vergessen, das ganze immer in Formation!").
///
/// Zwei Gruppen:
/// <list type="bullet">
///   <item><b>Heimgruppe</b> — alle Soldaten, die nicht in einer Welle sind. Sie steht in
///         <see cref="Formation"/> am Sammelpunkt vor dem Dorf (<see cref="RallyDistance"/>
///         Kacheln vom Stadtzentrum in Richtung des Gegners) und schlägt Eindringlinge im
///         <see cref="AiProfile.HomeDefenseRadius"/> nach Rollen zurück (<see cref="Fight"/>).
///         Bei Defense ist das alles: sie greift nie an.</item>
///   <item><b>Angriffswelle</b> (nur mit <see cref="AiProfile.Raids"/>) — sobald genug Soldaten
///         (<see cref="AiProfile.RaidMinSoldiers"/>) in Aufstellung stehen und ein feindliches
///         Gebäude bekannt ist, zieht die Heimgruppe los: Marsch in Schritten von
///         <see cref="MarchStep"/> Kacheln; der nächste Schritt erst, wenn
///         <see cref="InPlaceShare"/> der Welle auf ihren Plätzen steht (so läuft der Verband im
///         Tempo der Langsamsten, die Reiter warten). Feinde in der Nähe → Kampf nach Rollen,
///         danach neu aufstellen und weiter; am Ziel → Belagerung; nach schweren Verlusten →
///         Rückzug.</item>
/// </list>
/// Kampf nach Rollen (<see cref="Fight"/>): Nahkämpfer stellen sich den Feinden, die den
/// eigenen Schützen am nächsten sind; Schützen schießen aus der zweiten Reihe und weichen
/// zurück, wenn ein Nahkämpfer an sie herankommt; Reiter greifen gemeinsam Schützen (sonst
/// Dorfbewohner, sonst den nächsten Feind) an und ziehen sich nach <see cref="ChargeSeconds"/>
/// hinter die Aufstellung zurück (<see cref="CavalryMode"/>).
///
/// Wer schon kämpft (<see cref="UnitSnapshot.HasAttack"/>), bekommt keinen neuen Angriffsbefehl —
/// jeder Befehl setzt den Schlagtakt zurück (Lehre aus K3). Laufbefehle auf denselben Platz
/// werden nicht wiederholt, solange die Einheit läuft.
/// </summary>
public sealed class ArmyCommander
{
    /// <summary>Kacheln vom Stadtzentrum zum Sammelpunkt, in Richtung des Gegners.</summary>
    public const int RallyDistance = 6;

    /// <summary>So weit (Kacheln, in Zweierschritten) tiefer und seitlich vom idealen Sammelpunkt sucht
    /// <see cref="ChooseRally"/> nach freierem Feld.</summary>
    public const int RallySearch = 6;

    /// <summary>Der Sammelpunkt wird höchstens so oft neu gewählt (Sekunden), außer die Heimgruppe oder
    /// ihre Blickrichtung ändert sich.</summary>
    public const double RallyRefreshSeconds = 5;

    /// <summary>Nachschub (<see cref="AiProfile.Reinforce"/>): so viele Soldaten über der Heimwache stoßen
    /// gemeinsam zur laufenden Welle.</summary>
    public const int ReinforceMin = 3;
    /// <summary>Nachschub gilt als angekommen, wenn er höchstens so weit (Chebyshev) von seinem Platz steht;
    /// bis dahin zählt er für den Marschtakt nicht mit.</summary>
    public const int JoinDistance = 3;
    /// <summary>Wirtschaftsziele (<see cref="AiProfile.EconomyTargets"/>): Sichtungen feindlicher Dorfbewohner
    /// bis zu so vielen Kacheln (Chebyshev) vom Gebäude zählen.</summary>
    public const int WorkRadius = 6;
    /// <summary>Wirtschaftsziele: so viele Kacheln näher zählt ein Gebäude je Sichtung.</summary>
    public const int WorkBonus = 4;
    /// <summary>Wirtschaftsziele: höchstens so viele Sichtungen je Gebäude.</summary>
    public const int WorkCap = 5;
    /// <summary>Wirtschaftsziele: eine Sichtung gilt so viele Sekunden.</summary>
    public const double WorkMemorySeconds = 120;
    /// <summary>Kräftevergleich (<see cref="AiProfile.ForceCheck"/>): ist die Abwehr bei der Welle mehr als
    /// so viel Mal stärker (<see cref="Strength(IEnumerable{EnemyInfo})"/>), weicht die Welle aus.</summary>
    public const double OutmatchedRatio = 1.5;
    /// <summary>Ausweichen: das Ziel und Gebäude bis zu so vielen Kacheln daneben meidet die nächste Welle ...</summary>
    public const int AvoidRadius = 8;
    /// <summary>... so viele Sekunden lang.</summary>
    public const double AvoidSeconds = 120;
    /// <summary>Kacheln je Marschschritt.</summary>
    public const int MarchStep = 3;

    /// <summary>Spätestens nach so vielen Sekunden geht der Marsch weiter, auch wenn Nachzügler fehlen.
    /// 10 statt 8 seit F15: ein Katapult braucht für einen Schritt von <see cref="MarchStep"/> Kacheln
    /// bei Tempo 0,5 rund 6 s plus Befehlsverzögerung — die Frist ist der Notfall für Geräte hinter
    /// Mauern und Freund, nicht der Regel-Takt.</summary>
    public const double StepTimeoutSeconds = 10;

    /// <summary>Spätestens nach so vielen Sekunden Sammeln zieht eine Welle los, auch wenn noch nicht
    /// alle auf ihren Plätzen stehen (verkeilte Einheiten).</summary>
    public const double GatherTimeoutSeconds = 30;

    /// <summary>Dieser Anteil der Gruppe muss auf seinen Plätzen stehen, bevor es weitergeht.</summary>
    public const double InPlaceShare = 0.8;

    /// <summary>„Auf dem Platz": höchstens so viele Kacheln (Chebyshev) daneben.</summary>
    public const int InPlaceTolerance = 1;

    /// <summary>Feinde bis zu so vielen Kacheln (Chebyshev) von einem Soldaten der Welle lösen den Kampf aus.</summary>
    public const int EngageRadius = 8;

    /// <summary>Steht der Anker so nah am Zielgebäude, beginnt die Belagerung.</summary>
    public const int SiegeDistance = 4;

    /// <summary>So lange ohne Feind in der Nähe, dann stellt sich die Gruppe neu auf.</summary>
    public const double CalmSeconds = 3;

    /// <summary>Kommt ein feindlicher Nahkämpfer einem Schützen so nah (Chebyshev), weicht der Schütze aus.</summary>
    public const int KiteDistance = 2;

    /// <summary>So viele Kacheln weicht ein Schütze zurück.</summary>
    public const int KiteStep = 3;

    /// <summary>Ein Schütze weicht höchstens alle so viele Sekunden zurück (sonst schießt er nie).</summary>
    public const double KiteCooldownSeconds = 2.5;

    /// <summary>Schützen nehmen Feinde bis zu so vielen Kacheln ins Visier (Bogenvorlage 4 plus Anlauf).</summary>
    public const int ArcherReach = 6;

    /// <summary>Ist nichts in <see cref="ArcherReach"/>, rücken Schützen auf Feinde bis zu so vielen Kacheln
    /// nach: das Spiel hält sie dabei auf Bogenvorlage (AttackStandPoint), sie laufen also nicht in den
    /// Nahkampf, sondern bleiben hinter ihren Nahkämpfern.</summary>
    public const int ArcherSupport = 12;

    /// <summary>Dauer eines Reiterangriffs, danach Rückzug.</summary>
    public const double ChargeSeconds = 6;

    /// <summary>So lange sammeln sich die Reiter hinter der Aufstellung bis zum nächsten Schwall.</summary>
    public const double RestSeconds = 5;

    /// <summary>Reiter greifen Ziele bis zu so vielen Kacheln (Chebyshev) von ihrer Mitte an.</summary>
    public const int ChargeRange = 12;

    /// <summary>So weit hinter dem Anker sammeln sich die Reiter nach einem Angriff — außerhalb der
    /// Sichtweite der Späher (7), sonst zöge sie die automatische Gegenwehr gleich wieder in den Kampf.</summary>
    public const int CavalryFallback = 9;

    /// <summary>Unter diesem Anteil der Startstärke zieht sich die Welle zurück.</summary>
    public const double RetreatShare = 0.35;

    /// <summary>Denselben Laufbefehl frühestens nach so vielen Sekunden wiederholen (Einheit stand still).</summary>
    public const double ReorderSeconds = 3;

    /// <summary>Verteidiger der Heimgruppe: Wellensoldaten näher als so viele Kacheln am Dorf helfen mit.</summary>
    public const int HomeHelpRadius = 20;

    /// <summary>So viele bewaffnete Feinde im Dorf (<see cref="AiProfile.HomeDefenseRadius"/>) rufen die
    /// Angriffswelle zurück.</summary>
    public const int HomeRecall = 3;

    /// <summary>Leine der Heimgruppe: weiter als 2 × <see cref="AiProfile.HomeDefenseRadius"/> plus so viele
    /// Kacheln vom Stadtzentrum kehrt ein Soldat der Heimgruppe zum Sammelpunkt um, auch mitten im Kampf.</summary>
    public const int LeashSlack = 4;

    /// <summary>Schussweite bewehrter Gebäude ab ihrer Mitte (Wachturm 8, Stadtzentrum 6, plus eine Kachel):
    /// Ziele darin meidet die Welle, solange es andere gibt - am Stadtzentrum rieben Pfeile und die
    /// zurückschlagenden Dorfbewohner jede Welle auf (gemessen 2026-11-07).</summary>
    public const int ArmedCover = 9;

    /// <summary>Gebäudeschläger wehren sich: ein Feindsoldat höchstens so weit (Chebyshev) vom
    /// Nahkämpfer, der gerade ein Gebäude angreift, holt ihn in den Kampf (gemessen 2026-11-17:
    /// Milizen schlugen weiter auf ein Bergbaulager ein, während sieben Feindmilizen sie
    /// niedermachten - 47 von 786 Toten in 32 Duellen gegen Defense).</summary>
    public const int DefendRadius = 2;

    /// <summary>Wachen eines Reiterziels: feindliche Nahkämpfer (Miliz, Speer, Reiter) höchstens so
    /// weit (Chebyshev) vom Ziel (<see cref="Guarded"/>).</summary>
    public const int GuardRadius = 2;

    /// <summary>Ab so vielen Wachen gilt ein Ziel als bewacht: die Reiter (Späher, 45 LP, 3 Angriff
    /// gegen die Miliz mit 40 LP, 4 Angriff) stürmen es nicht (gemessen 2026-11-17: 152 von 265
    /// toten Spähern fielen neben drei und mehr Feindmilizen).</summary>
    public const int GuardLimit = 2;

    /// <summary>Höchstens so viele bewaffnete Feinde bei der marschierenden Welle sind ein Geplänkel: der
    /// Verband marschiert weiter, nur einzelne kümmern sich darum.</summary>
    public const int SkirmishMax = 2;

    /// <summary>Ein Geplänkel gibt es erst ab dieser Wellengröße - eine kleine Welle kämpft geschlossen.</summary>
    public const int SkirmishMinWave = 6;

    /// <summary>Belagerung durchhalten (<see cref="AiProfile.SiegeFocus"/>): bis zu einem Feind je so vielen
    /// Wellensoldaten (mindestens <see cref="SkirmishMax"/>) unterbricht die Belagerung nicht (gemessen 2026-12-23:
    /// ein einzelner Verteidiger holte alle paar Sekunden 25 Soldaten vom Gebäude).</summary>
    public const int SiegeSkirmishShare = 6;

    /// <summary>So viele Soldaten kümmern sich dann je Feind um ihn, der Rest schlägt weiter auf das Ziel ein.</summary>
    public const int SiegeDefenders = 3;

    /// <summary>Übermacht (This is Sparta): So viel stärker als die Feinde bei ihr ist eine Welle, die sich von ihnen
    /// nicht aufhalten lässt - einige Soldaten stellen sie, der Rest zieht oder belagert weiter.</summary>
    public const double OverwhelmingRatio = 3;

    /// <summary>Unter diesem Verhältnis stellt sich eine Welle, die im Vorbeiziehen kämpfte, doch als Ganzes - kleiner als
    /// <see cref="OverwhelmingRatio"/>, sonst wechselte sie an der Grenze im Sekundentakt.</summary>
    public const double HoldRatio = 2;

    /// <summary>Ab so vielen Soldaten gilt die Übermacht; kleinere Wellen kämpfen immer gemeinsam.</summary>
    public const int OverwhelmingWave = 16;

    /// <summary>Ab so vielen Wellensoldaten ist das bekannte Dorfzentrum das Ziel (<see cref="AiProfile.SiegeFocus"/>).</summary>
    public const int TownCenterWave = 22;

    /// <summary>Leine der Welle: ein Wellensoldat, der weiter als so viele Kacheln von seinem Platz kämpft,
    /// wird zurückgerufen.</summary>
    public const int WaveLeash = 10;

    /// <summary>Steht eine eigene Einheit so nah (Chebyshev) an der Mitte eines gemerkten Gebäudes und
    /// sieht es nicht, ist es zerstört (ein Stadtzentrum 4×4: wer daneben angreift, steht 3 weit weg).</summary>
    public const int ForgetRadius = 3;

    /// <summary>So lange (Sekunden) darf der Späher nach einem Laufbefehl stehen, bevor sein Ziel als
    /// unerreichbar gilt.</summary>
    public const double ScoutIdleSeconds = 3;

    /// <summary>So viele Soldaten mehr wartet die nächste Welle ab, je abgeschlagener Welle.</summary>
    public const int BeatenExtra = 4;

    /// <summary>Nach so vielen Sekunden ohne neue Niederlage fällt ein Zuschlag wieder weg - sonst
    /// wartete eine KI, deren Bevölkerung das Soll nie erreicht, für immer.</summary>
    public const double BeatenForgetSeconds = 300;

    /// <summary>Überfahrt: so lange (Sekunden ab der ersten Landung) wartet der Brückenkopf höchstens
    /// auf <see cref="InPlaceShare"/> der Welle, dann geht der Marsch mit denen weiter, die drüben sind.
    /// Ein Transportschiff fasst fünf - eine größere Welle braucht zwei Fahrten.</summary>
    public const double CrossWaitSeconds = 150;

    /// <summary>Überfahrt: kommt in so vielen Sekunden niemand drüben an (kein Schiff, kein Hafen), endet
    /// die Welle.</summary>
    public const double CrossGiveUpSeconds = 300;

    /// <summary>Ein Rückzug, der so lange (Sekunden) nicht am Sammelpunkt ankommt (auf der Wiking-Karte
    /// fehlt das Schiff zurück), löst die Welle auf - sonst bliebe die Armee für immer im Rückzug.</summary>
    public const double RetreatGiveUpSeconds = 240;

    private readonly AiProfile _profile;

    /// <summary>Der Abschnitt der Angriffswelle.</summary>
    public ArmyPhase Phase { get; private set; } = ArmyPhase.Gather;

    /// <summary>Der Punkt, an dem die Welle steht (Mitte ihres ersten Glieds).</summary>
    public (int X, int Y) Anchor { get; private set; }

    /// <summary>Blickrichtung der Welle.</summary>
    public (float X, float Y) Facing { get; private set; } = (1f, 0f);

    /// <summary>Das Zielgebäude der Welle (Mittelkachel), oder null.</summary>
    public (int X, int Y)? Target { get; private set; }

    /// <summary>Der Sammelpunkt der Heimgruppe aus dem letzten Takt.</summary>
    public (int X, int Y) Rally { get; private set; }

    /// <summary>Blickrichtung der Heimgruppe aus dem letzten Takt.</summary>
    public (float X, float Y) HomeFacing { get; private set; } = (1f, 0f);

    /// <summary>Die Ids der Soldaten in der Angriffswelle.</summary>
    public IReadOnlyCollection<int> Wave => _wave;

    /// <summary>Nachschub auf dem Weg zur Welle (Ids, Teilmenge von <see cref="Wave"/>).</summary>
    public IReadOnlyCollection<int> Joining => _joining;

    /// <summary>Der Reiterkreislauf der Welle.</summary>
    public CavalryMode WaveCavalry => _waveCav.Mode;

    /// <summary>Der Reiterkreislauf der Heimgruppe.</summary>
    public CavalryMode HomeCavalry => _homeCav.Mode;

    /// <summary>Die zuletzt berechneten Plätze (Heimgruppe und Welle), Id → Kachel — für Prüfungen.</summary>
    public IReadOnlyDictionary<int, (int X, int Y)> Slots => _slots;

    private readonly HashSet<int> _wave = new();
    private readonly HashSet<int> _joining = new();
    /// <summary>Wo feindliche Dorfbewohner gesehen wurden: Kachel → Spielsekunde (Wirtschaftsziele).</summary>
    private readonly Dictionary<(int X, int Y), double> _workSeen = new();
    /// <summary>Ziele, vor denen eine Welle ausgewichen ist: Mittelkachel → Spielsekunde (Kräftevergleich).</summary>
    private readonly Dictionary<(int X, int Y), double> _avoided = new();
    /// <summary>Spielsekunde des laufenden Takts (für <see cref="Avoided"/>).</summary>
    private double _now;
    private int _waveStart;
    private double _stepAt;
    private double _gatherSince = -1;
    private double _lastWaveEnemy = -1e9;
    private double _lastHomeEnemy = -1e9;
    private double _lastRaidEnd = -1e9;
    private int _beaten;
    private double _beatenAt;
    private double _crossSince = -1;
    private (int X, int Y)? _beachhead;
    private double _retreatSince = -1;
    private readonly Dictionary<(int X, int Y), EnemyInfo> _knownBuildings = new();
    private readonly Dictionary<int, ((int X, int Y) Slot, double At)> _ordered = new();
    private readonly Dictionary<int, double> _kitedAt = new();
    private readonly Dictionary<int, (int X, int Y)> _slots = new();
    private readonly CavalryCycle _waveCav = new();
    private readonly CavalryCycle _homeCav = new();
    private double _rallyAt = -1e9;
    private int _rallyCount = -1;
    private (float X, float Y) _rallyFacing;
    private bool _rallySet;

    public ArmyCommander(AiProfile profile)
        => _profile = profile ?? throw new ArgumentNullException(nameof(profile));

    /// <summary>Die bekannten feindlichen Gebäude (zuletzt gesehen), Mittelkachel → Info.</summary>
    public IReadOnlyDictionary<(int X, int Y), EnemyInfo> KnownBuildings => _knownBuildings;

    /// <summary>Abgeschlagene Wellen (Rückzug nach schweren Verlusten), die noch nachwirken.</summary>
    public int Beaten => _beaten;

    /// <summary>So viele Soldaten braucht die Heimgruppe für die nächste Welle:
    /// <see cref="AiProfile.RaidMinSoldiers"/> und je abgeschlagener Welle <see cref="BeatenExtra"/> mehr,
    /// höchstens <see cref="AiProfile.SoldierTarget"/>.</summary>
    public int RequiredWave => LastStand.Active ? LastStand.RequiredWave(_now) : Math.Min(Math.Max(_profile.RaidMinSoldiers, _profile.SoldierTarget),
                                        _profile.RaidMinSoldiers + BeatenExtra * _beaten);

    /// <summary>Die Regeln für die leergesammelte Karte; <see cref="EconomyAi"/> meldet die Lage.</summary>
    public LastStand LastStand { get; } = new();

    /// <summary>Der Soldat, der gerade nach dem Gegner späht, oder null.</summary>
    public int? Scout => _scoutId;

    /// <summary>Der Gegner, gegen den die Wellen ziehen (Owner), oder null, solange keiner bekannt ist.</summary>
    public int? Foe { get; private set; }

    /// <summary>So lange (Sekunden) bleibt die KI bei einem Gegner, bevor sie wieder den nächsten wählt.</summary>
    public const double FoeSeconds = 600;

    private double _foeSince;
    private bool _foeRepelled;
    private int? _scoutId;
    private (int X, int Y)? _scoutTarget;
    private double _scoutAt;
    private readonly HashSet<(int X, int Y)> _scoutUnreachable = new();

    /// <summary>
    /// Ein Takt der Armeeführung. <paramref name="homeThreat"/>: der Feind, den
    /// <c>EconomyAi.SettlementUnderThreat</c> als Bedrohung meldet (oder null) — ein Angreifer
    /// fern vom Dorf zählt bis zum doppelten <see cref="AiProfile.HomeDefenseRadius"/> als Eindringling.
    /// </summary>
    public void Tick(IWorldState state, IWorldActions actions, AiContext ctx, EnemyInfo? homeThreat = null)
    {
        double now = ctx.Time;
        _now = now;
        var soldiers = state.Units
            .Where(u => u.Kind != UnitKind.Villager && u.State != UnitStateKind.Dead)
            .OrderBy(u => u.Id)
            .ToList();
        var alive = soldiers.Select(u => u.Id).ToHashSet();
        _wave.IntersectWith(alive);
        _joining.IntersectWith(_wave);
        foreach (var id in _ordered.Keys.Where(id => !alive.Contains(id)).ToList()) _ordered.Remove(id);
        foreach (var id in _kitedAt.Keys.Where(id => !alive.Contains(id)).ToList()) _kitedAt.Remove(id);
        _slots.Clear();

        var visible = state.VisibleEnemies();
        RememberBuildings(state, visible);
        if (_profile.EconomyTargets) RememberWork(visible, now);

        var home = Home(state);
        ChooseFoe(state, ctx, Phase == ArmyPhase.Gather ? home : Anchor);
        var objective = Objective(home);
        HomeFacing = Direction(home, objective ?? (state.Width / 2, state.Height / 2), HomeFacing);

        var waveUnits = soldiers.Where(u => _wave.Contains(u.Id)).ToList();
        if (waveUnits.Count == 0 && Phase != ArmyPhase.Gather)
        {
            _beaten++;
            _beatenAt = now;
            _foeRepelled = true;
            EndWave(ctx, "Welle aufgerieben");
        }

        var intruders = Intruders(state, visible, home, homeThreat);

        // Heimgruppe: alle außerhalb der Welle; bei einem Angriff aufs Dorf helfen nahe Wellensoldaten
        var reserve = soldiers.Where(u => !_wave.Contains(u.Id)).ToList();
        reserve = Explore(state, actions, ctx, reserve, objective, intruders.Count > 0, now);
        Rally = ChooseRally(state, home, reserve, now);

        // Leine: wer aus der Heimgruppe Feinden zu weit nachjagt, kehrt zum Sammelpunkt um -
        // die Heimgruppe verteidigt, sie verfolgt nicht über die Karte (gemessen 2026-11-07:
        // Defense-Milizen 71 Kacheln vom eigenen Stadtzentrum).
        int leash = 2 * _profile.HomeDefenseRadius + LeashSlack;
        var strays = reserve.Where(u => Cheb(u.X, u.Y, home.X, home.Y) > leash).ToList();
        foreach (var u in strays)
            MoveTo(actions, u, Rally, now, force: true);
        if (strays.Count > 0)
            reserve = reserve.Except(strays).ToList();

        // Rückruf: ein feindlicher Trupp im Dorf geht vor - die Welle kehrt heim und hilft auf dem Weg
        // (gemessen 2026-11-07: Normal zerstörte drei Sparta-Gebäude, während die Welle draußen stand)
        int armed = intruders.Count(e => !e.IsBuilding && e.Kind is not UnitKind.Villager);
        LastStand.Intruders(armed, now);
        // Eine Übermacht, die näher beim Gegner steht als daheim, bleibt dran: Drei Feinde im Dorf riefen sonst 30 Soldaten
        // kurz vor dem Sieg quer über die Karte zurück (2026-12-26). Ums Dorf kümmern sich Heimwache und Nachschub.
        bool committed = _profile.SiegeFocus && waveUnits.Count >= TownCenterWave && Target is { } goal
                         && Cheb(Anchor.X, Anchor.Y, goal.X, goal.Y) < Cheb(Anchor.X, Anchor.Y, home.X, home.Y)
                         && Overwhelms(waveUnits, intruders)
                         // Leere Karte: Beide riefen sich mit kleinen Landungen endlos gegenseitig zurück
                         || LastStand.HoldsCourse(armed, waveUnits.Count);
        if (armed >= HomeRecall && !committed && Phase is ArmyPhase.March or ArmyPhase.Engage or ArmyPhase.Siege or ArmyPhase.Cross)
        {
            Phase = ArmyPhase.Retreat;
            ctx.Log?.Invoke($"RÜCKZUG: {armed} Feinde im Dorf, die Welle kehrt heim");
        }

        // wer aus der Welle daheim hilft, ist kein Verlust - der Rückzug zählt alle lebenden der Welle
        int waveAlive = waveUnits.Count;
        if (intruders.Count > 0)
        {
            _lastHomeEnemy = now;
            var defenders = reserve.Concat(waveUnits.Where(u => Cheb(u.X, u.Y, home.X, home.Y) <= HomeHelpRadius)).ToList();
            Fight(state, actions, ctx, defenders, intruders, HomeFacing, Rally, _homeCav);
            waveUnits = waveUnits.Where(u => !defenders.Contains(u)).ToList();
        }
        else if (now - _lastHomeEnemy >= CalmSeconds)
        {
            HoldFormation(state, actions, now, reserve, Rally, HomeFacing);
            _homeCav.Reset();
            TryLaunch(state, ctx, reserve, objective);
        }

        // Nachschub (This is Sparta): läuft eine Welle, stoßen neue Soldaten zu ihr, statt daheim zu warten
        if (_profile.Reinforce && intruders.Count == 0 && strays.Count == 0
            && Phase is ArmyPhase.March or ArmyPhase.Engage or ArmyPhase.Siege)
        {
            Reinforce(state, ctx, reserve);
            // der Nachschub steht schon in der Startstärke - er zählt auch bei den Lebenden (Partie 2026-12-25:
            // „14 Soldaten stoßen zur Welle“ und im selben Takt Rückzug, „nur noch 7 von 31“)
            waveAlive = soldiers.Count(u => _wave.Contains(u.Id));
        }

        if (Phase != ArmyPhase.Gather && waveUnits.Count > 0)
            RunWave(state, actions, ctx, waveUnits, waveAlive, visible, home);
    }

    // ------------------------------------------------------------------ Welle

    private void TryLaunch(IWorldState state, AiContext ctx, List<UnitSnapshot> reserve, (int X, int Y)? objective)
    {
        if (Phase != ArmyPhase.Gather || !_profile.Raids || objective is not { } target) { _gatherSince = -1; return; }
        // aus Niederlagen lernen: nach einer abgeschlagenen Welle wartet die nächste auf mehr Soldaten
        if (_beaten > 0 && ctx.Time - _beatenAt >= BeatenForgetSeconds) { _beaten--; _beatenAt = ctx.Time; }
        if (reserve.Count < RequiredWave) { _gatherSince = -1; return; }
        if (ctx.Time - _lastRaidEnd < _profile.RaidCooldownSeconds) return;
        if (_gatherSince < 0) _gatherSince = ctx.Time;
        bool ready = InPlace(reserve, _slots) >= InPlaceShare || ctx.Time - _gatherSince >= GatherTimeoutSeconds;
        if (!ready) return;

        // Heimwache: Nahkämpfer vor Schützen, die Reiter ziehen mit (ihr Schwall gehört zur Welle);
        // innerhalb einer Rolle die jüngsten (größte Ids)
        if (reserve.Count - Math.Max(0, _profile.HomeGuard) < 1) return;
        var guard = GuardOf(reserve);
        _wave.Clear();
        foreach (var u in reserve.Where(u => !guard.Contains(u.Id))) _wave.Add(u.Id);
        _waveStart = _wave.Count;
        Anchor = Rally;
        Target = target;
        Facing = Direction(Anchor, target, HomeFacing);
        Phase = ArmyPhase.March;
        _stepAt = ctx.Time;
        _gatherSince = -1;
        _waveCav.Reset();
        ctx.Log?.Invoke($"WELLE: {_waveStart} Soldaten ziehen in Aufstellung los, Ziel ({target.X},{target.Y})");
    }

    /// <summary>
    /// Die Heimwache einer Gruppe (TryLaunch und Nachschub).
    /// VERTRAG: die Ids von höchstens Math.Max(0, _profile.HomeGuard) Einheiten aus reserve, gewählt nach
    /// Rolle - Formation.RoleOf(u.Kind) == FormationRole.Front zuerst, dann FormationRole.Ranged, dann alle
    /// anderen - und innerhalb einer Rolle die größten Ids zuerst (OrderBy Rolle, ThenByDescending Id,
    /// Take, als HashSet&lt;int&gt;). Genau die Auswahl, die TryLaunch bis 2026-11-27 selbst traf.
    /// </summary>
    private HashSet<int> GuardOf(List<UnitSnapshot> reserve)
    {
        return reserve
            .OrderBy(u => Formation.RoleOf(u.Kind) switch
            {
                FormationRole.Front => 0,
                FormationRole.Ranged => 1,
                _ => 2
            })
            .ThenByDescending(u => u.Id)
            .Take(Math.Max(0, _profile.HomeGuard))
            .Select(u => u.Id)
            .ToHashSet();
    }

    /// <summary>
    /// Nachschub (This is Sparta, Nutzer 2026-11-27: „weit agressiver"): neue Soldaten der Heimgruppe stoßen
    /// zur laufenden Welle, statt am Sammelpunkt zu warten.
    /// VERTRAG:
    /// - Nichts, wenn state.SameLand(Rally.X, Rally.Y, Anchor.X, Anchor.Y) false ist (die Welle steht auf
    ///   einer anderen Insel).
    /// - home = die Einheiten aus reserve, deren Id NICHT in _wave steht (wer eben in diesem Takt mit der
    ///   Welle losgezogen ist, steht noch in der Liste - er darf nicht doppelt zählen).
    /// - guard = GuardOf(home); extra = die Einheiten aus home, deren Id nicht in guard steht (Reihenfolge
    ///   wie in home).
    /// - Sind es weniger als ReinforceMin, nichts.
    /// - Sonst je Einheit aus extra: Id in _wave und in _joining aufnehmen; danach _waveStart um extra.Count
    ///   erhöhen und ctx.Log?.Invoke($"NACHSCHUB: {extra.Count} Soldaten stoßen zur Welle").
    /// </summary>
    private void Reinforce(IWorldState state, AiContext ctx, List<UnitSnapshot> reserve)
    {
        // die Welle steht auf einer anderen Insel: kein Nachschub
        if (!state.SameLand(Rally.X, Rally.Y, Anchor.X, Anchor.Y)) return;
        // wer in diesem Takt mit der Welle losgezogen ist, zählt nicht doppelt
        var home = reserve.Where(u => !_wave.Contains(u.Id)).ToList();
        var guard = GuardOf(home);
        var extra = home.Where(u => !guard.Contains(u.Id)).ToList();
        if (extra.Count < ReinforceMin) return;
        foreach (var u in extra)
        {
            _wave.Add(u.Id);
            _joining.Add(u.Id);
        }
        _waveStart += extra.Count;
        ctx.Log?.Invoke($"NACHSCHUB: {extra.Count} Soldaten stoßen zur Welle");
    }

    private void RunWave(IWorldState state, IWorldActions actions, AiContext ctx,
                         List<UnitSnapshot> wave, int alive, IReadOnlyList<EnemyInfo> visible, (int X, int Y) home)
    {
        double now = ctx.Time;

        // Der Nachschub zählt zur Startstärke, Gefallene bleiben darin: Eine lange Belagerung brach sonst als „nur noch
        // 23 von 66“ ab, obwohl die Welle dem Gegner weit überlegen war (KI-Spiel 1, 2026-12-26)
        if (_profile.SiegeFocus && Phase != ArmyPhase.Retreat && alive >= OverwhelmingWave && alive < _waveStart * RetreatShare
            && Overwhelms(wave, visible.Where(e => !e.IsBuilding && e.Kind != UnitKind.Villager
                                                   && wave.Any(u => Cheb(u.X, u.Y, e.X, e.Y) <= 2 * EngageRadius)).ToList()))
            _waveStart = alive;

        // Rückzug nach schweren Verlusten - zurück an den Sammelpunkt, dort löst sich die Welle auf
        int minimum = Math.Max(2, (int)Math.Ceiling(_waveStart * RetreatShare));
        if (Phase != ArmyPhase.Retreat && alive < minimum)
        {
            Phase = ArmyPhase.Retreat;
            _beaten++;
            _beatenAt = now;
            _foeRepelled = true;
            ctx.Log?.Invoke($"RÜCKZUG: nur noch {alive} von {_waveStart} Soldaten - die nächste Welle wartet auf {RequiredWave}");
        }
        if (Phase == ArmyPhase.Retreat)
        {
            if (_retreatSince < 0) _retreatSince = now;
            if (now - _retreatSince >= RetreatGiveUpSeconds)
            {
                EndWave(ctx, "Rückzug kommt nicht an");
                return;
            }
            var back = Formation.Slots(Rally, HomeFacing, wave, state.IsWalkable);
            foreach (var u in wave)
            {
                _slots[u.Id] = back[u.Id];
                MoveTo(actions, u, back[u.Id], now, force: true);
            }
            // Nicht auf den letzten Nachzügler warten, sonst steht die ganze Armee bis zu vier Minuten
            if (wave.Count(u => Cheb(u.X, u.Y, Rally.X, Rally.Y) <= 6) >= InPlaceShare * wave.Count)
                EndWave(ctx, "Welle zurück am Sammelpunkt");
            return;
        }

        // Turmleine: liegt das Ziel frei, jagt niemand Feinden unter Turm oder Stadtzentrum nach -
        // wer im Feuer steht, kehrt auf seinen Platz zurück (liegt der selbst im Feuer: zum Anker)
        _underFire = UnderFire(Target, _knownBuildings);
        if (_underFire is { } fire)
            foreach (var u in wave.Where(u => fire(u.X, u.Y)))
                MoveTo(actions, u, _slots.TryGetValue(u.Id, out var slot) && !fire(slot.X, slot.Y) ? slot : Anchor, now, force: true);

        // Bewaffnete Feinde (oder wer uns angreift) in der Nähe: Kampf nach Rollen. Ein einzelner
        // Dorfbewohner hält die Welle nicht auf - den jagen die Reiter im Vorbeiziehen (gemessen
        // 2026-11-07: der Späher des Gegners stoppte die Welle alle 12 s, sie kam kaum voran).
        var near = visible.Where(e => !e.IsBuilding && !(_underFire?.Invoke(e.X, e.Y) ?? false)
                                      && (e.Kind != UnitKind.Villager || e.IsAttackingUs)
                                      && wave.Any(u => Cheb(u.X, u.Y, e.X, e.Y) <= (e.IsAttackingUs ? EngageRadius + 4 : EngageRadius)))
                          .ToList();
        // Geplänkel: ein, zwei Feinde beim Marsch halten den Verband nicht auf - Reiter (sonst die
        // zwei nächsten Nahkämpfer je Feind) und Schützen in Reichweite erledigen sie, der Rest
        // marschiert weiter (gemessen 2026-11-07: eine einzelne Miliz zog die Welle 4 Minuten
        // lang quer über die Karte).
        // Übermacht: Auch mehr Feinde halten sie nicht auf, und ein begonnener Kampf endet, sobald nur noch wenige übrig
        // sind (KI-Spiel 1, 2026-12-26: 55 Soldaten standen eine Stunde lang, weil immer wieder ein einzelner kam).
        bool overwhelming = _profile.SiegeFocus && near.Count > 0 && wave.Count >= OverwhelmingWave
                            && Overwhelms(wave, near, Phase == ArmyPhase.Engage ? OverwhelmingRatio : HoldRatio);
        if (overwhelming && Phase == ArmyPhase.Engage)
            Regroup(state, ctx, wave);
        bool skirmish = Phase == ArmyPhase.March && near.Count > 0 && (near.Count <= SkirmishMax || overwhelming)
                        && wave.Count >= SkirmishMinWave;
        // Kräftevergleich (This is Sparta): ist die Abwehr bei der Welle klar stärker, weicht sie aus, statt sich
        // aufzureiben, und die nächste Welle meidet das Ziel eine Weile (gemessen 2026-11-27: kleine Wellen der
        // Dunklen Zeit liefen am Stadtzentrum in 8 Milizen und verloren 4 von 5). Bewehrte Gebäude bei der Welle
        // (Wachturm, Stadtzentrum, Burg) zählen als Teil der Abwehr mit, damit die Welle nicht in eine bewehrte
        // Position geschickt wird, wo sie zerschellt - die Turmleine (KK3) hält sie zusätzlich aus ihrem Feuer
        // fern. Das Wellenziel selbst zählt nicht mit: die Welle greift es an.
        // Für den Kräftevergleich zählen auch Feinde im Feuer der Turmleine. Die Leine
        // verhindert nur deren Verfolgung; sie darf die reale Abwehr nicht kleiner rechnen.
        var engaged = visible.Where(e => !e.IsBuilding
            && (e.Kind != UnitKind.Villager || e.IsAttackingUs)
            && wave.Any(u => Cheb(u.X, u.Y, e.X, e.Y) <= (e.IsAttackingUs ? EngageRadius + 4 : EngageRadius)))
            .ToList();
        List<EnemyInfo> defense = _profile.ForceCheck
            ? engaged.Concat(visible.Where(e => e.IsBuilding && e.IsArmed
                && (Target is null || (e.X, e.Y) != Target.Value)
                && wave.Any(u => Cheb(u.X, u.Y, e.X, e.Y) <= EngageRadius))).ToList()
            : near;
        if (_profile.ForceCheck && !LastStand.Active && engaged.Count > 0 && Phase != ArmyPhase.Engage && Outmatched(wave, defense)
            // Stadtzentrum und Burg zählen mit all ihren Lebenspunkten: 32 Soldaten wichen so vor 8 zurück (2026-12-26)
            && !(_profile.SiegeFocus && wave.Count >= TownCenterWave && Overwhelms(wave, engaged)))
        {
            if (Target is { } avoid) _avoided[avoid] = now;
            Phase = ArmyPhase.Retreat;
            ctx.Log?.Invoke($"AUSWEICHEN: Abwehr {Strength(defense):0} gegen Welle {Strength(wave):0}, zurück");
            return;
        }
        // Belagerung durchhalten: wenige Verteidiger übernehmen einzelne Soldaten
        bool siegeSkirmish = _profile.SiegeFocus && Phase == ArmyPhase.Siege && near.Count > 0
                             && wave.Count >= SkirmishMinWave
                             && (overwhelming || near.Count <= Math.Max(SkirmishMax, wave.Count / SiegeSkirmishShare));
        // Leere Karte: Die Gelandeten halten den Strand, der Rest setzt weiter über. Sonst brach jeder Feind am Ufer die
        // Überfahrt ab, und die Welle kam einzeln an.
        if (LastStand.Active && Phase == ArmyPhase.Cross && near.Count > 0 && Target is { } shore && _knownBuildings.ContainsKey(shore))
        {
            var ashore = wave.Where(u => state.IsWalkable(u.X, u.Y) && state.SameLand(u.X, u.Y, shore.X, shore.Y)).ToList();
            var foes = near.Where(e => state.SameLand(e.X, e.Y, shore.X, shore.Y)).ToList();
            var holding = new HashSet<int>();
            if (ashore.Count > 0 && foes.Count > 0)
            {
                Fight(state, actions, ctx, ashore, foes, Facing, _beachhead ?? (ashore[0].X, ashore[0].Y), _waveCav);
                holding = ashore.Select(u => u.Id).ToHashSet();
            }
            Cross(state, actions, ctx, wave, shore, now, holding);
            return;
        }
        if (near.Count > 0 && !skirmish && !siegeSkirmish)
        {
            if (Phase != ArmyPhase.Engage)
                ctx.Log?.Invoke($"KAMPF: {near.Count} Feinde bei der Welle");
            Phase = ArmyPhase.Engage;
            _lastWaveEnemy = now;
            Fight(state, actions, ctx, wave, near, Facing, Anchor, _waveCav);
            return;
        }
        if (Phase == ArmyPhase.Engage)
        {
            if (now - _lastWaveEnemy < CalmSeconds) return;   // Kämpfe ausklingen lassen
            Regroup(state, ctx, wave);
        }

        // Ziel prüfen: zerstört (nicht mehr bekannt) → nächstes bekanntes Gebäude, sonst heim
        if (Target is not { } target || !_knownBuildings.ContainsKey(target))
        {
            // ein Ziel fiel: ein Zuschlag weniger
            if (Target is not null && _beaten > 0) _beaten--;
            var next = Objective(Anchor);
            if (next is null)
            {
                Phase = ArmyPhase.Retreat;
                ctx.Log?.Invoke("WELLE: kein Ziel mehr bekannt, zurück");
                return;
            }
            Target = target = next.Value;
            if (Phase == ArmyPhase.Siege) Phase = ArmyPhase.March;
            _stepAt = now;
            ctx.Log?.Invoke($"WELLE: nächstes Ziel ({target.X},{target.Y})");
        }

        // Der Anker kann auf eine von Gebäuden eingeschlossene Kachel fallen, die für sich als Insel gilt: Steht die halbe
        // Welle beim Ziel an Land, ist es keine Überfahrt - sonst wechselte sie endlos zwischen Marsch und Überfahrt.
        if (Phase == ArmyPhase.March && !state.SameLand(Anchor.X, Anchor.Y, target.X, target.Y))
        {
            var ashore = wave.Where(u => state.IsWalkable(u.X, u.Y) && state.SameLand(u.X, u.Y, target.X, target.Y)).ToList();
            if (2 * ashore.Count >= wave.Count)
            {
                var closest = ashore.OrderBy(u => Cheb(u.X, u.Y, Anchor.X, Anchor.Y)).ThenBy(u => u.Id).First();
                Anchor = (closest.X, closest.Y);
            }
        }

        // Überfahrt: Ziel auf einer anderen Insel als der Anker
        if (Phase is ArmyPhase.March or ArmyPhase.Cross && !state.SameLand(Anchor.X, Anchor.Y, target.X, target.Y))
        {
            Cross(state, actions, ctx, wave, target, now);
            return;
        }

        if (Phase == ArmyPhase.Siege)
        {
            var busy = siegeSkirmish ? DefendSiege(actions, wave, near) : new HashSet<int>();
            Siege(actions, wave.Where(u => !busy.Contains(u.Id)).ToList(), visible, target);
            return;
        }

        // Marsch in Aufstellung; Dorfbewohner (oder die Feinde eines Geplänkels) in Reichweite der
        // Reiter: Schwall auf sie
        var riders = wave.Where(u => Formation.RoleOf(u.Kind) == FormationRole.Flank).ToList();
        var prey = skirmish
            ? near
            : visible.Where(e => !e.IsBuilding && e.Kind == UnitKind.Villager && !(_underFire?.Invoke(e.X, e.Y) ?? false)
                                 && riders.Any(r => Cheb(r.X, r.Y, e.X, e.Y) <= ChargeRange)).ToList();
        if (prey.Count > 0 || _waveCav.Mode != CavalryMode.Ready)
            _waveCav.Step(state, actions, ctx, this, riders, prey, Facing, Anchor);
        bool hunting = _waveCav.Mode == CavalryMode.Charging;
        var responders = skirmish ? Skirmish(state, actions, wave, near, riders.Count > 0 && hunting, now) : new HashSet<int>();

        Facing = Direction(Anchor, target, Facing);
        var slots = Formation.Slots(Anchor, Facing, wave, state.IsWalkable);
        foreach (var u in wave)
        {
            _slots[u.Id] = slots[u.Id];
            if (responders.Contains(u.Id) || (hunting && Formation.RoleOf(u.Kind) == FormationRole.Flank)) continue;
            if (u.HasAttack)
            {
                // Leine der Welle: wer einem Feind zu weit vom Verband nachjagt, kehrt auf seinen Platz zurück
                if (!skirmish && Cheb(u.X, u.Y, slots[u.Id].X, slots[u.Id].Y) > WaveLeash)
                    MoveTo(actions, u, slots[u.Id], now, force: true);
                continue;
            }
            MoveTo(actions, u, slots[u.Id], now);
        }
        if (Cheb(Anchor.X, Anchor.Y, target.X, target.Y) <= SiegeDistance)
        {
            Phase = ArmyPhase.Siege;
            ctx.Log?.Invoke($"BELAGERUNG von ({target.X},{target.Y})");
            Siege(actions, wave, visible, target);
            return;
        }
        // wer im Geplänkel kämpft oder als Reiter jagt, zählt für den Schritt nicht mit
        // Nachschub zählt erst mit, wenn er bei der Welle angekommen ist - sonst stünde der Marsch bei
        // jedem Nachzügler bis zur Frist
        foreach (var u in wave.Where(u => _joining.Contains(u.Id)
                                          && Cheb(u.X, u.Y, slots[u.Id].X, slots[u.Id].Y) <= JoinDistance))
            _joining.Remove(u.Id);
        var frei = wave.Where(u => !responders.Contains(u.Id) && !_joining.Contains(u.Id)
                                   && (Formation.RoleOf(u.Kind) != FormationRole.Flank || !hunting)).ToList();
        double inPlace = InPlace(frei, slots);
        // F15: Geräte marschieren im eigenen Tempo (Katapult 0,5 gegen Fußvolk 0,9). Da sie
        // unter dem Anteil von <see cref="InPlaceShare"/> bleiben, schritt der Verband sonst
        // immer im Fußvolk-Tempo weiter und die Geräte fielen von Schritt zu Schritt weiter
        // zurück (gemessen 2026-11-15: „in Form" 30–46 % statt 74–84 % vor F15). Der nächste
        // Schritt wartet deshalb auch auf die nicht kämpfenden Geräte; die Frist unten hält
        // den Marsch lebendig, falls ein Gerät hinter Mauern oder Freund steht.
        bool slowHome = frei.All(u => u.Kind != UnitKind.Catapult
                                      || !slots.ContainsKey(u.Id) || u.HasAttack
                                      || Cheb(u.X, u.Y, slots[u.Id].X, slots[u.Id].Y) <= InPlaceTolerance);
        if (inPlace >= InPlaceShare && slowHome || now - _stepAt >= StepTimeoutSeconds)
        {
            if (inPlace < InPlaceShare)
                ctx.Log?.Invoke($"MARSCH: Frist abgelaufen, {inPlace:P0} auf dem Platz bei ({Anchor.X},{Anchor.Y})");
            Anchor = NextAnchor(state, Anchor, target);
            Facing = Direction(Anchor, target, Facing);
            _stepAt = now;
        }
    }

    /// <summary>Nach einem Kampf: neu aufstellen, wo die Welle jetzt steht, dann weiter.</summary>
    private void Regroup(IWorldState state, AiContext ctx, List<UnitSnapshot> wave)
    {
        Anchor = SnapWalkable(state, Centroid(wave.Where(u => Formation.RoleOf(u.Kind) == FormationRole.Front).DefaultIfEmpty(wave[0])));
        Phase = ArmyPhase.March;
        _stepAt = ctx.Time;
        _waveCav.Reset();
        ctx.Log?.Invoke($"NEU AUFSTELLEN bei ({Anchor.X},{Anchor.Y})");
    }

    private static bool Overwhelms(List<UnitSnapshot> wave, List<EnemyInfo> near, double ratio = OverwhelmingRatio)
        => Strength(wave) >= ratio * Strength(near);

    /// <summary>Wenige Verteidiger bei der Belagerung: je Feind die SiegeDefenders nächsten Soldaten (kein
    /// Katapult, keiner doppelt). Den Befehl bekommt, wer nichts angreift oder sich wehren muss
    /// (<see cref="DefendsItself"/>); die anderen behalten ihren Schlagtakt. Liefert ihre Ids.</summary>
    private static HashSet<int> DefendSiege(IWorldActions actions, List<UnitSnapshot> wave, List<EnemyInfo> enemies)
    {
        var busy = new HashSet<int>();
        foreach (var e in enemies)
            foreach (var u in wave.Where(u => u.Kind != UnitKind.Catapult && !busy.Contains(u.Id))
                                  .OrderBy(u => Cheb(u.X, u.Y, e.X, e.Y)).ThenBy(u => u.Id)
                                  .Take(SiegeDefenders).ToList())
            {
                busy.Add(u.Id);
                if (!u.HasAttack || DefendsItself(u, enemies)) actions.Attack(u.Id, e.X, e.Y);
            }
        return busy;
    }

    /// <summary>Geplänkel beim Marsch: ohne Reiter im Angriff greifen die zwei nächsten Nahkämpfer je Feind
    /// an, Schützen schießen auf Feinde in <see cref="ArcherReach"/> (ohne nachzurücken). Liefert die Ids,
    /// die in diesem Takt einen Angriffsbefehl bekamen oder schon kämpfen - sie marschieren nicht mit.</summary>
    private HashSet<int> Skirmish(IWorldState state, IWorldActions actions, List<UnitSnapshot> wave, List<EnemyInfo> enemies,
                                  bool cavalryOnIt, double now)
    {
        var busy = wave.Where(u => u.HasAttack && Formation.RoleOf(u.Kind) != FormationRole.Flank).Select(u => u.Id).ToHashSet();
        if (!cavalryOnIt)
            foreach (var e in enemies)
            {
                var fighters = wave.Where(u => Formation.RoleOf(u.Kind) == FormationRole.Front)
                                   .OrderBy(u => Cheb(u.X, u.Y, e.X, e.Y)).ThenBy(u => u.Id).Take(2);
                foreach (var u in fighters)
                {
                    if (!u.HasAttack) actions.Attack(u.Id, e.X, e.Y);
                    busy.Add(u.Id);
                }
            }
        foreach (var u in wave.Where(u => Formation.RoleOf(u.Kind) == FormationRole.Ranged))
        {
            if (Kite(state, actions, u, enemies, Facing, now)) { busy.Add(u.Id); continue; }
            if (u.HasAttack) continue;
            var shot = enemies.Where(e => Cheb(u.X, u.Y, e.X, e.Y) <= ArcherReach)
                              .OrderBy(e => Cheb(u.X, u.Y, e.X, e.Y)).Select(e => (EnemyInfo?)e).FirstOrDefault();
            if (shot is not { } s) continue;
            actions.Attack(u.Id, s.X, s.Y);
            busy.Add(u.Id);
        }
        return busy;
    }

    /// <summary>
    /// Überfahrt (Wiking-Karte): das Ziel liegt auf einer anderen Insel als der Anker.
    /// VERTRAG:
    /// - Beim ersten Takt: Phase Cross, Uhr ab jetzt, kein Brückenkopf; Meldung „ÜBERFAHRT“.
    /// - Drüben ist, wer mit dem Ziel auf derselben Landmasse steht (IWorldState.SameLand), und zwar auf
    ///   einer begehbaren Kachel. Wer beim Anlegen noch an Bord ist, zählt nicht: Sein Platz ist Wasser, und
    ///   zu einem Brückenkopf im Wasser fährt der Fährdienst niemanden (Partie 2026-12-25).
    /// - Ist niemand drüben: alle bekommen einen Laufbefehl auf den Brückenkopf (vor der ersten Landung
    ///   aufs Ziel) - den übernimmt der Fährdienst des Spiels. Nach CrossGiveUpSeconds ohne Landung
    ///   endet die Welle.
    /// - Ist CrossGiveUpSeconds nach Beginn wieder niemand drüben (alle gefallen), endet die Welle ebenso.
    /// - Sonst ist der Brückenkopf der Platz des Gelandeten, der der Mitte der Gelandeten am nächsten
    ///   steht (einmal gewählt, bleibt er, solange er drüben liegt). Die Gelandeten stellen sich dort in
    ///   Aufstellung mit Blick zum Ziel auf, die anderen fahren dorthin nach.
    /// - Sind InPlaceShare der Welle drüben, oder ist seit Beginn CrossWaitSeconds vergangen, wird der
    ///   Brückenkopf zum Anker und die Welle marschiert in Aufstellung weiter (Phase March, Meldung
    ///   „BRÜCKENKOPF“); Nachzügler fährt der Fährdienst auf ihre Plätze nach.
    /// </summary>
    private void Cross(IWorldState state, IWorldActions actions, AiContext ctx, List<UnitSnapshot> wave,
                       (int X, int Y) target, double now, HashSet<int>? fighting = null)
    {
        if (Phase != ArmyPhase.Cross)
        {
            Phase = ArmyPhase.Cross;
            _crossSince = now;
            _beachhead = null;
            ctx.Log?.Invoke($"ÜBERFAHRT: {wave.Count} Soldaten setzen nach ({target.X},{target.Y}) über");
        }
        var landed = wave.Where(u => state.IsWalkable(u.X, u.Y) && state.SameLand(u.X, u.Y, target.X, target.Y)).ToList();
        if (_beachhead is { } old && !state.SameLand(old.X, old.Y, target.X, target.Y))
            _beachhead = null;
        if (landed.Count == 0 && now - _crossSince >= CrossGiveUpSeconds)
        {
            EndWave(ctx, "keine Überfahrt");
            return;
        }
        if (landed.Count == 0 && _beachhead is null)
        {
            foreach (var u in wave)
                MoveTo(actions, u, target, now);
            return;
        }
        if (_beachhead is null)
        {
            var mid = Centroid(landed);
            var head = landed.OrderBy(u => Cheb(u.X, u.Y, mid.X, mid.Y)).ThenBy(u => u.Id).First();
            _beachhead = (head.X, head.Y);
        }
        var beach = _beachhead.Value;
        Facing = Direction(beach, target, Facing);
        var slots = Formation.Slots(beach, Facing, landed, state.IsWalkable);
        foreach (var u in landed)
        {
            _slots[u.Id] = slots[u.Id];
            if (!u.HasAttack && fighting?.Contains(u.Id) != true) MoveTo(actions, u, slots[u.Id], now);
        }
        foreach (var u in wave.Where(u => !landed.Contains(u)))
            MoveTo(actions, u, beach, now);
        bool enough = landed.Count >= Math.Ceiling(wave.Count * InPlaceShare);
        if (landed.Count > 0 && (enough || now - _crossSince >= CrossWaitSeconds))
        {
            Anchor = beach;
            Phase = ArmyPhase.March;
            _stepAt = now;
            ctx.Log?.Invoke($"BRÜCKENKOPF bei ({beach.X},{beach.Y}): {landed.Count} von {wave.Count} drüben, weiter in Aufstellung");
        }
    }

    /// <summary>Belagerung: alle greifen das Zielgebäude an; Reiter jagen sichtbare Dorfbewohner in der Nähe.</summary>
    private void Siege(IWorldActions actions, List<UnitSnapshot> wave, IReadOnlyList<EnemyInfo> visible, (int X, int Y) target)
    {
        var villagers = visible.Where(e => !e.IsBuilding && e.Kind == UnitKind.Villager && !(_underFire?.Invoke(e.X, e.Y) ?? false)).ToList();
        foreach (var u in wave)
        {
            if (u.HasAttack) continue;
            if (Formation.RoleOf(u.Kind) == FormationRole.Flank
                && villagers.Where(v => Cheb(u.X, u.Y, v.X, v.Y) <= ChargeRange)
                            .OrderBy(v => Cheb(u.X, u.Y, v.X, v.Y)).FirstOrDefault() is { Kind: UnitKind.Villager } prey)
            {
                actions.Attack(u.Id, prey.X, prey.Y);
                continue;
            }
            actions.Attack(u.Id, target.X, target.Y);
        }
    }

    /// <summary>Die Turmleine dieses Takts (<see cref="UnderFire"/>), null = keine Leine.
    /// <see cref="RunWave"/> setzt sie, <see cref="Siege"/> liest sie.</summary>
    private Func<int, int, bool>? _underFire;

    private void EndWave(AiContext ctx, string why)
    {
        _wave.Clear();
        _joining.Clear();
        _crossSince = -1;
        _beachhead = null;
        _retreatSince = -1;
        Phase = ArmyPhase.Gather;
        Target = null;
        _lastRaidEnd = ctx.Time;
        LastStand.WaveEnded(ctx.Time);
        _waveCav.Reset();
        ctx.Log?.Invoke("WELLE ENDE: " + why);
    }

    // ------------------------------------------------------------------ Kampf nach Rollen

    /// <summary>
    /// Kampf nach Rollen. Nahkämpfer: jeder Untätige greift den Feind an, der ihm am nächsten steht,
    /// wobei Feinde nahe den eigenen Schützen 3 Kacheln näher zählen (die Fußsoldaten decken die
    /// Schützen) und jeder schon in diesem Takt gewählte Feind 2 Kacheln weiter (verteilen statt
    /// alle auf einen). Schützen: weichen vor nahen Nahkämpfern zurück, sonst schießen sie auf den
    /// nächsten Feind in Reichweite - wer gerade Eigene angreift, zuerst -, ohne Feind in Reichweite
    /// rücken sie nach (<see cref="ArcherSupport"/>). Reiter: Schwall und Rückzug.
    /// </summary>
    private void Fight(IWorldState state, IWorldActions actions, AiContext ctx, List<UnitSnapshot> units,
                       List<EnemyInfo> enemies, (float X, float Y) facing, (int X, int Y) anchor, CavalryCycle cav)
    {
        double now = ctx.Time;
        var front = units.Where(u => Formation.RoleOf(u.Kind) == FormationRole.Front).ToList();
        var ranged = units.Where(u => Formation.RoleOf(u.Kind) == FormationRole.Ranged).ToList();
        var riders = units.Where(u => Formation.RoleOf(u.Kind) == FormationRole.Flank).ToList();
        var targets = enemies.Where(e => !e.IsBuilding).ToList();
        if (targets.Count == 0) targets = enemies;   // nur Gebäude im Dorf: die reißen alle ein

        // Nahkämpfer
        var load = new Dictionary<(int X, int Y), int>();
        foreach (var u in front)
        {
            if (u.HasAttack && !DefendsItself(u, targets)) continue;
            EnemyInfo? best = null;
            int bestScore = int.MaxValue;
            foreach (var e in targets)
            {
                int score = Cheb(u.X, u.Y, e.X, e.Y);
                if (ranged.Any(r => Cheb(r.X, r.Y, e.X, e.Y) <= 3)) score -= 3;
                score += 2 * load.GetValueOrDefault((e.X, e.Y));
                if (score < bestScore) { bestScore = score; best = e; }
            }
            if (best is not { } t) continue;
            actions.Attack(u.Id, t.X, t.Y);
            load[(t.X, t.Y)] = load.GetValueOrDefault((t.X, t.Y)) + 1;
        }

        // Schützen
        foreach (var u in ranged)
        {
            if (Kite(state, actions, u, targets, facing, now)) continue;
            if (u.HasAttack && !DefendsItself(u, targets)) continue;
            var shot = targets.Where(e => Cheb(u.X, u.Y, e.X, e.Y) <= ArcherReach)
                              .OrderByDescending(e => e.IsAttackingUs)
                              .ThenBy(e => Cheb(u.X, u.Y, e.X, e.Y))
                              .Select(e => (EnemyInfo?)e).FirstOrDefault()
                    ?? targets.Where(e => Cheb(u.X, u.Y, e.X, e.Y) <= ArcherSupport)
                              .OrderBy(e => Cheb(u.X, u.Y, e.X, e.Y))
                              .Select(e => (EnemyInfo?)e).FirstOrDefault();
            if (shot is { } s)
                actions.Attack(u.Id, s.X, s.Y);
        }

        // Reiter im Schwall
        cav.Step(state, actions, ctx, this, riders, targets, facing, anchor);
    }

    /// <summary>Ausweichen: steht ein feindlicher Nahkämpfer höchstens <see cref="KiteDistance"/> neben dem
    /// Schützen, weicht er <see cref="KiteStep"/> Kacheln von ihm weg (höchstens alle
    /// <see cref="KiteCooldownSeconds"/>). true: der Schütze ist bedroht (ob er gerade ausweicht oder nicht).</summary>
    private bool Kite(IWorldState state, IWorldActions actions, UnitSnapshot u, List<EnemyInfo> enemies,
                      (float X, float Y) facing, double now)
    {
        var threat = enemies.Where(e => !e.IsBuilding && IsMelee(e) && Cheb(u.X, u.Y, e.X, e.Y) <= KiteDistance)
                            .OrderBy(e => Cheb(u.X, u.Y, e.X, e.Y)).Select(e => (EnemyInfo?)e).FirstOrDefault();
        if (threat is not { } th) return false;
        if (now - _kitedAt.GetValueOrDefault(u.Id, -1e9) >= KiteCooldownSeconds)
        {
            float dx = u.X - th.X, dy = u.Y - th.Y;
            if (dx == 0 && dy == 0) { dx = -facing.X; dy = -facing.Y; }
            float len = MathF.Sqrt(dx * dx + dy * dy);
            var dest = SnapWalkable(state, (u.X + (int)MathF.Round(dx / len * KiteStep),
                                            u.Y + (int)MathF.Round(dy / len * KiteStep)));
            actions.Move(u.Id, dest.X, dest.Y);
            _ordered[u.Id] = (dest, now);
            _kitedAt[u.Id] = now;
        }
        return true;
    }

    /// <summary>
    /// Gebäudeschläger wehrt sich (KK1, Nutzer 2026-11-17 „Kampf AI optimieren“): darf
    /// <paramref name="u"/>, der gerade ein Gebäude angreift, in <see cref="Fight"/> einen neuen
    /// Angriffsbefehl bekommen? Bis dahin übersprang Fight jede Einheit mit HasAttack - auch die,
    /// die neben Feindsoldaten weiter auf eine Mauer einschlugen.
    /// VERTRAG:
    /// - u.AttacksBuilding false (kämpft nicht oder gegen eine Einheit): false.
    /// - Nahkämpfer (Formation.RoleOf(u.Kind) == FormationRole.Front): true genau dann, wenn in
    ///   enemies ein e mit !e.IsBuilding, e.Kind != UnitKind.Villager und
    ///   Cheb(u.X, u.Y, e.X, e.Y) &lt;= DefendRadius steht. Dorfbewohner zählen hier NICHT (die halten
    ///   eine Belagerung nicht auf); Kind null zählt mit (null != Villager).
    /// - Schützen (u.Kind == UnitKind.Archer): true genau dann, wenn in enemies ein e mit
    ///   !e.IsBuilding und Cheb(u.X, u.Y, e.X, e.Y) &lt;= ArcherReach steht - auch ein Dorfbewohner
    ///   (Pfeile richten an Mauern kaum etwas aus).
    /// - Alle anderen (Reiter, Katapulte): false - Katapulte bleiben am Gebäude.
    /// - enemies leer: false.
    /// </summary>
    public static bool DefendsItself(UnitSnapshot u, IReadOnlyList<EnemyInfo> enemies)
    {
        if (!u.AttacksBuilding) return false;
        if (Formation.RoleOf(u.Kind) == FormationRole.Front)
            return enemies.Any(e => !e.IsBuilding && e.Kind != UnitKind.Villager && Cheb(u.X, u.Y, e.X, e.Y) <= DefendRadius);
        if (u.Kind == UnitKind.Archer)
            return enemies.Any(e => !e.IsBuilding && Cheb(u.X, u.Y, e.X, e.Y) <= ArcherReach);
        return false;
    }

    /// <summary>
    /// Bewachtes Reiterziel (KK2): steht <paramref name="e"/> im Schutz feindlicher Nahkämpfer?
    /// Dann stürmen die Reiter es nicht (<see cref="CavalryCycle"/>).
    /// VERTRAG:
    /// - Wache ist jedes o in enemies mit !o.IsBuilding, o.Kind ist UnitKind.Militia,
    ///   UnitKind.Spearman oder UnitKind.Cavalry (NICHT null, Villager, Archer, Catapult) und
    ///   Cheb(o.X, o.Y, e.X, e.Y) &lt;= GuardRadius.
    /// - Ist e selbst so ein Nahkämpfer (!e.IsBuilding und Kind Militia, Spearman oder Cavalry),
    ///   hat es sich eben mitgezählt (es steht selbst in enemies, Abstand 0): genau 1 abziehen.
    /// - Ergebnis: Zahl der Wachen &gt;= GuardLimit.
    /// - enemies leer: false.
    /// </summary>
    public static bool Guarded(EnemyInfo e, IReadOnlyList<EnemyInfo> enemies)
    {
        static bool Melee(EnemyInfo o) => !o.IsBuilding && o.Kind is UnitKind.Militia or UnitKind.Spearman or UnitKind.Cavalry;
        int guards = enemies.Count(o => Melee(o) && Cheb(o.X, o.Y, e.X, e.Y) <= GuardRadius);
        if (Melee(e)) guards--;
        return guards >= GuardLimit;
    }

    /// <summary>
    /// Turmleine (KK3): wo liegt das Feuer bewehrter Gebäude, aus dem sich die Welle heraushält?
    /// (gemessen 2026-11-17: nach gewonnener Feldschlacht jagten Schützen und Milizen Dorfbewohnern
    /// bis unter Turm und Stadtzentrum nach - 31 % der Toten fielen dort.)
    /// VERTRAG:
    /// - null, wenn target null ist, target kein Schlüssel in known ist oder known[target].IsArmed
    ///   (die Welle greift selbst einen Turm oder ein Stadtzentrum an: keine Leine).
    /// - armed = alle Werte a in known mit a.IsArmed (darf leer sein).
    /// - cover(x, y) = true genau dann, wenn ein a in armed mit Cheb(a.X, a.Y, x, y) &lt;= ArmedCover existiert.
    /// - Liegt das Ziel selbst im Feuer (cover(target.X, target.Y)): null - die Welle muss hinein.
    /// - Sonst cover als Funktion (bei leerem armed liefert sie immer false). Sie liest armed, nicht
    ///   known: spätere Änderungen an known ändern das Ergebnis nicht.
    /// </summary>
    public static Func<int, int, bool>? UnderFire((int X, int Y)? target, IReadOnlyDictionary<(int X, int Y), EnemyInfo> known)
    {
        if (target is not { } t || !known.TryGetValue(t, out var tb) || tb.IsArmed) return null;
        var armed = known.Values.Where(a => a.IsArmed).ToList();
        bool Cover(int x, int y) => armed.Any(a => Cheb(a.X, a.Y, x, y) <= ArmedCover);
        if (Cover(t.X, t.Y)) return null;
        return Cover;
    }

    private static bool IsMelee(EnemyInfo e)
        => e.Kind is null or UnitKind.Militia or UnitKind.Spearman or UnitKind.Cavalry or UnitKind.Villager;

    /// <summary>Reiterkreislauf: alle Reiter greifen gemeinsam an, ziehen sich zurück, sammeln sich.</summary>
    private sealed class CavalryCycle
    {
        public CavalryMode Mode { get; private set; } = CavalryMode.Ready;
        private double _since;

        public void Reset() { Mode = CavalryMode.Ready; _since = 0; }

        public void Step(IWorldState state, IWorldActions actions, AiContext ctx, ArmyCommander army,
                         List<UnitSnapshot> riders, List<EnemyInfo> enemies, (float X, float Y) facing, (int X, int Y) anchor)
        {
            if (riders.Count == 0) { Reset(); return; }
            double now = ctx.Time;
            var mid = Centroid(riders);
            EnemyInfo? Pick() =>
                enemies.Where(e => Cheb(mid.X, mid.Y, e.X, e.Y) <= ChargeRange && !Guarded(e, enemies))
                       .OrderBy(e => e.Kind is UnitKind.Archer or UnitKind.Catapult or UnitKind.Monk ? 0
                                   : e.Kind == UnitKind.Villager ? 1 : 2)
                       .ThenBy(e => Cheb(mid.X, mid.Y, e.X, e.Y))
                       .Select(e => (EnemyInfo?)e).FirstOrDefault();

            switch (Mode)
            {
                case CavalryMode.Ready:
                    if (Pick() is not { } t) return;
                    foreach (var r in riders)
                        actions.Attack(r.Id, t.X, t.Y);
                    Mode = CavalryMode.Charging;
                    _since = now;
                    ctx.Log?.Invoke($"REITER: {riders.Count} im Schwall auf ({t.X},{t.Y})");
                    return;

                case CavalryMode.Charging:
                    if (now - _since >= ChargeSeconds)
                    {
                        // Rückzug hinter die Aufstellung, je Seite verteilt
                        var back = (anchor.X - (int)MathF.Round(facing.X * CavalryFallback),
                                    anchor.Y - (int)MathF.Round(facing.Y * CavalryFallback));
                        var slots = Formation.Slots(back, facing, riders, state.IsWalkable);
                        foreach (var r in riders)
                            army.MoveTo(actions, r, slots[r.Id], now, force: true);
                        Mode = CavalryMode.Returning;
                        _since = now;
                        ctx.Log?.Invoke("REITER: Rückzug hinter die Aufstellung");
                        return;
                    }
                    // wer sein Ziel verloren hat, schließt sich dem nächsten an
                    if (Pick() is { } next)
                        foreach (var r in riders.Where(r => !r.HasAttack))
                            actions.Attack(r.Id, next.X, next.Y);
                    return;

                case CavalryMode.Returning:
                    if (now - _since >= RestSeconds)
                        Mode = CavalryMode.Ready;
                    return;
            }
        }
    }

    // ------------------------------------------------------------------ Aufstellung halten

    private void HoldFormation(IWorldState state, IWorldActions actions, double now,
                               List<UnitSnapshot> units, (int X, int Y) anchor, (float X, float Y) facing)
    {
        if (units.Count == 0) return;
        var slots = Formation.Slots(anchor, facing, units, state.IsWalkable);
        foreach (var u in units)
        {
            _slots[u.Id] = slots[u.Id];
            if (!u.HasAttack) MoveTo(actions, u, slots[u.Id], now);
        }
    }

    /// <summary>Laufbefehl auf einen Platz - nicht, wenn die Einheit schon dort steht, und denselben
    /// Platz erst nach <see cref="ReorderSeconds"/> wieder, solange sie noch läuft.</summary>
    private void MoveTo(IWorldActions actions, UnitSnapshot u, (int X, int Y) slot, double now, bool force = false)
    {
        bool atSlot = u.X == slot.X && u.Y == slot.Y;
        if (atSlot && (!force || !u.HasAttack)) return;
        if (_ordered.TryGetValue(u.Id, out var o) && o.Slot == slot)
        {
            if (now - o.At < ReorderSeconds) return;
            // läuft schon dorthin - wer aber wieder kämpft (die Gegenwehr des Spiels zog ihn in
            // den Kampf zurück), wird erneut gerufen, sonst hielte keine Leine
            if (u.State == UnitStateKind.Moving && !u.HasAttack) return;
        }
        actions.Move(u.Id, slot.X, slot.Y);
        _ordered[u.Id] = (slot, now);
    }

    /// <summary>Anteil der Einheiten (ohne Kämpfende) auf ihren Plätzen; ohne Einheiten 1.</summary>
    private static double InPlace(List<UnitSnapshot> units, IReadOnlyDictionary<int, (int X, int Y)> slots)
    {
        var free = units.Where(u => !u.HasAttack && slots.ContainsKey(u.Id)).ToList();
        if (free.Count == 0) return 1;
        return free.Count(u => Cheb(u.X, u.Y, slots[u.Id].X, slots[u.Id].Y) <= InPlaceTolerance) / (double)free.Count;
    }

    // ------------------------------------------------------------------ Lage

    /// <summary>
    /// Der Sammelpunkt der Heimgruppe: <see cref="RallyDistance"/> Kacheln vom Stadtzentrum in
    /// Blickrichtung - oder, stehen dort Häuser und Bäume im Weg, ein Punkt bis
    /// <see cref="RallySearch"/> Kacheln tiefer oder seitlich, an dem die Aufstellung am wenigsten
    /// verschoben wird (<see cref="FormationCost"/>, dazu die Entfernung vom idealen Punkt). Der
    /// bisherige Punkt bleibt, solange ein neuer nicht um mehr als 2 besser ist - sonst zöge die
    /// Gruppe bei jedem neuen Soldaten um.
    /// </summary>
    private (int X, int Y) ChooseRally(IWorldState state, (int X, int Y) home, List<UnitSnapshot> reserve, double now)
    {
        var ideal = SnapWalkable(state, (home.X + (int)MathF.Round(HomeFacing.X * RallyDistance),
                                         home.Y + (int)MathF.Round(HomeFacing.Y * RallyDistance)));
        if (reserve.Count == 0) { _rallySet = false; return ideal; }
        if (_rallySet && now - _rallyAt < RallyRefreshSeconds && reserve.Count == _rallyCount && _rallyFacing == HomeFacing)
            return Rally;

        float fx = HomeFacing.X, fy = HomeFacing.Y, px = -fy, py = fx;
        (int X, int Y) best = ideal;
        int bestScore = int.MaxValue;
        for (int depth = 0; depth <= RallySearch; depth += 2)
            for (int side = -RallySearch; side <= RallySearch; side += 2)
            {
                var c = (X: Math.Clamp(ideal.X + (int)MathF.Round(fx * depth + px * side), 0, state.Width - 1),
                         Y: Math.Clamp(ideal.Y + (int)MathF.Round(fy * depth + py * side), 0, state.Height - 1));
                if (!state.IsWalkable(c.X, c.Y)) continue;
                int score = 4 * FormationCost(state, c, HomeFacing, reserve) + Math.Abs(side) + depth;
                if (score < bestScore) { bestScore = score; best = c; }
            }
        if (_rallySet && _rallyFacing == HomeFacing && state.IsWalkable(Rally.X, Rally.Y))
        {
            int keep = 4 * FormationCost(state, Rally, HomeFacing, reserve)
                       + Cheb(Rally.X, Rally.Y, ideal.X, ideal.Y);
            if (keep <= bestScore + 2) best = Rally;
        }
        _rallySet = true;
        _rallyAt = now;
        _rallyCount = reserve.Count;
        _rallyFacing = HomeFacing;
        return best;
    }

    /// <summary>
    /// Erkundung durch die Armee: ist die Heimgruppe stark genug für eine Welle
    /// (<see cref="AiProfile.RaidMinSoldiers"/>), kennt aber kein feindliches Gebäude, späht ein Soldat -
    /// ein Reiter, sonst der jüngste Nahkämpfer. Wie der Dorfbewohner-Späher (K8) läuft er zur nächsten
    /// Kachel im Nebel; die Lage des Gegners kennt er nicht. Steht er nach einem Laufbefehl
    /// <see cref="ScoutIdleSeconds"/> still, obwohl sein Ziel noch im Nebel liegt, ist es unerreichbar.
    /// Sobald ein Ziel bekannt ist (oder die Welle zieht), kehrt er in die Heimgruppe zurück.
    /// Liefert die Heimgruppe ohne den Späher. Gezielte Erkundung (<see cref="AiProfile.AimedScouting"/>):
    /// schon ein einzelner Soldat späht, Richtung gegenüberliegender Startplatz (<see cref="AimedFog"/>).
    /// Stehen Feinde im Dorf (<paramref name="threatened"/>), späht niemand - der Späher gehört dann zur Abwehr.
    /// </summary>
    private List<UnitSnapshot> Explore(IWorldState state, IWorldActions actions, AiContext ctx,
                                       List<UnitSnapshot> reserve, (int X, int Y)? objective, bool threatened,
                                       double now)
    {
        bool need = _profile.Raids && objective is null && Phase == ArmyPhase.Gather && !threatened
                    && reserve.Count >= (_profile.AimedScouting ? 1 : _profile.RaidMinSoldiers);
        var scout = _scoutId is int id ? reserve.FirstOrDefault(u => u.Id == id) : null;
        if (!need || (_scoutId is not null && scout is null))
        {
            if (_scoutId is not null && need) ctx.Log?.Invoke("ERKUNDUNG: Späher verloren");
            _scoutId = null;
            _scoutTarget = null;
            if (!need) return reserve;
        }
        if (scout is null)
        {
            scout = reserve.Where(u => u.Kind == UnitKind.Cavalry).OrderByDescending(u => u.Id).FirstOrDefault()
                    ?? reserve.Where(u => Formation.RoleOf(u.Kind) == FormationRole.Front).OrderByDescending(u => u.Id).FirstOrDefault()
                    ?? reserve.OrderByDescending(u => u.Id).First();
            _scoutId = scout.Id;
            _scoutTarget = null;
            ctx.Log?.Invoke($"ERKUNDUNG: {scout.Kind} {scout.Id} sucht den Gegner");
        }
        var rest = reserve.Where(u => u.Id != scout.Id).ToList();
        if (_scoutTarget is { } t && !state.IsExplored(t.X, t.Y))
        {
            if (scout.State == UnitStateKind.Moving || now - _scoutAt < ScoutIdleSeconds) return rest;
            _scoutUnreachable.Add(t);
        }
        _scoutTarget = _profile.AimedScouting
            ? AimedFog(state, (scout.X, scout.Y), Guess(state), _scoutUnreachable)
            : NearestFog(state, (scout.X, scout.Y), _scoutUnreachable);
        if (_scoutTarget is { } next)
        {
            actions.Move(scout.Id, next.X, next.Y);
            _scoutAt = now;
        }
        return rest;
    }

    /// <summary>
    /// Wo der Gegner vermutlich steht (gezielte Erkundung): die Startplätze liegen sich gegenüber - eine
    /// Schlussfolgerung aus der Karte, kein Wissen über den Gegner (K8 bleibt: die KI kennt seine Lage nicht).
    /// VERTRAG: home = Home(state); Ergebnis (state.Width - 1 - home.X, state.Height - 1 - home.Y) - der eigene
    /// Startplatz, gespiegelt am Kartenmittelpunkt.
    /// </summary>
    private static (int X, int Y) Guess(IWorldState state)
    {
        var home = Home(state);
        return (state.Width - 1 - home.X, state.Height - 1 - home.Y);
    }

    /// <summary>
    /// Gezielte Erkundung: die erste Nebelkachel auf dem Weg vom Späher zur Vermutung.
    /// VERTRAG: unter allen Kacheln (x von 0 bis state.Width - 1, y von 0 bis state.Height - 1, äußere
    /// Schleife über y, innere über x), die noch im Nebel liegen (state.IsExplored(x, y) false) und nicht in
    /// skip stehen: near = (x - from.X)² + (y - from.Y)² und far = (guess.X - x)² + (guess.Y - y)² (als long);
    /// score = (long)Math.Round(Math.Sqrt(near) + Math.Sqrt(far)). Gewählt wird die Kachel mit dem kleinsten
    /// score, bei gleichem score die mit dem kleineren near; bei völligem Gleichstand bleibt die zuerst
    /// gefundene. Null, wenn es keine gibt.
    /// </summary>
    private static (int X, int Y)? AimedFog(IWorldState state, (int X, int Y) from, (int X, int Y) guess,
                                            HashSet<(int X, int Y)> skip)
    {
        (int X, int Y)? best = null;
        long bestScore = long.MaxValue, bestNear = long.MaxValue;
        for (int y = 0; y < state.Height; y++)
            for (int x = 0; x < state.Width; x++)
            {
                if (state.IsExplored(x, y) || skip.Contains((x, y))) continue;
                long near = (long)(x - from.X) * (x - from.X) + (long)(y - from.Y) * (y - from.Y);
                long far = (long)(guess.X - x) * (guess.X - x) + (long)(guess.Y - y) * (guess.Y - y);
                long score = (long)Math.Round(Math.Sqrt(near) + Math.Sqrt(far));
                if (score < bestScore || (score == bestScore && near < bestNear))
                {
                    bestScore = score;
                    bestNear = near;
                    best = (x, y);
                }
            }
        return best;
    }

    /// <summary>Die nächste Kachel im Nebel (kleinster quadrierter Abstand, bei Gleichstand kleineres Y,
    /// dann X), ohne <paramref name="skip"/>; null, wenn alles erkundet ist.</summary>
    private static (int X, int Y)? NearestFog(IWorldState state, (int X, int Y) from, HashSet<(int X, int Y)> skip)
    {
        (int X, int Y)? best = null;
        long bestDist = long.MaxValue;
        for (int y = 0; y < state.Height; y++)
            for (int x = 0; x < state.Width; x++)
            {
                if (state.IsExplored(x, y) || skip.Contains((x, y))) continue;
                long dx = x - from.X, dy = y - from.Y, d = dx * dx + dy * dy;
                if (d < bestDist) { bestDist = d; best = (x, y); }
            }
        return best;
    }

    /// <summary>Wie stark Hindernisse die Aufstellung am Punkt <paramref name="anchor"/> verschieben: die
    /// Summe der Chebyshev-Abstände zwischen den Plätzen auf freiem Feld und den tatsächlichen Plätzen,
    /// dazu 3 je Platz mit einem Nachbarn auf der Nachbarkachel.</summary>
    private static int FormationCost(IWorldState state, (int X, int Y) anchor, (float X, float Y) facing, List<UnitSnapshot> units)
    {
        int w = state.Width, h = state.Height;
        var open = Formation.Slots(anchor, facing, units, (x, y) => x >= 0 && y >= 0 && x < w && y < h);
        var real = Formation.Slots(anchor, facing, units, state.IsWalkable);
        int cost = 0;
        var tiles = real.Values.ToHashSet();
        foreach (var (id, p) in real)
        {
            var o = open[id];
            cost += Cheb(p.X, p.Y, o.X, o.Y);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                    if ((dx != 0 || dy != 0) && tiles.Contains((p.X + dx, p.Y + dy))) { cost += 3; dy = 2; break; }
        }
        return cost;
    }

    private static (int X, int Y) Home(IWorldState state)
    {
        if (state.TownCenter is { } tc) return (tc.X + tc.Width / 2, tc.Y + tc.Height / 2);
        if (state.Buildings.FirstOrDefault() is { } b) return (b.X + b.Width / 2, b.Y + b.Height / 2);
        if (state.Units.FirstOrDefault() is { } u) return (u.X, u.Y);
        return (state.Width / 2, state.Height / 2);
    }

    /// <summary>Eindringlinge: sichtbare feindliche Einheiten im Heimradius (sonst Gebäude darin), dazu
    /// die gemeldete Bedrohung, wenn sie höchstens doppelt so weit weg ist.</summary>
    private List<EnemyInfo> Intruders(IWorldState state, IReadOnlyList<EnemyInfo> visible, (int X, int Y) home, EnemyInfo? threat)
    {
        int r = _profile.HomeDefenseRadius;
        var list = visible.Where(e => !e.IsBuilding && Cheb(e.X, e.Y, home.X, home.Y) <= r).ToList();
        if (threat is { IsBuilding: false } t && Cheb(t.X, t.Y, home.X, home.Y) <= 2 * r && !list.Contains(t))
            list.Add(t);
        if (list.Count == 0)
            list = visible.Where(e => e.IsBuilding && Cheb(e.X, e.Y, home.X, home.Y) <= r).ToList();
        return list;
    }

    /// <summary>Feindliche Gebäude merken; vergessen, wenn eine eigene Einheit höchstens
    /// <see cref="ForgetRadius"/> Kacheln von der Mitte steht und es nicht mehr sieht (zerstört).</summary>
    private void RememberBuildings(IWorldState state, IReadOnlyList<EnemyInfo> visible)
    {
        foreach (var e in visible.Where(e => e.IsBuilding))
            _knownBuildings[(e.X, e.Y)] = e;
        var seen = visible.Where(e => e.IsBuilding).Select(e => (e.X, e.Y)).ToHashSet();
        foreach (var pos in _knownBuildings.Keys.ToList())
            if (!seen.Contains(pos) && state.Units.Any(u => u.State != UnitStateKind.Dead && Cheb(u.X, u.Y, pos.X, pos.Y) <= ForgetRadius))
                _knownBuildings.Remove(pos);
    }

    /// <summary>
    /// Der Gegner für die nächsten Wellen: einer nach dem anderen statt alle zugleich. Die Gebäude Ausgeschiedener
    /// (<see cref="IWorldState.IsDefeated"/>) werden vergessen. Der bisherige Gegner bleibt, solange eine Welle läuft
    /// oder <see cref="FoeSeconds"/> nicht um sind und er keine Welle abgeschlagen hat. Sonst zählt der Gegner mit
    /// dem bekannten Gebäude, das <paramref name="from"/> am nächsten steht (bei Gleichstand der kleinere Owner) -
    /// wer gerade eine Welle abgeschlagen hat, nur, wenn sonst keiner bekannt ist.
    /// </summary>
    private void ChooseFoe(IWorldState state, AiContext ctx, (int X, int Y) from)
    {
        foreach (var gone in _knownBuildings.Where(k => state.IsDefeated(k.Value.Owner)).Select(k => k.Key).ToList())
            _knownBuildings.Remove(gone);
        var owners = _knownBuildings.Values.Select(e => e.Owner).Distinct().ToList();
        bool known = Foe is { } foe && owners.Contains(foe);
        if (known && (Phase != ArmyPhase.Gather || (!_foeRepelled && ctx.Time - _foeSince < FoeSeconds))) return;

        int? before = Foe;
        Foe = _knownBuildings.Values
            .OrderBy(e => _foeRepelled && e.Owner == before)
            .ThenBy(e => Cheb(e.X, e.Y, from.X, from.Y))
            .ThenBy(e => e.Owner)
            .Select(e => (int?)e.Owner)
            .FirstOrDefault();
        _foeSince = ctx.Time;
        _foeRepelled = false;
        if (Foe != before && owners.Count > 1) ctx.Log?.Invoke($"GEGNER: die Wellen ziehen gegen Spieler {Foe}");
    }

    /// <summary>Das Ziel einer Welle vom Dorf aus (nur Gebäude des gewählten Gegners <see cref="Foe"/>): das nächste bekannte unbewehrte feindliche Gebäude
    /// außerhalb der Schussweite bewehrter Gebäude (<see cref="ArmedCover"/>), sonst das nächste
    /// unbewehrte, sonst das nächste bewehrte (Wachturm, Stadtzentrum) - wie die Wellen seit F1.</summary>
    private (int X, int Y)? Objective((int X, int Y) from)
    {
        // eine große Welle zieht direkt zum Dorfzentrum (This is Sparta)
        if (_profile.SiegeFocus && _wave.Count >= TownCenterWave)
            foreach (var e in _knownBuildings.Values)
                if (e.Owner == Foe && e.IsTownCenter && !Avoided(e))
                    return (e.X, e.Y);
        return _profile.EconomyTargets ? EconomicBuilding(from) : NearestBuilding(from);
    }

    private (int X, int Y)? NearestBuilding((int X, int Y) from)
    {
        if (!_knownBuildings.Values.Any(e => e.Owner == Foe)) return null;
        var armed = _knownBuildings.Values.Where(e => e.IsArmed).ToList();
        bool Covered(EnemyInfo e) => armed.Any(a => (a.X != e.X || a.Y != e.Y) && Cheb(a.X, a.Y, e.X, e.Y) <= ArmedCover);
        var best = _knownBuildings.Values
            .Where(e => e.Owner == Foe)
            .OrderBy(e => e.IsArmed)
            .ThenBy(e => _profile.ForceCheck && Avoided(e))
            .ThenBy(Covered)
            .ThenBy(e => Cheb(e.X, e.Y, from.X, from.Y))
            .ThenBy(e => e.X).ThenBy(e => e.Y)
            .First();
        return (best.X, best.Y);
    }

    /// <summary>
    /// Sichtungen feindlicher Dorfbewohner merken (Wirtschaftsziele).
    /// VERTRAG: für jedes e aus visible mit !e.IsBuilding und e.Kind == UnitKind.Villager:
    /// _workSeen[(e.X, e.Y)] = now. Danach jeden Eintrag aus _workSeen entfernen, dessen Zeit mehr als
    /// WorkMemorySeconds vor now liegt (now - Zeit &gt; WorkMemorySeconds; erst die Schlüssel in eine Liste
    /// kopieren, dann entfernen).
    /// </summary>
    private void RememberWork(IReadOnlyList<EnemyInfo> visible, double now)
    {
        // Sichtungen feindlicher Dorfbewohner merken
        foreach (var e in visible.Where(e => !e.IsBuilding && e.Kind == UnitKind.Villager))
            _workSeen[(e.X, e.Y)] = now;
        // abgelaufene Sichtungen entfernen (erst kopieren, dann entfernen)
        foreach (var key in _workSeen.Where(kv => now - kv.Value > WorkMemorySeconds).Select(kv => kv.Key).ToList())
            _workSeen.Remove(key);
    }

    /// <summary>
    /// Wirtschaftsziel (This is Sparta): die Welle zieht dorthin, wo feindliche Dorfbewohner arbeiten.
    /// VERTRAG: null, wenn _knownBuildings kein Gebäude von Foe enthält. Sonst wie NearestBuilding - armed = alle e aus
    /// _knownBuildings.Values mit e.IsArmed; Covered(e) = ein a aus armed mit (a.X != e.X || a.Y != e.Y) und
    /// Cheb(a.X, a.Y, e.X, e.Y) &lt;= ArmedCover -, aber mit einer Wirtschaftswertung: Work(e) =
    /// Math.Min(WorkCap, Zahl der Schlüssel w in _workSeen mit Cheb(w.X, w.Y, e.X, e.Y) &lt;= WorkRadius).
    /// Sortiert werden die Gebäude von Foe: OrderBy(e.IsArmed), ThenBy(_profile.ForceCheck &amp;&amp; Avoided(e)),
    /// ThenBy(Covered(e)), ThenBy(Cheb(e.X, e.Y, from.X, from.Y) - WorkBonus * Work(e)), ThenBy(e.X), ThenBy(e.Y);
    /// Ergebnis (X, Y) des ersten.
    /// </summary>
    private (int X, int Y)? EconomicBuilding((int X, int Y) from)
    {
        if (!_knownBuildings.Values.Any(e => e.Owner == Foe)) return null;
        var armed = _knownBuildings.Values.Where(e => e.IsArmed).ToList();
        bool Covered(EnemyInfo e) => armed.Any(a => (a.X != e.X || a.Y != e.Y) && Cheb(a.X, a.Y, e.X, e.Y) <= ArmedCover);
        int Work(EnemyInfo e) => Math.Min(WorkCap, _workSeen.Count(w => Cheb(w.Key.X, w.Key.Y, e.X, e.Y) <= WorkRadius));
        var best = _knownBuildings.Values
            .Where(e => e.Owner == Foe)
            .OrderBy(e => e.IsArmed)
            .ThenBy(e => _profile.ForceCheck && Avoided(e))
            .ThenBy(Covered)
            .ThenBy(e => Cheb(e.X, e.Y, from.X, from.Y) - WorkBonus * Work(e))
            .ThenBy(e => e.X).ThenBy(e => e.Y)
            .First();
        return (best.X, best.Y);
    }

    /// <summary>
    /// Ist ein Gebäude ein Ziel, vor dem eine Welle ausgewichen ist (Kräftevergleich)?
    /// VERTRAG: true genau dann, wenn in _avoided ein Eintrag (Kachel k, Zeit z) mit _now - z &lt; AvoidSeconds
    /// und Cheb(k.X, k.Y, e.X, e.Y) &lt;= AvoidRadius steht.
    /// </summary>
    private bool Avoided(EnemyInfo e)
    {
        return _avoided.Any(kv => _now - kv.Value < AvoidSeconds && Cheb(kv.Key.X, kv.Key.Y, e.X, e.Y) <= AvoidRadius);
    }

    /// <summary>
    /// Kampfwert je Lebenspunkt einer Art (Kräftevergleich): grob der Schaden, den sie austeilt.
    /// VERTRAG: UnitKind.Villager 0.5, UnitKind.Militia 4, UnitKind.Spearman 3, UnitKind.Archer 4,
    /// UnitKind.Cavalry 3, UnitKind.Catapult 2, UnitKind.Monk 2 (kämpft nicht, bekehrt aber), alles andere
    /// (auch null) 3 - als switch-Ausdruck.
    /// </summary>
    private static double Power(UnitKind? kind)
    {
        return kind switch
        {
            UnitKind.Villager => 0.5,
            UnitKind.Militia => 4,
            UnitKind.Spearman => 3,
            UnitKind.Archer => 4,
            UnitKind.Cavalry => 3,
            UnitKind.Catapult => 2,
            UnitKind.Monk => 2,
            _ => 3
        };
    }

    /// <summary>
    /// Kampfkraft feindlicher Einheiten und bewehrter Gebäude.
    /// VERTRAG: Summe über alle e aus enemies mit !e.IsBuilding || e.IsArmed von Math.Max(1, e.Health) * Power(e.Kind);
    /// unbewehrte Gebäude zählen nicht.
    /// </summary>
    private static double Strength(IEnumerable<EnemyInfo> enemies)
    {
        return enemies.Where(e => !e.IsBuilding || e.IsArmed).Sum(e => Math.Max(1, e.Health) * Power(e.Kind));
    }

    /// <summary>
    /// Kampfkraft eigener Einheiten.
    /// VERTRAG: Summe über alle u aus units von Math.Max(1, u.Health) * Power(u.Kind).
    /// </summary>
    private static double Strength(IEnumerable<UnitSnapshot> units)
    {
        return units.Sum(u => Math.Max(1, u.Health) * Power(u.Kind));
    }

    /// <summary>
    /// Ist die Abwehr klar stärker als die Welle (Kräftevergleich)?
    /// VERTRAG: Strength(near) &gt; OutmatchedRatio * Strength(wave).
    /// </summary>
    private static bool Outmatched(List<UnitSnapshot> wave, List<EnemyInfo> near)
    {
        return Strength(near) > OutmatchedRatio * Strength(wave);
    }

    /// <summary>Der nächste Halt des Marsches. Bringt der gewöhnliche Schritt die Welle dem Ziel nicht näher (See, Fels
    /// oder Häuser im Weg), der erste begehbare Punkt dahinter: Den Weg darum herum findet jeder Soldat selbst. Bis
    /// 2026-12-26 stand die Welle vor so einem Hindernis für immer.</summary>
    private static (int X, int Y) NextAnchor(IWorldState state, (int X, int Y) from, (int X, int Y) to)
    {
        static long Dist((int X, int Y) a, (int X, int Y) b)
            => (long)(a.X - b.X) * (a.X - b.X) + (long)(a.Y - b.Y) * (a.Y - b.Y);
        var plain = Advance(state, from, to);
        if (Dist(plain, to) < Dist(from, to) && state.SameLand(plain.X, plain.Y, to.X, to.Y)) return plain;
        float len = MathF.Sqrt(Dist(from, to));
        for (int step = 2 * MarchStep; step < len + MarchStep; step += MarchStep)
        {
            float part = Math.Min(1, step / len);
            var p = SnapWalkable(state, (from.X + (int)MathF.Round((to.X - from.X) * part),
                                         from.Y + (int)MathF.Round((to.Y - from.Y) * part)));
            if (state.IsWalkable(p.X, p.Y) && Dist(p, to) < Dist(from, to) && state.SameLand(p.X, p.Y, to.X, to.Y)) return p;
        }
        return plain;
    }

    private static (int X, int Y) Advance(IWorldState state, (int X, int Y) from, (int X, int Y) to)
    {
        float dx = to.X - from.X, dy = to.Y - from.Y;
        float len = MathF.Sqrt(dx * dx + dy * dy);
        if (len < 0.5f) return from;
        float step = Math.Min(MarchStep, len);
        return SnapWalkable(state, (from.X + (int)MathF.Round(dx / len * step),
                                    from.Y + (int)MathF.Round(dy / len * step)));
    }

    private static (float X, float Y) Direction((int X, int Y) from, (int X, int Y) to, (float X, float Y) fallback)
    {
        float dx = to.X - from.X, dy = to.Y - from.Y;
        float len = MathF.Sqrt(dx * dx + dy * dy);
        return len < 0.5f ? fallback : (dx / len, dy / len);
    }

    /// <summary>Die nächste begehbare Kachel (Chebyshev-Ringe bis 4), sonst der Punkt selbst; in der Karte.</summary>
    private static (int X, int Y) SnapWalkable(IWorldState state, (int X, int Y) p)
    {
        p = (Math.Clamp(p.X, 0, Math.Max(0, state.Width - 1)), Math.Clamp(p.Y, 0, Math.Max(0, state.Height - 1)));
        if (state.IsWalkable(p.X, p.Y)) return p;
        for (int d = 1; d <= 4; d++)
            for (int dy = -d; dy <= d; dy++)
                for (int dx = -d; dx <= d; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != d) continue;
                    if (state.IsWalkable(p.X + dx, p.Y + dy)) return (p.X + dx, p.Y + dy);
                }
        return p;
    }

    private static (int X, int Y) Centroid(IEnumerable<UnitSnapshot> units)
    {
        var list = units.ToList();
        if (list.Count == 0) return (0, 0);
        return ((int)MathF.Round((float)list.Average(u => u.X)), (int)MathF.Round((float)list.Average(u => u.Y)));
    }

    private static int Cheb(int ax, int ay, int bx, int by) => Math.Max(Math.Abs(ax - bx), Math.Abs(ay - by));
}
