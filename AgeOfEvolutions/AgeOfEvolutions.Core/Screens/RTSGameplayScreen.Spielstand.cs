using System;
using AgeOfEvolutions.Core.Data;
using SeasonClock = AoE.Core.World.SeasonClock;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private AoE.Core.Ai.AiProfile _aiProfile = AoE.Core.Ai.AiProfile.Standard;

    /// <summary>
    /// Das laufende Spiel als Spielstand (Pausenmenü → Spiel speichern). Ändert nichts am Spiel.
    /// VERTRAG: save = SaveGameMapper.Capture(tileMap, player1, player2, _mapSize); dazu
    /// - SavedAt = DateTime.Now, GameSeconds = _gameSeconds, AnimationTime = animationTime,
    ///   YearSeconds = tileMap.Seasons.YearSeconds (JZ2);
    /// - AiDifficulty aus _aiProfile, die Zuordnung von ApplyGameSettings rückwärts:
    ///   AiProfile.LevelOf (Defense 0, Sparta 2, jedes andere 1);
    /// - AiEnabled = AiEnabled, BothSidesAi = BothSidesAi;
    /// - RelativeZoom = cameraZoom / ZoomScale;
    /// - CameraCenterX/CameraCenterY = der Weltpunkt in der Mitte des Spielfelds zwischen den
    ///   Leisten: new Vector2(screenBounds.Width / (2f * cameraZoom), HUD_TOP_HEIGHT / cameraZoom
    ///   + FreeHeight / (2f * cameraZoom)) - cameraPosition;
    /// - der Fluchtzustand fliehender Dorfbewohner: CaptureFlee(save).
    /// - das Lagebild jeder KI-Instanz (F2): save.Players[owner].AiSeen = economy.Seen —
    ///   nach dem Laden kontert die KI sofort weiter, ohne erst wieder Soldaten zu sehen.
    /// Rückgabe: save.
    /// </summary>
    internal SaveGame CaptureSave()
    {
        // Spielstand aus der Welt (Simulation); die Welt bleibt unangetastet
        var save = CaptureWorld();
        save.SavedAt = DateTime.Now;
        save.AnimationTime = animationTime;
        // KI-Schwierigkeit rückwärts aus dem Profil (die Profile sind feste Instanzen)
        save.AiDifficulty = AoE.Core.Ai.AiProfile.LevelOf(_aiProfile);
        save.AiEnabled = AiEnabled;
        save.BothSidesAi = BothSidesAi;
        save.RelativeZoom = cameraZoom / ZoomScale;
        // Weltpunkt in der Mitte des Spielfelds zwischen den Leisten
        save.CameraCenterX = screenBounds.Width / (2f * cameraZoom) - cameraPosition.X;
        save.CameraCenterY = HUD_TOP_HEIGHT / cameraZoom + FreeHeight / (2f * cameraZoom) - cameraPosition.Y;
        // Das Lagebild jeder KI-Instanz in den Stand (F2): die KI nach dem Laden
        // sofort weiterkontern lassen. Je Owner das Bild seiner EconomyAi.
        foreach (var (owner, agent) in _agents)
            if (agent.Ai is AoE.Core.Ai.EconomyAi economy && owner < save.Players.Count)
                save.Players[owner].AiSeen = economy.Seen;
        return save;
    }

    /// <summary>
    /// Der Weltteil des Spielstands (Netzwerkspiel, Etappe 1: gehört der Simulation):
    /// SaveGameMapper.Capture(tileMap, player1, player2, _mapSize), GameSeconds =
    /// _gameSeconds, die Jahreslänge (JZ2) und der Fluchtzustand fliehender Dorfbewohner
    /// (CaptureFlee). Ansicht, Zeitpunkt und KI ergänzt <see cref="CaptureSave"/>.
    /// </summary>
    internal SaveGame CaptureWorld()
    {
        var save = SaveGameMapper.Capture(tileMap, player1, player2, _mapSize);
        save.GameSeconds = _gameSeconds;
        save.YearSeconds = tileMap.Seasons.YearSeconds;   // JZ2: die Jahreszeit folgt aus GameSeconds
        // Wer gerade flieht, flieht geladen weiter (Raubflucht, B2)
        CaptureFlee(save);
        return save;
    }

    /// <summary>
    /// Baut die Welt aus einem Spielstand statt einer neuen Karte (LoadContent, Spiel laden).
    /// VERTRAG: (tileMap, player1, player2) = SaveGameMapper.Restore(save); _gameSeconds =
    /// save.GameSeconds; animationTime = save.AnimationTime; tileMap.StartSeasons(new
    /// SeasonClock(save.YearSeconds), _gameSeconds) (JZ2); _aiProfile nach save.AiDifficulty
    /// genau wie in ApplyGameSettings (AiProfile.ForLevel: 0 Defense, 1 Normal, ab 2 Sparta); AiEnabled =
    /// save.AiEnabled; BothSidesAi = save.BothSidesAi; zuletzt RestoreFlee(save) (fliehende
    /// Dorfbewohner fliehen weiter); das gespeicherte Lagebild (F2) geht wieder in die KI-
    /// Instanzen, die schon stehen. Sonst nichts - gatherWorld, units, die
    /// Spielerlisten und die Bevölkerung richtet LoadContent danach für beide Wege gleich ein.
    /// </summary>
    private void RestoreWorld(SaveGame save)
    {
        // Die gespeicherte Welt statt einer neuen Karte (Simulation)
        RestoreWorldState(save);
        animationTime = save.AnimationTime;
        // KI-Schwierigkeit wie in ApplyGameSettings (ältere Spielstände: 3 Extrem = Sparta)
        _aiProfile = AoE.Core.Ai.AiProfile.ForLevel(save.AiDifficulty);
        AiEnabled = save.AiEnabled;
        BothSidesAi = save.BothSidesAi;
        // Das gespeicherte Lagebild (F2) geht wieder in die KI-Instanzen, die schon
        // stehen. (Auf dem Ladepfad steht noch keine: die Agenten aktiviert
        // LoadContent erst nach RestoreWorld.)
        foreach (var (owner, agent) in _agents)
            if (agent.Ai is AoE.Core.Ai.EconomyAi economy && owner < save.Players.Count)
                economy.Seen = save.Players[owner].AiSeen;
    }

    /// <summary>
    /// Der Weltteil von <see cref="RestoreWorld"/> (Netzwerkspiel, Etappe 1: gehört der
    /// Simulation): (tileMap, player1, player2) = SaveGameMapper.Restore(save); _gameSeconds =
    /// save.GameSeconds; die Jahreszeiten (JZ2; ältere Stände ohne Jahreslänge: aus); zuletzt
    /// RestoreFlee(save) (fliehende Dorfbewohner fliehen weiter).
    /// </summary>
    internal void RestoreWorldState(SaveGame save)
    {
        (tileMap, player1, player2) = SaveGameMapper.Restore(save);
        _gameSeconds = save.GameSeconds;
        tileMap.StartSeasons(new SeasonClock(save.YearSeconds), _gameSeconds);
        RestoreFlee(save);
    }
}
