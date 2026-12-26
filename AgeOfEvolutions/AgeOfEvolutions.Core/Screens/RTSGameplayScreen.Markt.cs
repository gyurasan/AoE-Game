using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using AgeOfEvolutions.Core.Simulation;
using BuildingType = AoE.Core.Entities.BuildingType;
using MarketPrices = AoE.Core.Economy.MarketPrices;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Handelt am Markt <paramref name="b"/> für Spieler 0 (F8): Tasten und Tastenkürzel des
    /// ausgewählten Markts.
    /// VERTRAG:
    /// - Nur an einem fertigen eigenen Markt (b nicht null, OwnerId 0, IsComplete, BuildingType
    ///   Market), nur für Nahrung, Holz, Stein (MarketPrices.IsGood) und mit
    ///   <paramref name="lots"/> &gt; 0; sonst 0, ohne Meldung, nichts ändert sich.
    /// - Sonst tileMap.Market.Trade(good, buy, lots, player1.Resources): bis zu lots Lose zu je
    ///   MarketPrices.LOT, jedes zum dann gültigen Kurs. Kam kein Los zustande:
    ///   ShowHudMessage - beim Kauf $"Nicht genug Gold ({BuyCost} Gold für 100 {Gut})", beim
    ///   Verkauf $"Nicht genug {Gut} (100 zum Verkaufen)".
    /// - Rückgabe: die Zahl der gehandelten Lose.
    /// </summary>
    internal int TradeAtMarket(Data.Building b, Resource good, bool buy, int lots)
    {
        if (b == null || b.OwnerId != 0 || !b.IsComplete || b.Core.BuildingType != BuildingType.Market
            || !MarketPrices.IsGood(good) || lots <= 0)
            return 0;
        var market = tileMap.Market;
        int cost = market.BuyCost(good);
        int done = market.Trade(good, buy, lots, player1.Resources);
        if (done == 0)
            sim.Notify(buy ? Lang.F("Nicht genug Gold ({0} Gold für 100 {1})", cost, GameSimulation.ResourceName(good))
                               : Lang.F("Nicht genug {0} (100 zum Verkaufen)", GameSimulation.ResourceName(good)));
        return done;
    }
}
