using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using Accrual = AoE.Core.Combat.Accrual;
using BuildingType = AoE.Core.Entities.BuildingType;
using HealRules = AoE.Core.Combat.HealRules;
using RelicRules = AoE.Core.Economy.RelicRules;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

// Reliquien (F16). Auf der Karte liegen Reliquien (TileMap.Relics); nur ein Mönch hebt sie auf:
// Linksklick mit ausgewähltem Mönch. Danach trägt er sie von selbst ins nächste eigene Kloster, wo jede
// laufend Gold bringt (AoE.Core RelicRules, 30 je Minute). Stirbt der Träger oder fällt das Kloster,
// liegt sie wieder am Boden - für jeden.
public partial class RTSGameplayScreen
{
    /// <summary>So nah (Kacheln, Mitte zu Mitte) muss ein Mönch an der Reliquie stehen, um sie aufzuheben.</summary>
    private const float RELIC_REACH_TILES = 1f;

    /// <summary>Takt (Sekunden), in dem untätige Träger nach einem eigenen Kloster suchen.</summary>
    private const float RELIC_SEARCH_INTERVAL = 1f;

    private float _relicSearchTimer;

    // Bruchteil eines Goldstücks je Spieler, der noch aussteht; bewusst nicht im Spielstand
    private readonly float[] _relicGold = new float[Player.MAX_PLAYERS];

    /// <summary>So viele Reliquien stehen in diesem Kloster.</summary>
    internal int RelicsIn(Building monastery) => tileMap.Relics.Count(r => r.Home == monastery);

    /// <summary>Steht der Mönch direkt am Gebäude (höchstens eine Kachel neben der Grundfläche)?</summary>
    private bool AtBuilding(Unit unit, Building b)
    {
        var c = tileMap.WorldToGrid(unit.Position);
        return c.X >= b.X - 1 && c.X <= b.X + b.Width && c.Y >= b.Y - 1 && c.Y <= b.Y + b.Height;
    }

    /// <summary>Ist das Gebäude ein fertiges Kloster von <paramref name="ownerId"/>?</summary>
    private static bool IsMonasteryOf(Building b, int ownerId)
        => b != null && b.OwnerId == ownerId && b.IsComplete && b.Core.BuildingType == BuildingType.Monastery;

    /// <summary>
    /// Der nächste freie Mönch geht eine Reliquie holen (F16).
    /// VERTRAG:
    /// - Ist <paramref name="relic"/> null oder nicht OnGround: null.
    /// - Frei ist jede Einheit m aus <paramref name="monks"/> mit HealRules.IsHealer(m.Core), State nicht
    ///   Dead und Relic null. Es geht der, dessen Position der Kachelmitte der Reliquie (GridToWorld(new
    ///   Vector2(relic.X, relic.Y))) am nächsten ist; ohne freien Mönch: null.
    /// - DropOrders(m); m.RelicGoal = relic; m.TargetPosition = diese Kachelmitte. Steht er schon
    ///   höchstens RELIC_REACH_TILES * tileMap.TileSize davon entfernt, ArriveWithRelic(m) und Rückgabe m.
    /// - Sonst m.Path = tileMap.FindPathKnown(m.OwnerId, m.Position, m.TargetPosition); ist der Weg leer,
    ///   m.RelicGoal = null, State Idle, Rückgabe null; sonst State Moving, Rückgabe m.
    /// </summary>
    internal Unit FetchRelic(List<Unit> monks, Relic relic)
    {
        if (relic == null || !relic.OnGround)
            return null;
        var spot = tileMap.GridToWorld(new Vector2(relic.X, relic.Y));
        var m = monks.Where(u => HealRules.IsHealer(u.Core) && u.State != UnitState.Dead && u.Relic == null)
                     .MinBy(u => Vector2.Distance(u.Position, spot));
        if (m == null)
            return null;
        DropOrders(m);
        m.RelicGoal = relic;
        m.TargetPosition = spot;
        if (Vector2.Distance(m.Position, spot) <= RELIC_REACH_TILES * tileMap.TileSize)
        {
            ArriveWithRelic(m);
            return m;
        }
        m.Path = tileMap.FindPathKnown(m.OwnerId, m.Position, spot);
        if (m.Path.Count == 0)
        {
            m.RelicGoal = null;
            m.State = UnitState.Idle;
            return null;
        }
        m.State = UnitState.Moving;
        return m;
    }

