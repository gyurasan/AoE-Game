using System;
using System.Collections.Generic;
using System.Linq;
using AoE.Core.Entities;
using AoE.Core.Map;
using AoE.Core.Pathfinding;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Lange Schritte auf dem Server (2026-12-26): Die schnellen Suchen müssen genau dasselbe liefern wie die einfachen
/// Verfahren, die sie ersetzen - auch bei gleich langen Wegen. Sonst verliefen Spiele anders als vorher.
/// </summary>
public class SchnelleSucheTests
{
    private static readonly (int X, int Y)[] Richtungen = { (0, -1), (1, 0), (0, 1), (-1, 0) };

    private static MapGrid Gitter(Random zufall, int breite, int hoehe, double gesperrt)
    {
        var map = new MapGrid(breite, hoehe);
        for (int x = 0; x < breite; x++)
            for (int y = 0; y < hoehe; y++)
                map.GetTile(x, y)!.IsPassable = zufall.NextDouble() >= gesperrt;
        return map;
    }

    [Fact]
    public void Wege_und_naechste_Kachel_sind_dieselben_wie_beim_einfachen_Verfahren()
    {
        var zufall = new Random(7);
        int mitWeg = 0, ohneWeg = 0;
        for (int i = 0; i < 1500; i++)
        {
            // wechselnde Größen: die Felder werden wiederverwendet
            var map = Gitter(zufall, zufall.Next(3, 40), zufall.Next(3, 40), zufall.NextDouble() * 0.5);
            Position Kachel() => new(zufall.Next(map.Width), zufall.Next(map.Height));
            Position start = Kachel(), ziel = Kachel();
            var erwartet = EinfacherWeg(map, start, ziel);
            Assert.Equal(erwartet, GridSearch.FindPath(map, start, ziel));
            Assert.Equal(EinfachNaechste(map, start, ziel), GridSearch.Nearest(map, start, ziel));
            if (erwartet == null) ohneWeg++; else mitWeg++;
        }
        Assert.True(mitWeg > 300 && ohneWeg > 300, $"{mitWeg} mit, {ohneWeg} ohne Weg");
        Assert.Null(GridSearch.FindPath(new MapGrid(5, 5), new Position(-1, 0), new Position(2, 2)));
    }

    [Fact]
    public void Ein_Bauplatz_schneidet_genau_dann_etwas_ab_wenn_das_einfache_Verfahren_es_sagt()
    {
        var zufall = new Random(11);
        int ja = 0, nein = 0;
        for (int i = 0; i < 3000; i++)
        {
            var map = Gitter(zufall, 24, 24, 0.1 + zufall.NextDouble() * 0.45);
            bool Frei(int x, int y) => map.GetTile(x, y) is { IsPassable: true };
            int size = zufall.Next(1, 5), x0 = zufall.Next(0, 24 - size), y0 = zufall.Next(0, 24 - size), falle = zufall.Next(2, 70);
            bool erwartet = SchneidetEinfachAb(Frei, x0, y0, size, falle);
            Assert.Equal(erwartet, TrapCheck.CutsOff(Frei, x0, y0, size, falle));
            if (erwartet) ja++; else nein++;
        }
        Assert.True(ja > 300 && nein > 300, $"{ja} ja, {nein} nein");
    }

