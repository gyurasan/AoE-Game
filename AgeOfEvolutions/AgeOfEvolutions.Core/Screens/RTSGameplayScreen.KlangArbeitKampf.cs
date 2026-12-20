using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using CoreVillager = AoE.Core.Entities.Villager;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Trifft ein Werkzeug zwischen den Animationszeiten t - dt und t auf? SwingAngle
    /// schlägt am Ende jedes Takts auf - dort, wo t * rate eine ganze Zahl erreicht.
    /// VERTRAG: false, wenn dt &lt;= 0; sonst true genau dann, wenn
    /// MathF.Floor(t * rate) größer als MathF.Floor((t - dt) * rate) ist.
    /// </summary>
    internal static bool StrikeLanded(float t, float dt, float rate)
        => dt > 0f && MathF.Floor(t * rate) > MathF.Floor((t - dt) * rate);

    /// <summary>
    /// Welches Geräusch macht <paramref name="unit"/> gerade bei der Arbeit?
    /// VERTRAG: null, wenn unit kein Dorfbewohner ist (unit.Core is not CoreVillager).
    /// State Building: "hammer". Sonst nur in der Sammelphase (unit.Job?.Phase ==
    /// GatherPhase.Gathering), nach unit.Job.Resource: Wood "axt"; Stone und Gold
    /// "spitzhacke"; Food nach der Quelle auf der Kachel unit.Job.Source
    /// (tileMap.GetTile(x, y)?.Food): FoodSource.Farm "erde", FoodSource.Berries "rascheln",
    /// jede andere Quelle null (Angel und Fleisch klingen nicht). In jedem anderen Fall null.
    /// </summary>
    private string WorkSoundFor(Unit unit)
    {
        // Nur Dorfbewohner arbeiten mit Werkzeugen
        if (unit.Core is not CoreVillager)
            return null;

        // Am Bau hämmert es
        if (unit.State == UnitState.Building)
            return "hammer";

        // Sonst nur in der Sammelphase
        if (unit.Job is not { Phase: GatherPhase.Gathering } job)
            return null;

        return job.Resource switch
        {
            Resource.Wood => "axt",
            Resource.Stone or Resource.Gold => "spitzhacke",
            Resource.Food => tileMap.GetTile(job.Source.X, job.Source.Y)?.Food switch
            {
                FoodSource.Farm => "erde",
                FoodSource.Berries => "rascheln",
                _ => null,   // Angel und Fleisch klingen nicht
            },
            _ => null,
        };
    }

    /// <summary>
    /// Werkzeugschläge hörbar machen: jeder arbeitende Dorfbewohner schlägt im Takt seiner
    /// Animation auf (DrawVillager, SwingAngle), und genau dann klingt es.
    /// VERTRAG: für jede Einheit in units mit WorkSoundFor(unit) nicht null, die nicht läuft
    /// (_unitMotion.GetValueOrDefault(unit).MovingFor &lt;= 0): t = animationTime +
    /// (unit.GetHashCode() &amp; 0xFF) / 40f - derselbe Takt wie in DrawVillager -, rate =
    /// ToolStyles[ToolFor(unit)].Rate; gilt StrikeLanded(t, dt, rate), dann
    /// EmitSound(WorkSoundFor(unit), unit.Position). Update ruft es direkt nach
    /// UpdateUnitMotion auf - animationTime ist dann schon um dt weiter.
    /// </summary>
    private void UpdateWorkSounds(float dt)
    {
        foreach (var unit in units)
        {
            // Das Geräusch einmal ermitteln und merken
            if (WorkSoundFor(unit) is not { } sound)
                continue;

            // Wer läuft, schlägt nicht im Takt zu
            if (_unitMotion.GetValueOrDefault(unit).MovingFor > 0f)
                continue;

            // Derselbe Takt wie in DrawVillager
            float t = animationTime + (unit.GetHashCode() & 0xFF) / 40f;
            float rate = ToolStyles[ToolFor(unit)].Rate;
            if (StrikeLanded(t, dt, rate))
                EmitSound(sound, unit.Position);
        }
    }

    /// <summary>
    /// Welches Geräusch macht ein Treffer von <paramref name="attacker"/> auf
    /// <paramref name="target"/>?
    /// VERTRAG: "bogen", wenn attacker ein Fernkämpfer ist (attacker.AttackType ==
    /// AttackType.Ranged). Sonst "schwert", wenn beide bewaffnete Nahkämpfer sind - kein
    /// Dorfbewohner (Core is not CoreVillager), AttackPower &gt; 0 und AttackType ==
    /// AttackType.Melee -, da klirren die Klingen; in jedem anderen Fall "treffer".
    /// </summary>
    internal static string UnitHitSound(Unit attacker, Unit target)
    {
        // Bewaffneter Nahkämpfer: kein Dorfbewohner, AttackPower > 0 und AttackType Melee
        static bool Armed(Unit u)
            => u.Core is not CoreVillager && u.AttackPower > 0 && u.AttackType == AttackType.Melee;

        // Fernkämpfer: der Bogen
        if (attacker.AttackType == AttackType.Ranged)
            return "bogen";
        // Beide bewaffnete Nahkämpfer: da klirren die Klingen
        if (Armed(attacker) && Armed(target))
            return "schwert";
        // In jedem anderen Fall
        return "treffer";
    }
}
