using AgeOfEvolutions.Core.Data;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    internal static readonly string[] AgeFolders = { "dunkel", "feudal", "ritter", "imperial" };   // Index = Age

    internal readonly MapSize _mapSize;   // Kartengröße aus dem Hauptmenü
}
