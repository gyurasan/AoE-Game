using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using AoE.Core.Economy;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

/// <summary>
/// Stein- und Goldhaufen leben (Nutzer 2026-12-23: „Steine und Gold schöner animieren“): Goldadern schimmern in einer
/// Welle über das ganze Feld, auf Gold und Steinkanten blitzen Lichter auf, und wo jemand schlägt, fliegen Splitter
/// und Staub. Alles hängt nur an animationTime und der Lage der Kachel - kein Zustand, nichts im Spielstand.
/// </summary>
public partial class RTSGameplayScreen
{
    internal const int GOLD_GLINTS = 3, STONE_GLINTS = 2, CHIPS = 6;
    internal const float CHIP_SECONDS = 0.8f;

    // Je Haufenbild: wo etwas blitzen kann (helle Bildpunkte), beim Gold dazu ein Bild nur aus seinen Goldpunkten
    private readonly Dictionary<Texture2D, (Point[] Spots, Texture2D Ore)> _pileShine = new();
    private readonly HashSet<(int X, int Y)> _minedTiles = new();
    private Texture2D _glintTex;

    /// <summary>
    /// Ein Lichtblitz auf einem Haufen: Glow 0 bis 1, Cycle zählt die Blitze (jeder sitzt woanders).
    /// VERTRAG: period = 2.4 + (hash &gt;&gt; k) % 7 * 0.35 Sekunden, bei Stein (rare) doppelt; jeder Blitz k ist um
    /// seinen Anteil und den Hash versetzt; er dauert 0,7 Sekunden und steigt und fällt als Sinusbogen, sonst 0.
    /// </summary>
    internal static (float Glow, int Cycle) PileGlint(float time, int hash, int k, bool rare)
    {
        float period = (2.4f + (hash >> k) % 7 * 0.35f) * (rare ? 2f : 1f);
        float t = time + period * k / 3f + hash % 97 * 0.13f;
        int cycle = (int)MathF.Floor(t / period);
        float age = t - cycle * period;
        return (age < 0.7f ? MathF.Sin(MathF.PI * age / 0.7f) : 0f, cycle);
    }

    /// <summary>
    /// Ein Splitter beim Abbau: Versatz als Anteil an Breite und Höhe des Haufens, Alpha 0 bis 1.
    /// VERTRAG: fliegt CHIP_SECONDS lang in einem Bogen nach links oder rechts, startet und landet auf Höhe 0
    /// (Y nie positiv) und verblasst im letzten Drittel.
    /// </summary>
    internal static (Vector2 Offset, float Alpha) PileChip(float time, int hash, int k)
    {
        float t = time + k * CHIP_SECONDS / CHIPS + hash % 31 * 0.07f;
        int cycle = (int)MathF.Floor(t / CHIP_SECONDS);
        float f = t / CHIP_SECONDS - cycle;
        int h = Hash(cycle, k, hash % 1009);
        float side = (h % 1000) / 500f - 1f;
        float high = 0.25f + (h >> 10) % 1000 / 1000f * 0.35f;
        return (new Vector2(side * 0.55f * f, -high * 4f * f * (1f - f)), MathHelper.Clamp((1f - f) * 3f, 0f, 1f));
    }

    /// <summary>Die Kacheln, an denen gerade Stein oder Gold geschlagen wird - einmal je Bild gesammelt.</summary>
    private void CollectMinedTiles()
    {
        _minedTiles.Clear();
        foreach (var u in units)
            if (u.State != UnitState.Dead && u.Job is { Phase: GatherPhase.Gathering, Resource: Resource.Stone or Resource.Gold } job)
                _minedTiles.Add((job.Source.X, job.Source.Y));
    }

    private (Point[] Spots, Texture2D Ore) PileShine(Texture2D tex, bool gold)
    {
        if (_pileShine.TryGetValue(tex, out var known))
            return known;
        var data = new Color[tex.Width * tex.Height];
        tex.GetData(0, null, data, 0, data.Length);
        var ore = new Color[data.Length];
        var spots = new List<Point>();
        for (int i = 0; i < data.Length; i++)
        {
            var c = data[i];
            bool shines = c.A > 200 && (gold ? c.R > 200 && c.G > 140 && c.B < 150 : c.R > 150 && c.G > 150 && c.B > 150);
            if (!shines)
                continue;
            ore[i] = c;
            if (c.R + c.G > (gold ? 420 : 320))
                spots.Add(new Point(i % tex.Width, i / tex.Width));
        }
        Texture2D oreTex = null;
        if (gold)
        {
            oreTex = new Texture2D(graphicsDevice, tex.Width, tex.Height);
            oreTex.SetData(ore);
        }
        return _pileShine[tex] = (spots.ToArray(), oreTex);
    }

