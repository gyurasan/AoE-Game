using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using CorePosition = AoE.Core.Entities.Position;
using CoreVillager = AoE.Core.Entities.Villager;
using GatherJob = AoE.Core.Economy.GatherJob;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Owner-generic Version — die KI-Schnittstelle. <paramref name="ownerId"/>
    /// ist der Spieler, <paramref name="selectedUnits"/> seine Einheiten.
    /// </summary>
    internal void IssueCommand(int ownerId, List<Unit> selectedUnits, Vector2 gridPos)
        => IssueCommand(ownerId, selectedUnits, gridPos, board: true);

    /// <summary>
    /// Wie oben; <paramref name="board"/> false: Liegt ein eigenes Transportschiff über dem Ziel, steigt
    /// niemand ein (KI und Absetzen, Partie 2026-12-25).
    /// </summary>
    internal void IssueCommand(int ownerId, List<Unit> selectedUnits, Vector2 gridPos, bool board)
    {
        // Jeder Befehl beendet ein laufendes Einsteigen und ein geplantes Absetzen,
        // eine laufende Flucht (B2: „ein neuer Befehl beendet die Flucht“)
        // und einen alten Marsch-Tempo-Faktor (B3: Gleichschritt gilt nur für
        // den Marsch, der ihn gesetzt hat)
        foreach (var u in selectedUnits)
        {
            u.BoardShip = null;
            if (u.IsShip)
                u.UnloadAt = null;
            StopFlee(u);
            _marchFactor.Remove(u);
            u.RepairTarget = null;   // F15: jeder neue Befehl beendet eine Geräte-Reparatur
            u.HealTarget = null;     // F16: und das Heilen eines Mönchs
            u.RelicGoal = null;      // F16: und den Weg zu einer Reliquie
        }
        // Klick der Landeinheiten auf das eigene Transportschiff: sie steigen ein
        if (board && selectedUnits.Any(u => !u.IsShip) && OwnTransportAt(gridPos, ownerId) is { } ferry)
        {
            foreach (var u in selectedUnits)
                u.ConvertTarget = null;
            BoardUnits(selectedUnits.Where(u => !u.IsShip).ToList(), ferry);
            return;
        }

        // Transportschiffe greifen nie an: sie fahren auch bei einem Klick auf Gegner hin und setzen an der nächsten
        // Küste ab (Bugliste 2026-12-23: das beladene Schiff blieb stehen)
        var transports = selectedUnits.Where(u => u.Type == UnitType.TransportShip).ToList();
        if (transports.Count > 0)
        {
            CommandShips(transports, gridPos);
            selectedUnits = selectedUnits.Where(u => u.Type != UnitType.TransportShip).ToList();
            if (selectedUnits.Count == 0)
                return;
        }

        // Linksklick auf ein erkundetes fremdes Gebäude: die Auswahl greift es an
        var attackTarget = BuildingAt(gridPos);
        if (attackTarget != null && !Allied(attackTarget.OwnerId, ownerId)
            && tileMap.IsTileExplored((int)gridPos.X, (int)gridPos.Y, ownerId))
        {
            AttackBuilding(selectedUnits, attackTarget);
            return;
        }

        // Klick auf eine Kachel mit einer sichtbaren feindlichen EINHEIT:
        // die Auswahl greift sie direkt an (Einheiten sind prioritätshöchste
        // Ziele — sie sind die Armee). Sonst läuft es weiter (Sammeln/Lauf).
        var enemy = EnemyUnitAt(gridPos, ownerId);
        if (enemy != null)
        {
            EngageUnit(ownerId, selectedUnits, enemy);
            return;
        }

        // Klick auf ein lebendes, sichtbares Raubtier: die Auswahl greift es an (RT)
        if (PredatorAt(gridPos, ownerId) is { } beast)
        {
            AttackAnimal(selectedUnits, beast.X, beast.Y);
            return;
        }

        // Jeder andere Befehl bricht einen laufenden Angriff ab
        foreach (var unit in selectedUnits)
        {
            unit.AttackTarget = null;
            unit.UnitTarget = null;
            unit.PreyTarget = null;
            unit.ConvertTarget = null;   // F16: und eine laufende Bekehrung
        }

        // Reliquien (F16): auf eine am Boden, die der Besitzer kennt, geht der nächste freie Mönch der Auswahl
        // sie holen, auf das eigene Kloster bringen Träger ihre hin - der Rest der Auswahl läuft wie sonst
        int cellX = (int)gridPos.X, cellY = (int)gridPos.Y;
        tileMap.UpdateKnownRelics(ownerId);
        if (tileMap.KnownRelics(ownerId).Contains(new Point(cellX, cellY)) && tileMap.RelicAt(cellX, cellY) is { } relic)
        {
            if (FetchRelic(selectedUnits, relic) is { } porter)
                selectedUnits = selectedUnits.Where(u => u != porter).ToList();
        }
        else if (BuildingAt(gridPos) is { } cloister && IsMonasteryOf(cloister, ownerId))
        {
            var carriers = selectedUnits.Where(u => u.Relic != null && SendRelicHome(u, cloister)).ToList();
            selectedUnits = selectedUnits.Where(u => !carriers.Contains(u)).ToList();
        }
        if (selectedUnits.Count == 0)
            return;

        // Schiffe fahren nur auf Wasser und setzen an Land ab (RTSGameplayScreen.Schiffe)
        if (selectedUnits.Any(u => u.IsShip))
        {
            CommandShips(selectedUnits.Where(u => u.IsShip).ToList(), gridPos);
            selectedUnits = selectedUnits.Where(u => !u.IsShip).ToList();
            if (selectedUnits.Count == 0)
                return;
        }

        var tile = tileMap.GetTile((int)gridPos.X, (int)gridPos.Y);
        // Nur Erforschtes lässt sich gezielt ernten; ein Klick in den Nebel ist ein Laufbefehl
        bool isSource = tile != null && tile.ResourceType.HasValue && tile.ResourceAmount > 0
                        && string.IsNullOrEmpty(tile.Building)
                        && tileMap.IsTileExplored((int)gridPos.X, (int)gridPos.Y, ownerId);
        // Eine eigene, noch unfertige Baustelle unter dem Klick
        var site = BuildingAt(gridPos);
        if (site != null && (site.OwnerId != ownerId || site.IsComplete))
            site = null;

        // Klick auf ein eigenes, fertiges Gebäude mit Schaden: die Dorfbewohner
        // reparieren es — Kosten und Dauer anteilig zum fehlenden
        // Schadensvolumen (50 % angeschlagen kostet rund die Hälfte), einmalig
        // pro Auftrag. Ohne Dorfbewohner in der Auswahl bleibt es ein Laufbefehl.
        var repairTarget = BuildingAt(gridPos);
        if (repairTarget is { IsComplete: true }
            && Allied(repairTarget.OwnerId, ownerId)
            && repairTarget.Health < repairTarget.MaxHealth
            && selectedUnits.Any(u => u.OwnerId == ownerId && u.Core is CoreVillager))
        {
            if (RepairBuildingFor(ownerId, repairTarget, selectedUnits))
                return;
            // Nicht bezahlbar: die Meldung steht in der Leiste (Spieler 0);
            // der Befehl ist ein Laufbefehl wie zuvor.
        }

        // F15: Klick mit Dorfbewohnern auf ein eigenes beschädigtes Belagerungs-
        // gerät: sie reparieren es — Kosten anteilig zum Schaden wie am Gebäude.
        // Ohne Dorfbewohner in der Auswahl bleibt es ein Laufbefehl wie zuvor.
        if (selectedUnits.Any(u => u.OwnerId == ownerId && u.Core is CoreVillager)
            && DamagedDeviceAt(gridPos, ownerId) is { } device
            && RepairDeviceFor(ownerId, device, selectedUnits))
            return;

        // Laufbefehl: eine einzige Einheit läuft auf den exakten
        // angeklickten Punkt; mehrere verteilen sich im Umkreis (je ein
        // Standplatz pro Einheit), damit alle sichtbar bleiben und nicht
        // auf denselben Pixeln übereinander stehen (Nutzer 2026-10-11).
        bool isMove = site == null && !isSource;
        bool spread = isMove && selectedUnits.Count > 1;
        var assigned = new List<Vector2>(selectedUnits.Count);   // bereits vergebene Standplätze
        bool fieldFull = false;

        // Aufstellungs-Marsch (B3, Nutzer 2026-11-08: „…müssten sie immer sich in
        // Formation bewegen und sich hinstellen. Der Zielpunkt ist nur der Zentrum
        // der Aufstellung“): zwei oder mehr Soldaten des Befehls stellen sich wie
        // die KI-Armee um den Klickpunkt auf — die MITTE der Aufstellung liegt auf
        // dem Punkt; der Rest (Dorfbewohner) verteilt sich wie bisher.
        if (isMove)
        {
            var army = selectedUnits.Where(u => u.OwnerId == ownerId && !(u.Core is CoreVillager)).ToList();
            if (army.Count >= 2)
            {
                FormArmyMove(army, gridPos);
                selectedUnits = selectedUnits.Where(u => !army.Contains(u)).ToList();
                if (selectedUnits.Count == 0)
                    return;
                spread = true;
            }
        }

        foreach (var unit in selectedUnits)
        {
            unit.BuildSite = null;
            // Auf einem Feld bekommt jeder Bauer seine eigene Kachel (je Feldkachel einer,
            // Nutzer 2026-11-01): die angeklickte, sonst die nächste freie desselben Felds,
            // sonst eines Felds in der Nähe. Ist keine frei, wartet er neben dem Feld.
            CorePosition? cell = null;
            if (isSource && unit.Core is CoreVillager)
            {
                if (!tile.Farm)
                    cell = new CorePosition((int)gridPos.X, (int)gridPos.Y);
                else if (tileMap.FreeFarmTile((int)gridPos.X, (int)gridPos.Y, unit, GatherJob.SEARCH_RADIUS) is { } free)
                    cell = new CorePosition(free.X, free.Y);
                else
                    fieldFull = true;
            }

            if (site != null && unit.Core is CoreVillager)
            {
                AssignBuilder(unit, site);
            }
            else if (cell is { } source)
            {
                // Gleiche Ressource: die Traglast kommt mit, wie in AoE
                int carrying = unit.Job != null && unit.Job.Resource == tile.ResourceType.Value
                    ? unit.Job.Carrying : 0;
                unit.Job = new GatherJob(unit.OwnerId, tile.ResourceType.Value, source, carrying);
                FollowJob(unit);
            }
            else
            {
                // Laufbefehl - auch für den Bauern, für den das Feld voll ist: er stellt
                // sich daneben wie bei einem Gruppen-Laufbefehl
                bool spreadThis = spread || (isSource && unit.Core is CoreVillager);
                unit.Job = null;
                unit.TargetPosition = spreadThis
                    ? MoveStandPoint(gridPos, assigned.Count, assigned)
                    : GridToWorld(gridPos);
                if (spreadThis)
                    assigned.Add(unit.TargetPosition);
                // geplant nur mit dem Wissen des Spielers, damit ein Klick ins Schwarze nicht verrät, was darunter liegt
                unit.Path = tileMap.FindPathKnown(unit.OwnerId, unit.Position, unit.TargetPosition);
                if (unit.Path.Count == 0)
                    // Ziel-Kachel nicht begehbar (Wasser/Ruin): untätig statt ewig Moving.
                    unit.State = UnitState.Idle;
                else
                    unit.State = UnitState.Moving;
            }
        }

        if (fieldFull)
            Notify(ownerId, Lang.T(FIELD_FULL_MESSAGE));
    }

    /// <summary>Meldung, wenn für einen Bauern keine Feldkachel mehr frei ist.</summary>
    internal const string FIELD_FULL_MESSAGE = "Feld voll - je Feldkachel arbeitet ein Bauer";
}
