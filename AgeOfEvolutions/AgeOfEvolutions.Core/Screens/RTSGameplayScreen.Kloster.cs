using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using HealRules = AoE.Core.Combat.HealRules;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

// Kloster und Mönche (F16, Nutzer 2026-12-17: „haben alle gebäude bis auf Weltwunder auch einen
// Sinn. Zum Beispiel kloster haben mönche die Heilen“ → „ja“). Das Kloster bildet ab der
// Ritterzeit Mönche aus (Taste Q, 100 Gold, 51 s). Ein Mönch heilt eigene verwundete Einheiten
// in seiner Reichweite, einen Lebenspunkt nach dem anderen (Regeln: AoE.Core HealRules): auf
// Befehl - mit ausgewählten Mönchen ein Linksklick auf die verwundete Einheit - und von selbst,
// solange er untätig ist. Belagerungsgeräte, Schiffe und Gebäude heilt er nicht, sich selbst
// auch nicht; kämpfen kann er nicht.
public partial class RTSGameplayScreen
{
    /// <summary>So nah (Kacheln) stellt sich ein Mönch zum Heilen an den Patienten - gut
    /// innerhalb der Reichweite, damit ein kleiner Schritt des Patienten nicht gleich stört.</summary>
    private const float HEAL_STAND_TILES = 2f;

    /// <summary>Takt (Sekunden), in dem untätige Mönche nach Verwundeten suchen (AutoHeal).</summary>
    private const float HEAL_SEARCH_INTERVAL = 1f;

    private float _healSearchTimer;

    // Die Anzeige des Heilens: grüne Kreuze steigen über dem Patienten auf und verblassen
    private const int HEAL_SPARKS = 3;
    private const float HEAL_SPARK_SECONDS = 1.4f;
    private static readonly Color HealGlow = new Color(120, 255, 140);

    /// <summary>Die ausgewählten eigenen Mönche (Spieler 0).</summary>
    private List<Unit> SelectedMonks()
        => selectedUnits.Where(u => u.OwnerId == 0 && HealRules.IsHealer(u.Core)).ToList();

