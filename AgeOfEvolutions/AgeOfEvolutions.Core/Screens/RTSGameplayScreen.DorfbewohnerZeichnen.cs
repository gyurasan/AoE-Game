using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using CoreVillager = AoE.Core.Entities.Villager;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const float TOOL_REST = -2.7f;   // auf der Schulter, der Kopf schräg hinten oben

    // Wie weit der Körper in jeder der acht Gehphasen tiefer steht als im Standbild, als Anteil
    // an der Bildhöhe (gemessen in tools/bilder/gang.py): unten, wenn die Beine gespreizt sind
    // (Phase 0 und 4), oben, wenn ein Bein am anderen vorbeischwingt. Werkzeug und Traglast
    // gehen mit
    private static readonly float[] VillagerWalkHub = { 0.033f, 0.023f, 0.007f, -0.006f, 0.034f, 0.022f, 0.005f, -0.005f };

    /// <summary>
    /// Dorfbewohner als Sprite mit Bewegung aus dem Code: beim Gehen wippt und
    /// pendelt er, beim Sammeln und Bauen holt er im Takt mit dem Werkzeug aus,
    /// im Stehen atmet er. Er blickt in Laufrichtung, steht mit den Füßen auf
    /// screenPos und ist size Pixel groß wie die Auswahl- und Trefferfläche.
    /// Was er trägt, zeigt ein Bündel in der Farbe des Rohstoffs auf dem Rücken.
    /// </summary>
    private void DrawVillager(SpriteBatch spriteBatch, Unit unit, Texture2D figure, Vector2 screenPos, int size, bool hover = false)
    {
        var motion = _unitMotion.GetValueOrDefault(unit);
        bool moving = motion.MovingFor > 0f;
        bool working = !moving && (unit.Job?.Phase == GatherPhase.Gathering || unit.State == UnitState.Building || unit.State == UnitState.Attacking);
        // Jede Einheit im eigenen Takt, sonst wippt das ganze Dorf im Gleichschritt
        float t = animationTime + (unit.GetHashCode() & 0xFF) / 40f;
        var tool = ToolFor(unit);
        // Ein Werkzeug haben nur Dorfbewohner - Soldaten tragen ihre Waffe im Bild
        bool hasTool = unit.Core is CoreVillager && _toolSprites.ContainsKey(tool);

        // Gehphasen: die eines Dorfbewohners kommen wie bisher aus _villagerWalk,
        // die anderer Einheiten aus _unitWalk (P1)
        var walk = unit.Core is CoreVillager
            ? _villagerWalk.GetValueOrDefault((sim.AgeOf(unit.OwnerId), unit.OwnerId))
            : _unitWalk.GetValueOrDefault(FigureOf(unit));
        // Ein Mönch mit Reliquie trägt sie im Arm (F16)
        if (unit.Relic != null && _relicMonk.TryGetValue(unit.OwnerId, out var carrier))
        {
            figure = carrier.Stand;
            walk = carrier.Walk;
        }
        int phase = VillagerWalkPhase(motion.Walked);
        // Ein Soldat, der ein Gebäude oder eine Einheit angreift, schwingt seine Waffe (C4n, K7)
        var attack = unit.Core is CoreVillager ? null : _unitAttack.GetValueOrDefault(FigureOf(unit));
        // ... und ein Mönch, der heilt oder bekehrt, segnet mit erhobener Hand (F16)
        bool blessing = IsBlessing(unit);
        bool striking = !moving && attack != null && (IsStriking(unit) || blessing);
        // Ein arbeitender Dorfbewohner zeigt die Bilder seiner Arbeit, in denen Rumpf, Arme und
        // Werkzeug zusammen gehen (AR1) - dann zeichnet DrawTool kein Werkzeug dazu
        var stand = figure;
        var workFrames = working && WorkFor(unit) is { } work
            ? _villagerWork.GetValueOrDefault((sim.AgeOf(unit.OwnerId), unit.OwnerId, work))
            : null;

        float bob = 0f, tilt = 0f, stretch = 1f, hub = 0f;
        if (moving)
        {
            // er neigt sich beim Gehen leicht nach vorn, statt von Seite zu Seite zu kippeln
            tilt = Gait.Lean(unit.Pace);
            if (walk != null)
            {
                // das Auf und Ab steckt im Bild (C4m): wie weit der Körper in dieser
                // Phase tiefer steht, nur Werkzeug und Traglast gehen mit
                hub = VillagerWalkHub[phase] * size;
            }
            else
            {
                // ohne Gehphasen wippt er im Takt seiner Schritte, nach der gelaufenen Strecke
                bob = Gait.Bob(motion.Walked, Gait.VILLAGER_STRIDE) * 1.2f * cameraZoom;
            }
        }
        else if (working && !hasTool && !striking && workFrames == null)
        {
            // Ohne Werkzeugbild holt die ganze Figur aus: kräftig nach vorn, verhalten zurück
            float swing = MathF.Sin(t * 7f);
            tilt = (swing > 0f ? swing : swing * 0.3f) * 0.2f;
        }
        else if (!working)
        {
            stretch = 1f + MathF.Sin(t * 2.2f) * 0.02f;
        }

        // Beim Gehen setzt er die Beine, nach der gelaufenen Strecke (C4m)
        if (moving && walk != null)
            figure = walk[phase];
        // Beim Schlagen zeigt das passende Schlagbild (C4n)
        if (striking)
            // ein Fernkämpfer zeigt die Schussbilder im Takt seines Abschusses (Bogenschuss)
            figure = attack[blessing ? BlessFrame(t, attack.Length)
                            : unit.AttackType == AttackType.Ranged ? ShotPhase(unit) : AttackPhase(unit.AttackTimer)];
        // Bei der Arbeit im Takt des Werkzeugs: Bild 0 beim Aufschlag, wo es auch klingt
        // (UpdateWorkSounds rechnet mit demselben t und derselben Rate)
        if (workFrames != null)
            figure = workFrames[WorkFrame(t, ToolStyles[tool].Rate, workFrames.Length)];
        // Winterkleidung (JZ7): wer bei diesem Schnee schon umgezogen ist, zeigt dasselbe Bild in
        // Winterkleidung (gleiche Größe, gleiche Lage - Schatten, Werkzeug und Maßstab bleiben)
        figure = DressedForWeather(unit, figure);
        // Schlag- und Arbeitsbilder haben eine größere Leinwand im Maßstab des Standbilds (C4n, AR1)
        int standHeight = striking ? _unitSprites[FigureOf(unit)].Height
                        : workFrames != null ? stand.Height
                        : figure.Height;

        // Schlagschatten (C7): die Figur im Maßstab ihres Bilds an den Füßen - er bleibt
        // am Boden, während die Figur wippt
        float shadowScale = (float)size / standHeight;
        int shadowWidth = (int)(figure.Width * shadowScale), shadowHeight = (int)(figure.Height * shadowScale);
        DrawCastShadow(spriteBatch, figure,
                       new Rectangle((int)screenPos.X - shadowWidth / 2, (int)screenPos.Y - shadowHeight, shadowWidth, shadowHeight),
                       motion.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, false);

        // Das Werkzeug liegt hinter der Figur: die Faust umschließt den Stiel, Kopf
        // und Hut verdecken ihn auf der Schulter. Beim Arbeiten holt es aus und
        // schlägt zu, die Figur selbst steht dabei still. In den Arbeitsbildern (AR1) steckt
        // das Werkzeug schon in der Hand.
        if (hasTool && workFrames == null)
        {
            float angle = working ? SwingAngle(ToolStyles[tool], t) : TOOL_REST;
            // das Werkzeug geht mit dem Körper um hub nach unten (C4m)
            DrawTool(spriteBatch, tool, angle, figure, screenPos - new Vector2(0, bob - hub), size, stretch,
                     tilt, motion.FacingLeft);
        }

        // Das Sprite blickt nach rechts; nach links gespiegelt kippt es auch gespiegelt.
        // Beim Schlagen und Arbeiten gilt der Maßstab des Standbilds: die Schlag- und Arbeitsbilder
        // haben eine größere Leinwand (das ausgeholte Schwert, die Axt ragt hinaus), im selben
        // Maßstab (C4n, AR1)
        float scale = (float)size / standHeight;
        spriteBatch.Draw(figure, screenPos - new Vector2(0, bob), null, Color.White,
                         motion.FacingLeft ? -tilt : tilt,
                         new Vector2(figure.Width / 2f, figure.Height),
                         new Vector2(scale, scale * stretch),
                         motion.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        // C17: hover - dieselbe Figur in derselben Lage noch einmal additiv (Alpha 0)
        if (hover)
            spriteBatch.Draw(figure, screenPos - new Vector2(0, bob), null, HoverLift,
                             motion.FacingLeft ? -tilt : tilt,
                             new Vector2(figure.Width / 2f, figure.Height),
                             new Vector2(scale, scale * stretch),
                             motion.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);

        if (unit.CarryingResource is { } carried)
        {
            var colour = carried switch
            {
                Resource.Wood => new Color(140, 92, 48),
                Resource.Food => new Color(205, 70, 55),
                Resource.Gold => new Color(232, 192, 60),
                _ => new Color(160, 160, 165),   // Stein
            };
            int bundle = Math.Max(3, (int)(size * 0.28f));
            float side = motion.FacingLeft ? 0.22f : -0.22f;   // auf dem Rücken, gegen die Laufrichtung
            int bx = (int)(screenPos.X + side * size) - bundle / 2;
            // die Traglast geht mit dem Körper um hub nach unten (C4m)
            int by = (int)(screenPos.Y - size * 0.72f - bob + hub) - bundle / 2;
            spriteBatch.Draw(px, new Rectangle(bx - 1, by - 1, bundle + 2, bundle + 2), new Color(40, 28, 16));
            spriteBatch.Draw(px, new Rectangle(bx, by, bundle, bundle), colour);
        }
    }
}
