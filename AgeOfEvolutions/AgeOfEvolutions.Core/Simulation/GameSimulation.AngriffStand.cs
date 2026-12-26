using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Wo sich eine Einheit hinstellt, um <paramref name="target"/> anzugreifen, in
    /// Weltkoordinaten, oder null.
    /// VERTRAG:
    /// - Kandidaten sind begehbare Kacheln (tileMap.IsWalkable), deren Abstand zur Grundfläche
    ///   des Gebäudes in Kacheln (Chebyshev: max von waagrechtem und senkrechtem Abstand zum
    ///   Rechteck b.X .. b.X + b.Width - 1, b.Y .. b.Y + b.Height - 1) höchstens
    ///   max(1, unit.AttackRange) beträgt - Nahkampf also der Ring direkt um das Gebäude,
    ///   Fernkampf auch weiter weg.
    /// - Davon die, deren Mitte (GridToWorld) der Einheit am nächsten liegt.
    /// - Zurück kommt der Punkt dieser Kachel, der dem Gebäude (dem Rechteck seiner
    ///   Grundfläche in Weltpixeln) am nächsten liegt, mit 2 Pixeln Abstand zu den
    ///   Kachelrändern - die Einheit steht am Gebäude, nicht mitten in der Kachel.
    /// </summary>
    internal Vector2? AttackStand(Unit unit, Building target)
    {
        int ts = tileMap.TileSize;
        int ring = Math.Max(1, unit.AttackRange);
        // F15: Mindestreichweite — der Mangonel nimmt keine Kacheln dentro des
        // inneren Rings (er würde zu nah stehen und nicht werfen können).
        int floorTiles = (int)Math.Ceiling(AoE.Core.Combat.SiegeRules.MinRangeTiles(unit.Core.Type));
        // Ein Schiff steht auf befahrbarem Wasser seines Gewässers statt auf begehbarem Land
        var shipCell = tileMap.WorldToGrid(unit.Position);
        int water = unit.IsShip ? tileMap.WaterRegion((int)shipCell.X, (int)shipCell.Y) : 0;

        // Begehbare Kacheln im Ring um die Grundfläche, deren Mitte der
        // Einheit am nächsten liegt
        Vector2? bestCell = null;
        float bestDistance = float.MaxValue;
        for (int x = target.X - ring; x <= target.X + target.Width - 1 + ring; x++)
        {
            for (int y = target.Y - ring; y <= target.Y + target.Height - 1 + ring; y++)
            {
                // Nur der Ring selbst, nicht das Innere der Grundfläche
                bool onRing = x < target.X || x >= target.X + target.Width
                            || y < target.Y || y >= target.Y + target.Height;
                bool standable = unit.IsShip
                    ? tileMap.IsNavigable(x, y) && tileMap.WaterRegion(x, y) == water
                    : tileMap.IsWalkable(x, y);
                if (!onRing || !standable)
                    continue;

                // F15: Kacheln innerhalb der Mindestreichweite des Geräts sind
                // verbotene Standplätze (Chebyshev-Abstand zur Grundfläche)
                if (floorTiles > 0)
                {
                    int dx = Math.Max(Math.Max(target.X - x, x - (target.X + target.Width - 1)), 0);
                    int dy = Math.Max(Math.Max(target.Y - y, y - (target.Y + target.Height - 1)), 0);
                    if (Math.Max(dx, dy) < floorTiles)
                        continue;
                }

                var cell = new Vector2(x, y);
                float distance = Vector2.DistanceSquared(GridToWorld(cell), unit.Position);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    bestCell = cell;
                }
            }
        }
        if (bestCell == null)
            return null;

        // Punkt in der Kachel, der der Grundfläche am nächsten liegt, mit
        // 2 Pixeln Abstand zu den Kachelrändern
        float left = bestCell.Value.X * ts + 2f;
        float right = (bestCell.Value.X + 1) * ts - 2f;
        float top = bestCell.Value.Y * ts + 2f;
        float bottom = (bestCell.Value.Y + 1) * ts - 2f;
        float px = MathHelper.Clamp(target.X * ts, left, right);
        float py = MathHelper.Clamp((target.Y + target.Height) * ts, top, bottom);
        return new Vector2(px, py);
    }

    // --- Einstellbare Spielwerte (Hauptmenü → Einstellungen) ----------------
    // Die Felder tragen die für DAS Spiel gültigen Werte. LoadContent liest sie
    // aus den Einstellungen — ohne ScreenManager (headless) behalten sie die
    // Defaults, also genau das bisherige Verhalten.
    // Kampf-Abstand, Verbands-Abstand und Kamera-Tempo sind seit 2026-12-13 keine
    // Optionen mehr (Nutzer: „Kamera pan, Verbands Abstand und Kampfabstand kannst du
    // rausnehmen (auf 0.5 lassen)“) - sie bleiben fest auf den Konstanten oben.
    internal readonly float _meleeStopTiles = MELEE_STOP_TILES;

    /// <summary>Anhalt-Entfernung in Weltpixeln: Nahkampf
    /// <see cref="MELEE_STOP_TILES"/>, Bogenschützen die eigene Bogenvorlage
    /// (Stats.Range in Kacheln) — sie greifen aus der Ferne, statt dicht
    /// ranzugehen (Nutzer 2026-10-11: „Bogenschützen müssen nicht in die
    /// Nähe des Gegners … Sie haben ja die Bogen", „ab zwei Häuser Abstand
    /// können sie schon angreifen").</summary>
    internal float AttackStopDistance(Unit unit)
        => (unit.AttackRange > 0 ? unit.AttackRange : _meleeStopTiles) * tileMap.TileSize;

    /// <summary>
    /// Der Punkt, an dem <paramref name="unit"/> gegen <paramref name="target"/>
    /// antritt: auf der Linie Ziel→Einheit in Anhalt-Entfernung, so halten
    /// Nahkämpfer Abstand statt auf dem Gegner zu stehen, und Bogenschützen
    /// schießen aus voller Bogenvorlage. Zusätzlich wird der Punkt radiale
    /// um <see cref="COMBAT_SPACING_TILES"/> von jeder anderen Verbündeten
    /// Einheit abgewichen — aber niemals über die (stop + spacing)-Reichweite,
    /// damit die Einheit dort angreifen kann, statt endlos umherzulaufen.
    /// Der Standpunkt wird bei jedem Pfadplan (AttackUnit, HandleAttack,
    /// StepAlongPath) neu gerechnet.
    /// </summary>
    internal Vector2 AttackStandPoint(Unit unit, Unit target)
    {
        var dir = unit.Position - target.Position;
        if (dir.Length() < 0.5f)
            dir = new Vector2(1, 0);        // exakt gleiche Lage: Seitenstand wählen
        dir.Normalize();
        var ideal = target.Position + dir * AttackStopDistance(unit);

        // Mindest-Abstand zu ALLEN anderen Kämpfern halten (2 Pässe, radial
        // begrenzt): Verbündete UND Gegner, sonst steht wieder jemand auf
        // jemandem (Nutzer: „Abstand nicht nur zu den eigenen Soldaten
        // sondern auch zu den Gegnern"). Die Ausweich darf nur so weit vom
        // Idealpunkt weg wie ein Mindest-Abstand, damit die Einheit in der
        // (stop + spacing)-Reichweite bleibt und angreifen kann, statt zu
        // pendeln.
        var stand = ideal;
        float gap = _combatSpacingTiles * tileMap.TileSize;
        for (int i = 0; i < 2; i++)
        {
            var push = Vector2.Zero;
            bool moved = false;
            foreach (var u in units)
            {
                if (ReferenceEquals(u, unit) || u.State == UnitState.Dead)
                    continue;
                var d = stand - u.Position;
                float dist = d.Length();
                if (dist < gap)
                {
                    // radial weg davon (fast gleiche Lage: radial vom Gegner)
                    var away = dist > 0.01f ? d / dist
                        : (stand - target.Position) / Math.Max(1f, (stand - target.Position).Length());
                    push += away * (gap - dist);
                    moved = true;
                }
            }
            if (!moved) break;
            stand += push;
        }

        // Radiale Begrenzung: die Ausweich darf nur so weit vom ideal Punkt
        // weg wie ein Mindest-Abstand (stop + spacing bleibt immer erreichbar)
        var offset = stand - ideal;
        if (offset.Length() > gap)
            stand = ideal + offset / offset.Length() * gap;

        // In der Karte halten
        return new Vector2(Math.Clamp(stand.X, 0f, tileMap.Width * tileMap.TileSize),
                           Math.Clamp(stand.Y, 0f, tileMap.Height * tileMap.TileSize));
    }
}
