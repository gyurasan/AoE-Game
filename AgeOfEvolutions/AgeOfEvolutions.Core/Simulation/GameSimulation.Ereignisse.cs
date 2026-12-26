using System.Collections.Generic;
using Microsoft.Xna.Framework;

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

    /// <summary>Eine Meldung nur für Spieler <paramref name="ownerId"/>.</summary>
    internal void Notify(int ownerId, string text) => Emit(new SimEvent.HudMessage(ownerId, text));

    /// <summary>Eine Meldung für alle; mit <paramref name="at"/> (Weltpixel) nur für die, die den Ort sehen.</summary>
    internal void NotifyAll(string text, Vector2? at = null) => Emit(new SimEvent.HudMessage(SimEvent.AnyOwner, text, at));

    /// <summary>Holt die gemeldeten Ereignisse ab, in ihrer Reihenfolge, und leert die Liste.</summary>
    public SimEvent[] TakeEvents()
    {
        if (_simEvents.Count == 0)
            return System.Array.Empty<SimEvent>();
        var batch = _simEvents.ToArray();
        _simEvents.Clear();
        return batch;
    }
}
