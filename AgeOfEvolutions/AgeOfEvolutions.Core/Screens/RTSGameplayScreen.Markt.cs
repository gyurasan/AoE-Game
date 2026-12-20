using System.Linq;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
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
            ShowHudMessage(buy ? Lang.F("Nicht genug Gold ({0} Gold für 100 {1})", cost, ResourceName(good))
                               : Lang.F("Nicht genug {0} (100 zum Verkaufen)", ResourceName(good)));
        return done;
    }

    /// <summary>
    /// Owner-generic Version des Markthandels — die KI-Schnittstelle (F8). Ein Los von
    /// <paramref name="good"/> kaufen oder verkaufen, wenn <paramref name="ownerId"/> einen
    /// fertigen Markt hat; false, wenn der Handel abgelehnt wurde (ohne HUD-Meldung).
    /// </summary>
    internal bool TradeForOwner(int ownerId, Resource good, bool buy)
    {
        if (!tileMap.Buildings.Any(b => b.OwnerId == ownerId && b.IsComplete
                                        && b.Core.BuildingType == BuildingType.Market))
            return false;
        var owner = ownerId == 0 ? player1 : player2;
        return buy ? tileMap.Market.TryBuy(good, owner.Resources)
                   : tileMap.Market.TrySell(good, owner.Resources);
    }

    private void UpdateResources(GameTime gameTime)
    {
        // No natural resource regeneration — resources are finite.
    }

    // --- Ende Minimap ------------------------------------------------------------

        private static string ResourceName(Resource resource) => Lang.T(ResourceNameDe(resource));

    /// <summary>Der deutsche Rohstoffname - Kennung (Tastennamen), angezeigt über <see cref="ResourceName"/>.</summary>
    private static string ResourceNameDe(Resource resource) => resource switch
    {
        Resource.Food => "Nahrung",
        Resource.Wood => "Holz",
        Resource.Gold => "Gold",
        Resource.Stone => "Stein",
        _ => resource.ToString()
    };
}
