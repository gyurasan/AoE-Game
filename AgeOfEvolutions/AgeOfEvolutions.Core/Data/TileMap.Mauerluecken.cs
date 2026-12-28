using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using CorePosition = AoE.Core.Entities.Position;

namespace AgeOfEvolutions.Core.Data;

// Zwei Mauerstücke, die sich nur über Eck berühren, lassen Einheiten durch: so sieht eine zerschossene schräge Mauer aus.
// Eine ganze schräge Mauer bleibt dicht, weil ihre Stücke immer eine ganze Seite teilen.
public partial class TileMap
{
    /// <summary>So nah an der gemeinsamen Ecke gilt eine Stelle noch als Lücke (Weltpixel).</summary>
    private const float WALL_GAP_REACH = 4f;

    /// <summary>Ob auf der Kachel ein Stück Palisade oder Steinmauer steht, auch als Baustelle.</summary>
    public bool IsWall(int x, int y) => GetTile(x, y)?.Building is "Palisadenmauer" or "Steinmauer";

    /// <summary>
    /// Ob <paramref name="p"/> an einer Ecke liegt, an der sich zwei Mauerstücke schräg gegenüberstehen und die beiden
    /// anderen Kacheln begehbar sind. Dort darf eine Figur die Mauerkacheln streifen.
    /// </summary>
    public bool IsWallGap(Vector2 p)
    {
        int x = (int)MathF.Round(p.X / TileSize), y = (int)MathF.Round(p.Y / TileSize);
        if (MathF.Abs(p.X - x * TileSize) > WALL_GAP_REACH || MathF.Abs(p.Y - y * TileSize) > WALL_GAP_REACH)
            return false;
        return IsWall(x - 1, y - 1) && IsWall(x, y) && IsWalkable(x - 1, y) && IsWalkable(x, y - 1)
            || IsWall(x - 1, y) && IsWall(x, y - 1) && IsWalkable(x - 1, y - 1) && IsWalkable(x, y);
    }

    /// <summary>
    /// Die Kachelmitten eines gefundenen Weges ohne die Startkachel. Vor einem schrägen Schritt kommt die gemeinsame Ecke
    /// dazu, damit die Figur genau durch die Lücke läuft.
    /// </summary>
    private void AddWaypoints(List<Vector2> path, List<CorePosition> steps)
    {
        for (int i = 1; i < steps.Count; i++)
        {
            var (a, b) = (steps[i - 1], steps[i]);
            if (a.X != b.X && a.Y != b.Y)
                path.Add(new Vector2(Math.Max(a.X, b.X) * TileSize, Math.Max(a.Y, b.Y) * TileSize));
            path.Add(GridToWorld(new Vector2(b.X, b.Y)));
        }
    }
}