using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Lage der drei Kronen je Waldkachel in Welteinheiten (Kachel = 32)
    private static readonly (int X, int Y)[] CrownSpots = { (9, 9), (23, 12), (14, 24) };

    // Stammfuß des Baums einer Waldkachel in Welteinheiten, wenn die Kachel keinen Platz im Baumraster
    // des Waldes hat (Einzelbaum, alter Spielstand). Ein Baum je Kachel, damit zwischen den Kronen
    // Boden und Figuren zu sehen bleiben
    private static readonly (int X, int Y)[] TreeSpots = { (16, 22) };

    private const float FELL_TEX_SCALE = 0.5f;

    private static readonly Vector2 FELL_ANCHOR = new(72, 176);

    // Liegendes Holz wirft nur wenig Schatten - als Kontur (Bodenkontakt je Spalte) und dünn
    private const float FELL_SHADOW_DENSITY = 0.35f;

    /// <summary>
    /// Drei Bäume je Waldkachel - als Sprite mit Stamm, wenn geladen, sonst als
    /// gezeichnete Krone. Lage und Variante kommen fest aus dem Ortshash der
    /// Kachel – sonst zappelten die Bäume von Frame zu Frame.
    /// </summary>
    private void DrawCrowns(SpriteBatch spriteBatch, int x, int y)
    {
        int crownSize = (int)(CROWN_SIZE * cameraZoom);
        var tileRect = TileScreenRect(x, y);
        // Kronen ragen bis zu einer halben Krone über die Kachel hinaus, Bäume
        // mit Stamm bis zu drei Kronen nach oben
        var reach = new Rectangle(tileRect.X - crownSize, tileRect.Y - 3 * crownSize,
                                  tileRect.Width + 2 * crownSize, tileRect.Height + 4 * crownSize);
        if (!reach.Intersects(screenBounds))
            return;

        int hash = unchecked(x * 73856093 ^ y * 19349663) & 0x7FFFFFFF;
        for (int k = 0; k < CrownSpots.Length; k++)
        {
            int jx = (hash >> (k * 4)) % 7 - 3;
            int jy = (hash >> (k * 4 + 2)) % 7 - 3;
            var tex = crownTex[(hash >> k) % crownTex.Length];
            var center = WorldToScreen(new Vector2(x * tileMap.TileSize + CrownSpots[k].X + jx,
                                                   y * tileMap.TileSize + CrownSpots[k].Y + jy));
            spriteBatch.Draw(tex, new Rectangle((int)center.X - crownSize / 2, (int)center.Y - crownSize / 2,
                                                crownSize, crownSize), Color.White);
        }
    }

    /// <summary>
    /// Baum k (Index in TreeSpots) der Waldkachel (x, y): Stammfuß in Welteinheiten,
    /// Baumart (Index in _treeSprites) und Look. Alles fest aus Lage und k - sonst
    /// zappelten die Bäume von Bild zu Bild. Die Sorte folgt den Hainen: zwei von
    /// fünf Hainen sind Nadelhaine, jeder sechste Baum ist von der anderen Sorte.
    /// </summary>
    private (Vector2 Foot, int Sprite, int Look) TreeSpot(int x, int y, int k)
    {
        int hash = unchecked(x * 73856093 ^ y * 19349663) & 0x7FFFFFFF;
        int look = unchecked(hash ^ (k + 1) * 7919 * 31337) & 0x7FFFFFFF;
        var foot = new Vector2(x * tileMap.TileSize + TreeSpots[k].X + look % 11 - 5,
                               y * tileMap.TileSize + TreeSpots[k].Y + (look >> 4) % 9 - 4);
        if (Data.TileMap.TreePoint(x, y) is { } point)
            foot = new Vector2((x + point.X) * tileMap.TileSize, (y + point.Y) * tileMap.TileSize);
        // Haine von etwa 6 x 5 Kacheln, je Band von 5 Zeilen um 3 Kacheln versetzt.
        int grove = unchecked((x + y / 5 * 3) / 6 * 83492791 ^ y / 5 * 19349663) & 0x7FFFFFFF;
        bool conifer = grove % 5 < 2;
        if ((look >> 8) % 6 == 0) conifer = !conifer;
        // Unter den Baumarten der Sorte der ((look >> 12) % Anzahl)-te; fehlt die Sorte,
        // einfach der ((look >> 12) % Gesamtnummer)-te.
        int count = 0;
        for (int i = 0; i < _treeSprites.Length; i++)
            if (_treeSprites[i].Conifer == conifer) count++;
        int sprite;
        if (count > 0)
        {
            int pick = (look >> 12) % count;
            sprite = 0;
            for (int i = 0; i < _treeSprites.Length; i++)
            {
                if (_treeSprites[i].Conifer == conifer)
                {
                    if (pick == 0) { sprite = i; break; }
                    pick--;
                }
            }
        }
        else
        {
            sprite = (look >> 12) % _treeSprites.Length;
        }
        return (foot, sprite, look);
    }

    /// <summary>
    /// Ein Baum als Sprite: so hoch, wie seine Art in TreeAssets sagt, mit dem
    /// Stammfuß unten in der Mitte. Cullt selbst (die Krone schwingt bis zu 5 %
    /// der Höhe zur Seite). Wiegt sich im Wind, in Streifen gezeichnet
    /// (Wind.TreeSway, Wind.SwayStrips).
    /// </summary>
    private void DrawTree(SpriteBatch spriteBatch, int x, int y, int k, bool hover = false)
    {
        var (foot, sprite, look) = TreeSpot(x, y, k);
        var (tex, height, _) = _treeSprites[sprite];
        // Wird an der Kachel Holz geschlagen, fällt ein Baum nach dem anderen (Tile.TreeStage)
        int stage = tileMap.GetTile(x, y)?.TreeStage(FellOrder(x, y, k), TreeSpots.Length) ?? Data.Tile.TREE_STANDING;
        if (stage != Data.Tile.TREE_STANDING && sprite < _treeFellSprites.Length
            && _treeFellSprites[sprite][stage - 1] is { } fell)
        {
            DrawFelledTree(spriteBatch, SeasonFelled(sprite, stage, fell), tex, height, foot, FellsLeft(look), hover);
            return;
        }
        var screen = WorldToScreen(foot);
        int treeHeight = (int)(height * cameraZoom);
        int treeWidth = treeHeight * tex.Width / tex.Height;
        var target = new Rectangle((int)screen.X - treeWidth / 2, (int)screen.Y - treeHeight,
                                   treeWidth, treeHeight);
        // Cullen: die Krone schwingt bis zu 5 % der Höhe zur Seite.
        var cull = new Rectangle(target.Left - treeHeight / 16, target.Top,
                                 target.Width + treeHeight / 8, target.Height);
        if (!screenBounds.Intersects(cull)) return;
        float sway = Wind.TreeSway(foot / tileMap.TileSize, animationTime, look);
        // Schlagschatten (C7, Wind): der Schatten wiegt sich mit dem Baum - jedes Band
        // rückt genau so, wie der Baumstreifen auf seiner Höhe; im Winter wirft der kahle Baum ihn
        DrawSwayCastShadow(spriteBatch, TreeShadowTex(sprite), target, SpriteEffects.None, 0, TREE_SHADOW_DENSITY, sway);
        // Jahreszeiten (JZ7): kahl, Herbstlaub und Schnee als gleich große Schichten übereinander
        var layers = TreeLayers(sprite);
        var shown = TreeShadowTex(sprite);
        // Schicht für Schicht, nicht Streifen für Streifen: jeder Wechsel des Bilds kostet einen
        // Zeichenaufruf - im Winter (Baum und Schnee) wären es sonst 24 je Baum. Die Streifen
        // überdecken sich nicht, das Bild bleibt dasselbe
        foreach (var (layer, alpha) in layers)
            foreach (var strip in Wind.SwayStrips(target, tex.Width, tex.Height, sway))
                spriteBatch.Draw(layer, strip.Position, strip.Source, Color.White * alpha, 0f, Vector2.Zero, strip.Scale, SpriteEffects.None, 0f);
        // C17: hover - dieselben Streifen noch einmal additiv (Alpha 0)
        if (hover)
            foreach (var strip in Wind.SwayStrips(target, tex.Width, tex.Height, sway))
                spriteBatch.Draw(shown, strip.Position, strip.Source, HoverLift, 0f, Vector2.Zero, strip.Scale, SpriteEffects.None, 0f);
    }

    /// <summary>
    /// In welcher Reihenfolge die Bäume der Waldkachel (x, y) fallen: 0 zuerst. Fest aus der
    /// Lage, damit derselbe Baum fällt, so oft das Bild auch gezeichnet wird.
    /// VERTRAG: first = ((x * 73856093 ^ y * 19349663) &amp; 0x7FFFFFFF) &gt;&gt; 7 mod TreeSpots.Length
    /// (unchecked); Ergebnis (k - first + TreeSpots.Length) mod TreeSpots.Length.
    /// </summary>
    internal static int FellOrder(int x, int y, int k)
    {
        int hash = unchecked(x * 73856093 ^ y * 19349663) & 0x7FFFFFFF;
        int first = (hash >> 7) % TreeSpots.Length;
        return (k - first + TreeSpots.Length) % TreeSpots.Length;
    }

    /// <summary>Fällt der Baum mit diesem Look nach links (sonst nach rechts)? Fest aus dem
    /// Look, damit ein liegender Baum nie die Seite wechselt.</summary>
    internal static bool FellsLeft(int look) => ((look >> 17) & 1) == 1;

    /// <summary>
    /// Wo ein Bild einer Fällstufe liegt: der Stammfuß (FELL_ANCHOR im Bild) auf
    /// <paramref name="footScreen"/>, ein Bildpunkt = height / standingHeight / FELL_TEX_SCALE
    /// Welteinheiten. Fällt der Baum nach links, wird gespiegelt gezeichnet - der Anker wandert
    /// auf texWidth - FELL_ANCHOR.X.
    /// VERTRAG: px = height / standingHeight / FELL_TEX_SCALE * zoom; ax = (left ? texWidth -
    /// FELL_ANCHOR.X : FELL_ANCHOR.X) * px; Ergebnis new Rectangle((int)MathF.Round(footScreen.X -
    /// ax), (int)MathF.Round(footScreen.Y - FELL_ANCHOR.Y * px), (int)MathF.Round(texWidth * px),
    /// (int)MathF.Round(texHeight * px)). Reine Rechnung ohne Grafik.
    /// </summary>
    internal static Rectangle FelledTreeRect(Vector2 footScreen, int texWidth, int texHeight, float height,
                                             int standingHeight, float zoom, bool left)
    {
        float px = height / standingHeight / FELL_TEX_SCALE * zoom;
        float ax = (left ? texWidth - FELL_ANCHOR.X : FELL_ANCHOR.X) * px;
        return new Rectangle((int)MathF.Round(footScreen.X - ax), (int)MathF.Round(footScreen.Y - FELL_ANCHOR.Y * px),
                             (int)MathF.Round(texWidth * px), (int)MathF.Round(texHeight * px));
    }

    /// <summary>
    /// Ein gefällter Baum in einer Stufe (Bild <paramref name="tex"/>): Stumpf am Stammfuß,
    /// daneben der liegende Baum oder die Stammstücke - im Maßstab des stehenden Baums
    /// <paramref name="standing"/>, ohne Wind, mit dünnem Konturschatten.
    /// </summary>
    private void DrawFelledTree(SpriteBatch spriteBatch, Texture2D tex, Texture2D standing, float height,
                                Vector2 foot, bool left, bool hover)
    {
        var target = FelledTreeRect(WorldToScreen(foot), tex.Width, tex.Height, height, standing.Height, cameraZoom, left);
        if (!screenBounds.Intersects(target)) return;
        var effects = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        DrawCastShadow(spriteBatch, tex, target, effects, contour: true, density: FELL_SHADOW_DENSITY);
        spriteBatch.Draw(tex, target, null, Color.White, 0f, Vector2.Zero, effects, 0f);
        if (hover)
            spriteBatch.Draw(tex, target, null, HoverLift, 0f, Vector2.Zero, effects, 0f);
    }
}
