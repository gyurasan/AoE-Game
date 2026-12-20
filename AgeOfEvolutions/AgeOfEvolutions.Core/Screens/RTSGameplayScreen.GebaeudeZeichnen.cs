using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Markierung des ausgewählten Gebäudes, VOR dem Gebäudebild gezeichnet (DrawTileMap):
    /// VERTRAG: ein Rahmen in der Auswahlfarbe der Einheiten (80, 255, 80), Linienstärke
    /// Math.Max(2, (int)(2 * cameraZoom)), um die Grundfläche TileScreenRect(b.X, b.Y, b.Width,
    /// b.Height), nach außen um 3 * cameraZoom Pixel vergrößert - das Bild überdeckt, was
    /// hinter dem Gebäude liegt, vorn und an den Seiten bleibt der Rahmen sichtbar.
    /// </summary>
    private void DrawBuildingSelection(SpriteBatch spriteBatch, Data.Building b)
    {
        // Rahmen in der Auswahlfarbe der Einheiten, um die Grundfläche, nach
        // außen vergrößert: das Bild überdeckt, was hinter dem Gebäude liegt,
        // vorn und an den Seiten bleibt der Rahmen sichtbar
        var rect = TileScreenRect(b.X, b.Y, b.Width, b.Height);
        int pad = (int)(3 * cameraZoom);
        int line = Math.Max(2, (int)(2 * cameraZoom));
        var frame = new Rectangle(rect.X - pad, rect.Y - pad, rect.Width + 2 * pad, rect.Height + 2 * pad);
        var color = new Color(80, 255, 80);
        spriteBatch.Draw(px, new Rectangle(frame.X, frame.Y, frame.Width, line), color);
        spriteBatch.Draw(px, new Rectangle(frame.X, frame.Bottom - line, frame.Width, line), color);
        spriteBatch.Draw(px, new Rectangle(frame.X, frame.Y, line, frame.Height), color);
        spriteBatch.Draw(px, new Rectangle(frame.Right - line, frame.Y, line, frame.Height), color);
    }

    /// <summary>
    /// Lebensbalken über einem Gebäude, NACH allen Gebäudebildern gezeichnet.
    /// VERTRAG: wie bei den Einheiten ein dunkler Balken (20, 20, 20) und darüber der grüne
    /// Anteil b.Health / b.MaxHealth (Color.Green; unter einem Drittel Color.Red), Höhe
    /// Math.Max(4, (int)(4 * cameraZoom)), halb so breit wie die Grundfläche auf dem
    /// Bildschirm und waagrecht mittig über ihr, 6 Pixel über der Oberkante des Bilds (die
    /// Unterkante der Grundfläche minus BuildingSpriteHeight(b) * cameraZoom).
    /// </summary>
    private void DrawBuildingHealth(SpriteBatch spriteBatch, Data.Building b)
    {
        // Dunkler Balken und darüber der grüne Anteil (unter einem Drittel rot),
        // halb so breit wie die Grundfläche und waagerecht mittig über ihr,
        // 6 Pixel über der Oberkante des Bilds
        var rect = TileScreenRect(b.X, b.Y, b.Width, b.Height);
        int barHeight = Math.Max(4, (int)(4 * cameraZoom));
        int barWidth = rect.Width / 2;
        int barX = rect.X + (rect.Width - barWidth) / 2;
        int barY = rect.Bottom - (int)(BuildingSpriteHeight(b) * cameraZoom) - barHeight - 6;
        var barRect = new Rectangle(barX, barY, barWidth, barHeight);
        spriteBatch.Draw(px, barRect, new Color(20, 20, 20));
        float fraction = b.MaxHealth > 0 ? (float)b.Health / b.MaxHealth : 0f;
        int healthWidth = (int)(barWidth * fraction);
        if (healthWidth > 0)
            spriteBatch.Draw(px, new Rectangle(barX, barY, healthWidth, barHeight),
                             fraction < 1f / 3f ? Color.Red : Color.Green);
    }

    private void DrawBuilding(SpriteBatch spriteBatch, Data.Building b, bool hover = false)
    {
        // Nur Gebäude mit bekanntem Typ zeichnen (erstmal: Stadtzentrum)
        Rectangle rect = TileScreenRect(b.X, b.Y, b.Width, b.Height);

        // Sprites ragen nach oben über die Grundfläche hinaus (der Wachturm um
        // fast eine weitere Grundfläche) - der Sichtbereich prüft das mit
        if (rect.Intersects(screenBounds) == false &&
            new Rectangle(rect.X - 32, rect.Y - rect.Height - 32, rect.Width + 64, rect.Height * 2 + 64).Intersects(screenBounds) == false)
            return;

        bool isPlayer1 = b.OwnerId == 0;

        // Baustellen zeigen den Fortschritt, fertige Gebäude ihre eigene Grafik;
        // was hier fehlt, sieht aus wie das Stadtzentrum
        if (!b.IsComplete)
        {
            // Bauphasen mit dem Bild des fertigen Gebäudes (A1)
            DrawConstructionStages(spriteBatch, b, rect, b.Construction.Progress);
            return;
        }

        // Sprite so breit wie die Grundfläche und unten bündig mit ihr - hohe
        // Gebäude wie Turm und Mühle ragen über die Kacheln dahinter hinaus
        // Jedes Zeitalter hat eigene Bilder: gezeichnet wird das des Besitzers
        var age = AgeOf(b.OwnerId);
        if (_buildingSprites.TryGetValue((b.Type, age, b.OwnerId), out var sprite))
        {
            // Die Mühle ohne gemalte Flügel, wenn das Flügelkreuz da ist und ihre
            // Nabe gemessen - es dreht sich davor
            Texture2D bare = null;
            bool windmill = b.Type == "Mühle" && _millSails != null
                            && _millBare.TryGetValue((age, b.OwnerId), out bare) && _millHubs.ContainsKey(bare);
            if (windmill)
                sprite = bare;
            int spriteHeight = rect.Width * sprite.Height / sprite.Width;
            var area = new Rectangle(rect.X, rect.Bottom - spriteHeight, rect.Width, spriteHeight);
            float phase = (b.X * 7 + b.Y * 13) * 0.37f;   // jedes Gebäude im eigenen Takt
            // Schlagschatten (C7): das Gebäude ohne Flügelkreuz und Rauch
            DrawCastShadow(spriteBatch, sprite, area, SpriteEffects.None, true);
            if (_flagCloths.TryGetValue(sprite, out var cloth))
                DrawWavingFlag(spriteBatch, sprite, area, cloth, phase);
            else
                spriteBatch.Draw(sprite, area, Color.White);
            // Jahreszeiten (JZ7): Schnee auf Dächern und Simsen
            if (BuildingSnow(sprite, area) is { } schnee)
                spriteBatch.Draw(schnee, area, Color.White * _look.Snow);
            // C17: hover - das Gebäudebild additiv darüber (Alpha 0); die wehende
            // Fahne steht dabei still, bei 40/255 Aufhellung unsichtbar anders
            if (hover)
                spriteBatch.Draw(sprite, area, HoverLift);
            if (windmill)
                DrawMillSails(spriteBatch, area, phase, _millHubs[bare]);
            // Feuer der Schmiede und Rauch aus den Kaminen (A5)
            DrawForgeFire(spriteBatch, sprite, area, phase);
            DrawChimneySmoke(spriteBatch, sprite, area, new Vector2(b.X, b.Y), phase);
            return;
        }
        switch (b.Core.BuildingType)
        {
            case BuildingType.House:
                DrawHouse(spriteBatch, rect, isPlayer1);
                return;
            case BuildingType.Mill:
                DrawMill(spriteBatch, rect, isPlayer1);
                return;
            case BuildingType.LumberCamp:
                DrawLumberCamp(spriteBatch, rect, isPlayer1);
                return;
            case BuildingType.MiningCamp:
                DrawMiningCamp(spriteBatch, rect, isPlayer1);
                return;
            case BuildingType.Tower:
                DrawTower(spriteBatch, rect, isPlayer1);
                return;
        }

        // Fundament (grün/braun)
        Color foundation = isPlayer1 ? new Color(120, 100, 70) : new Color(140, 90, 70);
        Color roof = isPlayer1 ? new Color(170, 160, 140) : new Color(180, 140, 120);
        Color wood = isPlayer1 ? new Color(100, 80, 55) : new Color(110, 75, 55);

        // Entworfen für 4 × 4 Kacheln = 128 × 128 Pixel bei Zoom 1. BuildingPart
        // rechnet jede Entwurfsangabe auf die tatsächliche Größe um – vorher
        // wuchs nur die Grundplatte mit, und bei Zoom 2 blieb das Haus ein
        // kleiner Fleck im großen Erdplatz.

        // Grundplatte
        spriteDraw(spriteBatch, px, rect, foundation);
        // Innenfläche (hellere Erde)
        spriteDraw(spriteBatch, px, BuildingPart(rect, 6, 6, 116, 116), new Color(140, 125, 90));

        // Hauptgebäude (Mittelslot): 80×80
        spriteDraw(spriteBatch, px, BuildingPart(rect, 24, 24, 80, 80), wood);
        // Dach (heller, nach oben schmaler)
        spriteDraw(spriteBatch, px, BuildingPart(rect, 30, 30, 68, 40), roof);
        // Dachschrägen
        for (int i = 0; i < 40; i++)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 30 + i / 2, 70 + i, 68 - i, 2),
                       i % 8 < 4 ? new Color(190, 180, 150) : new Color(160, 150, 130));
        // Tür
        spriteDraw(spriteBatch, px, BuildingPart(rect, 58, 80, 12, 24), new Color(60, 45, 30));
        // Fenster
        spriteDraw(spriteBatch, px, BuildingPart(rect, 38, 82, 10, 10), new Color(200, 200, 220));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 80, 82, 10, 10), new Color(200, 200, 220));

        // Ecktürme (kleine Türme in den 4 Ecken), 20 × 20 im Entwurf
        foreach (var (cx, cy) in new[] { (0, 0), (108, 0), (0, 108), (108, 108) })
        {
            spriteDraw(spriteBatch, px, BuildingPart(rect, cx, cy, 20, 20), wood);
            // Kuppel (halbrund, durch Stapeln)
            for (int i = 0; i < 8; i++)
                spriteDraw(spriteBatch, px, BuildingPart(rect, cx + i, cy - i, 20 - i * 2, 2), roof);
        }

        // Pfad von der Tür nach unten. Die frühere Fassung rechnete hier eine
        // negative Höhe aus und zeichnete ihn nie.
        spriteDraw(spriteBatch, px, BuildingPart(rect, 56, 104, 16, 12), new Color(160, 145, 100));
    }

    /// <summary>
    /// Rechnet ein Rechteck aus dem 128 × 128-Entwurf eines Gebäudes auf dessen
    /// tatsächliche Bildschirmgröße um. Mindestens 1 Pixel, damit schmale
    /// Streifen beim Herauszoomen nicht verschwinden.
    /// </summary>
    private static Rectangle BuildingPart(Rectangle rect, int x, int y, int width, int height)
    {
        float sx = rect.Width / 128f, sy = rect.Height / 128f;
        return new Rectangle(rect.X + (int)(x * sx), rect.Y + (int)(y * sy),
                             Math.Max(1, (int)(width * sx)), Math.Max(1, (int)(height * sy)));
    }

    private void spriteDraw(SpriteBatch sb, Texture2D tex, Rectangle r, Color c)
    {
        if (tex == null) return;
        // Clipping auf ScreenBounds, um GPU-Load zu sparen
        var clipped = Rectangle.Intersect(r, new Rectangle(0, 0, screenBounds.Width, screenBounds.Height));
        if (clipped.Width <= 0 || clipped.Height <= 0) return;
        // Zeichnen mit Tinting (px-Texture = weißes 1×1-Pixel)
        sb.Draw(tex, clipped, c);
    }
}
