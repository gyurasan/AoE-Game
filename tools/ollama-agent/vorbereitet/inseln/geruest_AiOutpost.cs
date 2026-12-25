using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AoE.Core.Ai;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.AI;

/// <summary>
/// Außenposten der KI auf Inselkarten (Plan Inselerweiterung, docs/Plan-Inselerweiterung.md, 2026-12-20).
/// Nutzer: „bei den Vikinger ist ein hafen sehr wichtig um zu neuen resourcen zu kommen und den gegner zu
/// finden“. Geht auf der Heiminsel ein Rohstoff zur Neige, schickt der Dienst bis zu OutpostPlanner.Team
/// Dorfbewohner mit dem Fährdienst (<see cref="AiFerry"/>) auf die nächste erkundete Insel mit diesem Rohstoff
/// und lässt dort ein Lager bauen. Danach sind sie gewöhnliche Sammler: EconomyAi findet die Quellen auf ihrer
/// Insel, abgeliefert wird am neuen Lager. Höchstens eine Expedition zugleich. Die Entscheidungen trifft
/// <see cref="OutpostPlanner"/> (AoE.Core), hier wird nur gelesen und ausgeführt.
/// </summary>
public sealed class AiOutpost
{
    public AiOutpost(RTSGameplayScreen screen, AiFerry ferry, int owner)
    {
        _screen = screen ?? throw new ArgumentNullException(nameof(screen));
        _ferry = ferry ?? throw new ArgumentNullException(nameof(ferry));
        Owner = owner;
    }

    public int Owner { get; }

    /// <summary>Optionales Protokoll: eine Zeile je Schritt, jede beginnt mit "Außenposten: ". Im Spiel meist null -
    /// jeder Aufruf geht über Log?.Invoke(...).</summary>
    public Action<string>? Log { get; set; }

    /// <summary>Eine laufende Expedition.</summary>
    public sealed class Expedition
    {
        public Resource Resource;
        public BuildingType Camp;
        public Point Target;          // die Quellkachel
        public Point Site;            // linke obere Ecke des Lagers
        public int Region;            // die Insel des Ziels (TileMap.LandRegion)
        public List<Unit> Team = new();
        public Building? Building;    // die Baustelle, sobald sie steht
        public float Age;             // Sekunden seit dem Start
    }

    /// <summary>Die laufende Expedition oder null.</summary>
    public Expedition? Active { get; private set; }

    /// <summary>Die Einheit gehört zur Mannschaft der laufenden Expedition, und es steht noch keine Baustelle.</summary>
    public bool IsReserved(Unit unit) => Active is { Building: null } e && e.Team.Contains(unit);

    private readonly RTSGameplayScreen _screen;
    private readonly AiFerry _ferry;
    private float _time;
    private float _planTimer;
    private readonly Dictionary<int, float> _failedUntil = new();   // Insel -> Spielzeit, bis zu der sie gesperrt ist

    /// <summary>Ein Takt (alle 0,5 s mit der KI, nach dem Fährdienst).</summary>
    public void Tick(float dt)
    {
        _time += dt;
        if (Active != null)
        {
            Advance(dt);
            return;
        }
        _planTimer -= dt;
        if (_planTimer > 0f)
            return;
        _planTimer = OutpostPlanner.PlanInterval;
        TryStart();
    }

    private Player OwnerPlayer => Owner == 0 ? _screen.player1 : _screen.player2;

    private Point Cell(Unit u)
    {
        var c = _screen.tileMap.WorldToGrid(u.Position);
        return new Point((int)c.X, (int)c.Y);
    }

    /// <summary>Die Landmasse, auf der die Einheit steht (auch auf der Hafenfläche: die daneben).</summary>
    private int RegionOf(Unit u)
    {
        var c = Cell(u);
        return _screen.tileMap.LandRegionAround(c.X, c.Y);
    }

    /// <summary>Die Einheit sitzt in einem Schiff.</summary>
    private bool Aboard(Unit u) => _screen.units.Any(s => s.IsShip && s.Passengers.Contains(u));

    /// <summary>
    /// VERTRAG: Die Summe von ResourceAmount über alle Kacheln (x, y) der Karte (tileMap.Width, tileMap.Height,
    /// tileMap.GetTile) mit tileMap.LandRegion(x, y) == region, ResourceType == r und ResourceAmount &gt; 0.
    /// </summary>
    private int HomeAmount(Resource r, int region)
    {
        throw new NotImplementedException("IE3a: HomeAmount");
    }

