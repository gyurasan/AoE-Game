using System;
using System.Diagnostics;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>Weltpunkt, auf den die Kamera schwenkt; null, wenn sie ruht.</summary>
    private Vector2? _cameraGoal;

    /// <summary>Anteil des Wegs, den die Kamera je Bild zurücklegt.</summary>
    private const float CAMERA_GLIDE = 0.08f;

    /// <summary>Mitte des Spielfelds zwischen den Leisten, in Weltmaßen ohne Kameraversatz.</summary>
    private Vector2 FieldCenter => new Vector2(screenBounds.Width / (2f * cameraZoom),
                                               HUD_TOP_HEIGHT / cameraZoom + FreeHeight / (2f * cameraZoom));

    /// <summary>
    /// Schwenkt die Kamera auf die Kachel (x, y), auf die Karte begrenzt (Befehl „camera“ der
    /// Schnittstelle: zum Zuschauen). Die Bewegung selbst macht GlideCamera.
    /// </summary>
    internal void LookAt(int x, int y)
        => _cameraGoal = new Vector2(Math.Clamp(x, 0, tileMap.Width - 1) + 0.5f,
                                     Math.Clamp(y, 0, tileMap.Height - 1) + 0.5f) * tileMap.TileSize;

    /// <summary>Die Kachel in der Mitte des Spielfelds.</summary>
    internal (int X, int Y) CameraTile
    {
        get
        {
            var world = (FieldCenter - cameraPosition) / tileMap.TileSize;
            return ((int)MathF.Floor(world.X), (int)MathF.Floor(world.Y));
        }
    }

    /// <summary>
    /// Ein Bild des Schwenks: ein Stück auf das Ziel zu. Am Ziel oder am Kartenrand (die Kamera
    /// kommt nicht mehr voran) ruht sie wieder und gehört ganz der Maus.
    /// </summary>
    private void GlideCamera()
    {
        if (_cameraGoal is not { } goal)
            return;
        var before = cameraPosition;
        var target = FieldCenter - goal;
        cameraPosition = Vector2.Distance(before, target) < 1f ? target : Vector2.Lerp(before, target, CAMERA_GLIDE);
        ClampCamera();
        if (Vector2.Distance(before, cameraPosition) < 0.05f)
            _cameraGoal = null;
    }

    private int _tempo = 1;

    /// <summary>Das höchste Tempo (Nutzer 2026-12-25: „Tempo über 8 für Testing ist ok“).</summary>
    public const int MAX_TEMPO = 10;

    /// <summary>
    /// Schritte je Bild (1 bis <see cref="MAX_TEMPO"/>). Höheres Tempo beschleunigt das Spiel für Tests und die Schnittstelle.
    /// </summary>
    public int Tempo
    {
        get => _tempo;
        set => _tempo = Math.Clamp(value, 1, MAX_TEMPO);
    }

    /// <summary>
    /// Gezeichnete Bilder pro Sekunde (gemessener FPS-Wert).
    /// </summary>
    internal double Fps { get; private set; }

    /// <summary>
    /// Rechenzeit der Welt-Simulation pro Bild in Millisekunden (gleitendes Mittel).
    /// </summary>
    internal double UpdateMs { get; private set; }

    /// <summary>Zeichenzeit eines Bilds auf der CPU in Millisekunden (gleitendes Mittel).</summary>
    internal double DrawMs { get; private set; }

    /// <summary>Nimmt die Zeichenzeit eines Bilds in das gleitende Mittel DrawMs auf.</summary>
    private void MeasureDrawTime(double ms) => DrawMs = DrawMs == 0 ? ms : DrawMs * 0.95 + ms * 0.05;

    private readonly Stopwatch _fpsWatch = Stopwatch.StartNew();
    private int _fpsFrames;

    /// <summary>
    /// Misst die Rechenzeit eines Simulationsschritts und aktualisiert das gleitende Mittel UpdateMs.
    /// </summary>
    private void MeasureUpdate(double ms)
    {
        UpdateMs = UpdateMs == 0 ? ms : UpdateMs * 0.95 + ms * 0.05;
    }

    /// <summary>
    /// Misst die Anzahl gezeichneter Bilder und aktualisiert Fps mindestens einmal pro Sekunde.
    /// </summary>
    private void MeasureDraw()
    {
        _fpsFrames++;
        double elapsed = _fpsWatch.Elapsed.TotalSeconds;
        if (elapsed >= 1.0)
        {
            Fps = _fpsFrames / elapsed;
            _fpsFrames = 0;
            _fpsWatch.Restart();
        }
    }
}