    [Fact]
    public void Ein_Weg_kennt_neue_Hindernisse_und_neu_Gesehenes_sofort()
    {
        var map = TileMap.CreateBlank(20, 12, 32, MapSettings.Default, MapStyle.Europa);
        map.RevealTo(0);
        Vector2 Mitte(int x, int y) => new(x * 32 + 16, y * 32 + 16);
        int Laenge() => map.FindPathKnown(0, Mitte(2, 5), Mitte(12, 5)).Count;
        Assert.Equal(10, Laenge());
        for (int y = 0; y < 11; y++) map.GetTile(7, y).Walkable = false;      // Durchgang nur ganz unten
        Assert.Equal(22, Laenge());
        for (int y = 0; y < 11; y++) map.GetTile(7, y).Walkable = true;
        Assert.Equal(10, Laenge());
        for (int y = 0; y < 11; y++) map.GetTile(7, y).Building = "Mauer";
        Assert.Equal(22, Laenge());
        // Spieler 1 hat nichts davon gesehen und plant geradeaus - auch gleich nach Spieler 0
        Assert.Equal(10, map.FindPathKnown(1, Mitte(2, 5), Mitte(12, 5)).Count);
        Assert.Equal(22, Laenge());
        map.RevealTo(1);
        Assert.Equal(22, map.FindPathKnown(1, Mitte(2, 5), Mitte(12, 5)).Count);
    }

    // --- die bisherigen Verfahren, unverändert

    private static List<Position>? EinfacherWeg(MapGrid map, Position start, Position target)
    {
        int H(Position a) => Math.Abs(a.X - target.X) + Math.Abs(a.Y - target.Y);
        var open = new PriorityQueue<Position, int>();
        open.Enqueue(start, H(start));
        var from = new Dictionary<Position, Position>();
        var g = new Dictionary<Position, int> { [start] = 0 };
        var closed = new HashSet<Position>();
        while (open.Count > 0)
        {
            var current = open.Dequeue();
            if (current.X == target.X && current.Y == target.Y)
            {
                var path = new List<Position> { current };
                while (from.TryGetValue(current, out var prev)) { path.Add(prev); current = prev; }
                path.Reverse();
                return path;
            }
            closed.Add(current);
            foreach (var (dx, dy) in Richtungen)
            {
                var n = new Position(current.X + dx, current.Y + dy);
                if (!map.IsPassable(n) || closed.Contains(n)) continue;
                int neu = g[current] + 1;
                if (neu >= g.GetValueOrDefault(n, int.MaxValue)) continue;
                from[n] = current;
                g[n] = neu;
                open.Enqueue(n, neu + H(n));
            }
        }
        return null;
    }

    private static Position EinfachNaechste(MapGrid map, Position start, Position ziel)
    {
        int Abstand(Position p) => (p.X - ziel.X) * (p.X - ziel.X) + (p.Y - ziel.Y) * (p.Y - ziel.Y);
        var seen = new HashSet<Position> { start };
        var queue = new Queue<Position>(seen);
        var best = start;
        while (queue.Count > 0)
        {
            var p = queue.Dequeue();
            foreach (var (dx, dy) in Richtungen)
            {
                var n = new Position(p.X + dx, p.Y + dy);
                if (!map.IsPassable(n) || !seen.Add(n)) continue;
                queue.Enqueue(n);
                if (Abstand(n) < Abstand(best)) best = n;
            }
        }
        return best;
    }

    private static bool SchneidetEinfachAb(Func<int, int, bool> begehbar, int x, int y, int size, int falle)
    {
        bool Frei(int cx, int cy) => (cx < x || cx >= x + size || cy < y || cy >= y + size) && begehbar(cx, cy);
        var ring = new List<(int X, int Y)>();
        for (int cx = x - 1; cx <= x + size; cx++)
            for (int cy = y - 1; cy <= y + size; cy++)
                if (Frei(cx, cy)) ring.Add((cx, cy));
        foreach (var start in ring)
        {
            var stueck = new HashSet<(int X, int Y)> { start };
            var queue = new Queue<(int X, int Y)>(stueck);
            while (queue.Count > 0)
            {
                var p = queue.Dequeue();
                foreach (var (dx, dy) in Richtungen)
                    if (Frei(p.X + dx, p.Y + dy) && stueck.Add((p.X + dx, p.Y + dy)))
                        queue.Enqueue((p.X + dx, p.Y + dy));
            }
            if (stueck.Count < falle && !ring.TrueForAll(stueck.Contains)) return true;
        }
        return false;
    }
}