    /// <summary>
    /// VERTRAG: true, wenn der Owner ein Gebäude b in tileMap.Buildings hat (b.OwnerId == Owner) mit
    /// b.Core.BuildingType == OutpostPlanner.CampFor(r), dessen Insel tileMap.LandRegion(b.X, b.Y) nicht 0 und
    /// nicht home ist, und das entweder noch nicht fertig ist (!b.IsComplete) oder in seiner Nähe eine Kachel mit
    /// ResourceType == r und ResourceAmount &gt; 0 hat. Nähe: x von b.X - OutpostPlanner.CampReach bis
    /// b.X + b.Width - 1 + OutpostPlanner.CampReach, y von b.Y - OutpostPlanner.CampReach bis
    /// b.Y + b.Height - 1 + OutpostPlanner.CampReach (tileMap.GetTile liefert außerhalb der Karte null).
    /// Sonst false.
    /// </summary>
    private bool HasOutpost(Resource r, int home)
    {
        throw new NotImplementedException("IE3a: HasOutpost");
    }

    /// <summary>
    /// VERTRAG: Die Inseln, auf die keine Expedition darf, als neues HashSet: jede Insel aus _failedUntil, deren
    /// Wert noch größer als _time ist, und die Insel jedes Gebäudes b in tileMap.Buildings mit
    /// b.OwnerId != Owner, das der Owner schon gesehen hat (tileMap.IsTileExplored(b.X, b.Y, Owner)). Die Insel
    /// eines Gebäudes ist tileMap.LandRegionAround(b.X + b.Width / 2, b.Y + b.Height / 2). Die 0 darf im
    /// Ergebnis stehen.
    /// </summary>
    private HashSet<int> Excluded()
    {
        throw new NotImplementedException("IE3a: Excluded");
    }

    /// <summary>
    /// VERTRAG: Die Kandidaten für die Mannschaft. Leert die Liste units und füllt sie mit jeder Einheit u aus
    /// _screen.units, für die gilt: u.OwnerId == Owner, u.Type == UnitType.Villager, u.State != UnitState.Dead,
    /// RegionOf(u) == home und !_ferry.IsWaiting(u). Zu jeder Einheit ein TeamCandidate in derselben
    /// Reihenfolge: Id = ihr Index in units, X und Y = Cell(u), Role: u.BuildSite != null → TeamRole.Busy;
    /// sonst u.State == UnitState.Idle → TeamRole.Idle; sonst u.Job != null und u.State ist Gathering,
    /// Returning oder Moving → TeamRole.Food, wenn u.Job.Resource == Resource.Food, sonst TeamRole.Gatherer;
    /// sonst TeamRole.Busy.
    /// </summary>
    private List<TeamCandidate> Candidates(int home, List<Unit> units)
    {
        throw new NotImplementedException("IE3a: Candidates");
    }

    /// <summary>
    /// VERTRAG: Versucht, eine Expedition zu starten. In dieser Reihenfolge:
    /// 1. Ist _ferry.IslandMap falsch: return. tc = das eigene Stadtzentrum (tileMap.Buildings, OwnerId == Owner,
    ///    Core.BuildingType == BuildingType.TownCenter); keins: return. home = tileMap.LandRegion(tc.X + tc.Width / 2,
    ///    tc.Y + tc.Height / 2).
    /// 2. dock = ein eigener fertiger Hafen (Core.BuildingType == BuildingType.Dock und IsComplete) oder null.
    ///    hasTransport = in _screen.units gibt es eine eigene Einheit mit Type == UnitType.TransportShip und
    ///    State != UnitState.Dead (Unit hat kein IsDead). Ohne dock: return. dx = dock.X + dock.Width / 2, dy = dock.Y + dock.Height / 2.
    /// 3. Für jeden Rohstoff r in OutpostPlanner.Order: camp = OutpostPlanner.CampFor(r); canAfford =
    ///    OwnerPlayer.Resources.HasEnough(BuildingRules.CostOf(camp)). Ist OutpostPlanner.NeedsOutpost(r,
    ///    HomeAmount(r, home), true, true, hasTransport, HasOutpost(r, home), canAfford, false) falsch: continue.
    /// 4. target = OutpostPlanner.ChooseTarget(tileMap.Width, tileMap.Height, isSource, explored,
    ///    tileMap.LandRegion, home, Excluded(), dx, dy) mit isSource(x, y): tileMap.GetTile(x, y) ist nicht null,
    ///    ResourceType == r und ResourceAmount &gt; 0; explored(x, y): tileMap.IsTileExplored(x, y, Owner).
    ///    null: continue. Sonst t = target.Value (ChooseTarget liefert (int X, int Y)?).
    /// 5. region = tileMap.LandRegion(t.X, t.Y); site = OutpostPlanner.CampSite(t.X, t.Y,
    ///    BuildingRules.SizeOf(camp), tileMap.Width, tileMap.Height,
    ///    (x, y) => _screen.CanPlace(Owner, camp, new Vector2(x, y)), tileMap.LandRegion). null:
    ///    _failedUntil[region] = _time + OutpostPlanner.Retry, Log "Außenposten: kein Bauplatz an (X,Y), Insel
    ///    {region} gesperrt", continue. Sonst s = site.Value.
    /// 6. units = new List&lt;Unit&gt;(); ids = OutpostPlanner.PickTeam(Candidates(home, units), dx, dy). Leer:
    ///    return (später wieder).
    /// 7. Active = new Expedition mit Resource = r, Camp = camp, Target = new Point(t.X, t.Y),
    ///    Site = new Point(s.X, s.Y), Region = region, Team = die Einheiten units[id] zu den ids, Age = 0.
    ///    Jede Einheit der Mannschaft bekommt _ferry.Request(einheit, t.X, t.Y) - beim Absetzen wird
    ///    daraus ein Sammelauftrag an der Quelle. Log "Außenposten: {r} auf Insel {region}, Quelle (X,Y),
    ///    Lager bei (X,Y), {Anzahl} Dorfbewohner". return - höchstens eine Expedition.
    /// </summary>
    private void TryStart()
    {
        throw new NotImplementedException("IE3b: TryStart");
    }

