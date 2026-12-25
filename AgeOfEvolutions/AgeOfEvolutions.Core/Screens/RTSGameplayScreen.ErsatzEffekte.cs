using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const int CROWN_SIZE = 24;   // Durchmesser einer Krone in Welteinheiten

    // Angriffskreis auf der Minikarte (AM1): Radius in Pixeln, Farbe und Deckkraft - auch voll
    // leicht durchsichtig, Gelände und Einheitenpunkte scheinen durch
    // (Nutzer 2026-11-27: „darf etwas dicker sein der rote kreis und leicht pulsierend“ -
    // Radius 11 statt 9, Rand 4,5 statt 3 px, deckender; die Scheibe ist ALERT_SUPERSAMPLE-fach
    // fein angelegt, damit sie beim Pulsieren glatt skaliert)
    private const int ALERT_RADIUS = 11;

    private const float ALERT_RIM = 4.5f;

    private const int ALERT_SUPERSAMPLE = 4;

    private Texture2D CreateTexture(GraphicsDevice device, int width, int height, Color color)
    {
        var texture = new Texture2D(device, width, height);
        var colors = new Color[width * height];
        for (int i = 0; i < colors.Length; i++)
            colors[i] = color;
        texture.SetData(colors);
        return texture;
    }

    /// <summary>
    /// Eine Baumkrone mit durchsichtigem Grund: Schatten nach rechts unten,
    /// Blattbüschel am Rand und Licht von links oben.
    /// </summary>
    private Texture2D BuildCrownTexture(GraphicsDevice gd, int variant)
    {
        var rng = new Random(815 + variant * 31);
        var b = new TextureBuilder(CROWN_SIZE, CROWN_SIZE);
        int m = CROWN_SIZE / 2;
        b.FillCircle(m + 2, m + 3, 10, new Color(24, 56, 22));
        b.FillCircle(m, m, 10, new Color(40, 98, 34));
        for (int i = 0; i < 6; i++)
            b.FillCircle(m + rng.Next(-7, 8), m + rng.Next(-7, 8), rng.Next(3, 5), new Color(50, 114, 40));
        b.FillCircle(m - 3, m - 4, 4, new Color(78, 140, 52));
        b.Set(m - 5, m - 6, new Color(110, 170, 70));
        return b.Build(gd);
    }

    /// <summary>
    /// Gibt nach einem eigenen Shader-Durchgang alle Texture Units frei (C16). Unter OpenGL darf
    /// dasselbe Bild nie an zwei Units zugleich hängen - auch nicht über Durchgänge hinweg (das
    /// Rauschbild nutzen Boden- und Wege-Shader) -, sonst zeichnet der Nebel danach die ganze
    /// Spielfläche schwarz.
    /// VERTRAG: graphicsDevice.Textures[i] = null für i von 0 bis 15.
    /// </summary>
    private void ReleaseTextureUnits()
    {
        // Alle Texture Units leeren, damit kein Bild an zwei Units zugleich hängt
        for (int i = 0; i < 16; i++)
            graphicsDevice.Textures[i] = null;
    }

    /// <summary>Kastenfilter mit Radius r, waagerecht und senkrecht, über den Rand hinweg kachelbar.</summary>
    private static float[] BoxBlurWrap(float[] v, int size, int r)
    {
        var tmp = new float[v.Length];
        var dst = new float[v.Length];
        float inv = 1f / (2 * r + 1);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float acc = 0f;
                for (int k = -r; k <= r; k++)
                    acc += v[y * size + ((x + k) % size + size) % size];
                tmp[y * size + x] = acc * inv;
            }
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float acc = 0f;
                for (int k = -r; k <= r; k++)
                    acc += tmp[((y + k) % size + size) % size * size + x];
                dst[y * size + x] = acc * inv;
            }
        return dst;
    }

    /// <summary>
    /// Kachelbares Rauschen für den Bodenshader, 256² Texel, in jedem Farbkanal ein
    /// eigenes: Wertrauschen in vier Oktaven ab einem 8×8-Gitter, auf gleichmäßig
    /// verteilte Werte von 0 bis 1 gebracht - so trifft eine Schwelle im Shader einen
    /// vorhersehbaren Anteil der Fläche. Mit Mipmaps, damit es beim Herauszoomen
    /// nicht flimmert; fester Seed, derselbe Boden bei jedem Start.
    /// finestCells: das feinste Gitter (64 für den Boden; der Nebel nimmt nur 8 und 16 und ist
    /// darum weich, Nutzer 2026-12-13: „Nebel grösser und weicher“). blur: so viele Texel weit
    /// wird jeder Kanal vor dem Angleichen weichgezeichnet (dreimal Kastenfilter, kachelbar) -
    /// das glättet auch die Knicke des Wertrauschens an den Gitterlinien („noch etwas weicher“).
    /// </summary>
    private static Texture2D BuildNoiseTexture(GraphicsDevice gd, int finestCells = 64, int seed = 4711, int blur = 0)
    {
        const int size = 256;
        var rng = new Random(seed);
        var level = new Vector4[size * size];
        for (int c = 0; c < 4; c++)
        {
            var v = new float[size * size];
            float amp = 1f;
            for (int cells = 8; cells <= finestCells; cells *= 2, amp *= 0.5f)
            {
                var grid = new float[cells * cells];
                for (int i = 0; i < grid.Length; i++)
                    grid[i] = (float)rng.NextDouble();
                float cell = size / (float)cells;
                for (int y = 0; y < size; y++)
                {
                    int y0 = (int)(y / cell), y1 = (y0 + 1) % cells;
                    float fy = MathHelper.SmoothStep(0f, 1f, y / cell - y0);
                    for (int x = 0; x < size; x++)
                    {
                        int x0 = (int)(x / cell), x1 = (x0 + 1) % cells;
                        float fx = MathHelper.SmoothStep(0f, 1f, x / cell - x0);
                        float top = MathHelper.Lerp(grid[y0 * cells + x0], grid[y0 * cells + x1], fx);
                        float bottom = MathHelper.Lerp(grid[y1 * cells + x0], grid[y1 * cells + x1], fx);
                        v[y * size + x] += amp * MathHelper.Lerp(top, bottom, fy);
                    }
                }
            }
            for (int pass = 0; blur > 0 && pass < 3; pass++)
                v = BoxBlurWrap(v, size, blur);
            // Rang statt Wert: gleichmäßig verteilt
            var order = Enumerable.Range(0, v.Length).OrderBy(i => v[i]).ToArray();
            for (int i = 0; i < order.Length; i++)
            {
                float rank = i / (float)(order.Length - 1);
                ref var texel = ref level[order[i]];
                if (c == 0) texel.X = rank;
                else if (c == 1) texel.Y = rank;
                else if (c == 2) texel.Z = rank;
                else texel.W = rank;
            }
        }
        var tex = new Texture2D(gd, size, size, true, SurfaceFormat.Color);
        for (int lv = 0, s = size; lv < tex.LevelCount; lv++, s /= 2)
        {
            tex.SetData(lv, null, level.Select(t => new Color(t)).ToArray(), 0, s * s);
            if (s == 1)
                break;
            // nächste Stufe: je 2×2 Texel gemittelt
            int n = s / 2;
            var next = new Vector4[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    next[y * n + x] = (level[2 * y * s + 2 * x] + level[2 * y * s + 2 * x + 1]
                                       + level[(2 * y + 1) * s + 2 * x] + level[(2 * y + 1) * s + 2 * x + 1]) / 4f;
                }
            }
            level = next;
        }
        return tex;
    }

    /// <summary>
    /// Scheibe für den Angriffskreis (AM1), weiß, einmal angelegt: innen zu 70 % gedeckt, ein
    /// ALERT_RIM Bildschirmpixel breiter Rand voll, die Kante 1 Bildschirmpixel weich - so bleibt
    /// der Kreis auch über rotem Einheitengewimmel als Kreis erkennbar. ALERT_SUPERSAMPLE-fach
    /// feiner als gezeichnet, damit das Pulsieren glatt skaliert.
    /// VERTRAG: ist _alertDisc nicht null, _alertDisc. Sonst k = ALERT_SUPERSAMPLE; n = 2 *
    /// ALERT_RADIUS * k; je Bildpunkt (x, y): d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f),
    /// new Vector2(n / 2f, n / 2f)); edge = MathHelper.Clamp((n / 2f - d) / k, 0f, 1f); fill = d >=
    /// n / 2f - ALERT_RIM * k ? 1f : 0.7f; Farbe Color.White * (edge * fill). _alertDisc = new
    /// Texture2D(graphicsDevice, n, n) mit SetData dieser Farben (Zeile für Zeile, Index y * n + x);
    /// Rückgabe _alertDisc.
    /// </summary>
    private Texture2D AlertDiscTexture()
    {
        if (_alertDisc != null)
            return _alertDisc;
        int k = ALERT_SUPERSAMPLE;
        int n = 2 * ALERT_RADIUS * k;
        Color[] data = new Color[n * n];
        for (int y = 0; y < n; y++)
        {
            for (int x = 0; x < n; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(n / 2f, n / 2f));
                float edge = MathHelper.Clamp((n / 2f - d) / k, 0f, 1f);
                float fill = d >= n / 2f - ALERT_RIM * k ? 1f : 0.7f;
                data[y * n + x] = Color.White * (edge * fill);
            }
        }
        _alertDisc = new Texture2D(graphicsDevice, n, n);
        _alertDisc.SetData(data);
        return _alertDisc;
    }
}
