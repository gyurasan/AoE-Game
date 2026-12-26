using System;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Welches Schlagbild im Lauf eines Schlags zu sehen ist, ab welchem Anteil an
    // BuildingCombat.RELOAD_SECONDS seit dem letzten Treffer (AttackTimer): erst durchziehen (6)
    // und zurücknehmen (7), dann bereit (0), ausholen (1), oben (2), über (3) und vor dem Kopf (4),
    // zuletzt der Hieb (5) - er trifft genau, wenn die Stärke sinkt und AttackTimer neu beginnt
    private static readonly (float From, int Frame)[] AttackTimeline =
    {
        (0f, 6), (0.06f, 7), (0.16f, 0), (0.62f, 1), (0.74f, 2), (0.84f, 3), (0.90f, 4), (0.95f, 5),
    };

    /// <summary>
    /// Das Schlagbild zum Schlagtakt <paramref name="timer"/> (Unit.AttackTimer, C4n).
    /// VERTRAG: f = timer / AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS, auf 0 bis höchstens
    /// 0,9999 begrenzt; Ergebnis ist Frame des letzten Eintrags in AttackTimeline, dessen From
    /// kleiner oder gleich f ist. Also 6 direkt nach einem Treffer, 5 kurz vor dem nächsten.
    /// </summary>
    private int AttackPhase(float timer)
    {
        // Anteil des Schlagtakts seit dem letzten Treffer, auf 0 bis 0,9999 begrenzt
        float f = Math.Clamp(timer / AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS, 0f, 0.9999f);
        // Frame des letzten Eintrags in AttackTimeline, dessen From kleiner oder gleich f ist
        int frame = AttackTimeline[0].Frame;
        foreach (var (from, fr) in AttackTimeline)
        {
            if (from <= f)
                frame = fr;
            else
                break;
        }
        return frame;
    }

    /// <summary>
    /// Merkt sich je Einheit, ob und wohin sie sich seit dem letzten Update
    /// bewegt hat - daraus wählt DrawVillager Gehen, Arbeiten oder Stehen und die
    /// Blickrichtung. Die kurze Nachlaufzeit verhindert Flackern, wenn eine
    /// Einheit ein einzelnes Bild lang stillsteht.
    /// </summary>
    private void UpdateUnitMotion(float dt)
    {
        animationTime += dt;
        foreach (var unit in units)
        {
            if (!_unitMotion.TryGetValue(unit, out var motion))
                motion.Last = unit.Position;
            var delta = unit.Position - motion.Last;
            bool moved = delta.LengthSquared() > 0.0001f;
            if (moved)
            {
                motion.Walked += delta.Length();
                motion.MovingFor = 0.15f;
            }
            else
            {
                motion.MovingFor = Math.Max(0f, motion.MovingFor - dt);
            }
            // Blickrichtung: die Figuren zeigen sich nur von der Seite, also
            // blickt die Einheit in die Seite, in die sie geht - und bei der
            // Arbeit zu dem, woran sie arbeitet, statt in die zuletzt gehabte
            // Richtung. toward ist der Weg zu dem Punkt, auf den sie zugeht
            // oder an dem sie arbeitet.
            var toward = Vector2.Zero;
            if (unit.Path.Count > 0)
                toward = unit.Path[unit.Path.Count - 1] - unit.Position;
            else if (unit.Job?.Phase == GatherPhase.Gathering)
                toward = sim.GridToWorld(new Vector2(unit.Job.Source.X, unit.Job.Source.Y)) - unit.Position;
            else if (unit.State == UnitState.Attacking && unit.AttackTarget is { } target)
            {
                // Blickrichtung zum Ziel: Mitte der Grundfläche des Gebäudes
                var center = new Vector2((target.X + target.Width / 2f) * tileMap.TileSize,
                                         (target.Y + target.Height / 2f) * tileMap.TileSize);
                toward = center - unit.Position;
            }
            else if (unit.State == UnitState.Attacking && unit.UnitTarget is { } foe)
            {
                // Blickrichtung zum angegriffenen Gegner (K7)
                toward = foe.Position - unit.Position;
            }
            else if (unit.State == UnitState.Attacking && sim.LivePrey(unit) is { } prey)
            {
                // Blickrichtung zum angegriffenen Raubtier (RT)
                toward = sim.PreyCenter(prey.X, prey.Y) - unit.Position;
            }
            else if (unit.State == UnitState.Healing && unit.HealTarget is { } patient)
            {
                // Der Mönch blickt den an, den er heilt (F16)
                toward = patient.Position - unit.Position;
            }
            else if (unit.State == UnitState.Converting && unit.ConvertTarget is { } convert)
            {
                // ... und den, den er bekehrt
                toward = convert.Position - unit.Position;
            }
            else if (unit.State == UnitState.Building && unit.BuildSite is { } site)
            {
                var center = new Vector2((site.X + site.Width / 2f) * tileMap.TileSize,
                                         (site.Y + site.Height / 2f) * tileMap.TileSize);
                toward = center - unit.Position;
            }
            motion.FacingLeft = Gait.FacingLeft(moved ? delta : Vector2.Zero, toward, motion.FacingLeft);
            motion.Last = unit.Position;
            _unitMotion[unit] = motion;
        }
    }

    /// <summary>
    /// Schlägt die Einheit gerade zu? Dann zeigt DrawVillager ihre Schlagbilder (C4n), statt sie
    /// als Ganzes vor- und zurückkippen zu lassen (K7, Nutzer 2026-10-11: "wieso wippt der
    /// Soldat, wenn er einen gegnerischen Dorfbewohner angreift, anstatt wie bei einem Gebäude
    /// die Waffe zu schwingen"). Bis K7 zählte nur ein Gebäude als Ziel.
    /// VERTRAG: true, wenn unit.State Attacking ist und die Einheit ein Ziel hat: ein Gebäude
    /// (AttackTarget nicht null), eine Einheit (UnitTarget nicht null und deren State nicht
    /// Dead) oder ein lebendes Raubtier (LivePrey(unit) nicht null, RT); sonst false. Ob sie gerade
    /// läuft und ob es Schlagbilder gibt, prüft DrawVillager.
    /// </summary>
    internal bool IsStriking(Unit unit)
        => unit.State == UnitState.Attacking
           && (unit.AttackTarget != null
               || (unit.UnitTarget is { } foe && foe.State != UnitState.Dead)
               || sim.LivePrey(unit) != null);

    /// <summary>
    /// Welches Laufbild eine Figur zeigt, die walked Welteinheiten gegangen ist:
    /// das Laufbild 0 bis Gait.WALK_FRAMES - 1, je Doppelschritt (2 * Gait.VILLAGER_STRIDE)
    /// alle acht Gehphasen - nach der Strecke, nicht nach der Uhr, damit die Füße nicht rutschen.
    /// </summary>
    private int VillagerWalkPhase(float walked) => Gait.WalkFrame(walked, Gait.VILLAGER_STRIDE, Gait.WALK_FRAMES);
}
