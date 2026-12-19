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
    private readonly float[] _relicGold = new float[2];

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
    /// Ein Mönch mit Reliquie trägt sie ins Kloster (F16).
    /// VERTRAG:
    /// - Trägt er keine (monk.Relic null): false.
    /// - Ziel ist <paramref name="monastery"/>; ist es null, das nächste aus tileMap.Buildings mit
    ///   IsMonasteryOf(b, monk.OwnerId) auf derselben Landmasse (tileMap.SameLand(Kachel des Mönchs,
    ///   b.X + b.Width / 2, b.Y + b.Height / 2)), gemessen von monk.Position zu BuildingCenter(b).
    ///   Gibt es keins, false - er bleibt, wie er ist.
    /// - Ist ein übergebenes Ziel kein eigenes fertiges Kloster (IsMonasteryOf false): false.
    /// - DropOrders(monk) (die Reliquie behält er). Steht er schon daran (AtBuilding(monk, Ziel)),
    ///   ArriveWithRelic(monk) und true.
    /// - Sonst der Platz am Gebäude: AttackStand(monk, Ziel); ist er null, State Idle und false.
    ///   monk.TargetPosition = Platz; monk.Path = PathToStand(monk, Platz); ist der Weg leer, State Idle
    ///   und false; sonst State Moving und true.
    /// </summary>
    internal bool SendRelicHome(Unit monk, Building monastery = null)
    {
        if (monk.Relic == null)
            return false;
        if (monastery == null)
        {
            var c = tileMap.WorldToGrid(monk.Position);
            monastery = tileMap.Buildings
                .Where(b => IsMonasteryOf(b, monk.OwnerId)
                            && tileMap.SameLand((int)c.X, (int)c.Y, b.X + b.Width / 2, b.Y + b.Height / 2))
                .MinBy(b => Vector2.Distance(monk.Position, BuildingCenter(b)));
        }
        if (!IsMonasteryOf(monastery, monk.OwnerId))
            return false;
        DropOrders(monk);
        if (AtBuilding(monk, monastery))
        {
            ArriveWithRelic(monk);
            return true;
        }
        if (AttackStand(monk, monastery) is not { } stand)
        {
            monk.State = UnitState.Idle;
            return false;
        }
        monk.TargetPosition = stand;
        monk.Path = PathToStand(monk, stand);
        monk.State = monk.Path.Count > 0 ? UnitState.Moving : UnitState.Idle;
        return monk.Path.Count > 0;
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
    /// - Für jeden Besitzer o (0 player1, 1 player2): tileMap.UpdateKnownRelics(o); n = Zahl der Reliquien in tileMap.Relics, deren Home
    ///   nicht null ist und o gehört; gold = Accrual.Step(ref _relicGold[o], n *
    ///   RelicRules.GOLD_PER_SECOND, dt); ist gold größer 0, Resources.Add(Resource.Gold, gold).
    /// - Dann im Takt: _relicSearchTimer -= dt; ist er danach größer 0, Ende; sonst _relicSearchTimer =
    ///   RELIC_SEARCH_INTERVAL. Jede Einheit aus units mit Relic nicht null, State Idle oder Guarding und
    ///   BoardShip null: SendRelicHome(sie). Erst sammeln (ToList), dann senden.
    /// </summary>
    private void UpdateRelics(float dt)
    {
        for (int o = 0; o < 2; o++)
        {
            tileMap.UpdateKnownRelics(o);
            int n = tileMap.Relics.Count(r => r.Home != null && r.Home.OwnerId == o);
            int gold = Accrual.Step(ref _relicGold[o], n * RelicRules.GOLD_PER_SECOND, dt);
            if (gold > 0)
                (o == 0 ? player1 : player2).Resources.Add(Resource.Gold, gold);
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
