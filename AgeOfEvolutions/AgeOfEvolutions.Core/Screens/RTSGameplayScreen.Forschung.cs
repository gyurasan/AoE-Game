using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Simulation;
using AgeRules = AoE.Core.Economy.AgeRules;
using Tech = AoE.Core.Economy.Tech;
using TechRules = AoE.Core.Economy.TechRules;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Beginnt im Gebäude <paramref name="b"/> die Forschung <paramref name="tech"/> für
    /// Spieler 0 (P2).
    /// VERTRAG:
    /// - Nur in einem fertigen eigenen Gebäude (OwnerId 0, IsComplete), in dem tech erforscht
    ///   wird (TechRules.BuildingOf(tech) gleich b.Core.BuildingType); sonst false, ohne Meldung.
    /// - Ist tech schon erforscht oder läuft schon (player1.Techs.IsResearched, IsPending) oder
    ///   ist es zu früh (TechRules.RequiredAgeOf(tech) später als player1.Ages.Current) oder fehlt der
    ///   Vorgänger (TechRules.PrerequisiteOf(tech)) - also nicht player1.Techs.CanStart: false,
    ///   ohne Meldung.
    /// - Forscht das Gebäude schon (b.Research.IsBusy) oder ist es ein Stadtzentrum, während
    ///   der Aufstieg läuft (player1.Ages.IsResearching): ShowHudMessage("Das Gebäude ist
    ///   beschäftigt"), false.
    /// - Sonst b.Research.TryStart(tech, player1.Ages.Current, player1.Techs, player1.Resources);
    ///   scheitert das an den Rohstoffen:
    ///   ShowHudMessage($"Nicht genug Rohstoffe ({CostText(TechRules.CostOf(tech))})"), false.
    ///   Gelingt es: true.
    /// </summary>
    internal bool Research(Data.Building b, Tech tech)
    {
        // Nur in einem fertigen eigenen Gebäude, in dem tech erforscht wird,
        // und erst ab dem Zeitalter der Forschung - sonst ohne Meldung
        if (b.OwnerId != 0 || !b.IsComplete || TechRules.BuildingOf(tech) != b.Core.BuildingType)
            return false;
        if (!player1.Techs.CanStart(tech, player1.Ages.Current))
            return false;

        // Forscht das Gebäude schon oder steigt das Stadtzentrum gerade auf:
        // es ist beschäftigt
        if (b.Research.IsBusy || sim.IsAdvancing(b))
        {
            sim.Notify(Lang.T("Das Gebäude ist beschäftigt"));
            return false;
        }

        // Kosten und Dauer kommen aus TechRules, bezahlt wird sofort
        if (!b.Research.TryStart(tech, player1.Ages.Current, player1.Techs, player1.Resources))
        {
            sim.Notify(Lang.F("Nicht genug Rohstoffe ({0})", GameSimulation.CostText(TechRules.CostOf(tech))));
            return false;
        }
        return true;
    }

    /// <summary>
    /// Startet im Stadtzentrum von Spieler 0 den Aufstieg ins nächste Zeitalter
    /// (Taste A). Kosten und Dauer kommen aus AoE.Core (AgeRules), bezahlt wird
    /// sofort. Läuft schon ein Aufstieg, ist die Imperialzeit erreicht oder
    /// reichen die Rohstoffe nicht, erscheint ein kurzer Hinweis.
    /// </summary>
    private void AdvanceAge()
    {
        var ages = player1.Ages;
        // Aufstieg nur im ausgewählten Stadtzentrum, nicht immer im ersten
        if (SelectedOwnTownCenter() == null)
        {
            ShowHudMessage(Lang.T("Erst das Stadtzentrum auswählen"));
            return;
        }

        // Aufgestiegen wird im Hauptzentrum; forscht es gerade, ist es beschäftigt (P2)
        if (sim.TownCenterOf(0).Research.IsBusy)
        {
            ShowHudMessage(Lang.T("Das Gebäude ist beschäftigt"));
            return;
        }

        if (ages.Target is { } target)
            ShowHudMessage(Lang.F("Aufstieg in die {0} läuft ({1} %)", Lang.T(AgeRules.NameOf(target)), (int)(ages.Progress * 100)));
        else if (AgeRules.Next(ages.Current) is not { } next)
            ShowHudMessage(Lang.T("Letztes Zeitalter erreicht"));
        else if (!ages.TryStart(player1.Resources))
            ShowHudMessage(Lang.F("{0} braucht {1}", Lang.T(AgeRules.NameOf(next)), GameSimulation.CostText(AgeRules.CostOf(next))));
    }
}
