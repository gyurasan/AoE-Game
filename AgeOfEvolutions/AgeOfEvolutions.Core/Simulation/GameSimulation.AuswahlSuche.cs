using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Die feindliche Einheit auf <paramref name="gridPos"/>, die der
    /// <paramref name="ownerId"/> gerade sieht — die vorderste (größtes y),
    /// damit ein Klick wie bei eigenen Einheiten die oberste Figur trifft.
    /// Null, wenn dort keine sichtbare feindliche Einheit steht.
    /// </summary>
    internal Unit? EnemyUnitAt(Vector2 gridPos, int ownerId)
    {
        int gx = (int)gridPos.X, gy = (int)gridPos.Y;
        if (!tileMap.IsTileVisible(gx, gy, ownerId))
            return null;

        int ts = tileMap.TileSize;
        float min = gridPos.X * ts, max = min + ts;
        float miny = gridPos.Y * ts, maxy = miny + ts;
        Unit best = null;
        foreach (var u in units)
        {
            if (Allied(u.OwnerId, ownerId) || u.State == UnitState.Dead)
                continue;
            if (u.Position.X < min || u.Position.X > max
                || u.Position.Y < miny || u.Position.Y > maxy)
                continue;
            if (best == null || u.Position.Y >= best.Position.Y)
                best = u;
        }
        return best;
    }

    /// <summary>Das Gebäude, das die Kachel bedeckt, oder null.</summary>
    internal Building BuildingAt(Vector2 cell)
        => tileMap.Buildings.FirstOrDefault(b => cell.X >= b.X && cell.X < b.X + b.Width
                                               && cell.Y >= b.Y && cell.Y < b.Y + b.Height);
}
