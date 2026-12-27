using System;
using System.Collections.Generic;
using System.Linq;

#nullable enable

namespace AoE.Core.Ai;

/// <summary>Merkt sich bereits gesehene gegnerische Gebäude.</summary>
public sealed class FoeMemory
{
    /// <summary>Maximaler Abstand in Kacheln für das Vergessen.</summary>
    public const int ForgetRadius = 3;

    private readonly Dictionary<(int X, int Y), EnemyInfo> _buildings = new();

    /// <summary>Gibt an, ob kein Gebäude gemerkt ist.</summary>
    public bool IsEmpty => _buildings.Count == 0;

    /// <summary>Nimmt sichtbare Gebäude auf und vergisst ausgeschiedene oder zerstörte.</summary>
    public void Update(IWorldState state, IReadOnlyList<EnemyInfo> visible)
    {
        foreach (var enemy in visible)
        {
            if (enemy.IsBuilding)
            {
                _buildings[(enemy.X, enemy.Y)] = enemy;
            }
        }

        var keys = _buildings.Keys.ToList();
        foreach (var key in keys)
        {
            if (!_buildings.TryGetValue(key, out var building))
            {
                continue;
            }

            var isVisible = visible.Any(e =>
                e.IsBuilding && e.X == key.X && e.Y == key.Y);
            var hasLivingUnitNearby = state.Units.Any(unit =>
                unit.State != UnitStateKind.Dead &&
                Chebyshev(unit.X, unit.Y, key.X, key.Y) <= ForgetRadius);

            if (state.IsDefeated(building.Owner) || (!isVisible && hasLivingUnitNearby))
            {
                _buildings.Remove(key);
            }
        }
    }

    /// <summary>Liefert das nächste gemerkte Gebäude, unbewaffnete zuerst, oder null.</summary>
    public EnemyInfo? Nearest(int x, int y)
    {
        return _buildings.Values
            .OrderBy(building => building.IsArmed)
            .ThenBy(building => Chebyshev(building.X, building.Y, x, y))
            .ThenBy(building => building.Y)
            .ThenBy(building => building.X)
            .Select(building => (EnemyInfo?)building)
            .FirstOrDefault();
    }

    /// <summary>Liefert das nächste gemerkte Dorfzentrum, oder null.</summary>
    public EnemyInfo? NearestTownCenter(int x, int y)
    {
        return _buildings.Values
            .Where(building => building.IsTownCenter)
            .OrderBy(building => Chebyshev(building.X, building.Y, x, y))
            .ThenBy(building => building.Y)
            .ThenBy(building => building.X)
            .Select(building => (EnemyInfo?)building)
            .FirstOrDefault();
    }

    private static int Chebyshev(int x1, int y1, int x2, int y2)
    {
        return Math.Max(Math.Abs(x1 - x2), Math.Abs(y1 - y2));
    }
}
