using AgeOfEvolutions.Core.Data;
using SeasonClock = AoE.Core.World.SeasonClock;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Der Weltteil des Spielstands (Netzwerkspiel, Etappe 1: gehört der Simulation):
    /// SaveGameMapper.Capture(tileMap, players, _mapSize), GameSeconds =
    /// _gameSeconds, die Jahreslänge (JZ2) und der Fluchtzustand fliehender Dorfbewohner
    /// (CaptureFlee). Ansicht, Zeitpunkt und KI ergänzt <see cref="Screens.RTSGameplayScreen.CaptureSave"/>.
    /// </summary>
    internal SaveGame CaptureWorld()
    {
        var save = SaveGameMapper.Capture(tileMap, players, _mapSize);
        save.GameSeconds = _gameSeconds;
        save.YearSeconds = tileMap.Seasons.YearSeconds;   // JZ2: die Jahreszeit folgt aus GameSeconds
        // Wer gerade flieht, flieht geladen weiter (Raubflucht, B2)
        CaptureFlee(save);
        return save;
    }

    /// <summary>
    /// Der Weltteil von <see cref="Screens.RTSGameplayScreen.RestoreWorld"/> (Netzwerkspiel, Etappe 1: gehört der
    /// Simulation): (tileMap, players) = SaveGameMapper.RestoreAll(save); _gameSeconds =
    /// save.GameSeconds; die Jahreszeiten (JZ2; ältere Stände ohne Jahreslänge: aus); zuletzt
    /// RestoreFlee(save) (fliehende Dorfbewohner fliehen weiter).
    /// </summary>
    internal void RestoreWorldState(SaveGame save)
    {
        (tileMap, players) = SaveGameMapper.RestoreAll(save);
        _restored = save;
        _gameSeconds = save.GameSeconds;
        tileMap.StartSeasons(new SeasonClock(save.YearSeconds), _gameSeconds);
        RestoreFlee(save);
    }
}
