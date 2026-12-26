using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    internal const float ARROW_SPEED = 260f;        // Weltpixel je Sekunde
    internal const float ARROW_MIN_FLIGHT = 0.15f;
    internal const float ARROW_MAX_FLIGHT = 0.6f;

    // F15: Steine von Katapult und Tribok fliegen langsamer und in höherem Bogen
    internal const float STONE_SPEED = 200f;        // Weltpixel je Sekunde
    internal const float STONE_MIN_FLIGHT = 0.45f;
    internal const float STONE_MAX_FLIGHT = 1.3f;

    /// <summary>
    /// Flugzeit eines Pfeils über distance Weltpixel.
    /// VERTRAG: MathHelper.Clamp(distance / ARROW_SPEED, ARROW_MIN_FLIGHT, ARROW_MAX_FLIGHT).
    /// </summary>
    internal static float ArrowFlight(float distance) => MathHelper.Clamp(distance / ARROW_SPEED, ARROW_MIN_FLIGHT, ARROW_MAX_FLIGHT);

    /// <summary>
    /// Flugzeit eines Steins über distance Weltpixel (F15).
    /// VERTRAG: MathHelper.Clamp(distance / STONE_SPEED, STONE_MIN_FLIGHT, STONE_MAX_FLIGHT).
    /// </summary>
    internal static float StoneFlight(float distance) => MathHelper.Clamp(distance / STONE_SPEED, STONE_MIN_FLIGHT, STONE_MAX_FLIGHT);

    /// <summary>
    /// Wohin ein Schütze zielt: auf die Brust einer Figur oder in die Mitte eines Gebäudes.
    /// VERTRAG: unit.UnitTarget nicht null: dessen Position + Vector2(0, -10). Sonst unit.AttackTarget
    /// b nicht null: Vector2((b.X + b.Width / 2f) * tileMap.TileSize, (b.Y + b.Height / 2f) *
    /// tileMap.TileSize - tileMap.TileSize * 0.4f). Sonst LivePrey(unit) p nicht null (RT):
    /// PreyCenter(p.X, p.Y) + Vector2(0, -8). Sonst unit.Position.
    /// </summary>
    internal Vector2 ArrowTarget(Unit unit)
    {
        // auf die Brust einer Figur
        if (unit.UnitTarget is { } u)
            return u.Position + new Vector2(0, -10);
        // in die Mitte eines Gebäudes
        if (unit.AttackTarget is { } b)
            return new Vector2((b.X + b.Width / 2f) * tileMap.TileSize, (b.Y + b.Height / 2f) * tileMap.TileSize - tileMap.TileSize * 0.4f);
        // auf ein Raubtier: in den Rumpf über der Mitte seiner Kachel (RT)
        if (LivePrey(unit) is { } prey)
            return PreyCenter(prey.X, prey.Y) + new Vector2(0, -8);
        // sonst die eigene Position
        return unit.Position;
    }

    // Wo der Pfeil den Schützen verlässt (Bogenschuss, 2026-11-27): im Schussbild liegt die
    // Pfeilspitze bei voll gespanntem Bogen 10,6 Weltpixel vor der Mitte und 18,8 über den Füßen
    // (Figur 24 hoch), der Griff 8 vor der Mitte - der Pfeil startet dazwischen am Bogen.
    // Vorher (A3) lag der Punkt bei (5, -13), mitten in der Brust.
    internal const float ARROW_ORIGIN_X = 9f;
    internal const float ARROW_ORIGIN_Y = -19f;

    /// <summary>
    /// Wo ein Pfeil den Schützen verlässt: am Bogen, auf der Seite des Ziels (Bogenschuss).
    /// VERTRAG: unit.Position + new Vector2(to.X &lt; unit.Position.X ? -ARROW_ORIGIN_X : ARROW_ORIGIN_X,
    /// ARROW_ORIGIN_Y).
    /// </summary>
    internal static Vector2 ArrowOrigin(Unit unit, Vector2 to)
    {
        // am Bogen, auf der Seite des Ziels
        return unit.Position + new Vector2(to.X < unit.Position.X ? -ARROW_ORIGIN_X : ARROW_ORIGIN_X, ARROW_ORIGIN_Y);
    }

    /// <summary>
    /// Für eine Einheit, deren Schlagtakt eben von before auf unit.AttackTimer gestiegen ist (A3): ein
    /// Fernkämpfer lässt den Pfeil so los, dass er genau beim Treffer ankommt - wenn AttackTimer
    /// BuildingCombat.RELOAD_SECONDS erreicht. Der Treffer selbst bleibt, wo er ist.
    /// VERTRAG: nichts, wenn unit.AttackType != AttackType.Ranged. Sonst to = ArrowTarget(unit);
    /// from = ArrowOrigin(unit, to) (am Bogen); flight =
    /// ArrowFlight(Abstand(from, to)); launch = AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS - flight.
    /// Gilt before &lt; launch und unit.AttackTimer &gt;= launch: _arrows bekommt new Arrow { From = from,
    /// To = to, Flight = MathF.Max(1f / 60f, RELOAD_SECONDS - unit.AttackTimer), Fletched =
    /// PlayerOf(unit).Techs.IsResearched(Tech.Fletching) } (Age 0) - die Forschung des Spielers,
    /// dem der Schütze gehört, nicht die des Gegners (A4).
    /// F15: Katapult und Tribok (StoneOf(unit.Type) &gt; 0) werfen stattdessen einen Stein: from =
    /// StoneLaunchPoint(unit, to) (Becher bzw. Schlinge), flight = StoneFlight(Abstand), Stone =
    /// StoneOf(unit.Type); sonst gilt alles wie beim Pfeil.
    /// </summary>
    internal void MaybeLaunchArrow(Unit unit, float before)
    {
        // nur Fernkämpfer schießen Pfeile
        if (unit.AttackType != AttackType.Ranged)
            return;
        // Bogen und Ziel, Flugzeit so, dass der Pfeil beim Treffer ankommt - Katapult und Tribok
        // werfen einen Stein aus Becher oder Schlinge (F15)
        Vector2 to = ArrowTarget(unit);
        int stone = StoneOf(unit.Type);
        Vector2 from = stone > 0
            ? StoneLaunchPoint(unit, to)
            : ArrowOrigin(unit, to);
        float flight = stone > 0 ? StoneFlight(Vector2.Distance(from, to)) : ArrowFlight(Vector2.Distance(from, to));
        float launch = AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS - flight;
        // der Schlagtakt hat die Abschusszeit ueberquert: Pfeil loslassen
        if (before < launch && unit.AttackTimer >= launch)
            Emit(new SimEvent.Projectile(
                from,
                to,
                MathF.Max(1f / 60f, AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS - unit.AttackTimer),
                // nach „Befiederte Pfeile“ fliegt das bessere Bild - je Spieler
                PlayerOf(unit).Techs.IsResearched(AoE.Core.Economy.Tech.Fletching),
                stone));
    }
}
