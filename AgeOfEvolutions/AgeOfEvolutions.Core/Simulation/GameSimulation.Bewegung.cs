using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using SeasonRules = AoE.Core.World.SeasonRules;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    internal bool StepAlongPath(Unit unit, float dt)
    {
        // Schiffe fahren nur auf Wasser (RTSGameplayScreen.Schiffe)
        if (unit.IsShip)
            return StepShip(unit, dt);

        // F15: Ein Gerät, das wegfährt, verliert seinen Reparatur-Auftrag —
        // die Arbeiter, die dort standen, werden untätig
        if (_deviceRepairs.Remove(unit))
            ReleaseDeviceRepairers(unit);

        // F15: Ein aufgebauter Tribok fährt erst, nachdem er den Balken
        // eingepackt hat — jeder Laufbefehl löst den Abbau aus, und während
        // Auf-/Abbau steht er still (der Weg bleibt erhalten).
        if (unit.Type == UnitType.Trebuchet && (unit.Deployed || unit.Deploying))
        {
            unit.Deployed = false;
            unit.Deploying = false;
            unit.DeployTimer = AoE.Core.Combat.SiegeRules.PACK_SECONDS;
            return false;
        }
        if (unit.Type == UnitType.Trebuchet && unit.DeployTimer > 0f)
            return false;   // Abbau läuft noch

        if (unit.Path.Count == 0)
        {
            unit.Pace = 0f;
            _marchFactor.Remove(unit);   // B3: Marsch vorbei, der Gleichschritt-Faktor wirkt nicht mehr
            return true;
        }

        // Neu geplant wird höchstens alle REPLAN_SECONDS - bei Hunderten Einheiten kostet eine Wegsuche
        // je Bild sonst mehr als alles andere zusammen
        unit.ReplanTimer -= dt;

        // über freies Land geradeaus statt im Zickzack der Kachelmitten
        // ein freier Laufbefehl, kein Sammel- oder Bauweg
        bool free = unit.Job == null && unit.BuildSite == null;

        // Zieh-Angriff zuerst planen: das Ziel läuft (Bogenschütze,
        // Dorfbewohner) oder der Standplatz hat sich verschoben — wenn
        // der aktuelle Ziel-Endpunkt mindestens so nah ist wie der
        // erste Schritt des alten Weges, wird der Weg direkt auf das
        // jetzt-aktuelle Ziel neu geplant. Sonst läuft der Angreifer
        // den ersten Weg bis zum Ende und erreicht ein Ziel, das längst
        // weg ist (das "läuft ins Leere"-Symptom).
        if (free && unit.UnitTarget is { } uTarget && uTarget.State != UnitState.Dead)
        {
            // Re-Plan auf dem STANDPUNKT (Abstand halten + Platz im Verband),
            // nicht auf dem Ziel selbst: der Angreifer hält Abstand
            // (Nahkampf) bzw. Bogenvorlage (Fernkampf) — und läuft nicht
            // auf das Ziel auf, das längst weg ist. Nur auf ein Ziel, das der
            // Besitzer sieht (Bugliste 2026-12-19, 10): sonst läuft er seinen
            // Weg zu Ende, und HandleAttack schickt ihn zur Stelle, an der er
            // es zuletzt sah.
            if (SeesTarget(unit, uTarget) && ReplanDue(unit, uTarget.Position))
            {
                var desiredPath = PathToStand(unit, AttackStandPoint(unit, uTarget));
                if (desiredPath.Count > 0)
                    unit.Path = desiredPath;
            }
        }
        else if (free && unit.AttackTarget is not null)
        {
            var b = unit.AttackTarget;
            if (unit.ReplanTimer <= 0f && tileMap.Buildings.Contains(b) && AttackStand(unit, b) is { } stand2
                && ReplanDue(unit, stand2))
            {
                var desiredPath = tileMap.FindPath(unit.Position, stand2);
                if (desiredPath.Count > 0)
                    unit.Path = desiredPath;
            }
        }
        else if (free && unit.PreyTarget is not null && unit.AttackPower > 0)
        {
            // F11: Das fliehende Reh zieht weg - der Jäger plant seinen Weg wie auf
            // ein laufendes Einheitenziel neu auf den aktuellen Standpunkt, sonst
            // steht er am leeren Ort des letzten Sichtkontakts.
            if (unit.ReplanTimer <= 0f && LivePrey(unit) is { } prey)
            {
                Vector2 desired = PreyStandPoint(unit, PreyCenter(prey.X, prey.Y));
                if (ReplanDue(unit, desired))
                {
                    var desiredPath = tileMap.FindPath(unit.Position, desired);
                    if (desiredPath.Count > 0)
                        unit.Path = desiredPath;
                }
            }
        }

        while (unit.Path.Count >= 2 && tileMap.IsSegmentWalkable(unit.Position, unit.Path[1], 6f, free ? unit.OwnerId : null))
            unit.Path.RemoveAt(0);

        var nextPosition = unit.Path[0];
        var direction = nextPosition - unit.Position;
        var distance = direction.Length();

        if (distance < 2)
        {
            // Durch eine Mauerlücke geht es nur genau über die Ecke
            if (tileMap.IsWallGap(nextPosition))
                unit.Position = nextPosition;
            unit.Path.RemoveAt(0);
            return false;
        }

        // anfahren, vor dem Ziel abbremsen
        float remaining = distance;
        for (int i = 1; i < unit.Path.Count; i++)
            remaining += Vector2.Distance(unit.Path[i - 1], unit.Path[i]);
        unit.Pace = Gait.Approach(unit.Pace, Gait.ArrivalSpeed(remaining), dt);
        var before = tileMap.WorldToGrid(unit.Position);
        // Auf Wegen (Stufe 1 und höher, C12) laufen Einheiten 20 % schneller
        // als auf der Wiese — der Status der Kachel unter den Füßen zählt.
        var unterFuss = tileMap.GetTile((int)before.X, (int)before.Y);
        float wegBonus = unterFuss is { RoadLevel: >= 1 } ? 1.2f : 1f;
        // JZ4: Schnee bremst um bis zu 15 % - nicht auf Wegen und Trampelpfaden, nicht auf dem Wasser
        float schnee = unit.IsShip || unterFuss is null or { Type: TileType.Water } ? 1f
            : SeasonRules.SpeedFactor(tileMap.SnowCover, unterFuss.RoadLevel >= 1 || unterFuss.IsPath, tileMap.Climate);
        // B3: Gleichschritt — das Tempo bleibt unter dem Marsch-Faktor
        float step = unit.MovementSpeed * 40 * MarchPace(unit, unit.Pace) * dt * _unitSpeed * wegBonus * schnee;
        var next = StepTo(unit.Position, nextPosition, step);
        var nextCell = tileMap.WorldToGrid(next);
        // dort ist etwas, das die Einheit erst jetzt sieht: nicht betreten, neuen Weg suchen
        if (nextCell != before && !tileMap.IsWalkable((int)nextCell.X, (int)nextCell.Y) && !tileMap.IsWallGap(next))
        {
            unit.Path = free ? tileMap.FindPathKnown(unit.OwnerId, unit.Position, unit.TargetPosition)
                             : tileMap.FindPath(unit.Position, unit.TargetPosition);
            return false;
        }
        unit.Position = next;
        PassWaypoint(unit);
        return false;
    }

    /// <summary>
    /// Ein Schritt auf <paramref name="point"/> zu, nie darüber hinaus: Der Server rechnet 20 Schritte je Sekunde, bei hohem Tempo
    /// sprang die Figur sonst ewig über den Punkt hin und her (Nutzer 2026-12-26: „bewegt sich sehr schnell aber nicht von der Stelle“).
    /// </summary>
    private static Vector2 StepTo(Vector2 from, Vector2 point, float step)
    {
        var way = point - from;
        float distance = way.Length();
        return step >= distance ? point : from + way / distance * step;
    }

    /// <summary>Genau auf einem Zwischenpunkt geht es im nächsten Schritt gleich weiter, ohne dort einen Schritt lang zu stehen.</summary>
    private static void PassWaypoint(Unit unit)
    {
        if (unit.Path.Count >= 2 && unit.Position == unit.Path[0])
            unit.Path.RemoveAt(0);
    }
}
