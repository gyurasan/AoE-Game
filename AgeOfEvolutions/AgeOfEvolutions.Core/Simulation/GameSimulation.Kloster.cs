using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using HealRules = AoE.Core.Combat.HealRules;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

// Kloster und Mönche (F16, Nutzer 2026-12-17: „haben alle gebäude bis auf Weltwunder auch einen
// Sinn. Zum Beispiel kloster haben mönche die Heilen“ → „ja“). Das Kloster bildet ab der
// Ritterzeit Mönche aus (Taste Q, 100 Gold, 51 s). Ein Mönch heilt eigene verwundete Einheiten
// in seiner Reichweite, einen Lebenspunkt nach dem anderen (Regeln: AoE.Core HealRules): auf
// Befehl - mit ausgewählten Mönchen ein Linksklick auf die verwundete Einheit - und von selbst,
// solange er untätig ist. Belagerungsgeräte, Schiffe und Gebäude heilt er nicht, sich selbst
// auch nicht; kämpfen kann er nicht.
public sealed partial class GameSimulation
{
    /// <summary>So nah (Kacheln) stellt sich ein Mönch zum Heilen an den Patienten - gut
    /// innerhalb der Reichweite, damit ein kleiner Schritt des Patienten nicht gleich stört.</summary>
    internal const float HEAL_STAND_TILES = 2f;

    /// <summary>Takt (Sekunden), in dem untätige Mönche nach Verwundeten suchen (AutoHeal).</summary>
    internal const float HEAL_SEARCH_INTERVAL = 1f;

    internal float _healSearchTimer;

    /// <summary>
    /// Schickt Mönche zu einem verwundeten Patienten (F16). Jeder Mönch aus
    /// <paramref name="monks"/>, der ihn heilen kann (HealRules.CanHeal - nicht sich selbst,
    /// nur eigene, verwundete, keine Geräte und Schiffe) und keine Reliquie trägt, lässt alles andere fallen wie bei
    /// einem neuen Befehl und bekommt HealTarget = patient. Steht er schon in Reichweite,
    /// heilt er sofort (State Healing); sonst läuft er zum Standplatz neben dem Patienten
    /// (State Moving) und heilt dort - ohne Weg bekommt er keinen Auftrag. Rückgabe: wie viele
    /// Mönche jetzt heilen oder dorthin unterwegs sind.
    /// </summary>
    internal int HealUnit(List<Unit> monks, Unit patient)
    {
        if (patient == null)
            return 0;
        int sent = 0;
        foreach (var m in monks)
        {
            // Mit einer Reliquie im Arm heilt er nicht
            if (m.Relic != null || !HealRules.CanHeal(m.Core, patient.Core))
                continue;
            // Was er vorher tat, endet - wie bei jedem neuen Befehl
            DropOrders(m);
            m.HealTarget = patient;
            if (HealRules.InRange(Vector2.Distance(m.Position, patient.Position), tileMap.TileSize))
            {
                m.Path.Clear();
                m.State = UnitState.Healing;
            }
            else
            {
                m.Path = PathToMonkStand(m, patient, HEAL_STAND_TILES);
                if (m.Path.Count == 0)
                {
                    // Kein Weg zum Patienten: kein Auftrag
                    m.HealTarget = null;
                    m.State = UnitState.Idle;
                    continue;
                }
                m.TargetPosition = m.Path[^1];
                m.State = UnitState.Moving;
            }
            sent++;
        }
        return sent;
    }

    /// <summary>
    /// Der Standplatz eines Mönchs bei <paramref name="other"/>: auf der Linie zu ihm, höchstens
    /// <paramref name="tiles"/> Kacheln entfernt (näher, wenn der Mönch schon näher steht), mindestens den
    /// Kampfabstand, damit niemand auf dem anderen steht; immer in der Karte. Zum Bekehren steht er weiter
    /// weg als zum Heilen.
    /// </summary>
    internal Vector2 MonkStandPoint(Unit monk, Unit other, float tiles)
    {
        var dir = monk.Position - other.Position;
        float dist = dir.Length();
        if (dist < 0.5f)
        {
            dir = new Vector2(1, 0);
            dist = 0f;
        }
        else
            dir /= dist;
        int ts = tileMap.TileSize;
        float stand = Math.Max(Math.Min(dist, tiles * ts), _combatSpacingTiles * ts);
        var p = other.Position + dir * stand;
        return new Vector2(Math.Clamp(p.X, 0f, tileMap.Width * ts), Math.Clamp(p.Y, 0f, tileMap.Height * ts));
    }

    /// <summary>Der Mönch hört auf zu heilen und steht untätig - AutoHeal sucht ihm im
    /// nächsten Takt den nächsten Verwundeten.</summary>
    internal static void StopHealing(Unit monk)
    {
        monk.HealTarget = null;
        monk.HealCarry = 0f;
        monk.Path.Clear();
        monk.State = UnitState.Idle;
    }

