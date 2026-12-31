using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const int WATER_FRAMES = 4;

    private int waterAnimationFrameCounter;

    private float waterAnimTimer;

    private float _groundLiveTimer;

    private const float GROUND_LIVE_INTERVAL = 0.25f;  // so oft übernimmt das Lebendbild die Karte

    // Spielstand, aus dem LoadContent die Welt baut (Spiel laden); null bei einem neuen Spiel
    private readonly SaveGame _loadedSave;

    public override void Update(GameTime gameTime, bool otherScreenHasFocus, bool coveredByOtherScreen)
    {
        base.Update(gameTime, otherScreenHasFocus, coveredByOtherScreen);
        // Lautstärken wirken sofort - auch wenn Pause → Einstellungen gerade über dem Spiel liegt
        FollowVolumeSettings();
        // auch im Pausenmenü und beim Verlassen: die Musik blendet ein und aus
        UpdateMusic((float)gameTime.ElapsedGameTime.TotalSeconds);

        // Auf dem Server geht das Spiel auch hinter dem Pausenmenü weiter
        if (!IsActive && _online == null)
            return;

        // Keep the HUD and selection maths in sync with window resizes.
        screenBounds = new Rectangle(0, 0,
            graphicsDevice.PresentationParameters.BackBufferWidth,
            graphicsDevice.PresentationParameters.BackBufferHeight);

        SyncZoomToWindow();
        // Ist das ausgewählte Gebäude zerstört worden, fällt die Auswahl weg
        if (selectedBuilding != null && !tileMap.Buildings.Contains(selectedBuilding))
            selectedBuilding = null;
        // Ohne Fensterfokus (nur mit --api, ScreenManager.RunWithoutFocus) läuft das Spiel weiter,
        // hört aber nicht auf Maus und Tasten - die gelten dann einem anderen Programm
        if (_watch != null && IsActive && ScreenManager.Game.IsActive)
            HandleWatchInput(gameTime);
        else if (_watch == null && IsActive && ScreenManager?.Game.IsActive != false)
            HandleRtsInput(gameTime, _online == null ? null : TeamKeys(Microsoft.Xna.Framework.Input.Keyboard.GetState()));
        // Was die Befehle des Spielers gemeldet haben, gleich anzeigen (Setzmodus, Meldungen)
        PresentSimEvents();

        // Tempo (--tempo, Schnittstelle): mehrere Schritte je Bild, jeder wie im normalen Spiel
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < Tempo; i++)
            Simulate(gameTime);
        MeasureUpdate(uhr.Elapsed.TotalMilliseconds);
        GlideCamera();
        if (_online != null)
        {
            CheckOnlineEnd();
            CheckReturned();
        }
    }

    /// <summary>Ein Schritt: erst die Welt (GameSimulation.Step), dann alles, was nur zum Ansehen da ist.</summary>
    private void Simulate(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (_online != null)
            _online.Advance(dt);
        else
            sim.Step(dt);

        UpdateUnitMotion(dt);
        UpdateWorkSounds(dt);
        if (hudMessageTimer > 0f)
            hudMessageTimer -= dt;
        // Angriffswarnung abklingen lassen
        if (_underAttackTimer > 0f)
            _underAttackTimer -= dt;
        _attackAlerts.Prune(_gameSeconds);   // AM1: vorbei ist vorbei

        // Effekte altern lassen und darstellen, was der Schritt gemeldet hat
        PresentStep(dt);

        // Trampelpfade und gefällter Wald: das Lebendbild des Bodens nachziehen
        _groundLiveTimer -= dt;
        if (_groundLive != null && _groundLiveTimer <= 0f)
        {
            _groundLiveTimer = GROUND_LIVE_INTERVAL;
            RefreshGroundLive();
        }

        // Wasser-Animation: alle ~400 ms ein Frame weiter (2,5 fps-Loop)
        waterAnimTimer += (float)gameTime.ElapsedGameTime.TotalMilliseconds;
        if (waterTex.Length > 0 && waterAnimTimer > 400f)
        {
            waterAnimTimer = 0f;
            waterAnimationFrameCounter = (waterAnimationFrameCounter + 1) % WATER_FRAMES;
        }
    }
}