    /// <summary>
    /// VERTRAG: Ein Takt der laufenden Expedition e = Active. In dieser Reihenfolge:
    /// 1. e.Age += dt. Aus e.Team fällt jede Einheit u mit u.State == UnitState.Dead (kein IsDead), mit u.OwnerId != Owner
    ///    (bekehrt) oder die weder in _screen.units steht noch Aboard(u) ist.
    /// 2. Ist e.Building == null (noch keine Baustelle):
    ///    a. e.Team leer: Fail("Mannschaft verloren"); return. e.Age &gt;= OutpostPlanner.Timeout:
    ///       Fail("keine Baustelle nach 240 s"); return.
    ///    b. landed = die Einheiten u aus e.Team, die in _screen.units stehen und RegionOf(u) == e.Region haben,
    ///       als neue List&lt;Unit&gt;. Leer: return.
    ///    c. Gelingt _screen.PlaceBuildingFor(Owner, e.Camp, new Vector2(e.Site.X, e.Site.Y), landed): e.Building =
    ///       das Gebäude b in tileMap.Buildings mit b.OwnerId == Owner, b.X == e.Site.X, b.Y == e.Site.Y und
    ///       b.Core.BuildingType == e.Camp (oder null); Log "Außenposten: Baustelle bei (X,Y)"; return.
    ///    d. Sonst: ist OwnerPlayer.Resources.HasEnough(BuildingRules.CostOf(e.Camp)) falsch: return (warten).
    ///       Sonst neuer Platz = OutpostPlanner.CampSite(e.Target.X, e.Target.Y, BuildingRules.SizeOf(e.Camp),
    ///       tileMap.Width, tileMap.Height, (x, y) => _screen.CanPlace(Owner, e.Camp, new Vector2(x, y)),
    ///       tileMap.LandRegion) - das ist ein (int X, int Y)?. null: Fail("kein Bauplatz"). Sonst
    ///       e.Site = new Point(platz.Value.X, platz.Value.Y) und Log
    ///       "Außenposten: neuer Bauplatz (X,Y)". return.
    /// 3. Sonst (Baustelle steht): steht e.Building nicht mehr in tileMap.Buildings: Fail("Lager zerstört").
    ///    Sonst ist e.Building.IsComplete: Log "Außenposten: Lager fertig bei (X,Y) nach {e.Age:0} s",
    ///    Active = null. Sonst ist e.Age &gt;= 2 * OutpostPlanner.Timeout: Fail("Lager nicht fertig geworden").
    /// </summary>
    private void Advance(float dt)
    {
        throw new NotImplementedException("IE3c: Advance");
    }

    /// <summary>
    /// VERTRAG: Bricht die laufende Expedition ab (Active ist nicht null): _failedUntil[Active.Region] =
    /// _time + OutpostPlanner.Retry; für jede Einheit der Mannschaft _ferry.Cancel(einheit); Log
    /// "Außenposten: abgebrochen ({reason}), Insel {Active.Region} für 600 s gesperrt"; Active = null.
    /// </summary>
    private void Fail(string reason)
    {
        throw new NotImplementedException("IE3c: Fail");
    }
}
