using System.Linq;
using AgeOfEvolutions.Core.Data;
using SeasonClock = AoE.Core.World.SeasonClock;
using StartingCapital = AoE.Core.Economy.StartingCapital;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    // Die Völker, den Spielern reihum zugeteilt
    internal static readonly string[] Civilizations = { "Briten", "Azteken", "Franken", "Mongolen" };

    /// <summary>
    /// Ein neues Spiel: Karte dieser Größe in Kacheln, Reliquien, Spieler mit Startkapital und die
    /// Jahreszeiten ab dem Frühling (<paramref name="seasonYearMinutes"/> 0: ohne). Danach
    /// <see cref="EnterWorld"/>.
    /// </summary>
    public void NewWorld(int width, int height, int playerCount, StartingCapital capital, int seasonYearMinutes)
    {
        tileMap = new TileMap(width, height, 32, MapSettings.ForStyle(_mapStyle, _mapSize), _mapStyle, playerCount);
        tileMap.PlaceRelics();   // F16: nur auf einer neuen Karte, sonst kommen sie aus dem Spielstand
        players = Enumerable.Range(0, playerCount)
            .Select(i => new Player(i, $"Player {i + 1}", Civilizations[i % Civilizations.Length], capital))
            .ToArray();
        tileMap.SharesSight = Allied;
        // Jahreszeiten (JZ2): ein neues Spiel nach der Einstellung, Beginn im Frühling
        tileMap.StartSeasons(SeasonClock.FromMinutes(seasonYearMinutes), 0);
    }

    /// <summary>
    /// Macht eine neue (<see cref="NewWorld"/>) oder geladene Welt (<see cref="RestoreWorldState"/>)
    /// spielbereit: Sammelwelt, Einheiten bei ihren Spielern - auch wer an Bord eines Schiffs ist - und
    /// die Bevölkerungsgrenze aus den Startgebäuden.
    /// </summary>
    public void EnterWorld()
    {
        gatherWorld = new TileMapGatherWorld(tileMap);
        units = tileMap.Units;
        foreach (var unit in units.Concat(units.Where(u => u.IsShip).SelectMany(u => u.Passengers)).ToList())
            PlayerById(unit.OwnerId).AddUnit(unit);
        UpdatePopulationLimits();
    }
}
