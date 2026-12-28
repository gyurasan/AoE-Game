using System;
using System.Collections.Generic;
using AoE.Core.Entities;
using AoE.Core.Map;

namespace AoE.Core.Pathfinding;

/// <summary>Sucht auf Kachelgittern mit wiederverwendeten Puffern.</summary>
public static class GridSearch
{
    // Erst die vier geraden Richtungen, dann die vier schrägen (nur durch Mauerlücken, IsWallGap)
    private static readonly int[] Dx = { 0, 1, 0, -1, 1, 1, -1, -1 };
    private static readonly int[] Dy = { -1, 0, 1, 0, -1, 1, 1, -1 };

    [ThreadStatic]
    private static Buffers? _buffers;

    private sealed class Buffers(int size)
    {
        internal int[] Seen = new int[size];
        internal int[] Closed = new int[size];
        internal int[] Cost = new int[size];
        internal int[] From = new int[size];
        internal int[] Queue = new int[size];
        internal int Stamp;
        internal PriorityQueue<int, int> Open = new();
    }

    private static Buffers Take(int size)
    {
        if (_buffers is null || _buffers.Seen.Length < size)
        {
            _buffers = new Buffers(size);
        }

        Buffers buffers = _buffers;
        buffers.Stamp++;
        buffers.Open.Clear();
        return buffers;
    }

    /// <summary>
    /// Ob der schräge Schritt zwischen zwei Mauerstücken hindurchführt, die sich nur über Eck berühren: beide Kacheln
    /// neben dem Schritt sind gesperrt und Mauer. Ist eine davon frei, geht der Weg ohnehin gerade außen herum.
    /// </summary>
    private static bool IsWallGap(MapGrid map, Func<int, int, bool> isWall, int x, int y, int nx, int ny)
        => map.GetTile(nx, y) is { IsPassable: false } && map.GetTile(x, ny) is { IsPassable: false }
           && isWall(nx, y) && isWall(x, ny);

    /// <summary>
    /// Findet die besuchte Kachel mit dem kleinsten quadrierten Zielabstand. Mit <paramref name="isWall"/>
    /// geht es auch schräg durch Mauerlücken.
    /// </summary>
    public static Position Nearest(MapGrid map, Position start, Position target, Func<int, int, bool>? isWall = null)
    {
        Buffers buffers = Take(map.Width * map.Height);
        int startIndex = start.Y * map.Width + start.X;
        Position best = start;
        long bestDistance = DistanceSquared(start.X, start.Y, target);
        if (bestDistance == 0)
        {
            return best;
        }

        buffers.Seen[startIndex] = buffers.Stamp;
        buffers.Queue[0] = startIndex;
        int head = 0;
        int tail = 1;

        while (head < tail)
        {
            int current = buffers.Queue[head++];
            int currentX = current % map.Width;
            int currentY = current / map.Width;

            for (int k = 0; k < (isWall is null ? 4 : 8); k++)
            {
                int nx = currentX + Dx[k];
                int ny = currentY + Dy[k];
                if (nx < 0 || nx >= map.Width || ny < 0 || ny >= map.Height)
                {
                    continue;
                }

                int next = ny * map.Width + nx;
                if (buffers.Seen[next] == buffers.Stamp)
                {
                    continue;
                }

                Tile? tile = map.GetTile(nx, ny);
                if (tile is null || !tile.IsPassable
                    || (k >= 4 && !IsWallGap(map, isWall!, currentX, currentY, nx, ny)))
                {
                    continue;
                }

                buffers.Seen[next] = buffers.Stamp;
                long distance = DistanceSquared(nx, ny, target);
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = new Position(nx, ny);
                    if (distance == 0)
                    {
                        return best;
                    }
                }

                buffers.Queue[tail++] = next;
            }
        }

        return best;
    }

    /// <summary>
    /// Findet einen kürzesten Weg per A* oder null, falls keiner existiert. Mit <paramref name="isWall"/> geht es
    /// auch schräg durch Mauerlücken; so ein Schritt kostet wie zwei gerade.
    /// </summary>
    public static List<Position>? FindPath(MapGrid map, Position start, Position target, Func<int, int, bool>? isWall = null)
    {
        if (start.X < 0 || start.X >= map.Width || start.Y < 0 || start.Y >= map.Height)
        {
            return null;
        }

        Buffers buffers = Take(map.Width * map.Height);
        int startIndex = start.Y * map.Width + start.X;
        buffers.Open.Enqueue(startIndex, Heuristic(start.X, start.Y, target));
        buffers.Cost[startIndex] = 0;
        buffers.From[startIndex] = -1;
        buffers.Seen[startIndex] = buffers.Stamp;

        while (buffers.Open.Count > 0)
        {
            int current = buffers.Open.Dequeue();
            int currentX = current % map.Width;
            int currentY = current / map.Width;
            if (currentX == target.X && currentY == target.Y)
            {
                List<Position> path = new();
                int step = current;
                while (step != -1)
                {
                    path.Add(new Position(step % map.Width, step / map.Width));
                    step = buffers.From[step];
                }

                path.Reverse();
                return path;
            }

            buffers.Closed[current] = buffers.Stamp;

            for (int k = 0; k < (isWall is null ? 4 : 8); k++)
            {
                int nx = currentX + Dx[k];
                int ny = currentY + Dy[k];
                if (nx < 0 || nx >= map.Width || ny < 0 || ny >= map.Height)
                {
                    continue;
                }

                Tile? tile = map.GetTile(nx, ny);
                if (tile is null || !tile.IsPassable
                    || (k >= 4 && !IsWallGap(map, isWall!, currentX, currentY, nx, ny)))
                {
                    continue;
                }

                int next = ny * map.Width + nx;
                if (buffers.Closed[next] == buffers.Stamp)
                {
                    continue;
                }

                int g = buffers.Cost[current] + (k < 4 ? 1 : 2);
                if (buffers.Seen[next] != buffers.Stamp || g < buffers.Cost[next])
                {
                    buffers.Seen[next] = buffers.Stamp;
                    buffers.Cost[next] = g;
                    buffers.From[next] = current;
                    buffers.Open.Enqueue(next, g + Heuristic(nx, ny, target));
                }
            }
        }

        return null;
    }

    private static long DistanceSquared(int x, int y, Position target)
    {
        long dx = (long)x - target.X;
        long dy = (long)y - target.Y;
        return dx * dx + dy * dy;
    }

    private static int Heuristic(int x, int y, Position target)
    {
        return Math.Abs(x - target.X) + Math.Abs(y - target.Y);
    }
}
