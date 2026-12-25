using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AoE.Core.World;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

// Alle Grasbüschel in einem Bild: Die Tiefenschicht zeichnet Tausende Büschel gemischt, und jeder
// Wechsel der Textur kostet einen eigenen Grafikaufruf. Mit getrennten Bildern waren das bei weiter
// Sicht rund 13 ms je Bild (Mac, Debug, 2026-12-25).
public partial class RTSGameplayScreen
{
    private Texture2D _tuftAtlas;

    // Lage im Atlas: erst die grünen Büschel (_tuftSprites), dann ihre Strohauflagen in derselben
    // Reihenfolge, dann die dürren Büschel (_tuftWinterSprites)
    private Rectangle[] _tuftCells = Array.Empty<Rectangle>();

    /// <summary>Baut den Atlas aus _tuftSprites und _tuftWinterSprites; ohne Büschel bleibt er null.</summary>
    private void BuildTuftAtlas()
    {
        UnloadTuftAtlas();
        if (_tuftSprites.Length == 0)
            return;

        var images = new List<(Color[] Data, int Width, int Height)>();
        foreach (var tex in _tuftSprites)
            images.Add((PixelsOf(tex), tex.Width, tex.Height));
        for (int i = 0; i < _tuftSprites.Length; i++)
        {
            var (data, w, h) = images[i];
            var straw = new Color[data.Length];
            SeasonSprites.AutumnOverlay(MemoryMarshal.AsBytes(data.AsSpan()), MemoryMarshal.AsBytes(straw.AsSpan()),
                                        w, h, AutumnPalette.Straw);
            images.Add((straw, w, h));
        }
        foreach (var tex in _tuftWinterSprites)
            images.Add((PixelsOf(tex), tex.Width, tex.Height));

        // Zellen auf Vielfachen von 64 und mindestens 32 Bildpunkte Luft: so mischen sich auch in
        // den kleinen Stufen (bis 1/32) keine Nachbarn
        int cell = 0;
        foreach (var (_, w, h) in images)
            cell = Math.Max(cell, (Math.Max(w, h) + 32 + 63) / 64 * 64);
        int columns = Math.Min(4, images.Count);
        int rows = (images.Count + columns - 1) / columns;
        int width = columns * cell, height = rows * cell;

        var level = new Color[width * height];
        _tuftCells = new Rectangle[images.Count];
        for (int i = 0; i < images.Count; i++)
        {
            var (data, w, h) = images[i];
            int left = i % columns * cell, top = i / columns * cell;
            _tuftCells[i] = new Rectangle(left, top, w, h);
            for (int y = 0; y < h; y++)
                Array.Copy(data, y * w, level, (top + y) * width + left, w);
        }

        _tuftAtlas = new Texture2D(graphicsDevice, width, height, true, SurfaceFormat.Color);
        for (int lv = 0; lv < _tuftAtlas.LevelCount; lv++)
        {
            _tuftAtlas.SetData(lv, null, level, 0, level.Length);
            level = HalfSize(level, ref width, ref height);
        }
    }

    private void UnloadTuftAtlas()
    {
        _tuftAtlas?.Dispose();
        _tuftAtlas = null;
        _tuftCells = Array.Empty<Rectangle>();
    }

    private static Color[] PixelsOf(Texture2D tex)
    {
        var data = new Color[tex.Width * tex.Height];
        tex.GetData(data);
        return data;
    }

    /// <summary>Die nächstkleinere Stufe: je 2 x 2 Bildpunkte gemittelt (Farben mit Alpha vormultipliziert).</summary>
    private static Color[] HalfSize(Color[] source, ref int width, ref int height)
    {
        int w = Math.Max(1, width / 2), h = Math.Max(1, height / 2);
        var result = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int x0 = Math.Min(2 * x, width - 1), x1 = Math.Min(2 * x + 1, width - 1);
                int y0 = Math.Min(2 * y, height - 1) * width, y1 = Math.Min(2 * y + 1, height - 1) * width;
                Color a = source[y0 + x0], b = source[y0 + x1], c = source[y1 + x0], d = source[y1 + x1];
                result[y * w + x] = new Color((a.R + b.R + c.R + d.R + 2) / 4, (a.G + b.G + c.G + d.G + 2) / 4,
                                              (a.B + b.B + c.B + d.B + 2) / 4, (a.A + b.A + c.A + d.A + 2) / 4);
            }
        width = w;
        height = h;
        return result;
    }

    /// <summary>Ein Büschel aus der Zelle <paramref name="index"/> des Atlas, ein Streifen des Winds.</summary>
    private void DrawTuftStrip(SpriteBatch spriteBatch, int index, (Rectangle Source, Vector2 Position, Vector2 Scale) strip,
                               float alpha, SpriteEffects effect)
    {
        var source = strip.Source;
        source.Offset(_tuftCells[index].Location);
        spriteBatch.Draw(_tuftAtlas, strip.Position, source, Color.White * alpha, 0f, Vector2.Zero, strip.Scale, effect, 0f);
    }
}
