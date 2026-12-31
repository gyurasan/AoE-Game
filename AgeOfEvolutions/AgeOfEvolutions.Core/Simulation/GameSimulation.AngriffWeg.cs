using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using CoreVillager = AoE.Core.Entities.Villager;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>So nah (Kacheln) kommt eine Einheit an die Stelle, an der sie ihr befohlenes Ziel zuletzt sah,
    /// bevor sie dort aufgibt.</summary>
    internal const float CHASE_ARRIVE_TILES = 1f;

    /// <summary>
    /// Sieht der Besitzer von <paramref name="unit"/> ihr Ziel <paramref name="target"/>? Ja: die Einheit merkt
    /// sich Ziel und Ort (ChaseSeenTarget, ChaseSeenAt).
    /// </summary>
    internal bool SeesTarget(Unit unit, Unit target)
    {
        var g = tileMap.WorldToGrid(target.Position);
        if (!tileMap.IsTileVisible((int)g.X, (int)g.Y, unit.OwnerId))
            return false;
        unit.ChaseSeenTarget = target;
        unit.ChaseSeenAt = target.Position;
        return true;
    }

    /// <summary>
    /// Wohin eine Einheit ihrem Einheitenziel nachläuft (Bugliste 2026-12-19, 10: „Vier Milizen liefen einem
    /// Fliehenden quer über die Karte nach, ohne ihn zu sehen; das verrät auch, wo er ist“).
    /// VERTRAG: target.Position, wenn der Besitzer das Ziel sieht (<see cref="SeesTarget"/>). Sonst null
    /// (aufgeben), wenn das Ziel selbst gewählt war (AutoTarget, wie seit 2026-11-01), wenn die Einheit dieses
    /// Ziel nie gesehen hat (ChaseSeenTarget nicht target) oder wenn sie der Stelle, an der sie es zuletzt sah,
    /// schon auf <see cref="CHASE_ARRIVE_TILES"/> nah ist; sonst diese Stelle (ChaseSeenAt).
    /// </summary>
    internal Vector2? ChasePoint(Unit unit, Unit target)
    {
        if (SeesTarget(unit, target))
            return target.Position;
        if (unit.AutoTarget || unit.ChaseSeenTarget != target
            || Vector2.Distance(unit.Position, unit.ChaseSeenAt) <= CHASE_ARRIVE_TILES * tileMap.TileSize)
            return null;
        return unit.ChaseSeenAt;
    }

    /// <summary>Die Verfolgung endet: kein Ziel, kein Weg, untätig.</summary>
    internal static void GiveUpChase(Unit unit)
    {
        unit.UnitTarget = null;
        unit.AutoTarget = false;
        unit.ChaseSeenTarget = null;
        unit.Path.Clear();
        unit.State = UnitState.Idle;
    }

    /// <summary>
    /// Weg zum Standpunkt eines Angriffs. FindPath liefert innerhalb derselben Kachel einen
    /// leeren Weg - liegt der Standpunkt in der eigenen Kachel, dann ein einziger Schritt
    /// direkt dorthin. Sonst blieb ein Angreifer 1-2 Kacheln vor dem Gegner untätig stehen
    /// (AttackUnit: kein Weg, nicht in Reichweite) oder lief auf der Stelle (2026-11-01).
    /// </summary>
    internal List<Vector2> PathToStand(Unit unit, Vector2 stand)
    {
        // Ein Schiff fährt an die erreichbare Wasserkachel, die dem Standpunkt am nächsten liegt
        if (unit.IsShip)
            return tileMap.FindShipPath(unit.Position, stand);
        var path = tileMap.FindPath(unit.Position, stand);
        if (path.Count == 0 && tileMap.WorldToGrid(unit.Position) == tileMap.WorldToGrid(stand)
            && Vector2.Distance(unit.Position, stand) >= 2f)
            path.Add(stand);
        return path;
    }

    /// <summary>
    /// Der Weg einer <paramref name="unit"/> zum Angriff auf <paramref name="target"/>: zum Standplatz
    /// (AttackStandPoint); ist der versperrt (Baum, Gebäude, Wasser, Steilkante), ein Stück näher heran und
    /// zuletzt auf die Kachel des Gegners selbst - sie hält ohnehin an, sobald sie in Reichweite ist.
    /// Leer nur, wenn kein Weg zum Gegner führt oder die Einheit schon am Platz steht.
    /// </summary>
    internal List<Vector2> PathToAttack(Unit unit, Unit target)
    {
        var stand = AttackStandPoint(unit, target);
        var path = PathToStand(unit, stand);
        if (path.Count > 0 || InAttackRange(unit, target))
            return path;
        for (int i = 0; i < 2 && path.Count == 0; i++)
        {
            stand += (target.Position - stand) * 0.5f;
            path = PathToStand(unit, stand);
        }
        return path.Count > 0 ? path : PathToStand(unit, target.Position);
    }

    /// <summary>
    /// Bewegt die Einheit ein Stück auf ihrem Weg. Gibt true zurück, sobald
    /// der Weg abgelaufen ist.
    /// </summary>
    /// <summary>
    /// Einheiten-Angriff: eine angreifende Einheit (State Attacking) mit
    /// einem Units-Ziel hält den Schlagtakt (alle BuildingCombat.RELOAD_SECONDS)
    /// ein und führt den Schlag aus (Unit.Attack — Klassenebene, Konter-Dreieck
    /// via DamageCalculator). Tote Einheiten werden nicht hier entfernt (wir
    /// iterieren gerade über units) — der Aufräumer am Ende von UpdateUnits tut das.
    /// </summary>
    internal void HandleAttack(Unit unit, float dt)
    {
        if (unit.UnitTarget is not { } target)
        {
            unit.State = UnitState.Idle;
            return;
        }
        if (target.State == UnitState.Dead)
        {
            unit.UnitTarget = null;
            unit.State = UnitState.Idle;
            return;
        }

        if (unit.AttackPower <= 0)
        {
            // Kein Angriff (z. B. Dorfbewohner) — nur stehen
            return;
        }

        // F15: Der Tribok wirft nur gegen Gebäude — ein Einheitenziel (etwa aus
        // einem alten Spielstand) lässt er fallen und steht untätig.
        if (AoE.Core.Combat.SiegeRules.OnlyBuildings(unit.Core.Type))
        {
            unit.UnitTarget = null;
            unit.State = UnitState.Idle;
            return;
        }

        // In Reichweite? (Chebyshev, pixelgenau — gleiche Rechnung wie der
        // Standpunkt, an dem die Einheit hält, siehe InAttackRange)
        bool inRange = InAttackRange(unit, target);

        // F15: Mindestreichweite — steht ein Feind näher als die Mindestwurfweite
        // (Mangonel 3 Kacheln), wirft das Gerät nicht, sondern weicht auf den
        // Abstand zurück; von dort gilt die ganz normale Reichweiten-Regel.
        float minPx = AoE.Core.Combat.SiegeRules.MinRangeTiles(unit.Core.Type) * tileMap.TileSize;
        if (minPx > 0f)
        {
            float ddx = unit.Position.X - target.Position.X;
            float ddy = unit.Position.Y - target.Position.Y;
            float dist = MathF.Sqrt(ddx * ddx + ddy * ddy);
            if (dist < minPx)
            {
                var away = dist > 0.01f ? new Vector2(ddx, ddy) / dist : new Vector2(1f, 0f);
                var back = target.Position + away * (minPx + _combatSpacingTiles * tileMap.TileSize);
                unit.Path = PathToStand(unit, back);
                unit.State = UnitState.Moving;
                return;
            }
        }
        if (!inRange)
        {
            // Ziel außer Sicht des Besitzers: ein selbst gewähltes gibt sie auf, statt ihm in den Nebel
            // nachzulaufen (2026-11-01); einem befohlenen läuft sie nur bis zur Stelle nach, an der sie es
            // zuletzt sah, und gibt dort auf (Bugliste 2026-12-19, 10)
            if (ChasePoint(unit, target) is not { } chase)
            {
                GiveUpChase(unit);
                return;
            }
            if (chase != target.Position)
            {
                unit.Path = PathToStand(unit, chase);
                if (unit.Path.Count == 0)
                    GiveUpChase(unit);
                else
                    unit.State = UnitState.Moving;
                return;
            }

            // Zum STANDPUNKT laufen (Abstand zum Gegner, Platz im Verband),
            // nicht auf das Ziel — sonst stapeln sich alle aufeinander,
            // und Bogenschützen ginge die Bogenvorlage verloren.
            unit.Path = PathToAttack(unit, target);
            // Zwischen Wasser und Land führt oft kein Weg in Reichweite: dann aufgeben,
            // statt jedes Bild neu zu planen (Schiffe, RTSGameplayScreen.Schiffe)
            if (unit.Path.Count == 0 && (unit.IsShip || target.IsShip))
            {
                unit.UnitTarget = null;
                unit.AutoTarget = false;
                unit.State = UnitState.Idle;
                return;
            }
            unit.State = UnitState.Moving;
            return;
        }

        float before = unit.AttackTimer;
        unit.AttackTimer += dt;
        // Ein Schütze lässt den Pfeil so los, dass er beim Treffer ankommt (A3)
        MaybeLaunchArrow(unit, before);
        if (unit.AttackTimer >= AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS)
        {
            unit.AttackTimer -= AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS;
            int hitDamage = unit.Attack(target);
            // F15: Flächenschaden — Mangonel und Tribok treffen beim Schlag auch
            // gegnerische Einheiten binnen dem Radius um das Getroffene.
            ApplySiegeSplash(unit, target.Position,
                AoE.Core.Combat.SiegeRules.SplashDamage(hitDamage));
            RegisterDamageTaken(target.OwnerId, target.Position);

            // Der Bogen erklingt beim Schützen, Hieb und Klinge beim Getroffenen
            EmitSound(UnitHitSound(unit, target),
                      unit.AttackType == AttackType.Ranged ? unit.Position : target.Position);

            // AUTOMATISCHE GEGENWEHR (Nutzer 2026-10-11: „wenn ein Soldat
            // angegriffen wird, muss er sich automatisch wehren"). Der
            // Getroffene schlägt zurück, sobald er (a) überhaupt angreifen
            // kann (AttackPower > 0) und (b) noch kein eigenes Ziel hat: dann
            // bricht er aus Sammel-/Baustellung aus und greift den Angreifer
            // an. Ist er schon selbst auf ein Ziel angesetzt (UnitTarget/
            // AttackTarget gesetzt), bleibt sein Ziel unverändert — kein
            // Abbrechen beim laufenden Kampf. Einheit-gegen-Einheit-Schaden
            // läuft an genau dieser Stelle durch (HandleAttack ruft unit.Attack),
            // daher deckt dieser Hook jeden Angriffsablauf ab: Klick-Auswahl,
            // KI-Befehl und die K6-TZ-Defense.
            // DORFBEWOHNER (Nutzer 2026-11-08: „Dorfbewohner sollten flüchten
            // nicht angreifen da sie keine Krieger sind"): statt der Gegenwehr
            // die Flucht (StartFlee); auf Befehl angreifende wehren sich weiter
            // (dann ist UnitTarget gesetzt und dieser Hook greift nicht).
            if (!Allied(target.OwnerId, unit.OwnerId)
                && target.UnitTarget == null
                && target.AttackTarget == null
                && target.State != UnitState.Dead)
            {
                if (target.Core is CoreVillager)
                    StartFlee(target, unit);
                else if (target.AttackPower > 0)
                    AttackUnit(new List<Unit> { target }, unit);
            }

            // Tote Einheit: nicht hier entfernen (Units-Liste wird gerade
            // von UpdateUnits iteriert) — der Aufräumer übernimmt.
        }
    }
}
