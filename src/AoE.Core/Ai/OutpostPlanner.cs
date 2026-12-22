using System;
using System.Collections.Generic;
using System.Linq;
using AoE.Core.Entities;

namespace AoE.Core.Ai;

/// <summary>Wofür ein Dorfbewohner gerade eingeteilt ist - die Reihenfolge, in der er mitfährt.</summary>
public enum TeamRole
{
    Idle,
    Food,
    Gatherer,
    Busy,
}

/// <summary>Ein Dorfbewohner, der für eine Expedition in Frage kommt.</summary>
public readonly record struct TeamCandidate(int Id, int X, int Y, TeamRole Role);

/// <summary>
/// Planung der Außenposten auf Inselkarten (Plan Inselerweiterung, docs/Plan-Inselerweiterung.md, 2026-12-20).
/// Reine Funktionen ohne Spielbezug: das Spiel (AiOutpost) reicht die Karte über Funktionen herein.
/// </summary>
public static class OutpostPlanner
{
    public const int LowWood = 300;
    public const int LowGold = 200;
    public const int LowStone = 200;
    public const int Team = 4;
    public const int SiteRing = 6;
    public const int CampReach = 10;
    public const float PlanInterval = 5f;
    public const float Timeout = 240f;
    public const float Retry = 600f;

    /// <summary>In dieser Reihenfolge prüft die KI den Bedarf.</summary>
    public static readonly Resource[] Order = { Resource.Gold, Resource.Wood, Resource.Stone };

    /// <summary>Höchster Rohstoffvorrat auf der Heiminsel, bei dem ein Außenposten sinnvoll ist.</summary>
    public static int LowMark(Resource r) => r switch
    {
        Resource.Wood => LowWood,
        Resource.Gold => LowGold,
        Resource.Stone => LowStone,
        _ => -1,
    };

    /// <summary>Das Lager, das den Rohstoff auf der Zielinsel sammelt.</summary>
    public static BuildingType CampFor(Resource r) => r switch
    {
        Resource.Wood => BuildingType.LumberCamp,
        Resource.Gold or Resource.Stone => BuildingType.MiningCamp,
        _ => throw new ArgumentException($"Für {r} wird kein Außenposten geplant.", nameof(r)),
    };

    /// <summary>Ist eine Expedition für diesen Rohstoff fällig und sind alle Voraussetzungen erfüllt?</summary>
    public static bool NeedsOutpost(Resource r, int homeAmount, bool islandMap, bool hasDock, bool hasTransport,
                                    bool hasOutpost, bool canAfford, bool busy)
    {
        int low = LowMark(r);
        return low >= 0 && islandMap && hasDock && hasTransport && !hasOutpost && canAfford && !busy
               && homeAmount <= low;
    }

    /// <summary>Wählt die der Heimat nächstgelegene erkundete Quelle auf einer anderen, erlaubten Insel.</summary>
    public static (int X, int Y)? ChooseTarget(int width, int height,
                                               Func<int, int, bool> isSource,
                                               Func<int, int, bool> explored,
                                               Func<int, int, int> region,
                                               int homeRegion,
                                               ICollection<int> excluded,
                                               int fromX, int fromY)
    {
        (int X, int Y)? best = null;
        long bestDistance = long.MaxValue;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int currentRegion = region(x, y);
                if (!isSource(x, y) || !explored(x, y) || currentRegion == 0 || currentRegion == homeRegion
                    || excluded.Contains(currentRegion))
                    continue;
                long dx = x - fromX;
                long dy = y - fromY;
                long distance = dx * dx + dy * dy;
                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = (x, y);
                }
            }
        }
        return best;
    }

    /// <summary>Sucht in KI-Ringreihenfolge einen freien Bauplatz auf derselben Insel wie die Quelle.</summary>
    public static (int X, int Y)? CampSite(int sx, int sy, int size, int width, int height,
                                           Func<int, int, bool> canPlace,
                                           Func<int, int, int> region)
    {
        int sourceRegion = region(sx, sy);
        for (int ring = 1; ring <= SiteRing; ring++)
        {
            for (int x = sx - ring; x <= sx + ring; x++)
            {
                for (int y = sy - ring; y <= sy + ring; y++)
                {
                    if (Math.Max(Math.Abs(x - sx), Math.Abs(y - sy)) != ring
                        || x < 0 || y < 0 || x + size > width || y + size > height
                        || (sx >= x && sx < x + size && sy >= y && sy < y + size)
                        || region(x, y) != sourceRegion || !canPlace(x, y))
                        continue;
                    return (x, y);
                }
            }
        }
        return null;
    }

    /// <summary>Wählt höchstens vier Dorfbewohner nach Tätigkeit und Hafenabstand aus.</summary>
    public static List<int> PickTeam(IReadOnlyList<TeamCandidate> candidates, int dockX, int dockY)
    {
        int RoleOrder(TeamRole role) => role switch
        {
            TeamRole.Idle => 0,
            TeamRole.Food => 1,
            TeamRole.Gatherer => 2,
            _ => 3,
        };
        return candidates
            .Where(c => c.Role != TeamRole.Busy)
            .OrderBy(c => RoleOrder(c.Role))
            .ThenBy(c => (long)(c.X - dockX) * (c.X - dockX) + (long)(c.Y - dockY) * (c.Y - dockY))
            .ThenBy(c => c.Id)
            .Take(Team)
            .Select(c => c.Id)
            .ToList();
    }
}
