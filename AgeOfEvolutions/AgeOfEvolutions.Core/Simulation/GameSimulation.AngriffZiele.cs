using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Steht <paramref name="target"/> in Angriffreichweite von
    /// <paramref name="unit"/>? Euklidisch, pixelgenau, mit
    /// <see cref="COMBAT_SPACING_TILES"/>-Aufschlag, da der Standpunkt durch
    /// die Verbands-Abweichung bis COMBAT_SPACING_TILES vom idealen Punkt
    /// weichen darf. Der Standpunkt liegt höchstens stop + spacing vom Ziel,
    /// daher muss er hier liegen — die Einheit pendelt nicht zwischen
    /// „zu weit" und „zu nah". Der 0.25-px-Spielraum ist nur ein
    /// Gleitkomma-Sicherheitsrand.
    ///
    /// Euklidisch statt Chebyshev (Nutzer 2026-10-18: „der Soldat hat den
    /// Bogenschützen getroffen, obwohl er mehr als eine Kachel entfernt
    /// stand"): die Diagonale einer Kachel ist 1,41 Kacheln — Chebyshev
    /// zählte sie trotzdem als in Reichweite, der Nahkämpfer griff dann
    /// sichtbar über eine Kachel an. Euklidisch erreicht der Nahkampf
    /// höchstens Anhalt (0,5) + Abstand (0,5) = genau eine Kachel, der
    /// Bogen seinen Ring (4 + 0,5) — Kreise statt Kachel-Quadrate.
    /// </summary>
    internal bool InAttackRange(Unit unit, Unit target)
    {
        float range = AttackStopDistance(unit) + _combatSpacingTiles * tileMap.TileSize + 0.25f;
        float dx = target.Position.X - unit.Position.X;
        float dy = target.Position.Y - unit.Position.Y;
        return MathF.Sqrt(dx * dx + dy * dy) <= range;
    }

    /// <summary>
    /// Der nächstgelegene lebende Feind einer <paramref name="unit"/> innerhalb
    /// von <paramref name="maxRange"/> Weltpixeln, oder null. Feind heißt:
    /// anderer <c>OwnerId</c>, nicht tot. Dient zum Weiterkämpfen nach dem Tod
    /// des aktuellen Ziels (DestroyUnit): der Soldat fällt sofort auf den
    /// nächsten Gegner in der Nähe zurück, statt untätig zu stehen
    /// (Nutzer 2026-10-11).
    /// </summary>
    internal Unit NearestLiveEnemy(Unit unit, float maxRange)
    {
        Unit best = null;
        float bestDist = maxRange;
        foreach (var u in units)
        {
            if (Allied(u.OwnerId, unit.OwnerId) || u.State == UnitState.Dead)
                continue;
            float d = Vector2.Distance(u.Position, unit.Position);
            if (d <= bestDist)
            {
                bestDist = d;
                best = u;
            }
        }
        return best;
    }

    /// <summary>
    /// Das Ziel dieses Angreifers gibt es nicht mehr (gefallen, oder bekehrt und jetzt auf seiner Seite,
    /// F16): er greift den nächsten Feind in 6 Kacheln an, sonst steht er untätig.
    /// </summary>
    internal void NextTarget(Unit unit)
    {
        var next = NearestLiveEnemy(unit, maxRange: 6f * tileMap.TileSize);
        if (next != null)
        {
            // Weitermachen: neues Ziel + Standpunkt, ohne den ganzen
            // Angriffs-Befehl von vorn (AttackUnit würde auch Job/Build
            // rühren).
            unit.UnitTarget = next;
            unit.AttackTimer = 0f;
            unit.TargetPosition = next.Position;
            unit.Path = PathToAttack(unit, next);
            if (unit.Path.Count > 0) unit.State = UnitState.Moving;
            else if (InAttackRange(unit, next)) unit.State = UnitState.Attacking;
            else { unit.UnitTarget = null; unit.State = UnitState.Idle; }
        }
        else
        {
            unit.UnitTarget = null;
            unit.Path.Clear();
            unit.State = UnitState.Idle;
        }
    }
}
