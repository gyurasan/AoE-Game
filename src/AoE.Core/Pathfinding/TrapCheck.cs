using System;
using System.Collections.Generic;

#nullable enable

namespace AoE.Core.Pathfinding;

/// <summary>Prüft Bauplätze auf abgeschnittene freie Bereiche.</summary>
public static class TrapCheck
{
    [ThreadStatic]
    private static int[] _marks = null!;

    [ThreadStatic]
    private static int[] _queue = null!;

    [ThreadStatic]
    private static int _searchNumber;

    /// <summary>Prüft, ob das Gebäude einen kleinen freien Bereich abschneidet.</summary>
    public static bool CutsOff(Func<int, int, bool> isWalkable, int x, int y, int size, int trapTiles)
    {
        if (size <= 0 || trapTiles <= 0)
            return false;

        var ring = new List<RingTile>(4 * size + 4);

        // Ring im Uhrzeigersinn, ohne doppelte Ecken.
        for (int i = 0; i < size + 2; i++)
            AddRingTile(ring, isWalkable, x - 1 + i, y - 1);
        for (int i = 0; i < size + 1; i++)
            AddRingTile(ring, isWalkable, x + size, y + i);
        for (int i = 0; i < size + 1; i++)
            AddRingTile(ring, isWalkable, x + size - 1 - i, y + size);
        for (int i = 0; i < size; i++)
            AddRingTile(ring, isWalkable, x - 1, y + size - 1 - i);

        int freeRingCount = 0;
        int transitions = 0;
        for (int i = 0; i < ring.Count; i++)
        {
            if (ring[i].Free)
                freeRingCount++;

            int previous = (i + ring.Count - 1) % ring.Count;
            if (!ring[previous].Free && ring[i].Free)
                transitions++;
        }

        // Null oder ein Übergang bedeutet: keine oder ein zusammenhängender Ringabschnitt.
        if (transitions <= 1)
            return false;

        int edge = size + 2 + 2 * trapTiles;
        int left = x - 1 - trapTiles;
        int top = y - 1 - trapTiles;
        int right = left + edge - 1;
        int bottom = top + edge - 1;
        EnsureCapacity(edge * edge);

        int[] marks = _marks;
        int[] queue = _queue;
        bool[] processed = new bool[ring.Count];

        for (int i = 0; i < ring.Count; i++)
        {
            if (!ring[i].Free || processed[i])
                continue;

            _searchNumber++;
            int searchNumber = _searchNumber;
            int start = (ring[i].Y - top) * edge + ring[i].X - left;
            int head = 0;
            int tail = 0;
            int count = 0;
            int ringHits = 0;
            bool largeEnough = false;

            queue[tail++] = start;
            marks[start] = searchNumber;

            while (head < tail)
            {
                int current = queue[head++];
                int cx = left + current % edge;
                int cy = top + current / edge;
                count++;

                int ringIndex = GetRingIndex(cx, cy, x, y, size);
                if (ringIndex >= 0)
                {
                    ringHits++;
                    processed[ringIndex] = true;
                }

                if (count == trapTiles)
                {
                    largeEnough = true;
                    break;
                }

                // Alte Markierungen blockieren nicht; nur die aktuelle Suche vermeidet Zyklen.
                if (cx > left && IsFree(isWalkable, cx - 1, cy, x, y, size))
                {
                    int next = current - 1;
                    if (marks[next] != searchNumber)
                    {
                        marks[next] = searchNumber;
                        queue[tail++] = next;
                    }
                }
                if (cx < right && IsFree(isWalkable, cx + 1, cy, x, y, size))
                {
                    int next = current + 1;
                    if (marks[next] != searchNumber)
                    {
                        marks[next] = searchNumber;
                        queue[tail++] = next;
                    }
                }
                if (cy > top && IsFree(isWalkable, cx, cy - 1, x, y, size))
                {
                    int next = current - edge;
                    if (marks[next] != searchNumber)
                    {
                        marks[next] = searchNumber;
                        queue[tail++] = next;
                    }
                }
                if (cy < bottom && IsFree(isWalkable, cx, cy + 1, x, y, size))
                {
                    int next = current + edge;
                    if (marks[next] != searchNumber)
                    {
                        marks[next] = searchNumber;
                        queue[tail++] = next;
                    }
                }
            }

            if (!largeEnough && ringHits < freeRingCount)
                return true;
        }

        return false;
    }

    private static void AddRingTile(List<RingTile> ring, Func<int, int, bool> isWalkable, int cx, int cy)
    {
        ring.Add(new RingTile(cx, cy, isWalkable(cx, cy)));
    }

    private static bool IsFree(Func<int, int, bool> isWalkable, int cx, int cy, int x, int y, int size)
    {
        bool underBuilding = cx >= x && cx < x + size && cy >= y && cy < y + size;
        return !underBuilding && isWalkable(cx, cy);
    }

    private static int GetRingIndex(int cx, int cy, int x, int y, int size)
    {
        if (cy == y - 1 && cx >= x - 1 && cx <= x + size)
            return cx - (x - 1);
        if (cx == x + size && cy >= y && cy <= y + size)
            return size + 2 + cy - y;
        if (cy == y + size && cx >= x - 1 && cx <= x + size - 1)
            return 2 * size + 3 + (x + size - 1 - cx);
        if (cx == x - 1 && cy >= y && cy <= y + size - 1)
            return 3 * size + 4 + (y + size - 1 - cy);
        return -1;
    }

    private static void EnsureCapacity(int capacity)
    {
        if (_marks == null || _marks.Length < capacity)
            Array.Resize(ref _marks, capacity);
        if (_queue == null || _queue.Length < capacity)
            Array.Resize(ref _queue, capacity);
    }

    private struct RingTile
    {
        public RingTile(int x, int y, bool free)
        {
            X = x;
            Y = y;
            Free = free;
        }

        public int X;
        public int Y;
        public bool Free;
    }
}
