using System.Linq;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using AgeRules = AoE.Core.Economy.AgeRules;
using BuildingRules = AoE.Core.Economy.BuildingRules;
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
            ShowHudMessage(WinterFarmMessage());
        else if (VillagerSelected())
            placing = type;
        else
            ShowHudMessage(Lang.T("Erst einen Dorfbewohner auswählen"));
    }

    /// <summary>
    /// Ob ein Gebäude dieses Typs mit der linken oberen Ecke auf
    /// <paramref name="cell"/> Platz hat: freie, bebaubare Fläche
    /// (TileMap.CanPlaceBuilding), schon einmal gesehen und ohne Einheit
    /// darauf. Ruft mit <c>ownerId = 0</c>.
    /// </summary>
    private bool CanPlace(BuildingType type, Vector2 cell) => CanPlace(0, type, cell);

    /// <summary>
    /// Owner-generic Version — die KI-Schnittstelle.
    /// </summary>
    internal bool CanPlace(int ownerId, BuildingType type, Vector2 cell)
    {
        int x = (int)cell.X, y = (int)cell.Y, size = BuildingRules.SizeOf(type);
        // Der Hafen steht am Strand, halb im Wasser (TileMap.CanPlaceDock), alles andere auf Land
        if (type == BuildingType.Dock ? !DockFits(cell, size) : !tileMap.CanPlaceBuilding(x, y, size))
            return false;
        for (int bx = x; bx < x + size; bx++)
            for (int by = y; by < y + size; by++)
                if (!tileMap.IsTileExplored(bx, by, ownerId) || tileMap.RelicAt(bx, by) != null)
                    return false;   // nie Gesehenes; und auf einer Reliquie (F16) steht nichts
        return !units.Any(u =>
        {
            if (u.OwnerId != ownerId) return false;
            var c = WorldToGrid(u.Position);
            return c.X >= x && c.X < x + size && c.Y >= y && c.Y < y + size;
        });
    }

    /// <summary>
    /// Legt eine Baustelle mit der linken oberen Ecke auf
    /// <paramref name="cell"/> an und bezahlt sie; die ausgewählten
    /// Dorfbewohner gehen bauen. Passt das Gebäude nicht hin oder reichen die
    /// Rohstoffe nicht, bleibt der Setzmodus an und ein Hinweis erscheint.
    /// </summary>
    private void PlaceBuilding(BuildingType type, Vector2 cell)
    {
        // 1) Platz nicht frei ODER Stadtzentrum (es gibt genau EINES — das
        //    Start-Dorfzentrum, PlaceBuildingFor verbietet es): generische
        //    Meldung, der Nutzer sieht ja, wo er hinwollte.
        if (type == BuildingType.TownCenter || !CanPlace(0, type, cell))
        {
            ShowHudMessage(Lang.T("Hier kann nicht gebaut werden"));
            return;
        }
        // JZ3: im Winter wird nicht gesät (der Setzmodus kann aus dem Herbst stammen)
        if (type == BuildingType.Farm && !tileMap.CanSow)
        {
            ShowHudMessage(WinterFarmMessage());
            placing = null;
            return;
        }

        // 2) Rohstoffe fehlen: die fehlenden Mengen benennen, statt
        //    „Hier kann nicht gebaut werden" zu melden (Nutzer 2026-10-11:
        //    „Macht keinen Sinn wenn einfach bestimmte Rohstoffe fehlen").
        var cost = BuildingRules.CostOf(type);
        if (!player1.Resources.HasEnough(cost))
        {
            var fehlt = new System.Collections.Generic.List<string>();
            foreach (var (res, amt) in cost)
            {
                int habe = player1.Resources[res];
                if (habe < amt)
                    fehlt.Add($"{amt} {ResourceName(res)}");
            }
            ShowHudMessage(Lang.T("Fehlende Rohstoffe: ") + string.Join(" + ", fehlt));
            return;
        }

        // 3) Platz + Rohstoffe ok — bauen lassen (KI-Logik in PlaceBuildingFor).
        PlaceBuildingFor(0, type, cell,
                         selectedUnits.Where(u => u.OwnerId == 0).ToList());
    }

    /// <summary>
    /// Name eines Gebäudetyps aus dem Baumenü, oder null, falls das Gebäude
    /// (noch) nicht im Menü ist — dann kann die KI es nicht bauen.
    /// </summary>
    private static string BuildingNameOrNull(BuildingType type)
    {
        foreach (var entry in BuildMenu)
            if (entry.Type == type) return entry.Name;
        return null;
    }

    /// <summary>Name eines Gebäudetyps aus dem Baumenü, etwa „Mühle".</summary>
    private static string BuildingName(BuildingType type) => BuildMenu.First(e => e.Type == type).Name;
}
