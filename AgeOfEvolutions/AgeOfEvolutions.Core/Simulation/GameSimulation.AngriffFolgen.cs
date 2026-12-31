using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Ein Gebäude ist zerstört (K2).
    /// VERTRAG: tileMap.RemoveBuilding(b); jede Einheit, die es angriff oder an ihm baute
    /// (AttackTarget oder BuildSite gleich b), lässt davon ab (beides null, Path leer,
    /// State Idle); war es ausgewählt, ist nichts mehr ausgewählt (selectedBuilding null);
    /// die Leiste meldet "{b.Type} zerstört" (ShowHudMessage). Forscht es gerade, bricht die
    /// Forschung ab (P2): b.Research.Cancel mit Techs und Resources seines Besitzers - sie ist
    /// wieder offen, die Kosten kommen zurück.
    /// </summary>
    internal void DestroyBuilding(Building b)
    {
        // Es stürzt hörbar ein: die Mitte der Grundfläche in Weltpixeln
        EmitSound("einsturz", new Vector2((b.X + b.Width / 2f) * tileMap.TileSize,
                                         (b.Y + b.Height / 2f) * tileMap.TileSize));
        // Forscht es gerade, bricht die Forschung ab (P2): die Kosten kommen
        // dem Besitzer zurück
        var owner = PlayerById(b.OwnerId);
        b.Research.Cancel(owner.Techs, owner.Resources);
        tileMap.RemoveBuilding(b);
        // Es stürzt sichtbar ein (A2), und die Auswahl lässt es los - beides stellt der
        // Bildschirm dar
        Emit(new SimEvent.BuildingDestroyed(b));
        // Die Reliquien eines Klosters liegen danach in den Trümmern (F16)
        foreach (var relic in tileMap.Relics.Where(r => r.Home == b).ToList())
            tileMap.DropRelic(relic, BuildingCenter(b));

        // Alle Einheiten, die es angriffen oder an ihm bauten, lassen davon ab
        foreach (var unit in units)
        {
            if (unit.AttackTarget != b && unit.BuildSite != b)
                continue;
            unit.AttackTarget = null;
            unit.BuildSite = null;
            unit.Path.Clear();
            unit.State = UnitState.Idle;
        }

        NotifyAll(Lang.F("{0} zerstört", Lang.T(b.Type)), BuildingCenter(b));
    }

    /// <summary>
    /// Tötet eine Einheit endgültig ab: aus den Listen (tileMap + Player)
    /// entfernen, alle angreifenden Einheiten abziehen. <paramref name="victim"/>
    /// muss Health 0 / State Dead haben — das prüft der Aufrufer.
    /// </summary>
    internal void DestroyUnit(Unit victim)
    {
        // Wer stirbt, fällt hörbar
        EmitSound("tod", victim.Position);
        victim.State = UnitState.Dead;
        var owner = PlayerById(victim.OwnerId);
        // Sinkt ein Schiff, ertrinken alle an Bord
        if (victim.IsShip)
            SinkPassengers(victim, owner);

        // Aus allen Listen nehmen. Achtung: units ist alias auf
        // tileMap.Units (ein und dieselbe Liste) — daher nur ein Remove.
        owner.RemoveUnit(victim);      // Populations-Zähler + Player-Liste
        if (units.Contains(victim))
            units.Remove(victim);
        // Ein fliehender Dorfbewohner stirbt: sein Flucht-Zustand geht weg (B2)
        _flee.Remove(victim);
        // Ein Mönch stirbt: seine Reliquie fällt zu Boden (F16)
        if (victim.Relic != null)
            tileMap.DropRelic(victim.Relic, victim.Position);

        // Alle, die gegen sie angriffen: nicht einfach aufhören (Idle), sondern
        // solange weiterkämpfen, bis keine Feinde mehr in der Nähe sind
        // (Nutzer 2026-10-11: „Der Soldat darf dann nicht nach dem ersten einfach
        // aufhören solange noch Gegner da sind").
        foreach (var unit in units)
            if (unit.UnitTarget == victim)
                NextTarget(unit);

        // Die Auswahl lässt sie los (Bildschirm)
        Emit(new SimEvent.UnitRemoved(victim));

        NotifyAll(Lang.F("{0} besiegt", Lang.T(UnitName(victim.Type, victim.OwnerId))), victim.Position);
    }

    /// <summary>Steht die Landeinheit auf einer Seekachel, die im Winter zufriert?</summary>
    internal bool OnLake(Unit u)
        => u.State != UnitState.Dead && !u.IsShip
           && tileMap.IsFreezingLake((int)(u.Position.X / tileMap.TileSize), (int)(u.Position.Y / tileMap.TileSize));

    /// <summary>
    /// Das Eis ist gebrochen: jede Landeinheit, die noch auf dem See steht, ertrinkt (beide Seiten).
    /// Jedem Betroffenen sagt es die Leiste.
    /// </summary>
    internal void DrownOnBrokenIce()
    {
        var lost = new int[players.Length];
        foreach (var u in units.Where(OnLake).ToList())
        {
            lost[u.OwnerId]++;
            DestroyUnit(u);
        }
        for (int owner = 0; owner < lost.Length; owner++)
            if (lost[owner] > 0)
                Notify(owner, lost[owner] == 1 ? Lang.T("Das Eis ist gebrochen – eine Einheit ist ertrunken")
                                               : Lang.F("Das Eis ist gebrochen – {0} Einheiten sind ertrunken", lost[owner]));
    }

    /// <summary>
    /// Flächenschaden der Wurfgeräte (F15): beim Einschlag eines Mangonel- oder
    /// Tribok-Schusses trifft <paramref name="splash"/> (Schadenswert, siehe
    /// SiegeRules.SplashDamage) auch feindliche EINHEITEN binnen
    /// <see cref="AoE.Core.Combat.SiegeRules.SplashRadiusTiles"/> Luftlinie um
    /// <paramref name="center"/> — Schiffe und der Getroffene selbst nicht
    /// (der bekam den vollen Schlag). Tote Einheiten räumt der Aufräumer am
    /// Ende von UpdateUnits; Verbündete bleiben verschont (kein Beschuss
    /// eigener Leute, wie in AoE). Kein Schallsignal pro Nebenperson — das
    /// überhört im Getümmel sonst nichts, rauscht aber bei jedem Wurf.
    /// </summary>
    internal void ApplySiegeSplash(Unit attacker, Vector2 center, int splash)
    {
        if (splash <= 0)
            return;
        float radius = AoE.Core.Combat.SiegeRules.SplashRadiusTiles(attacker.Core.Type) * tileMap.TileSize;
        if (radius <= 0f)
            return;
        foreach (var u in units)
        {
            if (Allied(u.OwnerId, attacker.OwnerId) || u.State == UnitState.Dead || u.IsShip)
                continue;
            if (Vector2.Distance(u.Position, center) > radius)
                continue;
            u.Health = Math.Max(0, u.Health - splash);
            if (u.Health == 0)
                u.State = UnitState.Dead;
            RegisterDamageTaken(u.OwnerId, u.Position);
        }
    }
}
