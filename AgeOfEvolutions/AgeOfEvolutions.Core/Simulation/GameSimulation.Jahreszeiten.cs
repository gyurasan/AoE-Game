using System.Collections.Generic;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    // --- Erfrorenes Getreide (JZ6) --------------------------------------------------------

    // Nach dem Frost steht das Getreide noch so lange (Spielsekunden): in den ersten
    // FROST_BROWN_SECONDS wird es grau-braun, ab FROST_FADE_FROM verschwindet es
    internal const float FROST_WITHER_SECONDS = 8f;

    internal Dictionary<(int X, int Y), float> _frostWheat;   // Deckkraft je Feldkachel vor dem Frost
    internal double _frostAt;

    /// <summary>Merkt sich vor dem Frost, wie dicht das Getreide auf jeder Feldkachel stand.</summary>
    internal void RememberWheatBeforeFrost()
    {
        _frostWheat = new Dictionary<(int, int), float>();
        _frostAt = _gameSeconds;
        for (int x = 0; x < tileMap.Width; x++)
            for (int y = 0; y < tileMap.Height; y++)
                if (tileMap.GetTile(x, y) is { Farm: true } tile && WheatLook(tile).Growth is > 0f and var g)
                    _frostWheat[(x, y)] = g;
    }
}
