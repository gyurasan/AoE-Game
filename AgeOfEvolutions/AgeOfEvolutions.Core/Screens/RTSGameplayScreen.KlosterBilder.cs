using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using MonkRules = AoE.Core.Combat.MonkRules;
using RelicRules = AoE.Core.Economy.RelicRules;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AgeOfEvolutions.Core.Screens;

// Was man vom Kloster sieht (F16): der Mönch segnet beim Heilen und Bekehren, trägt die Reliquie im Arm,
// sie liegt am Boden und als goldener Punkt auf der Minikarte; über dem, den er bekehrt, steigen goldene
// Kreuze auf, und ein goldener Balken zeigt, wie weit er sich erholt hat.
public partial class RTSGameplayScreen
{
    // Der Mönch mit der Reliquie im Arm, je Besitzer: Standbild und acht Gehphasen
    private readonly Dictionary<int, (Texture2D Stand, Texture2D[] Walk)> _relicMonk = new();
    private Texture2D _relicSprite;

    /// <summary>So lange dauert eine Segensbewegung: Arm heben und senken, acht Bilder.</summary>
    private const float BLESS_SECONDS = 2f;

    /// <summary>Höhe der Reliquie am Boden in Weltpixeln - knapp die halbe Höhe einer Figur.</summary>
    private const float RELIC_HEIGHT = 13f;

    private static readonly Color FaithGlow = new Color(255, 214, 90);
    private static readonly Color RelicMinimap = new Color(255, 222, 60);

    private void LoadMonasterySprites()
    {
        _relicSprite = LoadOptional("Rohstoffe/reliquie");
        foreach (var (owner, colour) in new[] { (0, "_blau"), (1, "_rot") })
            if (LoadOptional("Einheiten/moench_reliquie" + colour) is { } stand
                && LoadWalk("Einheiten/moench_reliquie", colour) is { } walk)
                _relicMonk[owner] = (stand, walk);
    }

    /// <summary>Segnet der Mönch gerade - heilt er, oder bekehrt er (nicht solange er sich erholt)?</summary>
    internal static bool IsBlessing(Unit unit)
        => unit.State == UnitState.Healing && unit.HealTarget != null
           || unit.State == UnitState.Converting && unit.ConvertTarget != null && unit.RestTimer <= 0f;

    /// <summary>Das Segensbild (0 bis <paramref name="frames"/> - 1) zur Zeit <paramref name="t"/>.</summary>
    internal static int BlessFrame(float t, int frames)
        => Math.Clamp((int)(t / BLESS_SECONDS % 1f * frames), 0, frames - 1);

    /// <summary>
    /// Wo Spieler 0 die Reliquien am Boden kennt, steht ihr Bild - im Nebel dort, wo er sie zuletzt sah
    /// (TileMap.KnownRelics). In der Tiefenschicht, an der Sohle ihrer Kachel.
    /// </summary>
    private void DrawRelic(SpriteBatch spriteBatch, int x, int y, bool hover)
    {
        if (_relicSprite == null)
            return;
        var foot = RelicFoot(x, y);
        float scale = RELIC_HEIGHT * cameraZoom / _relicSprite.Height;
        int w = Math.Max(1, (int)(_relicSprite.Width * scale)), h = Math.Max(1, (int)(_relicSprite.Height * scale));
        var dest = new Rectangle((int)foot.X - w / 2, (int)foot.Y - h, w, h);
        if (!dest.Intersects(screenBounds))
            return;
        DrawCastShadow(spriteBatch, _relicSprite, dest, SpriteEffects.None, false);
        spriteBatch.Draw(_relicSprite, dest, Color.White);
        if (hover)
            spriteBatch.Draw(_relicSprite, dest, HoverLift);
    }

    /// <summary>Der Fußpunkt einer Reliquie auf dem Bildschirm: unten in der Mitte ihrer Kachel.</summary>
    private Vector2 RelicFoot(int x, int y)
        => WorldToScreen(tileMap.GridToWorld(new Vector2(x, y)) + new Vector2(0, tileMap.TileSize * 0.3f));

