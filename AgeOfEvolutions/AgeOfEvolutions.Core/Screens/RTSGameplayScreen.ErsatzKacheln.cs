using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Fester Seed: die prozeduralen Texturen sollen bei jedem Start gleich aussehen.
    private readonly Random _texRng = new Random(1337);

    private Texture2D BuildSandTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        b.FillRect(0, 0, 32, 32, new Color(210, 190, 130));
        b.Noise(new Color(210, 190, 130), 8, _texRng, 0.7f);
        // Kleine Kieselsteine
        for (int i = 0; i < 8; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            b.Set(x, y, new Color(180, 160, 110));
        }
        return b.Build(gd);
    }

    private Texture2D BuildRockTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        b.FillRect(0, 0, 32, 32, new Color(130, 130, 125));
        b.Noise(new Color(130, 130, 125), 15, _texRng, 0.5f);
        // Felsbrocken
        for (int i = 0; i < 4; i++)
        {
            int x = _texRng.Next(28) + 2, y = _texRng.Next(28) + 2;
            b.FillCircle(x, y, _texRng.Next(2, 4), new Color(100, 100, 95));
            b.FillCircle(x - 1, y - 1, 1, new Color(150, 150, 140));
        }
        return b.Build(gd);
    }

    /// <summary>
    /// Wasser mit sanftem Kräuseln aus zwei überlagerten Wellen und kurzen
    /// Glanzlichtern, die je Variante woanders liegen. Der Grund ist in allen
    /// Frames gleich, damit nichts flimmert; beide Wellen schließen an allen
    /// Kachelrändern nahtlos an und laufen je Frame eine Viertelperiode weiter.
    /// </summary>
    private Texture2D BuildWaterTexture(GraphicsDevice gd, int frame, int variant)
    {
        var b = new TextureBuilder(32, 32);
        var deep = new Color(46, 96, 158);
        b.FillRect(0, 0, 32, 32, deep);
        b.Noise(deep, 4, new Random(99), 0.5f);

        var band = new Color(56, 110, 172);
        for (int y = 0; y < 32; y++)
        {
            for (int x = 0; x < 32; x++)
            {
                double a = 2 * Math.PI * (x + 2 * y) / 32.0 + frame * Math.PI / 2;
                double c = 2 * Math.PI * (3 * x - y) / 32.0 - frame * Math.PI / 2;
                if (Math.Sin(a) + 0.7 * Math.Sin(c) > 1.1)
                    b.Set(x, y, band);
            }
        }

        var glint = new Color(150, 195, 235);
        var rng = new Random(7 + variant * 13);
        for (int i = 0; i < 4; i++)
        {
            int gx = (rng.Next(32) + frame * 2) % 32, gy = rng.Next(32);
            b.FillRect(gx, gy, 2 + rng.Next(2), 1, glint);
        }
        return b.Build(gd);
    }

    private Texture2D BuildMountainTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        b.FillRect(0, 0, 32, 32, new Color(130, 125, 120));
        b.Noise(new Color(130, 125, 120), 12, _texRng, 0.6f);

        // Bergkamm: diagonale Felsen
        for (int i = 0; i < 6; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            int sz = _texRng.Next(2, 5);
            b.FillRect(x, y, sz, sz, new Color(110, 105, 100));
            b.Set(x + 1, y, new Color(140, 135, 128)); // Lichtkante
            b.Set(x, y + sz - 1, new Color(80, 78, 72)); // Schattenkante
        }
        // Steinbruch-Spuren (dunkle Punkte)
        for (int i = 0; i < 8; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            b.Set(x, y, new Color(95, 92, 88));
        }
        return b.Build(gd);
    }

    private Texture2D BuildGoldTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        // Brauner Untergrund
        b.FillRect(0, 0, 32, 32, new Color(140, 110, 70));
        b.Noise(new Color(140, 110, 70), 10, _texRng, 0.5f);

        // Goldklumpen
        for (int i = 0; i < 8; i++)
        {
            int x = _texRng.Next(28) + 2, y = _texRng.Next(28) + 2;
            int sz = _texRng.Next(1, 3);
            b.FillRect(x, y, sz, sz, new Color(255, 200, 50));
            if (sz > 1) b.Set(x, y, new Color(255, 230, 120)); // Glanz
        }
        // Fels um die Adern
        for (int i = 0; i < 5; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            b.FillCircle(x, y, _texRng.Next(1, 3), new Color(100, 80, 55));
        }
        return b.Build(gd);
    }
}
