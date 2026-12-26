using AgeOfEvolutions.Core.Data;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>Name eines Spielers für Meldungen; ab drei Spielern mit seiner Farbe: „Player 3 (Grün)“.</summary>
    internal string PlayerLabel(int owner)
        => players.Length > 2 ? $"{players[owner].Name} ({PlayerColours.Name(players[owner].Colour)})" : players[owner].Name;
}
