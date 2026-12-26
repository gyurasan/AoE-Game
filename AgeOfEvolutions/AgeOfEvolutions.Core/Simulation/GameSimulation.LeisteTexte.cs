using System.Collections.Generic;
using System.Linq;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>Kosten als Text, etwa „275 Holz, 100 Stein".</summary>
    internal static string CostText(Dictionary<Resource, int> cost)
        => string.Join(", ", cost.Select(c => $"{c.Value} {ResourceName(c.Key)}"));
}