    /// <summary>Ein vierstrahliger Stern, weiß mit weichem Kern, einmal angelegt.</summary>
    private Texture2D GlintTexture()
    {
        if (_glintTex != null)
            return _glintTex;
        const int n = 32;
        var data = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = MathF.Abs((x + 0.5f) / n * 2f - 1f), dy = MathF.Abs((y + 0.5f) / n * 2f - 1f);
                float rays = MathF.Max(0f, 1f - dx) * MathF.Exp(-dy * 14f) + MathF.Max(0f, 1f - dy) * MathF.Exp(-dx * 14f);
                float core = MathF.Exp(-(dx * dx + dy * dy) * 18f);
                data[y * n + x] = Color.White * MathHelper.Clamp(rays * 0.8f + core, 0f, 1f);
            }
        _glintTex = new Texture2D(graphicsDevice, n, n);
        _glintTex.SetData(data);
        return _glintTex;
    }

    /// <summary>
    /// Schimmer, Lichtblitze und Splitter über dem Haufen der Kachel (x, y), der auf <paramref name="target"/> steht.
    /// Nur auf gerade sichtbaren Kacheln, und nicht, wenn der Haufen winzig gezeichnet wird. Leuchtendes hat Alpha 0:
    /// es addiert sich im vormultiplizierten Batch. Unter Schnee blitzt es schwächer.
    /// </summary>
    private void DrawPileShine(SpriteBatch spriteBatch, int x, int y, Texture2D tex, Rectangle target, int hash)
    {
        if (target.Width < 24 || !tileMap.IsTileVisible(x, y, 0))
            return;
        bool gold = tileMap.GetTile(x, y)?.ResourceType == Resource.Gold;
        var (spots, ore) = PileShine(tex, gold);
        float light = 1f - 0.6f * _look.Snow;
        if (ore != null)
        {
            // Die Welle läuft schräg über das Feld: Nachbarhaufen schimmern kurz nacheinander
            float wave = MathF.Max(0f, MathF.Sin(animationTime * 1.5f - (x + y * 0.6f) * 0.55f));
            spriteBatch.Draw(ore, target, new Color(255, 225, 150, 0) * (0.12f + 0.6f * wave * wave * wave) * light);
        }
        float scale = target.Width / (float)tex.Width;
        for (int k = 0; k < (gold ? GOLD_GLINTS : STONE_GLINTS) && spots.Length > 0; k++)
        {
            var (glow, cycle) = PileGlint(animationTime, hash, k, !gold);
            if (glow < 0.04f)
                continue;
            var spot = spots[Hash(cycle, k, hash % 1009) % spots.Length];
            float size = target.Width * (gold ? 0.36f : 0.30f) * (0.5f + 0.5f * glow);
            var glint = GlintTexture();
            spriteBatch.Draw(glint, new Vector2(target.X + spot.X * scale, target.Y + spot.Y * scale), null,
                (gold ? new Color(255, 236, 170, 0) : new Color(215, 228, 245, 0)) * (glow * (gold ? 1f : 0.9f) * light),
                glow * 0.35f, new Vector2(glint.Width / 2f), size / glint.Width, SpriteEffects.None, 0f);
        }
        if (_minedTiles.Contains((x, y)))
            DrawPileChips(spriteBatch, target, hash, gold);
    }

    /// <summary>
    /// Steht ein Grasbüschel der Kachel (x, y) mit diesem Fuß (Welteinheiten) mitten in einem Haufen? Haufen liegen am
    /// Boden unter allen Büscheln - ohne die Prüfung wüchse das Gras von der Kachel dahinter auf dem Gold.
    /// </summary>
    private bool PileCovers(Vector2 foot, int x, int y)
    {
        float size = tileMap.TileSize;
        for (int py = y; py <= y + 1; py++)
            for (int px = x - 1; px <= x + 1; px++)
            {
                var tile = tileMap.GetTile(px, py);
                if (tile == null || PileSprites(tile.Type).Length == 0)
                    continue;
                float bottom = (py + 5f / 6f) * size;   // wie in DrawPile
                if (MathF.Abs(foot.X - (px + 0.5f) * size) < 0.7f * size && foot.Y < bottom && foot.Y > bottom - 1.25f * size)
                    return true;
            }
        return false;
    }

    private void DrawPileChips(SpriteBatch spriteBatch, Rectangle target, int hash, bool gold)
    {
        var foot = new Vector2(target.Center.X, target.Bottom - target.Height * 0.3f);
        // Staub: eine kleine Wolke je Schlagtakt, die wächst und vergeht
        for (int k = 0; k < 2; k++)
        {
            float f = (animationTime / 1.2f + k * 0.5f + hash % 13 * 0.1f) % 1f;
            float r = target.Width * (0.08f + 0.16f * f);
            spriteBatch.Draw(PuffTexture(), new Rectangle((int)(foot.X + (k * 2 - 1) * target.Width * 0.14f - r), (int)(foot.Y - r - target.Height * 0.2f * f),
                (int)(2 * r), (int)(2 * r)), (gold ? new Color(150, 122, 88) : new Color(176, 174, 168)) * (0.35f * (1f - f)));
        }
        int size = Math.Max(2, target.Width / 26);
        for (int k = 0; k < CHIPS; k++)
        {
            var (offset, alpha) = PileChip(animationTime, hash, k);
            var color = gold ? (k % 2 == 0 ? new Color(255, 205, 70) : new Color(96, 62, 44)) : (k % 2 == 0 ? new Color(206, 208, 212) : new Color(120, 122, 128));
            spriteBatch.Draw(px, new Rectangle((int)(foot.X + offset.X * target.Width), (int)(foot.Y + offset.Y * target.Height), size, size), color * alpha);
        }
    }
}
