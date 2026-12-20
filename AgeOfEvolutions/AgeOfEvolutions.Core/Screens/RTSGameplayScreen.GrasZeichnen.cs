using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const float TUFT_MIN_PIXELS = 10f;   // kleiner gezeichnet sieht man nur Punkte - dann die Textur allein

    private Texture2D[] _tuftSprites = Array.Empty<Texture2D>();

    /// <summary>
    /// Wertrauschen 0 bis 1: ein fester Wert je ganzzahligem Gitterpunkt, bilinear
    /// mit smootherstep geglättet.
    /// </summary>
    private static float ValueNoise(float fx, float fy, int salt)
    {
        // Fester Wert je Gitterpunkt (gx, gy)
        static float Wert(int gx, int gy, int s)
        {
            return (unchecked(gx * 73856093 ^ gy * 19349663 ^ (s + 1) * 83492791) & 0xFFFF) / 65535f;
        }

        int x0 = (int)MathF.Floor(fx);
        int y0 = (int)MathF.Floor(fy);
        float tx = fx - x0;
        float ty = fy - y0;
        // Smoothstep-Glättung
        tx = tx * tx * (3f - 2f * tx);
        ty = ty * ty * (3f - 2f * ty);
        // Bilinear
        float oben = MathHelper.Lerp(Wert(x0, y0, salt), Wert(x0 + 1, y0, salt), tx);
        float unten = MathHelper.Lerp(Wert(x0, y0 + 1, salt), Wert(x0 + 1, y0 + 1, salt), tx);
        return MathHelper.Lerp(oben, unten, ty);
    }

    /// <summary>
    /// Wie hoch das Gras auf Kachel (x, y) wächst, 0 (kurz) bis 1 (hüfthoch): Flecken von
    /// etwa 6 x 5 Kacheln, mit der Karte festgelegt (G15). Gras wird nicht zu anderem Gras -
    /// kein Tier und kein einzelner Tritt ändert es. Nur was darübergelegt wird, verdeckt es:
    /// ein Trampelpfad, ein Weg, ein Gebäude, ein Feld, ein Beerenbusch. Wo bei der Erzeugung
    /// Wald, Stein oder Gold war, wächst auch nach dem Fällen und Abbauen kein hohes Gras.
    /// VERTRAG: 0, wenn tileMap.GetTile(x, y) null ist, ihr Type oder ihr GroundType nicht
    /// TileType.Grassland ist, ein Gebäude auf ihr steht (Building nicht null oder leer), Farm
    /// gilt, RoadLevel &gt;= 1 ist, IsPath gilt oder Food == FoodSource.Berries ist. Sonst
    /// v = ValueNoise(x / 6f, y / 5f, 0) * 0.65f + ValueNoise(x / 2.3f, y / 2.1f, 1) * 0.35f,
    /// t = MathHelper.Clamp((v - 0.47f) / 0.16f, 0f, 1f), Rückgabe t * t * (3f - 2f * t) - ohne
    /// Abzug für Tritte (Wear) und unabhängig von Tieren auf der Kachel.
    /// </summary>
    private float TallGrassAt(int x, int y)
    {
        var tile = tileMap.GetTile(x, y);
        // Kein hohes Gras: außerhalb der Karte, kein Grasland (auch nicht mehr,
        // wenn der Wald gefällt ist), Gebäude, Feld, Weg, Pfad oder Beerenbusch
        if (tile == null
            || tile.Type != TileType.Grassland
            || tile.GroundType != TileType.Grassland
            || !string.IsNullOrEmpty(tile.Building)
            || tile.Farm
            || tile.RoadLevel >= 1
            || tile.IsPath
            || tile.Food == FoodSource.Berries)
            return 0f;
        float v = ValueNoise(x / 6f, y / 5f, 0) * 0.65f + ValueNoise(x / 2.3f, y / 2.1f, 1) * 0.35f;
        float t = MathHelper.Clamp((v - 0.47f) / 0.16f, 0f, 1f);
        return t * t * (3f - 2f * t);
    }

    /// <summary>
    /// Büschel k (0 bis TUFTS_PER_TILE - 1) der Kachel (x, y): Fuß in Welteinheiten,
    /// Bild (Index in _tuftSprites), Maßstab, Spiegelung, Look und die Wahrscheinlichkeit,
    /// mit der es dort wächst. Alles fest aus Lage und k - sonst zappelten die Büschel.
    /// </summary>
    private (Vector2 Foot, int Sprite, float Scale, bool Flip, int Look, float Chance) TuftSpot(int x, int y, int k)
    {
        int h = unchecked(x * 73856093 ^ y * 19349663 ^ (k + 1) * 83492791) & 0x7FFFFFFF;
        float zelle = tileMap.TileSize / 4f;
        var foot = new Vector2(x * tileMap.TileSize + (k % 4) * zelle + 1 + h % 6,
                               y * tileMap.TileSize + (k / 4) * zelle + 1 + (h >> 7) % 6);
        int r = (h >> 14) % 20;
        int sprite = _tuftSprites.Length == 4
            ? (r < 9 ? 1 : r < 17 ? 0 : r < 19 ? 2 : 3)   // meist grün, selten trocken
            : (h >> 14) % _tuftSprites.Length;
        float scale = 0.9f + ((h >> 17) % 41) / 100f;
        bool flip = ((h >> 24) & 1) == 1;
        float chance = ((h >> 3) % 1000) / 1000f;
        return (foot, sprite, scale, flip, h, chance);
    }

    /// <summary>
    /// Ein Grasbüschel mit dem Fuß unten in der Mitte, im Wind gebogen (Wind.TreeSway,
    /// stärker als ein Baum) und in Streifen gezeichnet (Wind.SwayStrips). Cullt selbst.
    /// </summary>
    private void DrawTuftAt(SpriteBatch spriteBatch, Vector2 foot, Texture2D tex, float scale, bool flip, int look, float alpha)
    {
        int height = (int)(TUFT_HEIGHT * scale * cameraZoom);
        if (height < TUFT_MIN_PIXELS)
            return;
        int width = height * tex.Width / tex.Height;
        var screen = WorldToScreen(foot);
        var target = new Rectangle((int)screen.X - width / 2, (int)screen.Y - height, width, height);
        var cull = new Rectangle(target.Left - height / 4, target.Top, target.Width + height / 2, target.Height);
        if (!screenBounds.Intersects(cull))
            return;
        float sway = 3f * Wind.TreeSway(foot / tileMap.TileSize, animationTime, look);
        // Jahreszeiten (JZ7): im Herbst strohig, ab dem Blattfall dürr, unter dem Schnee weg
        var (herbst, herbstAlpha, fade, duerr, duerrAnteil) = TuftSeason(tex, look);
        alpha *= fade;
        if (alpha <= 0.004f)
            return;
        var effekt = flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        int streifen = height < 20 ? 1 : 3;
        float gruen = alpha * (1f - duerrAnteil);
        if (gruen > 0.004f)
        {
            foreach (var strip in Wind.SwayStrips(target, tex.Width, tex.Height, sway, streifen))
            {
                spriteBatch.Draw(tex, strip.Position, strip.Source, Color.White * gruen, 0f, Vector2.Zero, strip.Scale, effekt, 0f);
                if (herbst != null)
                    spriteBatch.Draw(herbst, strip.Position, strip.Source, Color.White * (gruen * herbstAlpha), 0f, Vector2.Zero, strip.Scale, effekt, 0f);
            }
        }
        // das dürre Büschel im selben Rahmen und Wind
        if (duerr != null && alpha * duerrAnteil > 0.004f)
            foreach (var strip in Wind.SwayStrips(target, duerr.Width, duerr.Height, sway, streifen))
                spriteBatch.Draw(duerr, strip.Position, strip.Source, Color.White * (alpha * duerrAnteil), 0f, Vector2.Zero, strip.Scale, effekt, 0f);
    }

    /// <summary>Ein Grasbüschel k der Kachel (x, y) nach TuftSpot, in voller Deckkraft.</summary>
    private void DrawGrassTuft(SpriteBatch spriteBatch, int x, int y, int k)
    {
        var (foot, sprite, scale, flip, look, _) = TuftSpot(x, y, k);
        DrawTuftAt(spriteBatch, foot, _tuftSprites[sprite], scale, flip, look, 1f);
    }

    /// <summary>
    /// Drei Büschel um die Füße einer Figur im hohen Gras: sie steckt bis zur Hüfte
    /// darin, die Halme verdecken ihre Beine. Die Büschel gehen mit der Figur - in
    /// dichtem Gras fällt das nicht auf. alpha wächst mit der Grasöhe (TallGrassAt).
    /// </summary>
    private void DrawGrassAroundFeet(SpriteBatch spriteBatch, Vector2 feet, int seed)
    {
        if (_tuftSprites.Length == 0)
            return;
        float hoch = TallGrassAt((int)MathF.Floor(feet.X / tileMap.TileSize), (int)MathF.Floor(feet.Y / tileMap.TileSize));
        float t = MathHelper.Clamp((hoch - 0.25f) / 0.4f, 0f, 1f);
        if (t <= 0f)
            return;
        for (int i = 0; i < 3; i++)
        {
            int h = unchecked(seed * 31 + i * 7919) & 0x7FFFFFFF;
            var foot = feet + new Vector2((i - 1) * 5f, i == 1 ? 2.5f : 1.5f);
            DrawTuftAt(spriteBatch, foot, _tuftSprites[h % Math.Min(2, _tuftSprites.Length)],
                       1.05f + (h >> 8) % 20 / 100f, ((h >> 4) & 1) == 1, h, t * t * (3f - 2f * t));
        }
    }
}
