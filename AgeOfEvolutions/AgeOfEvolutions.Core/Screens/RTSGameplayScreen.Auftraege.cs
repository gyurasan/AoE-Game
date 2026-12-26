using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Befehl an die Auswahl (kurzer Linksklick). Dorfbewohner auf eine eigene
    /// Baustelle helfen bauen, auf eine Ressource bekommen sie einen
    /// Sammelauftrag; alles andere ist ein Laufbefehl. Jeder Befehl beendet,
    /// was die Einheit vorher tat (Command.Order).
    /// </summary>
    private void IssueCommand(Vector2 gridPos)
        => sim.Apply(new Command.Order(0, SelectedIds(), (int)gridPos.X, (int)gridPos.Y));

    /// <summary>Die NetIds der Auswahl, in ihrer Reihenfolge.</summary>
    private int[] SelectedIds() => Ids(selectedUnits);

    private static int[] Ids(List<Unit> chosen) => chosen.Select(u => u.NetId).ToArray();
}