    /// <summary>
    /// Ein Mönch im State Healing heilt seinen Patienten (F16); UpdateUnits ruft es je Bild auf.
    /// VERTRAG:
    /// - patient = monk.HealTarget. Ist patient null, steht er nicht (mehr) in units (gestorben,
    ///   an Bord eines Schiffs) oder kann der Mönch ihn nicht heilen
    ///   (!HealRules.CanHeal(monk.Core, patient.Core) - tot, voll geheilt, fremd, Gerät, Schiff):
    ///   StopHealing(monk) und Ende.
    /// - Steht er außer Reichweite
    ///   (!HealRules.InRange(Vector2.Distance(monk.Position, patient.Position), tileMap.TileSize)),
    ///   läuft der Mönch ihm nach: monk.Path = PathToMonkStand(monk, patient, HEAL_STAND_TILES) - ist der
    ///   Standplatz versperrt, näher heran; ist der Weg leer, StopHealing(monk); sonst monk.TargetPosition =
    ///   monk.Path[^1] und monk.State = UnitState.Moving. Ende - geheilt wird in diesem Bild nicht.
    /// - Sonst heilen: float carry = monk.HealCarry; int hp = HealRules.Tick(ref carry, dt,
    ///   HealRules.HpPerSecond(Techs des Besitzers)) - mit Heilkunde doppelt so schnell;
    ///   monk.HealCarry = carry; ist hp größer 0:
    ///   patient.Health = Math.Min(patient.MaxHealth, patient.Health + hp).
    /// </summary>
    internal void HandleHeal(Unit monk, float dt)
    {
        var patient = monk.HealTarget;
        // Patient weg oder nicht mehr heilbar: aufhören
        if (patient == null || !units.Contains(patient) || !HealRules.CanHeal(monk.Core, patient.Core))
        {
            StopHealing(monk);
            return;
        }
        // Außer Reichweite: dem Patienten nachlaufen, in diesem Bild nicht heilen
        if (!HealRules.InRange(Vector2.Distance(monk.Position, patient.Position), tileMap.TileSize))
        {
            monk.Path = PathToMonkStand(monk, patient, HEAL_STAND_TILES);
            if (monk.Path.Count == 0)
            {
                StopHealing(monk);
                return;
            }
            monk.TargetPosition = monk.Path[^1];
            monk.State = UnitState.Moving;
            return;
        }
        // Heilen: einen Punkt nach dem anderen, Rest als Bruchteil mitnehmen
        float carry = monk.HealCarry;
        int hp = HealRules.Tick(ref carry, dt, HealRules.HpPerSecond(PlayerById(monk.OwnerId).Techs));
        monk.HealCarry = carry;
        if (hp > 0)
            patient.Health = Math.Min(patient.MaxHealth, patient.Health + hp);
    }

    /// <summary>
    /// Was die Mönche je Bild von selbst tun (F16); UpdateUnits ruft es vor der Schleife auf: sie erholen
    /// sich von der letzten Bekehrung, Reliquien bringen Gold und kommen ins Kloster, untätige Mönche
    /// bekehren Feinde in Reichweite, sonst heilen sie.
    /// </summary>
    internal void UpdateMonks(float dt)
    {
        foreach (var u in units)
            if (u.RestTimer > 0f)
                u.RestTimer = Math.Max(0f, u.RestTimer - dt);
        UpdateRelics(dt);
        AutoConvert(dt);
        AutoHeal(dt);
    }

    /// <summary>
    /// Untätige Mönche heilen von selbst (F16, wie in AoE II), für beide Spieler; UpdateMonks
    /// ruft es je Bild auf.
    /// VERTRAG:
    /// - Gesucht wird nur alle HEAL_SEARCH_INTERVAL Sekunden: _healSearchTimer -= dt; ist er
    ///   danach größer 0, Ende; sonst _healSearchTimer = HEAL_SEARCH_INTERVAL und suchen.
    /// - Jeder Mönch m aus units (HealRules.IsHealer(m.Core)), der untätig ist (m.State ist
    ///   UnitState.Idle oder UnitState.Guarding) und weder eine Reliquie trägt noch auf ein Schiff
    ///   wartet (Relic und BoardShip null), sucht den nächsten Patienten: die Einheit p aus
    ///   units mit HealRules.CanHeal(m.Core, p.Core) und
    ///   Vector2.Distance(m.Position, p.Position) höchstens HealRules.SEARCH_TILES * tileMap.TileSize;
    ///   unter mehreren die mit dem kleinsten Abstand.
    /// - Gibt es einen, HealUnit(new List&lt;Unit&gt; { m }, p). Sonst bleibt m, wie er ist.
    /// - Die Mönche erst sammeln (ToList), dann senden - HealUnit ändert units nicht, aber die
    ///   Zustände der Mönche.
    /// </summary>
    internal void AutoHeal(float dt)
    {
        // Gesucht wird nur im Takt
        _healSearchTimer -= dt;
        if (_healSearchTimer > 0f)
            return;
        _healSearchTimer = HEAL_SEARCH_INTERVAL;
        float reach = HealRules.SEARCH_TILES * tileMap.TileSize;
        // Mönche erst sammeln, dann senden
        var monks = units.Where(m => HealRules.IsHealer(m.Core) && (m.State == UnitState.Idle || m.State == UnitState.Guarding)
                                     && m.Relic == null && m.BoardShip == null).ToList();
        foreach (var m in monks)
        {
            // Nächster heilbarer Patient in Reichweite
            Unit best = null;
            float bestDist = float.MaxValue;
            foreach (var p in units)
            {
                if (!HealRules.CanHeal(m.Core, p.Core))
                    continue;
                float d = Vector2.Distance(m.Position, p.Position);
                if (d <= reach && d < bestDist)
                {
                    bestDist = d;
                    best = p;
                }
            }
            if (best != null)
                HealUnit(new List<Unit> { m }, best);
        }
    }
}