    /// <summary>
    /// Bringt einen Mönch mit Reliquie zu einem Kloster (F16).
    /// VERTRAG:
    /// - Zuerst AttackStand(monk, b): ist der Platz nicht null und PathToStand(monk, Platz) nicht
    ///   leer, TargetPosition = Platz, Path = dieser Weg, State Moving, true.
    /// - Sonst die erreichbaren Randkacheln des Rings um die Grundfläche: reach =
    ///   tileMap.WalkReach(Kachel des Mönchs, int.MaxValue); Kandidaten nach Abstand ihrer Mitte zu
    ///   monk.Position, der erste nicht leere PathToStand-Weg gilt (TargetPosition, Path, Moving, true).
    /// - Kein Weg: Path leeren, State Idle, false. monk.Relic bleibt unverändert.
    /// </summary>
    private bool WalkToMonastery(Unit monk, Building b)
    {
        if (AttackStand(monk, b) is { } stand)
        {
            var path = PathToStand(monk, stand);
            if (path.Count > 0)
            {
                monk.TargetPosition = stand;
                monk.Path = path;
                monk.State = UnitState.Moving;
                return true;
            }
        }

        var c = tileMap.WorldToGrid(monk.Position);
        var reach = tileMap.WalkReach(new Point((int)c.X, (int)c.Y), int.MaxValue);
        var candidates = new List<Point>();
        for (int x = b.X - 1; x <= b.X + b.Width; x++)
        {
            for (int y = b.Y - 1; y <= b.Y + b.Height; y++)
            {
                if (x != b.X - 1 && x != b.X + b.Width
                    && y != b.Y - 1 && y != b.Y + b.Height)
                    continue;
                var p = new Point(x, y);
                if (reach.Contains(p))
                    candidates.Add(p);
            }
        }

        foreach (var p in candidates.OrderBy(p => Vector2.Distance(
                     monk.Position, tileMap.GridToWorld(new Vector2(p.X, p.Y)))))
        {
            var center = tileMap.GridToWorld(new Vector2(p.X, p.Y));
            var path = PathToStand(monk, center);
            if (path.Count == 0)
                continue;
            monk.TargetPosition = center;
            monk.Path = path;
            monk.State = UnitState.Moving;
            return true;
        }

        monk.Path.Clear();
        monk.State = UnitState.Idle;
        return false;
    }

    /// <summary>
    /// Ein Mönch mit Reliquie trägt sie ins Kloster (F16).
    /// VERTRAG:
    /// - Trägt er keine (monk.Relic null): false.
    /// - Ist <paramref name="monastery"/> angegeben, muss es ein eigenes fertiges Kloster sein
    ///   (IsMonasteryOf), sonst false; es ist das einzige Ziel.
    /// - Ist es null, Ziele sind alle Gebäude aus tileMap.Buildings mit IsMonasteryOf(b, monk.OwnerId)
    ///   auf derselben Landmasse (tileMap.SameLand wie bisher), nach Abstand von monk.Position zu
    ///   BuildingCenter(b) geordnet (ToList). Ist die Liste leer: false, er bleibt, wie er ist (kein
    ///   DropOrders).
    /// - DropOrders(monk) einmal. Für jedes Ziel der Reihe nach: steht er schon daran (AtBuilding),
    ///   ArriveWithRelic(monk) und true; sonst WalkToMonastery(monk, Ziel), bei true Ende.
    /// - Kein Ziel erreichbar: State Idle, false. monk.Relic ändert sich nicht.
    /// </summary>
    internal bool SendRelicHome(Unit monk, Building monastery = null)
    {
        if (monk.Relic == null)
            return false;
        List<Building> targets;
        if (monastery != null)
        {
            if (!IsMonasteryOf(monastery, monk.OwnerId))
                return false;
            targets = new List<Building> { monastery };
        }
        else
        {
            var c = tileMap.WorldToGrid(monk.Position);
            targets = tileMap.Buildings
                .Where(b => IsMonasteryOf(b, monk.OwnerId)
                            && tileMap.SameLand((int)c.X, (int)c.Y, b.X + b.Width / 2, b.Y + b.Height / 2))
                .OrderBy(b => Vector2.Distance(monk.Position, BuildingCenter(b)))
                .ToList();
            if (targets.Count == 0)
                return false;
        }
        DropOrders(monk);
        foreach (var target in targets)
        {
            if (AtBuilding(monk, target))
            {
                ArriveWithRelic(monk);
                return true;
            }
            if (WalkToMonastery(monk, target))
                return true;
        }
        monk.State = UnitState.Idle;
        return false;
    }

