using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using AgeOfEvolutions.Core.AI;
using AgeOfEvolutions.Core.Diagnostics;
using AgeOfEvolutions.Core.Effects;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.ScreenManagers;
using AgeOfEvolutions.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core
{
    /// <summary>
    /// The main class for the game, responsible for managing game components, settings, 
    /// and platform-specific configurations.
    /// </summary>
    /// <remarks>
    /// This class is the entry point for the game and handles initialization, content loading,
    /// and screen management.
    /// </remarks>}
    public class AgeOfEvolutionsGame : Game
    {
        // Resources for drawing.
        private GraphicsDeviceManager graphicsDeviceManager;

        // KI-API-Server; nicht null, wenn das Spiel mit --api gestartet wurde.
        // Die Server-Thread ist im Hintergrund; Shutdown über UnloadContent.
        private AiApiServer? _aiApi;

        // ApplyChanges() loest selbst wieder ClientSizeChanged aus — ohne
        // diese Sperre ruft sich die Behandlung endlos auf.
        private bool handlingResize;

        // Fenstergröße für die Rückkehr aus dem Vollbild. Im randlosen Vollbild
        // folgt der Bildpuffer dem Bildschirm; ohne diese Merkgröße ging das
        // Fenster danach in Bildschirmgröße auf, die Titelleiste lag oben
        // außerhalb, und es sah weiter aus wie Vollbild.
        private Point windowedSize;

        // Manages the game's screen transitions and screens.
        private ScreenManager screenManager;

        // Manages game settings, such as preferences and configurations.
        private SettingsManager<AgeOfEvolutionsSettings> settingsManager;

        // Manages leaderboard data for tracking high scores and achievements.
        private SettingsManager<AgeOfEvolutionsLeaderboard> leaderboardManager;

        // Texture for rendering particles.
        private Texture2D particleTexture;

        // Manages particle effects in the game.
        private ParticleManager particleManager;

        /// <summary>
        /// Indicates if the game is running on a mobile platform.
        /// </summary>
        public readonly static bool IsMobile = OperatingSystem.IsAndroid() || OperatingSystem.IsIOS();

        /// <summary>
        /// Indicates if the game is running on a desktop platform.
        /// </summary>
        public readonly static bool IsDesktop = OperatingSystem.IsMacOS() || OperatingSystem.IsLinux() || OperatingSystem.IsWindows();

        /// <summary>
        /// Initializes a new instance of the game. Configures platform-specific settings, 
        /// initializes services like settings and leaderboard managers, and sets up the 
        /// screen manager for screen transitions.
        /// </summary>
        public AgeOfEvolutionsGame()
        {
            // Fehler-Log: Fangnetze zuerst spannen, damit jede unbehaltete
            // Ausnahme (Haupt- wie Hintergrund-Thread) in logs/ neben der
            // Exe landet - auch wenn sie schon mitten in diesem
            // Konstruktor wirft.
            AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
            Exiting += (_, _) => GameLog.Info("Spiel beendet");

            Window.Title = "Age of Evolutions";
            graphicsDeviceManager = new GraphicsDeviceManager(this);

            // HiDef statt des Standardprofils Reach: Unter DirectX legt MonoGame
            // mit Reach ein Gerät mit Feature Level 9_3 an, und dort darf der
            // Bildpuffer höchstens 4096 Pixel breit oder hoch sein. 80 % eines
            // 6K-Bildschirms in physischen Pixeln sind 4812 - CreateSwapChain
            // scheiterte daran mit E_INVALIDARG. HiDef verlangt Feature Level
            // 10_0 oder höher (8192 bzw. 16384 Pixel); DesktopGL wertet das
            // Profil nicht aus.
            graphicsDeviceManager.GraphicsProfile = GraphicsProfile.HiDef;

            // Der Bildpuffer behält seinen Inhalt, wenn mitten im Bild in ein eigenes
            // Render-Target gezeichnet wird (Schlagschatten, C7) - sonst füllt MonoGame
            // ihn beim Zurückschalten mit seiner Verwerfen-Farbe
            graphicsDeviceManager.PreparingDeviceSettings += (_, e) =>
                e.GraphicsDeviceInformation.PresentationParameters.RenderTargetUsage = RenderTargetUsage.PreserveContents;

            // Share GraphicsDeviceManager as a service.
            Services.AddService(typeof(GraphicsDeviceManager), graphicsDeviceManager);

            // Determine the appropriate settings storage based on the platform.
            ISettingsStorage storage;
            if (IsMobile)
            {
                storage = new MobileSettingsStorage();
                graphicsDeviceManager.IsFullScreen = true;
                IsMouseVisible = false;
            }
            else if (IsDesktop)
            {
                storage = new DesktopSettingsStorage();
                graphicsDeviceManager.IsFullScreen = false;
                // Fenstergröße am Bildschirm ausrichten. Fest verdrahtete
                // 1280×768 waren auf hochauflösenden Anzeigen winzig.
                var display = GraphicsAdapter.DefaultAdapter.CurrentDisplayMode;
                graphicsDeviceManager.PreferredBackBufferWidth =
                    Math.Max(1280, (int)(display.Width * 0.8f));
                graphicsDeviceManager.PreferredBackBufferHeight =
                    Math.Max(768, (int)(display.Height * 0.8f));
                windowedSize = new Point(graphicsDeviceManager.PreferredBackBufferWidth,
                    graphicsDeviceManager.PreferredBackBufferHeight);

                Window.AllowUserResizing = true;
                Window.ClientSizeChanged += OnClientSizeChanged;
                IsMouseVisible = true;
            }
            else
            {
                throw new PlatformNotSupportedException();
            }

            // Initialize settings and leaderboard managers.
            settingsManager = new SettingsManager<AgeOfEvolutionsSettings>(storage);
            Services.AddService(typeof(SettingsManager<AgeOfEvolutionsSettings>), settingsManager);

            // Auf dem Desktop startet das Spiel so, wie es zuletzt eingestellt war: im
            // Fenster oder randlos im Vollbild auf der Auflösung des Bildschirms, ohne
            // dessen Modus umzuschalten. Vorher galt die gespeicherte Einstellung beim
            // Start nicht, und das Menü zeigte "Vollbild", obwohl das Spiel im Fenster lief.
            if (IsDesktop)
            {
                graphicsDeviceManager.HardwareModeSwitch = false;
                graphicsDeviceManager.IsFullScreen = settingsManager.Settings.FullScreen;
            }

            leaderboardManager = new SettingsManager<AgeOfEvolutionsLeaderboard>(storage);
            Services.AddService(typeof(SettingsManager<AgeOfEvolutionsLeaderboard>), leaderboardManager);

            Content.RootDirectory = "Content";

            // Configure screen orientations.
            graphicsDeviceManager.SupportedOrientations = DisplayOrientation.LandscapeLeft | DisplayOrientation.LandscapeRight;

            // Initialize the screen manager.
            screenManager = new ScreenManager(this);
            Components.Add(screenManager);

            // Sitzungsstart in die Logdatei: so lässt sich prüfen, dass das
            // Log überhaupt schreibt (logs/ neben der Exe).
            GameLog.Info("Spiel gestartet");
        }

        /// <summary>
        /// Übernimmt eine vom Benutzer geänderte Fenstergröße in den
        /// Bildpuffer. Ohne das bliebe der Puffer auf der Startgröße und das
        /// Bild würde verzerrt skaliert.
        /// </summary>
        private void OnClientSizeChanged(object sender, EventArgs e)
        {
            if (handlingResize)
                return;

            var bounds = Window.ClientBounds;
            if (bounds.Width <= 0 || bounds.Height <= 0)
                return;

            // Nur Fenstergrößen merken - im Vollbild meldet das Fenster die des Bildschirms
            if (!graphicsDeviceManager.IsFullScreen)
                windowedSize = new Point(bounds.Width, bounds.Height);

            handlingResize = true;
            try
            {
                graphicsDeviceManager.PreferredBackBufferWidth = bounds.Width;
                graphicsDeviceManager.PreferredBackBufferHeight = bounds.Height;
                graphicsDeviceManager.ApplyChanges();
            }
            finally
            {
                handlingResize = false;
            }
        }

        /// <summary>
        /// Schaltet zwischen Fenster und randlosem Vollbild um. Zurück ins Fenster
        /// geht es mit der zuletzt gemerkten Fenstergröße: Im Vollbild steht der
        /// Bildpuffer auf Bildschirmgröße, und mit der kehrten DesktopGL wie DirectX
        /// zurück - ein Fenster, dessen Titelleiste oben außerhalb des Bildschirms lag.
        /// </summary>
        public void ToggleFullScreen()
        {
            if (IsDesktop && graphicsDeviceManager.IsFullScreen)
            {
                graphicsDeviceManager.PreferredBackBufferWidth = windowedSize.X;
                graphicsDeviceManager.PreferredBackBufferHeight = windowedSize.Y;
            }
            graphicsDeviceManager.ToggleFullScreen();
        }

        /// <summary>
        /// Initializes the game, including setting up localization and adding the 
        /// initial screens to the ScreenManager.
        /// </summary>
        /// <summary>
        /// Startschalter --laden: das Spiel beginnt gleich mit einem Spielstand statt im Menü -
        /// für Tests und Fotos, wie --rts für ein neues Spiel.
        /// VERTRAG: ohne "--laden" in <paramref name="args"/>: null. Sonst den Spielstand lesen -
        /// aus dem Pfad direkt nach "--laden", wenn dort ein Argument steht, das nicht mit "--"
        /// beginnt, sonst aus new Data.SaveGameStore() (Standardort; mit Pfad: new
        /// Data.SaveGameStore(pfad)) -, ihn zur Probe mit Data.SaveGameMapper.Restore prüfen
        /// (Ergebnis verwerfen) und new RTSGameplayScreen(save) zurückgeben. Jede Ausnahme
        /// dabei: Console.WriteLine("[Laden] Spielstand nicht lesbar: " + ex.Message) und null -
        /// dann startet das Spiel wie ohne Schalter.
        /// </summary>
        internal static RTSGameplayScreen ScreenFromCommandLine(string[] args)
        {
            int i = Array.IndexOf(args, "--laden");
            if (i < 0)
                return null;

            try
            {
                Data.SaveGameStore store;
                if (i + 1 < args.Length && !args[i + 1].StartsWith("--"))
                    store = new Data.SaveGameStore(args[i + 1]);
                else
                    store = new Data.SaveGameStore();

                var save = store.Load();
                Data.SaveGameMapper.RestoreAll(save);
                return new RTSGameplayScreen(save);
            }
            catch (Exception ex)
            {
                Console.WriteLine("[Laden] Spielstand nicht lesbar: " + ex.Message);
                GameLog.Error(ex, "Spielstand laden (--laden)");
                return null;
            }
        }

        protected override void Initialize()
        {
            base.Initialize();

            // Bei Überlast höchstens drei Schritte je Bild nachholen (Standard wären 30): das Spiel läuft dann
            // etwas langsamer, statt mit immer mehr Rechenschritten ganz stehen zu bleiben
            MaxElapsedTime = TimeSpan.FromMilliseconds(50);

            // Load supported languages and set the default language.
            List<CultureInfo> cultures = LocalizationManager.GetSupportedCultures();
            var languages = new List<CultureInfo>();
            for (int i = 0; i < cultures.Count; i++)
            {
                languages.Add(cultures[i]);
            }
            var selectedLanguage = languages[settingsManager.Settings.Language].Name;
            LocalizationManager.SetCulture(selectedLanguage);
            // Sprache der Oberfläche (Hauptmenü „Sprache“): Deutsch, sonst Englisch
            Lang.Current = settingsManager.Settings.UiLanguage == (int)UiLanguage.English
                ? UiLanguage.English : UiLanguage.Deutsch;

            // Boot into the menu. The RTS mode is reachable from there, or directly
            // via the --rts command line switch (see below).
            var args = Environment.GetCommandLineArgs();
            // Testmodus: Karte komplett sichtbar ohne Nebel; Gegner-Einheiten
            // werden rot auf der Minimap eingezeichnet. Aktiviert mit --test.
            bool testMode = args.Contains("--test");
            if (testMode)
                Data.TileMap.TestNoFog = true;

            // Boot into the menu. The RTS mode is reachable from there, or directly
            // via the --rts command line switch (see below).
            // --laden [pfad]: gleich mit einem Spielstand beginnen
            var loaded = ScreenFromCommandLine(args);
            if (loaded != null)
            {
                screenManager.AddScreen(loaded, null);
            }
            else if (args.Contains("--rts"))
            {
                // --karte standard|kontinent|world startet auf der gewählten Karte;
                // die alten Namen (gross, max) meinen dieselben Karten wie heute
                int k = Array.IndexOf(args, "--karte");
                var size = k >= 0 && k + 1 < args.Length
                    ? args[k + 1] switch
                    {
                        "kontinent" or "max" => Data.MapSize.Continent,
                        "world" => Data.MapSize.World,
                        _ => Data.MapSize.Standard,
                    }
                    : Data.MapSize.Standard;
                // --land europa|aegypten|wiking: die Landart (ohne Angabe Europa)
                int l = Array.IndexOf(args, "--land");
                var land = l >= 0 && l + 1 < args.Length
                    ? args[l + 1] switch
                    {
                        "aegypten" => Data.MapStyle.Egypten,
                        "wiking" => Data.MapStyle.Wiking,
                        _ => Data.MapStyle.Europa,
                    }
                    : Data.MapStyle.Europa;
                // --gegner 1 bis 7: so viele Gegner (ohne Angabe 1); ab 4 mindestens die Karte „Kontinent“
                int g = Array.IndexOf(args, "--gegner");
                int spieler = 1 + (g >= 0 && g + 1 < args.Length && int.TryParse(args[g + 1], out int gegner)
                    ? Math.Clamp(gegner, 1, Data.Player.MAX_PLAYERS - 1) : 1);
                var rts = new RTSGameplayScreen(Data.MapSizes.ForPlayers(size, spieler), land, spieler)
                {
                    // --both: beide Seiten von der KI — AI vs. AI, ohne Mensch.
                    BothSidesAi = args.Contains("--both")
                };
                // --tempo n: n Schritte je Bild (1 bis 10), zum Testen und für die Schnittstelle
                int t = Array.IndexOf(args, "--tempo");
                if (t >= 0 && t + 1 < args.Length && int.TryParse(args[t + 1], out int tempo))
                    rts.Tempo = tempo;
                screenManager.AddScreen(rts, null);
            }
            else
            {
                screenManager.AddScreen(new BackgroundScreen(), null);
                screenManager.AddScreen(new MainMenuScreen(), null);
                // --zuschauen [server]: gleich zu „Online zuschauen“; steht das Admin-Passwort in AOE_ADMIN_PASSWORD,
                // auch gleich zur Auswahl der laufenden Spiele
                int z = Array.IndexOf(args, "--zuschauen");
                if (z >= 0)
                    screenManager.AddScreen(new WatchScreen(
                        z + 1 < args.Length && !args[z + 1].StartsWith("--") ? args[z + 1] : null,
                        Environment.GetEnvironmentVariable("AOE_ADMIN_PASSWORD") is { Length: > 0 } secret ? secret : null), null);
            }

            // KI-HTTP-API: --api [port] startet einen lokalen Server auf
            // 127.0.0.1 (Standard 8080). Die API zeigt auf die im
            // --rts-Pfad erzeugte RTSGameplayScreen; im Menüpfad (ohne
            // --rts) ist die API nicht verfügbar. Läuft parallel im
            // Hintergrund; der Shutdown happens in UnloadContent.
            int apiIdx = Array.IndexOf(args, "--api");
            if (apiIdx >= 0)
            {
                int port = AiApiServer.DefaultPort;
                if (apiIdx + 1 < args.Length && int.TryParse(args[apiIdx + 1], out int p))
                    port = p;

                // Die API braucht eine live RTSGameplayScreen. Wir suchen
                // sie im aktuellen Screen-Stack ab — im --rts-Pfad ist sie
                // die oberste; im Menüpfad gibt es noch keine, dann schal-
                // ten wir die API still aus und loggen.
                GameScreen[] screens = screenManager.GetScreens();
                for (int i = 0; i < screens.Length; i++)
                {
                    if (screens[i] is RTSGameplayScreen rts)
                    {
                        _aiApi = new AiApiServer(rts, port);
                        try
                        {
                            _aiApi.Start();
                            screenManager.RunWithoutFocus = true;
                            // MonoGame schläft ohne Fokus sonst 20 ms je Durchlauf - das drückte auf 20 Bilder/s
                            InactiveSleepTime = TimeSpan.Zero;
                            System.Diagnostics.Debug.WriteLine($"[AI-API] Aktiv: {_aiApi.Prefix}");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"[AI-API] Start fehlgeschlagen: {ex.Message}");
                            GameLog.Error(ex, "AI-API-Start");
                            _aiApi.Dispose();
                            _aiApi = null;
                        }
                        break;
                    }
                }

                if (_aiApi == null)
                    Console.WriteLine("[AI-API] Keine RTS-Screen gefunden — starte erneut mit --rts --api, damit der Server anbindet.");
            }
        }

        /// <summary>
        /// Loads game content, such as textures and particle systems.
        /// </summary>
        protected override void LoadContent()
        {
            base.LoadContent();

            // Load a texture for particles and initialize the particle manager.
            particleTexture = Content.Load<Texture2D>("Sprites/blank");
            particleManager = new ParticleManager(particleTexture, new Vector2(400, 200));

            // Share the particle manager as a service.
            Services.AddService(typeof(ParticleManager), particleManager);
        }

        /// <summary>
        /// Unbehandelte Ausnahme eines Threads: mit Stacktrace in die
        /// Logdatei; danach beendet sich das Spiel wie üblich.
        /// </summary>
        private void OnUnhandledException(object sender, UnhandledExceptionEventArgs e)
        {
            if (e.ExceptionObject is Exception ex)
            {
                GameLog.Error(ex, e.IsTerminating
                    ? "Unbehandelte Ausnahme (Prozess beendet sich)"
                    : "Unbehandelte Ausnahme");
            }
            else
            {
                GameLog.Error(e.ExceptionObject?.ToString()
                    ?? "(Fehlerobjekt ohne Typ Exception)");
            }
        }

        /// <summary>
        /// Unbeachtete Task-Ausnahme: loggen und als beobachtet markieren,
        /// damit der Prozess nicht ungewollt am Finalizer-Thread stirbt.
        /// </summary>
        private void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            e.SetObserved();
            GameLog.Error(e.Exception, "Unbeachtete Task-Ausnahme");
        }
    }
}
