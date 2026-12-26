using System.Linq;
using AgeOfEvolutions.Core.Localization;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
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
        var owner = PlayerById(ownerId);
        return buy ? tileMap.Market.TryBuy(good, owner.Resources)
                   : tileMap.Market.TrySell(good, owner.Resources);
    }

    // --- Ende Minimap ------------------------------------------------------------

        internal static string ResourceName(Resource resource) => Lang.T(ResourceNameDe(resource));

    /// <summary>Der deutsche Rohstoffname - Kennung (Tastennamen), angezeigt über <see cref="ResourceName"/>.</summary>
    internal static string ResourceNameDe(Resource resource) => resource switch
    {
        Resource.Food => "Nahrung",
        Resource.Wood => "Holz",
        Resource.Gold => "Gold",
        Resource.Stone => "Stein",
        _ => resource.ToString()
    };
}
