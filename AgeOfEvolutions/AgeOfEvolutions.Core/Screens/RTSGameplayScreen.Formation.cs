
namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Die Aufstellung des Menschen (Spieler 0): Leistentaste „Angriff"/„Verteidigung"
    /// (RTSGameplayScreen.LayoutButtons) - der nächste Laufbefehl seiner Soldaten marschiert
    /// in ihr.
    /// </summary>
    private AoE.Core.Ai.FormationLayout _selectedFormation
    {
        get => sim.FormationOf(0);
        set => sim.Apply(new Simulation.Command.SetFormation(0, value));
    }

    /// <summary>
    /// Die Aufstellung des Menschen wählen (Leistentaste „Angriff"/„Verteidigung").
    /// Die Wahl bleibt, bis eine andere Formation gewählt wird — der nächste Laufbefehl
    /// der Soldaten marschiert danach in ihr.
    /// </summary>
    internal void SetSelectedFormation(AoE.Core.Ai.FormationLayout layout)
        => _selectedFormation = layout;
}
