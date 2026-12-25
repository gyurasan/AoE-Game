using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const int GROUND_CONTROL_TEXELS = 4;       // Texel des Steuerbilds je Kachel und Richtung

    private const float GROUND_SMOOTHING = 0.85f;      // Glättung der Kachelgrenzen, in Kacheln

    /// <summary>
    /// Das Steuerbild des Bodenshaders: je Kachel GROUND_CONTROL_TEXELS² Texel, rot
    /// Sand, grün Wasser, blau die Wassertiefe. Jeder Texel mittelt die Kacheln um
    /// sich mit einer Glockenkurve (GROUND_SMOOTHING): auf einer Kachelgrenze steht
    /// so genau die Hälfte, und der Shader zieht dort, mit Rauschen verschoben,
    /// eine weiche, unregelmäßige Grenze statt einer Kachelkante. Die Tiefe wächst
    /// mit dem Abstand zum Land, voll ab vier Kacheln. Sand und Wasser ändern sich
    /// im Spiel nicht - das Bild entsteht einmal je Karte.
    /// </summary>
    private Texture2D BuildGroundControl(GraphicsDevice gd)
    {
        int w = tileMap.Width, h = tileMap.Height, r = GROUND_CONTROL_TEXELS;
        var fields = new float[3, w, h];   // Sand, Wasser, Tiefe je Kachel
        var dist = new int[w, h];          // Abstand zum Land in Schritten, auch schräg
        var queue = new Queue<(int x, int y)>();
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                var type = tileMap.GetTile(x, y).Type;
                fields[0, x, y] = type == TileType.Sand ? 1f : 0f;
                fields[1, x, y] = type == TileType.Water ? 1f : 0f;
                dist[x, y] = type == TileType.Water ? int.MaxValue : 0;
                if (type != TileType.Water)
                    queue.Enqueue((x, y));
            }
        }
        while (queue.Count > 0)
        {
            var (x, y) = queue.Dequeue();
            for (int dx = -1; dx <= 1; dx++)
            {
                for (int dy = -1; dy <= 1; dy++)
                {
                    int nx = x + dx, ny = y + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || dist[nx, ny] <= dist[x, y] + 1)
                        continue;
                    dist[nx, ny] = dist[x, y] + 1;
                    queue.Enqueue((nx, ny));
                }
            }
        }
        for (int x = 0; x < w; x++)
        {
            for (int y = 0; y < h; y++)
            {
                fields[2, x, y] = fields[1, x, y] > 0f ? Math.Clamp((dist[x, y] - 1) / 3f, 0f, 1f) : 0f;
                // Stein und Gold am Wasser liegen auf dem Strand - der Kartenbau macht
                // nur Wiese am Ufer zu Sand, und der Haufen stand auf einem Grasfleck
                var type = tileMap.GetTile(x, y).Type;
                if (type is TileType.Mountain or TileType.GoldMine && dist[x, y] == 0 && NextToWater(x, y))
                    fields[0, x, y] = 1f;
            }
        }

        // Gewichte je Lage im Kachelinneren und Nachbarkachel (-2 bis 2)
        var weight = new float[r, 5];
        for (int s = 0; s < r; s++)
        {
            for (int k = 0; k < 5; k++)
            {
                float d = k - 2 + 0.5f - (s + 0.5f) / r;
                weight[s, k] = MathF.Exp(-d * d / (2f * GROUND_SMOOTHING * GROUND_SMOOTHING));
            }
        }
        var data = new Color[w * r * h * r];
        var sum = new float[3];
        for (int ty = 0; ty < h * r; ty++)
        {
            int cy = ty / r, sy = ty % r;
            for (int tx = 0; tx < w * r; tx++)
            {
                int cx = tx / r, sx = tx % r;
                float total = 0f;
                sum[0] = sum[1] = sum[2] = 0f;
                for (int j = 0; j < 5; j++)
                {
                    int ny = Math.Clamp(cy + j - 2, 0, h - 1);
                    for (int i = 0; i < 5; i++)
                    {
                        int nx = Math.Clamp(cx + i - 2, 0, w - 1);
                        float k = weight[sx, i] * weight[sy, j];
                        total += k;
                        for (int f = 0; f < 3; f++)
                            sum[f] += k * fields[f, nx, ny];
                    }
                }
                data[ty * w * r + tx] = new Color(sum[0] / total, sum[1] / total, sum[2] / total, 1f);
            }
        }
        var tex = new Texture2D(gd, w * r, h * r);
        tex.SetData(data);
        return tex;
    }

    /// <summary>Ob eine der acht Nachbarkacheln von (x, y) Wasser ist.</summary>
    private bool NextToWater(int x, int y)
    {
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if ((dx != 0 || dy != 0) && tileMap.GetTile(x + dx, y + dy)?.Type == TileType.Water)
                    return true;
        return false;
    }
}
