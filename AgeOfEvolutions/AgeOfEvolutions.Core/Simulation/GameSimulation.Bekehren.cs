using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using CoreVillager = AoE.Core.Entities.Villager;
using HealRules = AoE.Core.Combat.HealRules;
using MonkRules = AoE.Core.Combat.MonkRules;
using Tech = AoE.Core.Economy.Tech;
using TechEffects = AoE.Core.Economy.TechEffects;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

// Bekehren (F16, Nutzer 2026-12-06: „wofür kann ein Kloster gebaut werden. Hier muss noch ein Sinn
// dazu“). Ein Mönch bekehrt eine feindliche Einheit aus bis zu 9 Kacheln: nach 4 bis 10 Sekunden
// wechselt sie die Seite, danach erholt er sich 30 Sekunden (Regeln: AoE.Core MonkRules). Auf Befehl
// - mit ausgewählten Mönchen ein Linksklick auf den Feind, Soldaten der Auswahl greifen ihn
// weiter an - und von selbst, solange er untätig ist, einen feindlichen Soldaten in Reichweite.
// Gebäude, Belagerungsgeräte, Schiffe und Mönche lassen sich nicht bekehren, und wer eine Reliquie
// trägt, bekehrt nicht.
public sealed partial class GameSimulation
{
    /// <summary>So nah (Kacheln) geht ein Mönch an sein Bekehrungsziel heran - knapp innerhalb der
    /// Reichweite (MonkRules.CONVERT_RANGE_TILES), damit ein Schritt des Ziels nicht gleich stört.</summary>
    internal const float CONVERT_STAND_TILES = 8f;

    /// <summary>Takt (Sekunden), in dem untätige Mönche nach Feinden in Reichweite suchen.</summary>
    internal const float CONVERT_SEARCH_INTERVAL = 0.5f;

    /// <summary>Meldung, wenn sich das angeklickte Ziel nicht bekehren lässt.</summary>
    internal const string CONVERT_IMPOSSIBLE_MESSAGE = "Mönche bekehren keine Gebäude, Geräte, Schiffe und Mönche";

    internal float _convertSearchTimer;

    /// <summary>Steht der Feind so nah, dass der Mönch ihn bekehren kann (Mitte zu Mitte)?</summary>
    internal bool InConvertRange(Unit monk, Unit target, float tiles = MonkRules.CONVERT_RANGE_TILES)
        => Vector2.Distance(monk.Position, target.Position) <= tiles * tileMap.TileSize;

    /// <summary>Was eine Einheit gerade tut oder vorhat, endet - wie bei jedem neuen Befehl. Weg und
    /// Zustand setzt der Aufrufer; eine getragene Reliquie behält sie.</summary>
    internal void DropOrders(Unit unit)
    {
        unit.BoardShip = null;
        StopFlee(unit);
        _marchFactor.Remove(unit);
        unit.Job = null;
        unit.BuildSite = null;
        unit.RepairTarget = null;
        unit.AttackTarget = null;
        unit.UnitTarget = null;
        unit.AutoTarget = false;
        unit.PreyTarget = null;
        unit.HealTarget = null;
        unit.HealCarry = 0f;
        unit.ConvertTarget = null;
        unit.ConvertTime = 0f;
        unit.RelicGoal = null;
    }

    /// <summary>Der Mönch bekehrt nicht mehr und steht untätig.</summary>
    internal static void StopConverting(Unit monk)
    {
        monk.ConvertTarget = null;
        monk.ConvertTime = 0f;
        monk.AutoTarget = false;
        monk.Path.Clear();
        monk.State = UnitState.Idle;
    }

    /// <summary>Weg des Mönchs zu seinem Bekehrungsziel. VERTRAG:
    /// - Standplatz stand = MonkStandPoint(monk, target, CONVERT_STAND_TILES); Weg = PathToStand(monk,
    ///   stand). Ist er nicht leer, ist er das Ergebnis.
    /// - Sonst bis zu dreimal: stand rückt um die Hälfte des Restes näher ans Ziel
    ///   (stand += (target.Position - stand) * 0.5f), Weg = PathToStand(monk, stand); der erste
    ///   nicht leere Weg ist das Ergebnis.
    /// - Sonst PathToStand(monk, target.Position) - auf die Kachel des Ziels selbst. Der Mönch hält
    ///   ohnehin an, sobald er in Reichweite ist (UpdateUnits). Leer bleibt der Weg nur, wenn gar
    ///   keiner zum Ziel führt.</summary>
    internal List<Vector2> PathToConvert(Unit monk, Unit target) => PathToMonkStand(monk, target, CONVERT_STAND_TILES);