    /// <summary>
    /// Ein Mönch ist angekommen: er hebt die Reliquie auf, die er holen wollte, oder stellt die getragene
    /// ins Kloster (F16). UpdateUnits ruft es am Ende des Wegs auf, FetchRelic und SendRelicHome, wenn er
    /// schon dort steht.
    /// VERTRAG:
    /// - Weg leeren (monk.Path.Clear()) und State Idle.
    /// - Holt er eine (goal = monk.RelicGoal nicht null): monk.RelicGoal = null. Liegt sie nicht mehr am
    ///   Boden (!goal.OnGround), trägt er schon eine (monk.Relic nicht null) oder steht er weiter als
    ///   RELIC_REACH_TILES * tileMap.TileSize von ihrer Kachelmitte (GridToWorld) weg: Ende. Sonst
    ///   goal.Carrier = monk; monk.Relic = goal; bei OwnerId 0 ShowHudMessage(Lang.T("Reliquie
    ///   aufgehoben")); dann SendRelicHome(monk); Ende.
    /// - Trägt er eine (monk.Relic nicht null) und steht er an einem eigenen fertigen Kloster (erstes aus
    ///   tileMap.Buildings mit IsMonasteryOf(b, monk.OwnerId) und AtBuilding(monk, b)): relic.Home = b;
    ///   relic.Carrier = null; monk.Relic = null; bei OwnerId 0 ShowHudMessage(Lang.F("Reliquie im Kloster:
    ///   {0} Gold je Minute", GoldPerMinute(RelicsIn(b)))).
    ///   Sonst bleibt er mit ihr untätig stehen.
    /// </summary>
    private void ArriveWithRelic(Unit monk)
    {
        monk.Path.Clear();
        monk.State = UnitState.Idle;
        if (monk.RelicGoal is { } goal)
        {
            monk.RelicGoal = null;
            var spot = tileMap.GridToWorld(new Vector2(goal.X, goal.Y));
            if (!goal.OnGround || monk.Relic != null
                || Vector2.Distance(monk.Position, spot) > RELIC_REACH_TILES * tileMap.TileSize)
                return;
            goal.Carrier = monk;
            monk.Relic = goal;
            if (monk.OwnerId == 0)
                ShowHudMessage(Lang.T("Reliquie aufgehoben"));
            SendRelicHome(monk);
            return;
        }
        if (monk.Relic is not { } relic)
            return;
        var home = tileMap.Buildings.FirstOrDefault(b => IsMonasteryOf(b, monk.OwnerId) && AtBuilding(monk, b));
        if (home == null)
            return;
        relic.Home = home;
        relic.Carrier = null;
        monk.Relic = null;
        if (monk.OwnerId == 0)
            ShowHudMessage(Lang.F("Reliquie im Kloster: {0} Gold je Minute",
                GoldPerMinute(RelicsIn(home))));
    }

    /// <summary>
    /// Reliquien je Bild (F16): Gold aus den Klöstern, und untätige Träger gehen von selbst heim.
    /// VERTRAG:
    /// - Für jeden Besitzer o (Index in players): tileMap.UpdateKnownRelics(o); n = Zahl der Reliquien in tileMap.Relics, deren Home
    ///   nicht null ist und o gehört; gold = Accrual.Step(ref _relicGold[o], n *
    ///   RelicRules.GOLD_PER_SECOND, dt); ist gold größer 0, Resources.Add(Resource.Gold, gold).
    /// - Dann im Takt: _relicSearchTimer -= dt; ist er danach größer 0, Ende; sonst _relicSearchTimer =
    ///   RELIC_SEARCH_INTERVAL. Jede Einheit aus units mit Relic nicht null, State Idle oder Guarding und
    ///   BoardShip null: SendRelicHome(sie). Erst sammeln (ToList), dann senden.
    /// </summary>
    private void UpdateRelics(float dt)
    {
        for (int o = 0; o < players.Length; o++)
        {
            tileMap.UpdateKnownRelics(o);
            int n = tileMap.Relics.Count(r => r.Home != null && r.Home.OwnerId == o);
            int gold = Accrual.Step(ref _relicGold[o], n * RelicRules.GOLD_PER_SECOND, dt);
            if (gold > 0)
                players[o].Resources.Add(Resource.Gold, gold);
        }

        _relicSearchTimer -= dt;
        if (_relicSearchTimer > 0f)
            return;
        _relicSearchTimer = RELIC_SEARCH_INTERVAL;
        foreach (var m in units.Where(u => u.Relic != null && u.BoardShip == null
                                           && (u.State == UnitState.Idle || u.State == UnitState.Guarding)).ToList())
            SendRelicHome(m);
    }
}
