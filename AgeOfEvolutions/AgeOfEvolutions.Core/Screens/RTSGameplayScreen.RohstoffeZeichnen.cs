using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private Effect _wheatEffect;          // Weizen im Wind (Effects/Weizen); fehlt er, steht der Weizen still.

    private const float BERRY_WIDTH = 0.95f;

    /// <summary>
    /// Fußpunkt des Beerenbuschs auf Kachel (x, y) in Bildschirmpunkten: im unteren
    /// Teil der Kachel, waagrecht leicht versetzt - alles fest aus dem Ortshash.
    /// </summary>
    private Vector2 BerryFoot(int x, int y)
    {
        int h = unchecked(x * 73856093 ^ y * 19349663 ^ 0x2545F491) & 0x7FFFFFFF;
        var rect = TileScreenRect(x, y);
        return new Vector2(rect.Center.X + (h % 7 - 3) * rect.Width / 32f, rect.Bottom - rect.Height * 0.2f);
    }

    /// <summary>
    /// Ein Beerenbusch als Sprite (B2): so breit wie BERRY_WIDTH der Kachel, Höhe im
    /// Seitenverhältnis, Fuß unten in der Mitte (BerryFoot). Cullt selbst.
    /// </summary>
    private void DrawBerryBush(SpriteBatch spriteBatch, int x, int y, bool hover = false)
    {
        int h = unchecked(x * 73856093 ^ y * 19349663 ^ 0x2545F491) & 0x7FFFFFFF;
        int index = (h >> 5) % _berrySprites.Length;
        var tex = _berrySprites[index];
        // Jahreszeiten (JZ7): im Winter kahl und verschneit, im Herbst rotes Laub
        var (seasonTex, auflage, auflageAlpha) = BerrySeason(index, tex, tex.Width / (tileMap.TileSize * BERRY_WIDTH));
        tex = seasonTex;
        int width = (int)(TileScreenRect(x, y).Width * BERRY_WIDTH);
        int height = width * tex.Height / tex.Width;
        var foot = BerryFoot(x, y);
        var target = new Rectangle((int)foot.X - width / 2, (int)foot.Y - height, width, height);
        if (!target.Intersects(screenBounds))
            return;
        var effekt = ((h >> 9) & 1) == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        // Schlagschatten (C7)
        DrawCastShadow(spriteBatch, tex, target, effekt, false, 0, TREE_SHADOW_DENSITY);
        spriteBatch.Draw(tex, target, null, Color.White, 0f, Vector2.Zero, effekt, 0f);
        if (auflage != null)
            spriteBatch.Draw(auflage, target, null, Color.White * auflageAlpha, 0f, Vector2.Zero, effekt, 0f);
        // C17: hover - dasselbe Bild additiv darüber (Alpha 0)
        if (hover)
            spriteBatch.Draw(tex, target, null, HoverLift, 0f, Vector2.Zero, effekt, 0f);
    }

    /// <summary>Die Haufen-Sprites für Stein- und Goldkacheln, sonst keine: je Bild seine Abbaustufen.</summary>
    private Texture2D[][] PileSprites(TileType type) => type switch
    {
        TileType.Mountain => _stoneSprites,
        TileType.GoldMine => _goldSprites,
        _ => Array.Empty<Texture2D[]>(),
    };

    /// <summary>
    /// Eine Feldkachel zeigt ihren Teil des Feldbilds: Felder/weizen und
    /// Felder/acker zeigen jedes das ganze Feld samt Zaun, mit denselben Reihen -
    /// das Ackerbild ist aus dem Weizenbild ausgebessert. Zuerst der abgeerntete
    /// Acker, darüber der Weizen mit Deckkraft und Ton aus WheatLook; jede Kachel
    /// wird für sich geerntet und wächst für sich nach.
    /// </summary>
    private void DrawField(SpriteBatch spriteBatch, Data.Tile tile, Rectangle rect)
    {
        spriteBatch.Draw(_soilTex, rect, FieldPart(tile, _soilTex.Width, _soilTex.Height), Color.White);
        var (growth, tint) = WheatLook(tile);
        // Sonst zeichnet DrawWheat den Weizen im Wind.
        if (growth > 0f && _wheatEffect == null)
            spriteBatch.Draw(_wheatTex, rect, FieldPart(tile, _wheatTex.Width, _wheatTex.Height), tint * growth);
    }

    /// <summary>
    /// Zeichnet den Weizen aller Feldkacheln mit dem Effekt Effects/Weizen, Kachel für Kachel,
    /// weil PartRect und TileOrigin je Kachel gelten.
    /// </summary>
    private void DrawWheat(SpriteBatch spriteBatch)
    {
        _wheatEffect.Parameters["Time"]?.SetValue(animationTime);
        spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, _wheatEffect);
        for (int x = 0; x < tileMap.Width; x++)
        {
            for (int y = 0; y < tileMap.Height; y++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null || !tile.Farm)
                    continue;
                var rect = TileScreenRect(x, y);
                if (!rect.Intersects(screenBounds))
                    continue;
                var (growth, tint) = WheatLook(tile);
                if (growth <= 0f && FrostWither(x, y) is { } welk)
                    (growth, tint) = welk;   // JZ6: erfroren, steht noch kurz grau-braun
                if (growth <= 0f)
                    continue;
                var part = FieldPart(tile, _wheatTex.Width, _wheatTex.Height);
                _wheatEffect.Parameters["PartRect"]?.SetValue(new Vector4(part.X / (float)_wheatTex.Width, part.Y / (float)_wheatTex.Height, part.Width / (float)_wheatTex.Width, part.Height / (float)_wheatTex.Height));
                _wheatEffect.Parameters["TileOrigin"]?.SetValue(new Vector2(x, y));
                spriteBatch.Draw(_wheatTex, rect, part, tint * growth);
            }
        }
        spriteBatch.End();
    }

    // Die Feldbilder zeigen außerhalb des Holzzauns noch einen schmalen Grasrand,
    // der neben dem dunkleren Gras des Bodenshaders als heller Rahmen wirkt.
    private const float FIELD_MARGIN_NEAR = 8f / 384f;   // Grasrand links und oben, Anteil an der Bildgröße

    private const float FIELD_MARGIN_FAR = 3f / 384f;    // Grasrand rechts und unten

    /// <summary>
    /// Der Ausschnitt einer Feldkachel aus einem Bild, das das ganze Feld zeigt -
    /// ohne den Grasrand außerhalb des Zauns;
    /// Spalte FarmCol und Zeile FarmRow von FarmSize × FarmSize gleichen Teilen.
    /// </summary>
    private Rectangle FieldPart(Data.Tile tile, int imageWidth, int imageHeight)
    {
        int size = Math.Max(1, tile.FarmSize);
        int left = (int)MathF.Round(imageWidth * FIELD_MARGIN_NEAR), top = (int)MathF.Round(imageHeight * FIELD_MARGIN_NEAR);
        int right = imageWidth - (int)MathF.Round(imageWidth * FIELD_MARGIN_FAR), bottom = imageHeight - (int)MathF.Round(imageHeight * FIELD_MARGIN_FAR);
        int w = (right - left) / size, h = (bottom - top) / size;
        return new Rectangle(left + tile.FarmCol * w, top + tile.FarmRow * h, w, h);
    }

    /// <summary>
    /// Die Weizendeckkraft und der Weizenton einer Feldkachel. Das stehende
    /// Getreide folgt dem Vorrat: mit jeder geernteten Einheit wird es lichter,
    /// bleibt aber sichtbar, bis die Kachel leer ist. Nach der Ernte wächst es
    /// nach - erst dünn und grün, zuletzt dicht und im Ton des Feldbilds -,
    /// sichtbar über FarmRegrow, bis bei FARM_FOOD wieder voller Weizen steht.
    /// </summary>
    private (float Growth, Color Tint) WheatLook(Data.Tile tile)
    {
        if (tile.ResourceType == Resource.Food && tile.ResourceAmount > 0)
            // Den Weizen am Vorrat der Kachel messen (P2): mit Pferdekummet ist
            // er größer als der Standard, sonst FARM_FOOD
            return (MathHelper.Clamp(0.3f + 0.7f * tile.ResourceAmount / (tile.FarmFood > 0 ? tile.FarmFood : TileMap.FARM_FOOD), 0f, 1f), Color.White);
        float nach = 1f - MathHelper.Clamp(tile.FarmRegrow / TileMap.FARM_REGROW_SECONDS, 0f, 1f);
        if (nach <= 0f) return (0f, Color.White);
        return (nach, Color.Lerp(new Color(150, 200, 90), Color.White, nach));
    }

    /// <summary>
    /// Ein Stein- oder Goldhaufen je Kachel, anderthalb bis gut eindreiviertel
    /// Kachelbreiten groß und gegeneinander versetzt - Nachbarhaufen überlappen
    /// so zu einem Steinbruch oder einer Goldader statt in Reihen zu stehen.
    /// Bild, Größe und Versatz kommen fest aus dem Ortshash der Kachel, sonst
    /// zappelten die Haufen. Wie viel vom Haufen noch steht, zeigt die Abbaustufe
    /// der Kachel (Tile.PileStage, R2): dasselbe Bild, nur niedriger - Größe und Lage
    /// richten sich nach dem vollen Bild, so schrumpft der Haufen an seinem Platz.
    /// </summary>
    private void DrawPile(SpriteBatch spriteBatch, int x, int y, Texture2D[][] sprites, bool hover = false)
    {
        var tileRect = TileScreenRect(x, y);
        int hash = unchecked(x * 73856093 ^ y * 19349663) & 0x7FFFFFFF;
        var stages = sprites[(hash >> 16) % sprites.Length];
        var full = stages[0];
        var tex = stages[Math.Clamp(tileMap.GetTile(x, y)?.PileStage ?? 0, 0, stages.Length - 1)];
        int width = tileRect.Width * (150 + (hash >> 20) % 26) / 100;
        int height = width * full.Height / full.Width;
        int jx = ((hash >> 4) % 11 - 5) * tileRect.Width / 32;
        int jy = ((hash >> 8) % 7 - 3) * tileRect.Width / 32;
        var target = new Rectangle(tileRect.Center.X - width / 2 + jx,
                                   tileRect.Bottom - tileRect.Height / 6 - height + jy, width, height);
        if (target.Intersects(screenBounds))
        {
            // Schlagschatten (C7): von jedem Steinfuß aus
            DrawCastShadow(spriteBatch, tex, target, SpriteEffects.None, true);
            spriteBatch.Draw(tex, target, Color.White);
            // Jahreszeiten (JZ7): Schnee auf den Brocken
            if (PileSnow(tex, target) is { } schnee)
                spriteBatch.Draw(schnee, target, Color.White * _look.Snow);
            // Schimmer, Lichtblitze und Splitter (HaufenGlanz)
            DrawPileShine(spriteBatch, x, y, tex, target, hash);
            // C17: hover - derselbe Haufen additiv darüber (Alpha 0)
            if (hover)
                spriteBatch.Draw(tex, target, HoverLift);
        }
    }
}