    /// <summary>Wie <see cref="PathToConvert"/>, höchstens <paramref name="tiles"/> Kacheln vom Ziel entfernt -
    /// zum Heilen steht der Mönch näher.</summary>
    internal List<Vector2> PathToMonkStand(Unit monk, Unit target, float tiles)
    {
        Vector2 stand = MonkStandPoint(monk, target, tiles);
        List<Vector2> path = PathToStand(monk, stand);
        if (path.Count > 0)
            return path;
        for (int i = 0; i < 3; i++)
        {
            stand += (target.Position - stand) * 0.5f;
            path = PathToStand(monk, stand);
            if (path.Count > 0)
                return path;
        }
        return PathToStand(monk, target.Position);
    }

    /// <summary>Der Mönch läuft auf CONVERT_STAND_TILES an sein Bekehrungsziel heran. Ohne Weg hört er auf:
    /// false.</summary>
    internal bool FollowConvertTarget(Unit monk, Unit target)
    {
        monk.Path = PathToConvert(monk, target);
        if (monk.Path.Count == 0)
        {
            StopConverting(monk);
            return false;
        }
        monk.TargetPosition = monk.Path[^1];
        monk.State = UnitState.Moving;
        return true;
    }

    /// <summary>
    /// Schickt Mönche, eine feindliche Einheit zu bekehren (F16).
    /// VERTRAG:
    /// - Ist <paramref name="target"/> null oder MonkRules.CanConvert(target.Core) false: Rückgabe 0,
    ///   nichts ändert sich.
    /// - Jeder m aus <paramref name="monks"/> zählt nur, wenn HealRules.IsHealer(m.Core), m.State nicht
    ///   Dead, m.Relic null und m.OwnerId ungleich target.OwnerId ist; die übrigen bleiben, wie sie sind.
    /// - Bekehrt m genau dieses Ziel schon (m.ConvertTarget == target und State Converting, oder Moving
    ///   mit nicht leerem Path), ändert derselbe Befehl nichts außer m.AutoTarget = false; m zählt mit.
    /// - Sonst DropOrders(m); dann m.ConvertTarget = target; m.ConvertNeed =
    ///   MonkRules.ConversionSeconds(tileMap.RollConversion(), hat der Besitzer des Ziels (OwnerId 0
    ///   player1, sonst player2) Tech.Faith erforscht: Techs.IsResearched).
    /// - Steht das Ziel in Reichweite (InConvertRange(m, target)): m.Path.Clear(), State Converting.
    ///   Sonst läuft m hin: FollowConvertTarget(m, target); ist der Weg leer, StopConverting(m), und
    ///   m zählt nicht; sonst State Moving.
    /// - Rückgabe: wie viele Mönche jetzt bekehren oder dorthin unterwegs sind.
    /// </summary>
    internal int ConvertUnits(List<Unit> monks, Unit target)
    {
        if (target == null || !MonkRules.CanConvert(target.Core))
            return 0;
        int sent = 0;
        foreach (var m in monks)
        {
            if (!HealRules.IsHealer(m.Core) || m.State == UnitState.Dead || m.Relic != null || Allied(m.OwnerId, target.OwnerId))
                continue;
            // Derselbe Befehl noch einmal: der Fortschritt bleibt
            if (m.ConvertTarget == target
                && (m.State == UnitState.Converting || m.State == UnitState.Moving && m.Path.Count > 0))
            {
                m.AutoTarget = false;
                sent++;
                continue;
            }
            DropOrders(m);
            m.ConvertTarget = target;
            m.ConvertNeed = MonkRules.ConversionSeconds(tileMap.RollConversion(),
                PlayerById(target.OwnerId).Techs.IsResearched(Tech.Faith));
            if (InConvertRange(m, target))
            {
                m.Path.Clear();
                m.State = UnitState.Converting;
            }
            else if (!FollowConvertTarget(m, target))
                continue;
            sent++;
        }
        return sent;
    }

