using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using CoreVillager = AoE.Core.Entities.Villager;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>Höchstens so viele Kacheln (Luftlinie zum Angreifer) steht ein
    /// untätiger Soldat vom Kampf entfernt, damit er einen sichtbaren, angreifenden
    /// Feind automatisch beantwortet (Auto-Antwort, 2026-10-18).</summary>
    internal const float AUTO_RESPONSE_RADIUS_TILES = 6f;

    internal float _autoResponseTimer;

    /// <summary>
    /// Automatische Antwort (Nutzer 2026-10-18: „Wenn die Gegner sichtbar sind
    /// und sie angreifen, sollten meine Soldaten in der Nähe automatisch
    /// angreifen, nicht nur die, die angegriffen werden“): greift ein sichtbarer
    /// Feind eine eigene Einheit ODER ein eigenes Gebäude an, steigen die
    /// untätigen eigenen Soldaten in der Nähe von selbst in den Kampf ein.
    /// Dazu der Sichtkontakt (Nutzer 2026-11-01: „läuft ein Gegnerischer Soldat
    /// zu einem eigenen Soldate, muss er angegriffen werden“): ein feindlicher
    /// Soldat, der einem untätigen Soldaten in die Sichtweite kommt, wird
    /// angegriffen - auch wenn er erst anrückt oder nur vorbeiläuft.
    /// Symmetrisch für beide Spieler; UpdateUnits ruft es zu Beginn jedes
    /// Bilds auf, wie <see cref="DefendTownCenters"/> (K6 bleibt zusätzlich
    /// bestehen: dort ist das Ziel das Stadtzentrum, hier jedes eigene Ziel).
    /// VERTRAG:
    /// - Gesucht wird nur alle TOWN_DEFENSE_INTERVAL Sekunden (gleicher Takt
    ///   wie K6): _autoResponseTimer um dt verringern, über 0 = nichts,
    ///   sonst Takt setzen und suchen.
    /// - Angreifer: Einheit mit State Attacking, deren Ziel (Einheit ODER
    ///   Gebäude) zum anderen Besitzer gehört und noch lebt/hält, oder ein
    ///   Mönch, der gerade eine eigene Einheit bekehrt (State Converting, F16);
    ///   zählt bis AUTO_RESPONSE_RADIUS_TILES Luftlinie vom Verteidiger, der
    ///   Mönch bis zu seiner Bekehrungsreichweite - sonst stünde sein Opfer
    ///   wehrlos da.
    /// - Eindringling: jeder lebende feindliche Soldat (AttackPower größer 0,
    ///   kein Dorfbewohner), gleich in welchem Zustand; zählt bis zur Sichtweite
    ///   des Verteidigers (Core.Stats.VisionRange Kacheln Luftlinie). Feindliche
    ///   Dorfbewohner, die nur vorbeigehen, bleiben unbehelligt.
    /// - Verteidiger: untätiger Soldat des Besitzers — KEINE Dorfbewohner
    ///   (K6-Regel), ohne Einheit-, Gebäude-, Sammel- und Bau-Ziel
    ///   (Befehle des Spielers haben Vorrang, kein Ping-Pong: wer schon ein
    ///   Ziel hat, wird nicht neu befehligt).
    /// - Der Feind muss für den Besitzer SICHTBAR sein (IsTileVisible) — nur
    ///   auf Bekanntem agieren.
    /// - Jeder Verteidiger greift den nächsten sichtbaren Feind an, der als
    ///   Angreifer oder Eindringling in seiner Reichweite steht, über AttackUnit
    ///   — der einzige saubere Angriffskanal; UnitTarget wird gesetzt, der
    ///   Schlagtakt läuft. Danach AutoTarget = true: verliert der Besitzer das
    ///   Ziel aus der Sicht, gibt der Verteidiger auf (HandleAttack), statt einem
    ///   schnellen Späher quer über die Karte nachzulaufen.
    /// </summary>
    internal void AutoRespond(float dt)
    {
        _autoResponseTimer -= dt;
        if (_autoResponseTimer > 0f)
            return;
        _autoResponseTimer = TOWN_DEFENSE_INTERVAL;

        for (int owner = 0; owner < players.Length; owner++)
        {
            // Sichtbare Feinde, die gerade eigene Einheiten oder Gebäude angreifen.
            var attackers = units
                .Where(u => !Allied(u.OwnerId, owner)
                    && (u.State == UnitState.Attacking
                        && (u.UnitTarget is { } ut && ut.State != UnitState.Dead && ut.OwnerId == owner
                            || u.AttackTarget is { } at && at.OwnerId == owner && tileMap.Buildings.Contains(at))
                        || u.State == UnitState.Converting && u.ConvertTarget?.OwnerId == owner))
                .ToHashSet();
            // Feindliche Soldaten überhaupt - im Anmarsch, im Vorbeigehen, im Kampf.
            var intruders = units
                .Where(u => !Allied(u.OwnerId, owner)
                    && u.State != UnitState.Dead
                    && u.AttackPower > 0
                    && u.Core is not CoreVillager)
                .ToList();
            if (attackers.Count == 0 && intruders.Count == 0)
                continue;

            // Untätige Soldaten ohne Auftrag — wie bei K6, nur ohne TC-Ring.
            var defenders = units
                .Where(u => u.OwnerId == owner
                    && u.AttackPower > 0
                    && u.Core is not CoreVillager
                    && (u.State == UnitState.Idle || u.State == UnitState.Guarding)
                    && u.UnitTarget == null
                    && u.AttackTarget == null
                    && u.Job == null
                    && u.BuildSite == null)
                .ToList();

            foreach (var d in defenders)
            {
                // Angreifer zählen bis AUTO_RESPONSE_RADIUS_TILES, jeder andere
                // feindliche Soldat erst in der Sichtweite des Verteidigers.
                float respond = AUTO_RESPONSE_RADIUS_TILES * tileMap.TileSize;
                float sight = d.Core.Stats.VisionRange * tileMap.TileSize;
                Unit nearest = null;
                float best = float.MaxValue;
                foreach (var a in attackers.Concat(intruders))
                {
                    float dist = Vector2.Distance(d.Position, a.Position);
                    float reach = !attackers.Contains(a) ? sight
                        : a.State == UnitState.Converting ? Math.Max(sight, AoE.Core.Combat.MonkRules.CONVERT_RANGE_TILES * tileMap.TileSize)
                        : Math.Max(respond, sight);
                    if (dist > reach || dist >= best)
                        continue;
                    var g = tileMap.WorldToGrid(a.Position);
                    if (!tileMap.IsTileVisible((int)g.X, (int)g.Y, owner))
                        continue;                        // nicht sichtbar: kein Angriff
                    best = dist;
                    nearest = a;
                }
                if (nearest == null)
                    continue;
                AttackUnit(new List<Unit> { d }, nearest);
                // Von selbst gewählt: außer Sicht gibt er auf (HandleAttack)
                if (d.UnitTarget == nearest)
                    d.AutoTarget = true;
            }
        }
    }
}
