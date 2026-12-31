using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using HealRules = AoE.Core.Combat.HealRules;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Die Anzeige des Heilens: grüne Kreuze steigen über dem Patienten auf und verblassen
    private const int HEAL_SPARKS = 3;
    private const float HEAL_SPARK_SECONDS = 1.4f;
    private static readonly Color HealGlow = new Color(120, 255, 140);

    /// <summary>Die ausgewählten eigenen Mönche (Spieler 0).</summary>
    private List<Unit> SelectedMonks()
        => selectedUnits.Where(u => u.OwnerId == 0 && HealRules.IsHealer(u.Core)).ToList();

    /// <summary>
    /// Mit ausgewählten Mönchen: die eigene oder verbündete Einheit unter dem Linksklick, die einer von ihnen
    /// heilen kann (HealRules.CanHeal, keine Reliquie im Arm), oder null - dann wählt der Klick wie bisher aus.
    /// </summary>
    private Unit HealPatientUnder(Vector2 worldPos)
    {
        if ((OwnUnitAt(worldPos) ?? AlliedUnitAt(worldPos)) is not { } patient)
            return null;
        return SelectedMonks().Any(m => m.Relic == null && sim.CanHeal(m, patient)) ? patient : null;
    }

    /// <summary>
    /// Zeigt, dass geheilt wird: über jedem Patienten, den ein Mönch gerade in Reichweite heilt,
    /// steigen HEAL_SPARKS grüne Kreuze auf und verblassen. Fremde Patienten nur, wenn Spieler 0
    /// ihre Kachel sieht.
    /// </summary>
    private void DrawHealing(SpriteBatch spriteBatch)
    {
        foreach (var monk in units)
        {
            if (monk.State != UnitState.Healing || monk.HealTarget is not { } patient
                || patient.State == UnitState.Dead
                || !HealRules.InRange(Vector2.Distance(monk.Position, patient.Position), tileMap.TileSize))
                continue;
            var cell = tileMap.WorldToGrid(patient.Position);
            if (patient.OwnerId != 0 && !tileMap.IsTileVisible((int)cell.X, (int)cell.Y, 0))
                continue;
            DrawRisingCrosses(spriteBatch, patient, monk, HealGlow);
        }
    }

    /// <summary>HEAL_SPARKS Kreuze steigen über der Einheit auf und verblassen: grün beim Heilen, golden
    /// beim Bekehren (DrawConverting).</summary>
    private void DrawRisingCrosses(SpriteBatch spriteBatch, Unit over, Unit monk, Color colour)
    {
        var foot = WorldToScreen(over.Position);
        float size = 24f * cameraZoom;
        // jeder Mönch im eigenen Takt, sonst steigen alle Kreuze im Gleichschritt
        float t = animationTime + (monk.GetHashCode() & 0xFF) / 40f;
        for (int i = 0; i < HEAL_SPARKS; i++)
        {
            float phase = (t / HEAL_SPARK_SECONDS + i / (float)HEAL_SPARKS) % 1f;
            float alpha = phase < 0.2f ? phase / 0.2f : 1f - (phase - 0.2f) / 0.8f;
            float x = foot.X + (i - (HEAL_SPARKS - 1) / 2f) * size * 0.35f;
            float y = foot.Y - size * (0.7f + 0.7f * phase);
            DrawHealCross(spriteBatch, new Vector2(x, y), Math.Max(4f, size * 0.25f), colour * alpha);
        }
    }

    /// <summary>Ein Pluszeichen aus zwei Balken, <paramref name="arm"/> Pixel breit und hoch.</summary>
    private void DrawHealCross(SpriteBatch spriteBatch, Vector2 center, float arm, Color colour)
    {
        int len = (int)MathF.Round(arm);
        int thick = Math.Max(1, (int)MathF.Round(arm / 3f));
        spriteBatch.Draw(px, new Rectangle((int)(center.X - len / 2f), (int)(center.Y - thick / 2f), len, thick), colour);
        spriteBatch.Draw(px, new Rectangle((int)(center.X - thick / 2f), (int)(center.Y - len / 2f), thick, len), colour);
    }
}
