using System.Linq;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using AgeOfEvolutions.Core.Simulation;
using AgeRules = AoE.Core.Economy.AgeRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using CoreVillager = AoE.Core.Entities.Villager;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Setz-Modus für ein Gebäude ein- oder ausschalten. Ein Klick auf die
    /// Befehlstaste (oder der Tastendruck) schaltet um; ohne ausgewählten
    /// Dorfbewohner gibt es einen Hinweis. Wird von Taste und Leiste gleichermaßen
    /// aufgerufen.
    /// </summary>
    /// <summary>Ein Dorfbewohner ist ausgewählt - nur der kann bauen.</summary>
    private bool VillagerSelected() => selectedUnits.Any(u => u.Core is CoreVillager);

    private void TogglePlacing(BuildingType type)
    {
        if (placing == type)
        {
            placing = null;
            return;
        }
        if (!AgeRules.IsUnlocked(type, player1.Ages.Current))
            ShowHudMessage(Lang.F("Erst ab der {0}", Lang.T(AgeRules.NameOf(AgeRules.RequiredAgeOf(type)))));
        else if (type == BuildingType.Farm && !tileMap.CanSow)
            ShowHudMessage(sim.WinterFarmMessage());
        else if (VillagerSelected())
            placing = type;
        else
            ShowHudMessage(Lang.T("Erst einen Dorfbewohner auswählen"));
    }

    /// <summary>Reißt ein eigenes Gebäude ab (Command.Demolish).</summary>
    private void Demolish(Data.Building b) => sim.Apply(new Command.Demolish(0, b.NetId));

    /// <summary>
    /// Ob ein Gebäude dieses Typs mit der linken oberen Ecke auf
    /// <paramref name="cell"/> Platz hat: freie, bebaubare Fläche
    /// (TileMap.CanPlaceBuilding), schon einmal gesehen und ohne Einheit
    /// darauf. Ruft mit <c>ownerId = 0</c>.
    /// </summary>
    private bool CanPlace(BuildingType type, Vector2 cell) => sim.CanPlace(0, type, cell);

    /// <summary>
    /// Legt eine Baustelle mit der linken oberen Ecke auf <paramref name="cell"/> an; die ausgewählten Dorfbewohner
    /// gehen bauen (Command.Build). Geht es nicht, bleibt der Setzmodus an, und die Leiste nennt den Grund.
    /// </summary>
    private void PlaceBuilding(BuildingType type, Vector2 cell)
    {
        sim.Apply(new Command.Build(0, type, (int)cell.X, (int)cell.Y, SelectedIds()));
        // JZ3: im Winter wird nicht gesät (der Setzmodus kann aus dem Herbst stammen)
        if (type == BuildingType.Farm && !tileMap.CanSow)
            placing = null;
    }
}
