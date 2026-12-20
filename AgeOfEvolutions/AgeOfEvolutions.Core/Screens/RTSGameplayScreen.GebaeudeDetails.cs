using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const float MILL_SAIL_SPEED = 0.6f;

    private const float FLAG_WAVE = 0.18f;

    private const float FLAG_SPEED = 5f;

    /// <summary>Höhe des Gebäudebilds in Weltpixeln - so hoch zeichnet DrawBuilding es
    /// über der Unterkante der Grundfläche; ohne Bild (tools/spielablauf) die Grundfläche.</summary>
    private float BuildingSpriteHeight(Data.Building b)
    {
        float width = b.Width * tileMap.TileSize;
        if (b.IsComplete && _buildingSprites.TryGetValue((b.Type, AgeOf(b.OwnerId), b.OwnerId), out var sprite))
            return Math.Max(b.Height * tileMap.TileSize, width * sprite.Height / sprite.Width);
        return b.Height * tileMap.TileSize;
    }

    /// <summary>
    /// Ein Gebäudebild mit wehender Fahne: alles außer dem Fahnentuch wird wie
    /// gemalt gezeichnet (vier Teile rund um das Tuch), das Tuch in senkrechten
    /// Streifen, die eine Welle hebt und senkt - am Mast fest, zum freien Ende
    /// hin stärker (FlagWave). Alle Teile runden ihre Bildkoordinaten gleich, damit
    /// keine Fugen entstehen; jeder Streifen ist mindestens einen Bildschirmpixel breit.
    /// </summary>
    private void DrawWavingFlag(SpriteBatch spriteBatch, Texture2D sprite, Rectangle area, Rectangle cloth, float phase)
    {
        float scale = area.Width / (float)sprite.Width;
        int X(int sx) => area.X + (int)MathF.Round(sx * scale);
        int Y(int sy) => area.Y + (int)MathF.Round(sy * scale);
        void Part(Rectangle src, int dy)
        {
            if (src.Width <= 0 || src.Height <= 0) return;
            var dest = new Rectangle(X(src.Left), Y(src.Top) + dy, X(src.Right) - X(src.Left), Y(src.Bottom) - Y(src.Top));
            if (dest.Width > 0 && dest.Height > 0)
                spriteBatch.Draw(sprite, dest, src, Color.White);
        }

        Part(new Rectangle(0, 0, sprite.Width, cloth.Top), 0);
        Part(new Rectangle(0, cloth.Bottom, sprite.Width, sprite.Height - cloth.Bottom), 0);
        Part(new Rectangle(0, cloth.Top, cloth.Left, cloth.Height), 0);
        Part(new Rectangle(cloth.Right, cloth.Top, sprite.Width - cloth.Right, cloth.Height), 0);

        int strip = Math.Max(1, (int)MathF.Ceiling(1f / scale));
        float amplitude = cloth.Height * FLAG_WAVE * scale;
        for (int sx = 0; sx < cloth.Width; sx += strip)
        {
            float frei = (sx + strip / 2f) / cloth.Width;
            int dy = (int)MathF.Round(FlagWave(frei, animationTime + phase) * amplitude);
            Part(new Rectangle(cloth.Left + sx, cloth.Top, Math.Min(strip, cloth.Width - sx), cloth.Height), dy);
        }
    }

    /// <summary>
    /// Wie weit das Fahnentuch an der Stelle frei (0 am Mast, 1 am freien Ende) zur
    /// Zeit time ausschlägt, als Anteil an FLAG_WAVE Tuchhöhen: eine Welle läuft vom
    /// Mast zum Ende, am Mast steht das Tuch fest, am Ende schlägt es am weitesten aus.
    /// </summary>
    private float FlagWave(float frei, float time)
        => MathF.Sin(time * FLAG_SPEED - frei * MathF.PI * 2f) * frei;

    /// <summary>
    /// Das Flügelkreuz der Mühle dreht sich vor dem Mühlenbild um die Nabe
    /// (mill.Hub, am Bild gemessen), mill.Size Mühlenbreiten groß.
    /// </summary>
    private void DrawMillSails(SpriteBatch spriteBatch, Rectangle area, float phase, (Vector2 Hub, float Size) mill)
    {
        var hub = new Vector2(area.X + area.Width * mill.Hub.X, area.Y + area.Height * mill.Hub.Y);
        float scale = area.Width * mill.Size / _millSails.Width;
        var origin = new Vector2(_millSails.Width / 2f, _millSails.Height / 2f);
        spriteBatch.Draw(_millSails, hub, null, Color.White, MillSailAngle(animationTime + phase), origin, scale,
                         SpriteEffects.None, 0f);
    }

    /// <summary>Drehwinkel des Windrads zur Zeit time: MILL_SAIL_SPEED Bogenmaß je Sekunde, 0 bis 2π.</summary>
    private float MillSailAngle(float time) => (time * MILL_SAIL_SPEED) % MathHelper.TwoPi;

    /// <summary>
    /// Offener Unterstand der beiden Lager: Grund, Rückwand, Pultdach, zwei
    /// Pfosten und ein Wimpel in Spielerfarbe. Davor legen DrawLumberCamp und
    /// DrawMiningCamp ihren Vorrat.
    /// </summary>
    private void DrawShed(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1,
                          Color wall, Color roof, Color roofTop)
    {
        Color wood = isPlayer1 ? new Color(100, 80, 55) : new Color(110, 75, 55);
        Color flag = isPlayer1 ? new Color(70, 110, 210) : new Color(200, 60, 50);

        spriteDraw(spriteBatch, px, BuildingPart(rect, 6, 100, 116, 22), new Color(140, 125, 90));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 14, 52, 100, 50), wall);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 6, 38, 116, 16), roof);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 6, 38, 116, 3), roofTop);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 14, 54, 6, 50), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 108, 54, 6, 50), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 110, 20, 3, 18), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 113, 20, 12, 7), flag);
    }
}
