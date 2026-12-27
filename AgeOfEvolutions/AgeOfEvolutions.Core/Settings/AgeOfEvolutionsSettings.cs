using System.ComponentModel;
using System.Runtime.CompilerServices;
using AgeOfEvolutions.Core.Effects;

namespace AgeOfEvolutions.Core.Settings;

/// <summary>
/// Represents the game settings, including display, language, and particle effects.
/// This class implements <see cref="INotifyPropertyChanged"/> to notify subscribers
/// when a property value changes, enabling data binding and UI updates.
/// </summary>
/// <remarks>
/// Die Spiel-Optionen gelten für jedes neue Spiel (das Menü wird im
/// Hauptmenü gewählt, der Spielbildschirm übernimmt sie beim Bildaufbau).
/// Alle sind Ints — System.Text.Json serialisiert sie verlustfrei, und eine
/// alte settings.json ohne diese Felder liefert einfach die Werte hier als
/// Default. Felder, die es nicht mehr gibt (MeleeStopTiles, FormationSpacingTiles,
/// CameraPanSpeed bis 2026-12-13), überliest das Laden.
/// </remarks>
public class AgeOfEvolutionsSettings : INotifyPropertyChanged
{
    private bool fullScreen;
    private int language = 2; // Default to English for now
    private ParticleEffectType particleEffect;
    private int mapSize;
    private int mapSizeVersion;
    private int mapStyle;
    private int soundVolume = 60;
    private int musicVolume = 50;
    private int aiDifficulty = 1;
    private int startingCapital = 1;
    private int populationCap = 200;
    private int unitSpeed = 100;
    private int gatherSpeed = 100;
    private int productionSpeed = 100;
    private int seasonYearMinutes = 20;
    private int opponents = 1;

    private string playerName = "";
    private int uiLanguage = 0;