    /// <summary>
    /// Ein Mönch im State Converting (F16); UpdateUnits ruft es je Bild auf.
    /// VERTRAG, in dieser Reihenfolge:
    /// - target = monk.ConvertTarget. Ist target null, steht nicht (mehr) in units, gehört schon dem
    ///   Besitzer des Mönchs (gleiche OwnerId), ist MonkRules.CanConvert(target.Core) false oder trägt
    ///   der Mönch eine Reliquie (monk.Relic nicht null): StopConverting(monk), Ende.
    /// - Außer Reichweite (!InConvertRange(monk, target)): hat er das Ziel von selbst gewählt
    ///   (monk.AutoTarget), StopConverting(monk). Sonst läuft er nach: FollowConvertTarget(monk,
    ///   target); ist der Weg leer, StopConverting(monk), sonst State Moving.
    ///   ConvertTime bleibt beim Nachlaufen erhalten. Ende.
    /// - Erholt er sich noch (monk.RestTimer größer 0): er wartet, Ende.
    /// - Ist monk.ConvertTime noch 0 (die Bekehrung beginnt gerade), gilt das Ziel als angegriffen:
    ///   RegisterDamageTaken(target.OwnerId, target.Position).
    /// - monk.ConvertTime += dt. Ist es kleiner als monk.ConvertNeed: Ende.
    /// - Bekehrt: ChangeOwner(target, monk.OwnerId); StopConverting(monk); monk.RestTimer =
    ///   MonkRules.REST_SECONDS. Die Leiste meldet es, mit Name = Lang.T(UnitName(target.Type,
    ///   monk.OwnerId)): seinem Besitzer Lang.F("{0} bekehrt", Name), dem bisherigen
    ///   Lang.F("{0} läuft zum Gegner über", Name).
    /// </summary>
    internal void HandleConvert(Unit monk, float dt)
    {
        var target = monk.ConvertTarget;
        if (target == null || !units.Contains(target) || Allied(target.OwnerId, monk.OwnerId)
            || !MonkRules.CanConvert(target.Core) || monk.Relic != null)
        {
            StopConverting(monk);
            return;
        }
        // Außer Reichweite: ein befohlenes Ziel verfolgt er, ein selbst gewähltes nicht
        if (!InConvertRange(monk, target))
        {
            if (monk.AutoTarget)
                StopConverting(monk);
            else
                FollowConvertTarget(monk, target);
            return;
        }
        if (monk.RestTimer > 0f)
            return;
        // Die Bekehrung beginnt: sie zählt als Angriff (Meldung, Kreis auf der Minikarte, Antwort der KI)
        if (monk.ConvertTime <= 0f)
            RegisterDamageTaken(target.OwnerId, target.Position);
        monk.ConvertTime += dt;
        if (monk.ConvertTime < monk.ConvertNeed)
            return;

        int loser = target.OwnerId;
        ChangeOwner(target, monk.OwnerId);
        StopConverting(monk);
        monk.RestTimer = MonkRules.REST_SECONDS;
        string name = Lang.T(UnitName(target.Type, monk.OwnerId));
        Notify(monk.OwnerId, Lang.F("{0} bekehrt", name));
        Notify(loser, Lang.F("{0} läuft zum Gegner über", name));
    }