    /// <summary>
    /// Mit ausgewählten Mönchen: die eigene Einheit unter dem Linksklick, die einer von ihnen
    /// heilen kann (HealRules.CanHeal, keine Reliquie im Arm), oder null - dann wählt der Klick wie bisher aus.
    /// </summary>
    private Unit HealPatientUnder(Vector2 worldPos)
    {
        if (OwnUnitAt(worldPos) is not { } patient)
            return null;
        return SelectedMonks().Any(m => m.Relic == null && HealRules.CanHeal(m.Core, patient.Core)) ? patient : null;
    }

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
                m.TargetPosition = HealStandPoint(m, patient);
                m.Path = PathToStand(m, m.TargetPosition);
                if (m.Path.Count == 0)
                {
                    // Kein Weg zum Patienten: kein Auftrag
                    m.HealTarget = null;
                    m.State = UnitState.Idle;
                    continue;
                }
                m.State = UnitState.Moving;
            }
            sent++;
        }
        return sent;
    }

    /// <summary>
    /// Der Standplatz eines Mönchs beim Patienten: auf der Linie Patient → Mönch, höchstens
    /// HEAL_STAND_TILES vom Patienten (näher, wenn der Mönch schon näher steht), mindestens den
    /// Kampfabstand, damit niemand auf dem anderen steht; immer in der Karte.
    /// </summary>
    private Vector2 HealStandPoint(Unit monk, Unit patient) => MonkStandPoint(monk, patient, HEAL_STAND_TILES);

    /// <summary>Wie <see cref="HealStandPoint"/>, aber höchstens <paramref name="tiles"/> Kacheln von
    /// <paramref name="other"/> - zum Bekehren steht er weiter weg als zum Heilen.</summary>
    private Vector2 MonkStandPoint(Unit monk, Unit other, float tiles)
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
    private static void StopHealing(Unit monk)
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
    ///   läuft der Mönch ihm nach: monk.TargetPosition = HealStandPoint(monk, patient);
    ///   monk.Path = PathToStand(monk, monk.TargetPosition); ist der Weg leer, StopHealing(monk);
    ///   sonst monk.State = UnitState.Moving. Ende - geheilt wird in diesem Bild nicht.
    /// - Sonst heilen: float carry = monk.HealCarry; int hp = HealRules.Tick(ref carry, dt,
    ///   HealRules.HpPerSecond(Techs des Besitzers)) - mit Heilkunde doppelt so schnell;
    ///   monk.HealCarry = carry; ist hp größer 0:
    ///   patient.Health = Math.Min(patient.MaxHealth, patient.Health + hp).
    /// </summary>
    private void HandleHeal(Unit monk, float dt)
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
            monk.TargetPosition = HealStandPoint(monk, patient);
            monk.Path = PathToStand(monk, monk.TargetPosition);
            if (monk.Path.Count == 0)
                StopHealing(monk);
            else
                monk.State = UnitState.Moving;
            return;
        }
        // Heilen: einen Punkt nach dem anderen, Rest als Bruchteil mitnehmen
        float carry = monk.HealCarry;
        int hp = HealRules.Tick(ref carry, dt, HealRules.HpPerSecond((monk.OwnerId == 0 ? player1 : player2).Techs));
        monk.HealCarry = carry;
        if (hp > 0)
            patient.Health = Math.Min(patient.MaxHealth, patient.Health + hp);
    }

    /// <summary>
    /// Was die Mönche je Bild von selbst tun (F16); UpdateUnits ruft es vor der Schleife auf: sie erholen
    /// sich von der letzten Bekehrung, Reliquien bringen Gold und kommen ins Kloster, untätige Mönche
    /// bekehren Feinde in Reichweite, sonst heilen sie.
    /// </summary>
    private void UpdateMonks(float dt)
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
    private void AutoHeal(float dt)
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

    /// <summary>
    /// Zeigt, dass geheilt wird: über jedem Patienten, den ein Mönch gerade in Reichweite heilt,
    /// steigen HEAL_SPARKS grüne Kreuze auf und verblassen. Fremde Patienten nur, wenn Spieler 0
    /// ihre Kachel sieht.
    /// </summary>
    private void DrawHealing(SpriteBatch spriteBatch)
    {
        foreach (var monk in units)
        {
            if (monk.State != UnitState.Healing || monk.HealTarget is not { } patient
                || patient.State == UnitState.Dead
                || !HealRules.InRange(Vector2.Distance(monk.Position, patient.Position), tileMap.TileSize))
                continue;
            var cell = tileMap.WorldToGrid(patient.Position);
            if (patient.OwnerId != 0 && !tileMap.IsTileVisible((int)cell.X, (int)cell.Y, 0))
                continue;
            DrawRisingCrosses(spriteBatch, patient, monk, HealGlow);
        }
    }

    /// <summary>HEAL_SPARKS Kreuze steigen über der Einheit auf und verblassen: grün beim Heilen, golden
    /// beim Bekehren (DrawConverting).</summary>
    private void DrawRisingCrosses(SpriteBatch spriteBatch, Unit over, Unit monk, Color colour)
    {
        var foot = WorldToScreen(over.Position);
        float size = 24f * cameraZoom;
        // jeder Mönch im eigenen Takt, sonst steigen alle Kreuze im Gleichschritt
        float t = animationTime + (monk.GetHashCode() & 0xFF) / 40f;
        for (int i = 0; i < HEAL_SPARKS; i++)
        {
            float phase = (t / HEAL_SPARK_SECONDS + i / (float)HEAL_SPARKS) % 1f;
            float alpha = phase < 0.2f ? phase / 0.2f : 1f - (phase - 0.2f) / 0.8f;
            float x = foot.X + (i - (HEAL_SPARKS - 1) / 2f) * size * 0.35f;
            float y = foot.Y - size * (0.7f + 0.7f * phase);
            DrawHealCross(spriteBatch, new Vector2(x, y), Math.Max(4f, size * 0.25f), colour * alpha);
        }
    }

    /// <summary>Ein Pluszeichen aus zwei Balken, <paramref name="arm"/> Pixel breit und hoch.</summary>
    private void DrawHealCross(SpriteBatch spriteBatch, Vector2 center, float arm, Color colour)
    {
        int len = (int)MathF.Round(arm);
        int thick = Math.Max(1, (int)MathF.Round(arm / 3f));
        spriteBatch.Draw(px, new Rectangle((int)(center.X - len / 2f), (int)(center.Y - thick / 2f), len, thick), colour);
        spriteBatch.Draw(px, new Rectangle((int)(center.X - thick / 2f), (int)(center.Y - len / 2f), thick, len), colour);
    }
}
