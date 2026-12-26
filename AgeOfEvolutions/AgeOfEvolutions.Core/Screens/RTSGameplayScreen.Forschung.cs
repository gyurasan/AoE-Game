using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Simulation;
using Tech = AoE.Core.Economy.Tech;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>Beginnt im Gebäude <paramref name="b"/> eine Forschung (Command.Research).</summary>
    internal bool Research(Data.Building b, Tech tech) => sim.Apply(new Command.Research(0, b.NetId, tech)) > 0;

    /// <summary>
    /// Startet den Aufstieg ins nächste Zeitalter (Taste A) - nur mit ausgewähltem Stadtzentrum, nicht immer im
    /// ersten (Command.AdvanceAge).
    /// </summary>
    private void AdvanceAge()
    {
        if (SelectedOwnTownCenter() == null)
            ShowHudMessage(Lang.T("Erst das Stadtzentrum auswählen"));
        else
            sim.Apply(new Command.AdvanceAge(0));
    }
}