    /// <summary>
    /// Zeigt, dass bekehrt wird: über dem Ziel jedes bekehrenden Mönchs steigen goldene Kreuze auf, um so
    /// kräftiger, je weiter er ist. Fremde Ziele nur, wenn Spieler 0 ihre Kachel sieht.
    /// </summary>
    private void DrawConverting(SpriteBatch spriteBatch)
    {
        foreach (var monk in units)
        {
            if (monk.State != UnitState.Converting || monk.ConvertTarget is not { } target || monk.ConvertTime <= 0f
                || !InConvertRange(monk, target))
                continue;
            var cell = tileMap.WorldToGrid(target.Position);
            if (target.OwnerId != 0 && !tileMap.IsTileVisible((int)cell.X, (int)cell.Y, 0))
                continue;
            float progress = Math.Clamp(monk.ConvertTime / Math.Max(0.1f, monk.ConvertNeed), 0f, 1f);
            DrawRisingCrosses(spriteBatch, target, monk, FaithGlow * (0.55f + 0.45f * progress));
        }
    }

    /// <summary>Der goldene Balken über dem Lebensbalken eines eigenen Mönchs: wie weit er sich von der
    /// letzten Bekehrung erholt hat. Ist er erholt, gibt es keinen.</summary>
    private void DrawFaithBar(SpriteBatch spriteBatch, Unit unit, Vector2 screenPos, int size, int sizeY)
    {
        if (unit.OwnerId != 0 || unit.RestTimer <= 0f)
            return;
        int barHeight = Math.Max(3, (int)(3 * cameraZoom));
        var bar = new Rectangle((int)(screenPos.X - size / 2), (int)(screenPos.Y - sizeY) - 2 * barHeight - 3, size, barHeight);
        spriteBatch.Draw(px, bar, null, new Color(20, 20, 20));
        int done = (int)(bar.Width * Math.Clamp(1f - unit.RestTimer / MonkRules.REST_SECONDS, 0f, 1f));
        spriteBatch.Draw(px, new Rectangle(bar.X, bar.Y, done, bar.Height), null, FaithGlow);
    }

    /// <summary>Die bekannten Reliquien am Boden als goldene Punkte mit dunklem Rand auf der Minikarte.</summary>
    private void DrawMinimapRelics(SpriteBatch sb, Rectangle r)
    {
        foreach (var spot in tileMap.KnownRelics(0))
        {
            var p = MinimapPoint(spot.X + 0.5f, spot.Y + 0.5f, r);
            sb.Draw(px, new Rectangle((int)p.X - 2, (int)p.Y - 2, 5, 5), new Color(60, 36, 8));
            sb.Draw(px, new Rectangle((int)p.X - 1, (int)p.Y - 1, 3, 3), RelicMinimap);
        }
    }

    /// <summary>Kann die Auswahl die Reliquie auf der Kachel holen: ein eigener Mönch mit freien Händen ist
    /// dabei, und Spieler 0 kennt sie dort?</summary>
    private bool RelicUnder(int x, int y)
        => tileMap.KnownRelics(0).Contains(new Point(x, y)) && SelectedMonks().Any(m => m.Relic == null);

    /// <summary>Was ein einzeln ausgewählter Mönch gerade tut, für die Infozeile; leer, wenn nichts davon gilt.</summary>
    internal string MonkStatus(Unit u)
    {
        if (u.Type != UnitType.Monk)
            return "";
        if (u.Relic != null)
            return "   " + Lang.T("trägt eine Reliquie");
        if (u.ConvertTarget is { } target)
        {
            string name = Lang.T(UnitName(target.Type, target.OwnerId));
            if (u.RestTimer <= 0f)
                return "   " + Lang.F("bekehrt: {0}", name);
        }
        if (u.RestTimer > 0f)
            return "   " + Lang.F("erholt sich: {0} s", (int)MathF.Ceiling(u.RestTimer));
        if (u.RelicGoal != null)
            return "   " + Lang.T("holt eine Reliquie");
        if (u.HealTarget is { } patient)
            return "   " + Lang.F("heilt: {0}", Lang.T(UnitName(patient.Type, patient.OwnerId)));
        return "";
    }

    /// <summary>Der Zusatz eines fertigen Klosters in der Infozeile: seine Reliquien und ihr Gold; leer ohne.</summary>
    private string RelicStatus(Building b)
    {
        int n = RelicsIn(b);
        return n == 0 ? "" : "   " + Lang.F("Reliquien: {0} (+{1} Gold je Minute)", n, GoldPerMinute(n));
    }

    private static int GoldPerMinute(int relics) => (int)MathF.Round(relics * RelicRules.GOLD_PER_SECOND * 60f);
}
