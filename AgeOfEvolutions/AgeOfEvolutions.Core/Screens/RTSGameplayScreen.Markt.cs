using AgeOfEvolutions.Core.Simulation;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Handelt am Markt <paramref name="b"/> (F8): Tasten und Tastenkürzel des ausgewählten Markts
    /// (Command.Trade). Rückgabe: die Zahl der gehandelten Lose.
    /// </summary>
    internal int TradeAtMarket(Data.Building b, Resource good, bool buy, int lots)
        => sim.Apply(new Command.Trade(0, b.NetId, good, buy, lots));
}
