using System;
using AgeOfEvolutions.Core.Data;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private AoE.Core.Ai.AiProfile _aiProfile = AoE.Core.Ai.AiProfile.Standard;

    /// <summary>
    /// Das laufende Spiel als Spielstand (Pausenmenü → Spiel speichern). Ändert nichts am Spiel.
    /// VERTRAG: save = SaveGameMapper.Capture(tileMap, players, _mapSize); dazu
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
        var save = sim.CaptureWorld();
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
        foreach (var (owner, agent) in sim._agents)
            if (agent.Ai is AoE.Core.Ai.EconomyAi economy && owner < save.Players.Count)
                save.Players[owner].AiSeen = economy.Seen;
        return save;
    }

    /// <summary>
    /// Baut die Welt aus einem Spielstand statt einer neuen Karte (LoadContent, Spiel laden).
    /// VERTRAG: (tileMap, players) = SaveGameMapper.RestoreAll(save); _gameSeconds =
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
        sim.RestoreWorldState(save);
        animationTime = save.AnimationTime;
        // KI-Schwierigkeit wie in ApplyGameSettings (ältere Spielstände: 3 Extrem = Sparta)
        _aiProfile = AoE.Core.Ai.AiProfile.ForLevel(save.AiDifficulty);
        AiEnabled = save.AiEnabled;
        BothSidesAi = save.BothSidesAi;
        // Das gespeicherte Lagebild (F2) geht wieder in die KI-Instanzen, die schon
        // stehen. (Auf dem Ladepfad steht noch keine: die Agenten aktiviert
        // LoadContent erst nach RestoreWorld.)
        foreach (var (owner, agent) in sim._agents)
            if (agent.Ai is AoE.Core.Ai.EconomyAi economy && owner < save.Players.Count)
                economy.Seen = save.Players[owner].AiSeen;
    }
}
