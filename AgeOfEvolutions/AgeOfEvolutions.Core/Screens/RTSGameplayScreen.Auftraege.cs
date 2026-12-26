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
        => Issue(new Command.Order(0, SelectedIds(), (int)gridPos.X, (int)gridPos.Y));

    /// <summary>Die NetIds der Auswahl, in ihrer Reihenfolge.</summary>
    private int[] SelectedIds() => Ids(selectedUnits);

    private static int[] Ids(List<Unit> chosen) => chosen.Select(u => u.NetId).ToArray();

    /// <summary>
    /// Jeder Befehl des Spielers geht hier durch. Im eigenen Spiel wirkt er sofort (<see cref="GameSimulation.Apply"/>, dessen
    /// Rückgabe), online geht er an den Server - dann heißt 1 nur: unterwegs.
    /// </summary>
    private int Issue(Command command)
    {
        if (_online == null)
            return sim.Apply(command);
        _online.Send(command);
        return 1;
    }
}
