using System;
using RelicRules = AoE.Core.Economy.RelicRules;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    internal static int GoldPerMinute(int relics) => (int)MathF.Round(relics * RelicRules.GOLD_PER_SECOND * 60f);
}
