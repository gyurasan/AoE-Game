using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const int WATER_FRAMES = 4;

    private int waterAnimationFrameCounter;

    private float waterAnimTimer;

    // Nebel des Krieges: die Sicht wird nicht jeden Frame neu gerechnet –
    // Einheiten bewegen sich langsam, viermal pro Sekunde genügt
    private float fogTimer;

    private const float FOG_INTERVAL = 0.25f;

    // ------------------------------------------------------------------
    // KI-Steuerung. Es dürfen pro Spieler (owner 0 oder 1) KI-Instanzen
    // ticken — typischerweise eine pro Seite, wenn beide Seiten KI gespielt
    // werden; alternativ nur eine (z. B. nur owner 1 als Gegner).
    //
    // Jede Instanz tickt im Update-Loop; alle Befehle laufen damit im
    // Spiel-Faden. Externe Anweisungen (REST-API, Skript) steuern über
    // EnqueueOrder dieselbe Schlange, die auch die eingebaute KI benutzt.
    // ------------------------------------------------------------------
    private readonly Dictionary<int, AgeOfEvolutions.Core.AI.AiAgent> _agents = new();

    private readonly Queue<System.Action> _orderQueue = new();

    /// <summary>
    /// Eine Handlung in den Spiel-Faden einreihen. Thread-sicher — wird im
    /// nächsten <see cref="Update"/>-Frame ausgeführt, wo sie dieselbe
    /// owner-generic Schnittstelle nimmt wie der Mensch. So steuern die
    /// eingebauten KI-Instanzen und externe REST-KIs über denselben Mechanismus.
    /// </summary>
    public void EnqueueOrder(System.Action order)
    {
        if (order == null) return;
        lock (_orderQueue) _orderQueue.Enqueue(order);
    }

    /// <summary>
    /// Die eingebaute KI für <paramref name="owner"/> einschalten (oder
    /// aus — <c>ai = null</c>). Läuft die Methode für denselben Owner ein
    /// zweites Mal, ersetzt die zweite Instanz die erste.
    /// </summary>
    public void ActivateAi(AoE.Core.Ai.IAi ai, int owner = 1, float tickInterval = 0.5f)
    {
        if (ai == null)
        {
            _agents.Remove(owner);
            return;
        }
        _agents[owner] = new AgeOfEvolutions.Core.AI.AiAgent(this, ai, owner, tickInterval);
        // Beim Laden stehen die Agenten erst jetzt und RestoreWorld konnte ihr
        // gespeichertes Lagebild noch nicht setzen. Nur EconomyAi merkt sich das
        // zuletzt gesehene Heer für die Konter-Ausbildung.
        if (_loadedSave is not null
            && ai is AoE.Core.Ai.EconomyAi economy
            && owner < _loadedSave.Players.Count)
            economy.Seen = _loadedSave.Players[owner].AiSeen;
    }

    /// <summary>
    /// Alle wartenden Orders in Ausführung ausführen. Läuft nur im
    /// Update-Frame — von anderen Fäden nur über <see cref="EnqueueOrder"/>
    /// einreichen, nicht direkt hier rufen.
    /// </summary>
    private void DrainOrders()
    {
        List<System.Action> snapshot;
        lock (_orderQueue)
        {
            if (_orderQueue.Count == 0) return;
            snapshot = new List<System.Action>(_orderQueue);
            while (_orderQueue.TryDequeue(out _)) { }
        }

        foreach (var order in snapshot)
        {
            try
            {
                order();
            }
            catch (System.Exception ex)
            {
                // Ein Fehler in einer einzelnen Order darf den Spiel-Faden
                // nicht abreißen; die nächste Order läuft weiter.
                System.Diagnostics.Debug.WriteLine($"[AI-Order] {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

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

        if (!IsActive)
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
        if (ScreenManager?.Game.IsActive != false)
            HandleRtsInput(gameTime);
        // Was die Befehle des Spielers gemeldet haben, gleich anzeigen (Setzmodus, Meldungen)
        PresentSimEvents();

        // Tempo (--tempo, Schnittstelle): mehrere Schritte je Bild, jeder wie im normalen Spiel
        var uhr = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < Tempo; i++)
            Simulate(gameTime);
        MeasureUpdate(uhr.Elapsed.TotalMilliseconds);
        GlideCamera();
    }

    /// <summary>Ein Schritt der Welt: Einheiten, Ausbildung, Bau, Natur, Nebel, Befehle und KI.</summary>
    private void Simulate(GameTime gameTime)
    {
        UpdateUnits(gameTime);
        UpdateUnitMotion((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateWorkSounds((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdatePopulationLimits();
        // Niederlage: ein Spieler ohne Dorfbewohner UND ohne Gebäude ist
        // erledigt — das Spiel ist beendet. Die Prüfung läuft, sobald die
        // Bevölkerungszähler und Gebäude-Listen aktuell sind.
        CheckDefeat();
        UpdateTraining((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateResearch((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateAges((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateConstruction((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateRepair((float)gameTime.ElapsedGameTime.TotalSeconds);
        UpdateDeviceRepair((float)gameTime.ElapsedGameTime.TotalSeconds);   // F15: Belagerungsgeräte
        tileMap.RegrowCrop((float)gameTime.ElapsedGameTime.TotalSeconds);
        tileMap.RegrowGrass((float)gameTime.ElapsedGameTime.TotalSeconds);
        tileMap.Market.Update((float)gameTime.ElapsedGameTime.TotalSeconds);   // Kurse kehren langsam zurück (F8)
        UpdateSheepClaims();    // Reservierung = der einzige Dorfbewohner, der gerade erntet
        tileMap.UpdateSheep((float)gameTime.ElapsedGameTime.TotalSeconds);
        // F11: Rehe fliehen vor Einheiten (braucht die Einheitenliste), Wildschweine
        // takten seit F11 in UpdatePredators (sie schlagen zu und verfolgen), Aas verdirbt.
        tileMap.UpdateDeer((float)gameTime.ElapsedGameTime.TotalSeconds, units);
        tileMap.UpdateRabbits((float)gameTime.ElapsedGameTime.TotalSeconds);
        tileMap.UpdateSpoilage((float)gameTime.ElapsedGameTime.TotalSeconds);

        if (hudMessageTimer > 0f)
            hudMessageTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Angriffswarnung abklingen lassen; die Gesamtzeit hält sich
        // selbst aktuell (Sound-Cooldown).
        if (_underAttackTimer > 0f)
            _underAttackTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        _gameSeconds += gameTime.ElapsedGameTime.TotalSeconds;
        _attackAlerts.Prune(_gameSeconds);   // AM1: vorbei ist vorbei
        UpdateSeasons();

        // Nebel des Krieges: Sicht von Spieler 0 im Takt FOG_INTERVAL neu rechnen
        fogTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
        if (fogTimer <= 0f)
        {
            fogTimer = FOG_INTERVAL;
            tileMap.UpdateFogOfWarForPlayer(0, units);
            // Der KI-Gegner (Spieler 1) braucht seine eigene Sicht — seine
            // Einheiten und Gebäude decken seine Startzone auf. Ohne den
            // zweiten Aufruf wäre seine ganze Karte im Nebel und er könnte
            // nie gezielt sammeln.
            tileMap.UpdateFogOfWarForPlayer(1, units);
        }

        // Befehle aus der Queue (eingebaute KI, REST-API, Skripte) im
        // Spiel-Faden ausführen. Jede Order läuft als geschlossener Block —
        // der menschliche und der KI-Eingabe pfaden teilen sich denselben
        // owner-generic Kernel.
        DrainOrders();

        // Die eingebauten KI-Instanzen ticken auf ihrem eigenen Rhythmus.
        // Sie lesen den gerade aktuellen Zustand und melden ihre Handlungen
        // als Orders — dieselbe Queue, die auch ein externer Spieler füttert.
        // Es können mehrere Instanzen gleichzeitig laufen (je eine pro Owner),
        // wenn beide Seiten KI gespielt werden.
        if (_agents.Count > 0)
        {
            foreach (var agent in _agents.Values)
                agent.Tick((float)gameTime.ElapsedGameTime.TotalSeconds);
        }

        // Effekte altern lassen und darstellen, was der Schritt gemeldet hat
        PresentStep((float)gameTime.ElapsedGameTime.TotalSeconds);

        UpdateResources(gameTime);

        // Trampelpfade und gefällter Wald: das Lebendbild des Bodens nachziehen
        _groundLiveTimer -= (float)gameTime.ElapsedGameTime.TotalSeconds;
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
