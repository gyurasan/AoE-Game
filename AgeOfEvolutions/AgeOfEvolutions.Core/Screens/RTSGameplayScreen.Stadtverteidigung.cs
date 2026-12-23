using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using CoreVillager = AoE.Core.Entities.Villager;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // „Unter Angriff" — das Spiel merkt sich pro Spieler, wann die eigene
    // Siedlung das letzte Mal einen Treffer kassiert hat (Einheiten oder
    /// Gebäude). Die KI liest das über <see cref="LastDamageReceivedAt"/>
    // und wehrt sich automatisch, wenn es frisch ist.
    private double _lastDamageP0;

    private double _lastDamageP1;

    /// <summary>Höchstens so viele Kacheln (Luftlinie zur Mitte) steht ein untätiger Soldat von
    /// seinem Stadtzentrum entfernt, damit er es verteidigt (K6).</summary>
    private const float TOWN_DEFENSE_RADIUS = 15f;

    /// <summary>Takt, in dem DefendTownCenters nach Angreifern sucht, in Sekunden (K6).</summary>
    private const float TOWN_DEFENSE_INTERVAL = 0.5f;

    private float _townDefenseTimer;

    /// <summary>
    /// Untätige Soldaten verteidigen ihr Stadtzentrum (K6, Nutzer 2026-10-11: "Zudem sollten
    /// Soldaten jemanden, der das Dorfzentrum angreift, automatisch angreifen"). Für beide
    /// Spieler gleich; UpdateUnits ruft es zu Beginn jedes Bilds auf.
    /// VERTRAG:
    /// - Gesucht wird nur alle TOWN_DEFENSE_INTERVAL Sekunden: _townDefenseTimer um dt
    ///   verringern; ist er danach größer als 0, nichts weiter tun, sonst auf
    ///   TOWN_DEFENSE_INTERVAL setzen und suchen.
    /// - Angreifer eines Stadtzentrums: jede Einheit aus units mit State Attacking, deren
    ///   AttackTarget ein Stadtzentrum (Core.BuildingType == BuildingType.TownCenter) mit einer
    ///   anderen OwnerId als ihrer eigenen ist, das noch in tileMap.Buildings steht.
    /// - Verteidiger eines angegriffenen Stadtzentrums: die Einheiten seines Besitzers mit
    ///   AttackPower größer 0, die keine Dorfbewohner sind (Core is not CoreVillager), mit State
    ///   Idle oder Guarding, ohne UnitTarget, AttackTarget, Job und BuildSite (alle null), deren
    ///   Position höchstens TOWN_DEFENSE_RADIUS * tileMap.TileSize (Luftlinie) von der Mitte des
    ///   Stadtzentrums ((X + Width / 2f) * TileSize, (Y + Height / 2f) * TileSize) entfernt ist.
    /// - Jeder Verteidiger greift den Angreifer dieses Stadtzentrums an, der ihm am nächsten
    ///   steht: AttackUnit mit einer Liste nur aus dem Verteidiger, und diesem Angreifer.
    /// - Wer läuft, kämpft, sammelt oder baut, bekommt keinen Befehl: ein Befehl des Spielers hat
    ///   Vorrang, und ein neuer Angriffsbefehl setzte den Schlagtakt zurück.
    /// </summary>
    private void DefendTownCenters(float dt)
    {
        // Takt: nur alle TOWN_DEFENSE_INTERVAL Sekunden suchen, das erste Mal
        // gleich im ersten Bild.
        _townDefenseTimer -= dt;
        if (_townDefenseTimer > 0f)
            return;
        _townDefenseTimer = TOWN_DEFENSE_INTERVAL;

        // Angreifer: Einheiten, die gerade zuschlagen (State Attacking) und deren
        // Ziel ein Stadtzentrum eines anderen Besitzers ist, das noch steht.
        var attackers = units
            .Where(u => u.State == UnitState.Attacking
                && u.AttackTarget is { } target
                && target.Core.BuildingType == BuildingType.TownCenter
                && target.OwnerId != u.OwnerId
                && tileMap.Buildings.Contains(target))
            .ToList();

        // Je angegriffenes Stadtzentrum: Mitte, die Angreifer genau dieses
        // Stadtzentrums, die Verteidiger, und für jeden Verteidiger seinen
        // nächsten Angreifer.
        foreach (var townCenter in attackers.Select(a => a.AttackTarget).Distinct().ToList())
        {
            // Mittelpunkt des Stadtzentrums in Weltpixeln.
            var center = new Vector2(
                (townCenter.X + townCenter.Width / 2f) * tileMap.TileSize,
                (townCenter.Y + townCenter.Height / 2f) * tileMap.TileSize);

            // Die Angreifer genau dieses Stadtzentrums.
            var townAttackers = attackers.Where(a => a.AttackTarget == townCenter).ToList();

            // Verteidiger: untätige Soldaten des Eigentümers im Verteidigungsradius
            // (Radius in Kacheln, daher mit TileSize in Pixel umrechnen).
            var defenders = units
                .Where(u => u.OwnerId == townCenter.OwnerId
                    && u.AttackPower > 0
                    && u.Core is not CoreVillager
                    && (u.State == UnitState.Idle || u.State == UnitState.Guarding)
                    && u.UnitTarget == null
                    && u.AttackTarget == null
                    && u.Job == null
                    && u.BuildSite == null
                    && Vector2.Distance(u.Position, center) <= TOWN_DEFENSE_RADIUS * tileMap.TileSize)
                .ToList();

            // Jeder Verteidiger greift den Angreifer an, der ihm am nächsten steht.
            foreach (var defender in defenders)
            {
                var nearestAttacker = townAttackers
                    .MinBy(a => Vector2.DistanceSquared(a.Position, defender.Position));
                AttackUnit(new List<Unit> { defender }, nearestAttacker);
            }
        }
    }

    /// <summary>
    /// Wann hat <paramref name="playerId"/> das letzte Mal Schaden bekommen?
    /// 0 = noch nie getroffen. Die KI vergleicht das mit ihrer eigenen
    /// Taktzeit und wehrt sich automatisch, wenn der Treffer frisch ist.
    /// </summary>
    internal double LastDamageReceivedAt(int playerId)
        => playerId == 0 ? _lastDamageP0 : _lastDamageP1;

    /// <summary>
    /// Der Spieler <paramref name="playerId"/> hat gerade einen Treffer
    /// kassiert — Uhr aktualisieren und (nur bei Spieler 0) die Alarm-Warnung
    /// setzen, weil die Ansicht dem Menschen gehört, und den Ort
    /// <paramref name="worldPos"/> (Weltpixel: der Getroffene bzw. die Gebäudemitte)
    /// für den Kreis auf der Minikarte melden (AM1). Ein Tierbiss (<paramref name="byAnimal"/>) ist kein
    /// Angriff des Gegners: nur der Kreis, keine rote Leiste, kein Signal und keine Angriffsmusik.
    /// </summary>
    private void RegisterDamageTaken(int playerId, Vector2 worldPos, bool byAnimal = false)
    {
        if (playerId == 0)
        {
            _lastDamageP0 = _gameSeconds;
            if (!byAnimal)
            {
                RaiseUnderAttack();
                // Die Angriffsmusik läuft, solange Treffer kommen (GameMusic.NotifyHit)
                _music.NotifyHit(_gameSeconds);
            }
            // AM1: der Ort in Kacheln für die Minikarte
            _attackAlerts.Report(worldPos.X / tileMap.TileSize, worldPos.Y / tileMap.TileSize, _gameSeconds);
        }
        else
        {
            _lastDamageP1 = _gameSeconds;
        }
    }
}
