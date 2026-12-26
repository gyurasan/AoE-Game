using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    internal Vector2 WorldToGrid(Vector2 worldPos)
    {
        return tileMap.WorldToGrid(worldPos);
    }

    internal Vector2 GridToWorld(Vector2 gridPos)
    {
        return tileMap.GridToWorld(gridPos);
    }
}