    /// <summary>
    /// Gets or sets whether the game is in full-screen mode.
    /// </summary>
    /// <value>
    /// <c>true</c> if the game is in full-screen mode; otherwise, <c>false</c>.
    /// </value>
    public bool FullScreen
    {
        get => fullScreen;
        set
        {
            if (fullScreen != value)
            {
                fullScreen = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Die im Hauptmenü gewählte Kartengröße (Bedeutung je <see cref="MapSizeVersion"/>):
    /// neu: 0 Standard (90×90), 1 Kontinent (128×128), 2 World (181×181).
    /// </summary>
    public int MapSize
    {
        get => mapSize;
        set
        {
            if (mapSize != value)
            {
                mapSize = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Bedeutung von <see cref="MapSize"/>: 0 = Datei von vor dem Größen-Umbau
    /// (2026-10-23; 0 Standard 64×64, 1 Groß 90×90, 2 Maximal 128×128),
    /// 1 = neu (0 Standard 90×90, 1 Kontinent 128×128, 2 World 181×181).
    /// Das Hauptmenü migriert alte Dateien genau einmal.
    /// </summary>
    public int MapSizeVersion
    {
        get => mapSizeVersion;
        set
        {
            if (mapSizeVersion != value)
            {
                mapSizeVersion = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Der im Hauptmenü gewählte Kartenstil (Bedeutung: 0 Europa, 1 Ägypten, 2 Wiking;
    /// <see cref="MapStyle"/>). Standard 0 = Europa; alte Einstellungsdateien ohne
    /// das Feld lesen als Europa ein.
    /// </summary>
    public int MapStyle
    {
        get => mapStyle;
        set
        {
            if (mapStyle != value)
            {
                mapStyle = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets the language setting for the game.
    /// </summary>
    /// <value>
    /// An integer representing the selected language. The value corresponds to a language
    /// option in the game's localization system.
    /// </value>
    public int Language
    {
        get => language;
        set
        {
            if (language != value)
            {
                language = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Gets or sets the type of particle effect used in the game.
    /// </summary>
    /// <value>
    /// A <see cref="ParticleEffectType"/> value representing the current particle effect.
    /// </value>
    public ParticleEffectType ParticleEffect
    {
        get => particleEffect;
        set
        {
            if (particleEffect != value)
            {
                particleEffect = value;
                OnPropertyChanged();
            }
        }
    }

    // Add more settings as needed

    // --- Die Spiel-Optionen ------------------------------------------------
    // Jede Option ist eine rohe Zahl in der Einheit der Klammer; die erlaubten
    // Wertschritte stehen in GameplayOptions (das Menü blätter sie durcheinander).
    // Alle Defaults sind EXAKT die bisher hartkodierten Werte im Code, damit ein
    // Spiel ohne Einstellungen sich genauso verhält wie vorher.

    /// <summary>
    /// „FX Lautstärke“ in Prozent (0–100): alle Geräusche - Welt, Menüklick, Angriffswarnung -,
    /// nicht die Musik (Nutzer 2026-12-16). Der Name SoundVolume bleibt, damit gespeicherte
    /// Einstellungen gelten.
    /// </summary>
    public int SoundVolume
    {
        get => soundVolume;
        set
        {
            if (soundVolume != value)
            {
                soundVolume = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Lautstärke der Musik im Spiel in Prozent der Menümusik (0–100; Standard 50, Nutzer
    /// 2026-12-13: „per default mit 50% der Menü Lautstärke“). Die Menümusik spielt fest
    /// (MenuMusic.LEVEL), die <see cref="SoundVolume"/> betrifft keine Musik.
    /// </summary>
    public int MusicVolume
    {
        get => musicVolume;
        set
        {
            if (musicVolume != value)
            {
                musicVolume = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Sprache der Oberfläche (Localization.UiLanguage): 0 Deutsch (Standard), 1 Englisch - im
    /// Hauptmenü umschaltbar. Nicht zu verwechseln mit <see cref="Language"/> aus der Vorlage.
    /// </summary>
    public int UiLanguage
    {
        get => uiLanguage;
        set
        {
            if (uiLanguage != value)
            {
                uiLanguage = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>KI-Schwierigkeit: 0 Defense, 1 Normal, 2 This is Sparta (ältere Dateien: 3 = Sparta).</summary>
    public int AiDifficulty
    {
        get => aiDifficulty;
        set
        {
            if (aiDifficulty != value)
            {
                aiDifficulty = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Startkapital: 0 Arm, 1 Normal, 2 Reich.</summary>
    public int StartingCapital
    {
        get => startingCapital;
        set
        {
            if (startingCapital != value)
            {
                startingCapital = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Bevölkerungs-Obergrenze (Plätze), als feste Zahl.</summary>
    public int PopulationCap
    {
        get => populationCap;
        set
        {
            if (populationCap != value)
            {
                populationCap = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Einheiten-Tempo in Prozent (100 = bisheriges Tempo).</summary>
    public int UnitSpeed
    {
        get => unitSpeed;
        set
        {
            if (unitSpeed != value)
            {
                unitSpeed = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Sammel-Tempo der Dorfbewohner in Prozent (100 = bisheriges Tempo).</summary>
    public int GatherSpeed
    {
        get => gatherSpeed;
        set
        {
            if (gatherSpeed != value)
            {
                gatherSpeed = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Produktions-Tempo (Bauen, Ausbilden, Forschen, Zeitalter) in Prozent
    /// (100 = bisheriges Tempo).
    /// </summary>
    public int ProductionSpeed
    {
        get => productionSpeed;
        set
        {
            if (productionSpeed != value)
            {
                productionSpeed = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Der Name, unter dem man online spielt. Leer: noch keiner gewählt.</summary>
    public string PlayerName
    {
        get => playerName;
        set
        {
            if (playerName != value)
            {
                playerName = value;
                OnPropertyChanged();
            }
        }
    }

    private string gateServer = "";

    /// <summary>Der Eingang im Internet, zu dem <see cref="GateTicket"/> gehört.</summary>
    public string GateServer
    {
        get => gateServer;
        set
        {
            if (gateServer != value)
            {
                gateServer = value;
                OnPropertyChanged();
            }
        }
    }

    private string gateTicket = "";

    /// <summary>Der Anmeldeschein statt eines Passworts; er gilt 30 Tage und lässt sich vom Admin entwerten.</summary>
    public string GateTicket
    {
        get => gateTicket;
        set
        {
            if (gateTicket != value)
            {
                gateTicket = value;
                OnPropertyChanged();
            }
        }
    }

    private string gateEmail = "", gateName = "";

    /// <summary>Womit man sich dort zuletzt angemeldet hat, damit man es nicht noch einmal tippt.</summary>
    public string GateEmail
    {
        get => gateEmail;
        set
        {
            if (gateEmail != value)
            {
                gateEmail = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Der eigene Name, wie ihn die anderen dort sehen.</summary>
    public string GateName
    {
        get => gateName;
        set
        {
            if (gateName != value)
            {
                gateName = value;
                OnPropertyChanged();
            }
        }
    }

    private string returnServer = "";

    /// <summary>Auf welchem Spielserver hinter dem Eingang <see cref="ReturnKey"/> gilt. Leer: im Heimnetz.</summary>
    public string ReturnServer
    {
        get => returnServer;
        set
        {
            if (returnServer != value)
            {
                returnServer = value;
                OnPropertyChanged();
            }
        }
    }

    private string returnKey = "";

    /// <summary>Schlüssel zum letzten Online-Spiel: Nach einem Absturz sitzt man beim Verbinden gleich wieder auf seinem Platz.</summary>
    public string ReturnKey
    {
        get => returnKey;
        set
        {
            if (returnKey != value)
            {
                returnKey = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>Gegner im letzten neuen Spiel (1 bis 7) - die Frage beim Start steht wieder auf dieser Zahl.</summary>
    public int Opponents
    {
        get => opponents;
        set
        {
            if (opponents != value)
            {
                opponents = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Jahreszeiten (JZ2): Länge eines Spieljahrs in Minuten, 0 = keine Jahreszeiten.
    /// Standard 20 (Frühling, Sommer, Herbst je 5:20 min, Winter 4 min; Nutzer 2026-12-13); ältere
    /// Einstellungen ohne den Eintrag bekommen diesen Standard.
    /// </summary>
    public int SeasonYearMinutes
    {
        get => seasonYearMinutes;
        set
        {
            if (seasonYearMinutes != value)
            {
                seasonYearMinutes = value;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>
    /// Event triggered when a property value changes.
    /// </summary>
    public event PropertyChangedEventHandler PropertyChanged;

    /// <summary>
    /// Raises the <see cref="PropertyChanged"/> event to notify subscribers that a property value has changed.
    /// </summary>
    /// <param name="propertyName">
    /// The name of the property that changed. If not provided, the name of the calling member is used.
    /// </param>
    protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
