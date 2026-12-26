using System.Globalization;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;

/// <summary>
/// Der Schritt aller Gruppen: die echte Simulation ohne Bildschirm, so wie der Server sie rechnet
/// (Netzwerkspiel, Etappe 1f). Bis dahin baute jede Gruppe die Spielschleife selbst nach, und jeder Nachbau
/// ließ etwas anderes weg. Der Schalter dt=0.05 (auch --dt=0.05) rechnet im Takt des Servers statt mit 60 Bildern.
/// </summary>
static class Takt
{
    public static float Dt { get; private set; } = 1f / 60f;

    /// <summary>So viele Schritte sind eine halbe Spielsekunde.</summary>
    public static int HalbeSekunde => Schritte(0.5);

    public static int Schritte(double sekunden) => (int)Math.Round(sekunden / Dt);

    /// <summary>Liest den Schalter dt=… und gibt die übrigen Argumente zurück.</summary>
    public static string[] Lies(string[] args)
    {
        var rest = new List<string>();
        foreach (var a in args)
        {
            var wert = a.TrimStart('-');
            if (!wert.StartsWith("dt="))
            {
                rest.Add(a);
                continue;
            }
            Dt = float.Parse(wert[3..], CultureInfo.InvariantCulture);
            if (Dt is not (> 0f and <= 0.25f))
                throw new ArgumentException($"dt muss über 0 und höchstens 0.25 sein, nicht {Dt}");
        }
        return rest.ToArray();
    }

    /// <summary>Eine Simulation um die fertige Karte und ihre Spieler, mit der ersten Sicht für alle.</summary>
    public static GameSimulation Welt(TileMap map, MapSize groesse, MapStyle land, params Player[] spieler)
    {
        var sim = new GameSimulation(groesse, land) { tileMap = map, players = spieler };
        sim.EnterWorld();
        for (int o = 0; o < spieler.Length; o++)
            map.UpdateFogOfWarForPlayer(o, map.Units);
        return sim;
    }

    /// <summary>Ein Schritt der Welt; die gemeldeten Ereignisse sieht hier niemand an.</summary>
    public static void Schritt(GameSimulation sim)
    {
        sim.Step(Dt);
        sim.TakeEvents();
    }
}
