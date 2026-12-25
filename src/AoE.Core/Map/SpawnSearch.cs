using System;
using System.Collections.Generic;

namespace AoE.Core.Map;

/// <summary>
/// Wohin eine fertig ausgebildete Einheit an ihr Gebäude kommt (Bugliste 2026-12-20, Punkt 1: neue
/// Dorfbewohner erschienen in einer zugebauten Tasche am Stadtzentrum und kamen nicht mehr heraus).
/// </summary>
public static class SpawnSearch
{
    /// <summary>So weit (Ringe) sucht <see cref="FindCell"/> um das Gebäude.</summary>
    public const int MaxRing = 8;

    /// <summary>So viele zusammenhängende begehbare Kacheln muss eine Kachel erreichen, damit sie als offen gilt.</summary>
    public const int OpenSize = 24;

    /// <summary>
    /// VERTRAG: Sucht Ring um Ring r = 1 bis MaxRing um das Rechteck x..x+width-1, y..y+height-1. Ring r:
    /// left = x - r, right = x + width - 1 + r, top = y - r, bottom = y + height - 1 + r; Reihenfolge wie
    /// bisher im Spiel: äußere Schleife Zeile cy von top bis bottom, innere Schleife Spalte cx von left bis
    /// right, nur Randkacheln (cx == left oder cx == right oder cy == top oder cy == bottom).
    /// Kandidat ist eine Kachel mit walkable(cx, cy) und nicht occupied(cx, cy). Die erste offene Kandidatin
    /// (IsOpen(cx, cy, walkable)) ist das Ergebnis. Gibt es keine offene, die erste Kandidatin überhaupt
    /// (wie früher); gibt es gar keine, null.
    /// </summary>
    public static (int X, int Y)? FindCell(int x, int y, int width, int height,
                                           Func<int, int, bool> walkable,
                                           Func<int, int, bool> occupied)
    {
        (int X, int Y)? firstCandidate = null;

        for (int r = 1; r <= MaxRing; r++)
        {
            int left = x - r;
            int right = x + width - 1 + r;
            int top = y - r;
            int bottom = y + height - 1 + r;

            for (int cy = top; cy <= bottom; cy++)
            {
                for (int cx = left; cx <= right; cx++)
                {
                    if (cx != left && cx != right && cy != top && cy != bottom)
                    {
                        continue;
                    }

                    if (!walkable(cx, cy) || occupied(cx, cy))
                    {
                        continue;
                    }

                    if (firstCandidate == null)
                    {
                        firstCandidate = (cx, cy);
                    }

                    if (IsOpen(cx, cy, walkable))
                    {
                        return (cx, cy);
                    }
                }
            }
        }

        return firstCandidate;
    }

    /// <summary>
    /// VERTRAG: false, wenn walkable(x, y) false ist. Sonst Breitensuche ab (x, y) über die vier Nachbarn
    /// (links, rechts, oben, unten; nicht schräg) auf begehbaren Kacheln, jede Kachel einmal (HashSet).
    /// Gezählt wird jede erreichte Kachel einschließlich der ersten; true, sobald die Zahl OpenSize erreicht;
    /// false, wenn die Suche vorher leerläuft. Belegung durch Einheiten spielt hier keine Rolle.
    /// </summary>
    public static bool IsOpen(int x, int y, Func<int, int, bool> walkable)
    {
        if (!walkable(x, y))
        {
            return false;
        }

        var visited = new HashSet<(int X, int Y)>();
        var queue = new Queue<(int X, int Y)>();
        visited.Add((x, y));
        queue.Enqueue((x, y));

        while (queue.Count > 0)
        {
            if (visited.Count >= OpenSize)
            {
                return true;
            }

            (int X, int Y) current = queue.Dequeue();
            (int X, int Y)[] neighbors =
            {
                (current.X - 1, current.Y),
                (current.X + 1, current.Y),
                (current.X, current.Y - 1),
                (current.X, current.Y + 1)
            };

            foreach ((int X, int Y) neighbor in neighbors)
            {
                if (!walkable(neighbor.X, neighbor.Y) || !visited.Add(neighbor))
                {
                    continue;
                }

                queue.Enqueue(neighbor);
            }
        }

        return false;
    }
}
