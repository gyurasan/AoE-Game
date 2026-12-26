using System.Collections.Generic;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    // ------------------------------------------------------------------
    // Ereignisse der Spielregeln (Netzwerkspiel, Etappe 1): die Regeln fassen
    // Leiste, Klang, Auswahl und Effekte nicht mehr direkt an, sondern melden
    // ein SimEvent. PresentSimEvents stellt die gemeldeten Ereignisse dar.
    // ------------------------------------------------------------------
    internal readonly List<SimEvent> _simEvents = new();

    /// <summary>Meldet ein Ereignis an die Darstellung.</summary>
    internal void Emit(SimEvent e) => _simEvents.Add(e);

    /// <summary>Eine Meldung der Spielregeln für die Leiste (Etappe 1: an die Ansicht, wie bisher).</summary>
    internal void Notify(string text) => Emit(new SimEvent.HudMessage(SimEvent.AnyOwner, text));
}
