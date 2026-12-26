using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Befehl an die Auswahl (kurzer Linksklick). Dorfbewohner auf eine eigene
    /// Baustelle helfen bauen, auf eine Ressource bekommen sie einen
    /// Sammelauftrag; alles andere ist ein Laufbefehl. Jeder Befehl beendet,
    /// was die Einheit vorher tat.
    /// </summary>
    private void IssueCommand(Vector2 gridPos)
    {
        // Menschliche UI-Ebene: die Auswahl gehört zu Spieler 0, deshalb
        // genau dieselben Einheiten, die gerade ausgewählt sind.
        var sel = new List<Unit>();
        foreach (var u in selectedUnits)
        {
            if (u.OwnerId == 0) sel.Add(u);
        }
        if (sel.Count == 0)
        {
            sel.AddRange(selectedUnits);    // Fallback: keine eigenen Einheiten — alle nehmen
        }
        sim.IssueCommand(0, sel, gridPos);
    }
}
