using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Reißt ein eigenes Gebäude oder eine Baustelle ab (Bugliste 2026-12-20, Nutzer: „die angefangene Arbeit
    /// eines Dorfbewohners … nicht wieder löschen“): Entf oder Rücktaste beim ausgewählten Gebäude.
    /// VERTRAG:
    /// - false, ohne etwas zu ändern, wenn b.OwnerId != ownerId, wenn tileMap.Buildings b nicht enthält oder
    ///   wenn b.Core.BuildingType == BuildingType.TownCenter ist.
    /// - owner = ownerId == 0 ? player1 : player2.
    /// - Ein fertiges Gebäude erstattet die Hälfte seiner Kosten (Nutzer 2026-12-25), eine Baustelle den nicht
    ///   verbauten Teil ganz und den verbauten zur Hälfte: für jedes (res, menge) aus
    ///   BuildingRules.CostOf(b.Core.BuildingType) kommt menge * (1 - Fortschritt / 2) zurück, abgerundet.
    /// - Laufende Ausbildung kommt zurück: while (b.Training.CancelLast(owner.Resources)) { }
    /// - Dann DestroyBuilding(b) (Einsturz, Forschung zurück, Bauarbeiter untätig, Auswahl weg), danach
    ///   ShowHudMessage(Lang.F("{0} abgerissen", Lang.T(b.Type))).
    /// - true.
    /// </summary>
    internal bool DemolishBuilding(int ownerId, Building b)
    {
        if (b.OwnerId != ownerId || !tileMap.Buildings.Contains(b) || b.Core.BuildingType == BuildingType.TownCenter)
        {
            return false;
        }

        var owner = ownerId == 0 ? player1 : player2;

        float fortschritt = b.Construction is { IsComplete: false } bau ? bau.Progress : 1f;
        foreach (var (res, menge) in BuildingRules.CostOf(b.Core.BuildingType))
        {
            owner.Resources.Add(res, (int)(menge * (1f - 0.5f * fortschritt)));
        }

        while (b.Training.CancelLast(owner.Resources)) { }

        DestroyBuilding(b);
        ShowHudMessage(Lang.F("{0} abgerissen", Lang.T(b.Type)));
        return true;
    }
}