    /// <summary>
    /// Untätige Mönche bekehren von selbst (F16), für beide Spieler; UpdateMonks ruft es je Bild auf,
    /// vor AutoHeal - ein feindlicher Soldat in Reichweite geht dem Heilen vor.
    /// VERTRAG:
    /// - Gesucht wird nur im Takt: _convertSearchTimer -= dt; ist er danach größer 0, Ende; sonst
    ///   _convertSearchTimer = CONVERT_SEARCH_INTERVAL und suchen.
    /// - Wer sucht: jede Einheit m aus units mit HealRules.IsHealer(m.Core), State Idle oder Guarding,
    ///   RestTimer höchstens 0, Relic null und BoardShip null. Erst sammeln (ToList), dann nacheinander
    ///   suchen und senden.
    /// - Mögliche Ziele für m: jede Einheit e aus units mit e.OwnerId ungleich m.OwnerId, e.AttackPower
    ///   größer 0, e.Core kein CoreVillager, MonkRules.CanConvert(e.Core), InConvertRange(m, e), die Kachel
    ///   unter e (tileMap.WorldToGrid) für m.OwnerId sichtbar (tileMap.IsTileVisible(x, y, m.OwnerId)),
    ///   und kein anderer Mönch desselben Besitzers bekehrt sie schon (ConvertTarget == e).
    /// - Das nächste davon (Vector2.Distance) bekommt ConvertUnits(new List&lt;Unit&gt; { m }, e); gibt das 1
    ///   zurück, m.AutoTarget = true. Ohne Ziel bleibt m, wie er ist.
    /// </summary>
    internal void AutoConvert(float dt)
    {
        _convertSearchTimer -= dt;
        if (_convertSearchTimer > 0f)
            return;
        _convertSearchTimer = CONVERT_SEARCH_INTERVAL;
        var idle = units.Where(m => HealRules.IsHealer(m.Core)
                                    && (m.State == UnitState.Idle || m.State == UnitState.Guarding)
                                    && m.RestTimer <= 0f && m.Relic == null && m.BoardShip == null).ToList();
        foreach (var m in idle)
        {
            Unit nearest = null;
            float best = float.MaxValue;
            foreach (var e in units)
            {
                if (Allied(e.OwnerId, m.OwnerId) || e.AttackPower <= 0 || e.Core is CoreVillager
                    || !MonkRules.CanConvert(e.Core) || !InConvertRange(m, e))
                    continue;
                float d = Vector2.Distance(m.Position, e.Position);
                if (d >= best)
                    continue;
                var c = tileMap.WorldToGrid(e.Position);
                if (!tileMap.IsTileVisible((int)c.X, (int)c.Y, m.OwnerId)
                    || units.Any(o => o != m && o.OwnerId == m.OwnerId && o.ConvertTarget == e))
                    continue;
                nearest = e;
                best = d;
            }
            if (nearest != null && ConvertUnits(new List<Unit> { m }, nearest) == 1)
                m.AutoTarget = true;
        }
    }

    /// <summary>
    /// Eine Einheit wechselt die Seite (F16): mit Lebenspunkten und Platz, aber ohne Auftrag.
    /// VERTRAG, in dieser Reihenfolge:
    /// - alt = der Spieler mit unit.OwnerId, neu = der mit <paramref name="newOwner"/> (0 player1, sonst
    ///   player2); ist beides derselbe, Ende.
    /// - alt.RemoveUnit(unit) (Liste und Bevölkerung) - bevor sich der Besitzer ändert.
    /// - DropOrders(unit); unit.ResumeJob = null; unit.ResumeSite = null; unit.Path.Clear(); unit.Pace = 0.
    /// - hp = unit.Health; unit.ChangeOwner(newOwner); TechEffects.ApplyAll(neu.Techs, unit.Core);
    ///   unit.Health = Math.Min(hp, unit.MaxHealth); unit.State = Idle. Es gilt also der Forschungsstand
    ///   des neuen Besitzers.
    /// - neu.AddUnit(unit) - auch über dessen Bevölkerungsgrenze hinaus.
    /// - Sie ist nicht mehr ausgewählt: Der Bildschirm nimmt sie auf UnitConverted hin aus der Auswahl.
    /// - Jede andere Einheit u aus units: war unit ihr UnitTarget und gehört u dem neuen Besitzer,
    ///   sucht sie sich den nächsten Feind (NextTarget(u)); war unit ihr ConvertTarget und gehört u dem
    ///   neuen Besitzer, StopConverting(u); war unit ihr HealTarget und gehört u nicht dem neuen
    ///   Besitzer, StopHealing(u). units selbst ändert sich nicht (die Schleife in UpdateUnits läuft).
    /// </summary>
    internal void ChangeOwner(Unit unit, int newOwner)
    {
        if (unit.OwnerId == newOwner)
            return;
        var from = PlayerById(unit.OwnerId);
        var to = PlayerById(newOwner);
        from.RemoveUnit(unit);

        DropOrders(unit);
        unit.ResumeJob = null;
        unit.ResumeSite = null;
        unit.Path.Clear();
        unit.Pace = 0f;

        int hp = unit.Health;
        unit.ChangeOwner(newOwner);
        TechEffects.ApplyAll(to.Techs, unit.Core);
        unit.Health = Math.Min(hp, unit.MaxHealth);
        unit.State = UnitState.Idle;
        to.AddUnit(unit);

        Emit(new Simulation.SimEvent.UnitConverted(unit));

        foreach (var u in units)
        {
            if (u == unit)
                continue;
            if (Allied(u.OwnerId, newOwner) && u.UnitTarget == unit)
                NextTarget(u);
            if (Allied(u.OwnerId, newOwner) && u.ConvertTarget == unit)
                StopConverting(u);
            if (!Allied(u.OwnerId, newOwner) && u.HealTarget == unit)
                StopHealing(u);
        }
    }
}
