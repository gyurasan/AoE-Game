using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Diagnostics;
using AoE.Core.Economy;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Media;

namespace AgeOfEvolutions.Core.Audio;

/// <summary>
/// Spielmusik je Karte und Zeitalter (docs/Musikliste.md): das Standardstück der
/// aktuellen Zeitalter für die gewählte Karte, das Angriffsstück der Karte, solange
/// der Spieler getroffen wird (derselbe Auslöser wie der rote Kreis auf der
/// Minikarte), und die Einspieler zum Spielende. Die Stücke liegen frei verfügbar
/// in <c>Content/Sounds</c> (Quellen und Lizenz in docs/Musikliste.md, Abschnitt
/// „Quellen“); das Haupt-Thema bleibt dem Menü vorbehalten (MenuMusic).
/// </summary>
/// <remarks>
/// Wie MenuMusic läuft alles über den <see cref="MediaPlayer"/> in Dauerschleife und
/// wirft nie: fehlt eine Datei oder das Audiogerät, bleibt es still, damit Menü und
/// Spiel nicht umfallen. Ein Stück wechselt, sobald das Zeitalter aufsteigt oder der
/// Angriff beginsst/endet; ein Einsatz (Sieg/Niederlage) unterbricht das Lied und
/// endet das Lied nicht mehr, bis Stop kommt.
/// </remarks>
public sealed class GameMusic
{
    /// <summary>
    /// Sekunden Ruhe nach dem letzten Treffer, nach denen die Angriffsmusik endet und
    /// zur Standardmusik zurückkehrt (docs/Musikliste.md: „etwa 20–30 s ohne Treffer“).
    /// </summary>
    public const double ATTACK_QUIET_SECONDS = 25.0;

    /// <summary>Einspieler „Spiel gewonnen“.</summary>
    public const string SIEG = "Sounds/Einspieler_Sieg";

    /// <summary>Einspieler „Spiel verloren“.</summary>
    public const string NIEDERLAGE = "Sounds/Einspieler_Niederlage";

    // Standardstücke je Karte und Zeitalter (docs/Musikliste.md, Abschnitt A):
    // Index 0 = Dunkle Zeit, 1 = Feudalzeit, 2 = Ritterzeit, 3 = Imperialzeit.
    private static readonly string[] Europa =
    {
        "Sounds/Europa_1_Dunkel", "Sounds/Europa_2_Feudal",
        "Sounds/Europa_3_Ritter", "Sounds/Europa_4_Imperial",
    };

    private static readonly string[] Aegypten =
    {
        "Sounds/Aegypten_1_Dunkel", "Sounds/Aegypten_2_Feudal",
        "Sounds/Aegypten_3_Ritter", "Sounds/Aegypten_4_Imperial",
    };

    private static readonly string[] Wiking =
    {
        "Sounds/Wiking_1_Dunkel", "Sounds/Wiking_2_Feudal",
        "Sounds/Wiking_3_Ritter", "Sounds/Wiking_4_Imperial",
    };

    // Angriffsstücke je Karte (docs/Musikliste.md, Abschnitt B):
    // Index 0 = Europa, 1 = Egypten, 2 = Wiking.
    private static readonly string[] Angriff =
    {
        "Sounds/Angriff_Europa", "Sounds/Angriff_Aegypten", "Sounds/Angriff_Wiking",
    };

    private ContentManager _content;
    private readonly Dictionary<string, Song> _songs = new();
    private string _asset;                 // zuletzt gespieltes oder versuchtes Asset
    private bool _playing;
    private float _volume = -1f;
    private bool _angriff;                 // läuft gerade die Angriffsmusik?
    private bool _einspieler;              // läuft gerade ein Einsatz (nicht wiederholend)?
    private double _letzterTreffer = -1;   // Spielzeit des letzten Treffers auf Spieler 0, -1 = keiner

    /// <summary>Läuft die Musik? (Start war erfolgreich, Stop noch nicht gerufen.)</summary>
    public bool Playing => _playing;

    /// <summary>Das zuletzt gestartete Asset, sonst null — für Log und Prüfung.</summary>
    public string Asset => _asset;

    /// <summary>
    /// Das Standardstück einer Karte und eines Zeitalters. VERTRAG: Europa → Europa-
    /// Stücke, Egypten → Aegypten-Stücke, Wiking → Wiking-Stücke; der Index ist
    /// <paramref name="age"/> auf 0..3 begrenzt.
    /// </summary>
    public static string StandardAsset(MapStyle style, Age age)
    {
        string[] karte = style switch
        {
            MapStyle.Europa => Europa,
            MapStyle.Egypten => Aegypten,
            MapStyle.Wiking => Wiking,
            _ => Europa,
        };
        return karte[Math.Clamp((int)age, 0, 3)];
    }

    /// <summary>Das Angriffsstück einer Karte.</summary>
    public static string AngriffsAsset(MapStyle style) => style switch
    {
        MapStyle.Europa => Angriff[0],
        MapStyle.Egypten => Angriff[1],
        MapStyle.Wiking => Angriff[2],
        _ => Angriff[0],
    };

    /// <summary>
    /// Lädt und spielt das Standardstück von <paramref name="style"/>/<paramref name="age"/>
    /// in Dauerschleife mit Lautstärke <paramref name="volume"/>. VERTRAG: ist _playing schon
    /// true, sofort return. Sonst Zustand zurücksetzen (kein Treffer, kein Angriff, kein
    /// Einsatz) und das Standardstück spielen. Die Methode wirft nie.
    /// </summary>
    public void Start(ContentManager content, float volume, MapStyle style, Age age)
    {
        if (_playing)
            return;
        _content = content;
        _letzterTreffer = -1;
        _angriff = false;
        _einspieler = false;
        Spielt(StandardAsset(style, age), volume, repeat: true);
    }

    /// <summary>
    /// Meldet einen Treffer auf Spieler 0 zur Spielzeit <paramref name="gameSeconds"/>.
    /// VERTRAG: _letzterTreffer = gameSeconds. Ob dadurch die Angriffsmusik startet,
    /// entscheidet <see cref="Update"/> im nächsten Bild. Die Methode wirft nie.
    /// </summary>
    public void NotifyHit(double gameSeconds)
    {
        _letzterTreffer = gameSeconds;
    }

    /// <summary>
    /// Bildaktualisierung: hält das passende Stück am Laufen. VERTRAG:
    /// - Läuft ein Einsatz (_einspieler), nur die Lautstärke setzen, nichts wechseln.
    /// - Sonst: trifft es einen Treffer weniger als <see cref="ATTACK_QUIET_SECONDS"/> her
    ///   zurück (<paramref name="gameSeconds"/> - _letzterTreffer &lt; Schwelle), dann das
    ///   Angriffsstück der Karte, einmalig wechseln; ist es ruhig, zur Standardmusik
    ///   zurück (einmalig wechseln).
    /// - Ohne Angriff: wechselt nur, wenn sich das Standardstück geändert hat
    ///   (Aufstieg ins nächste Zeitalter).
    /// - Zum Schluss die Lautstärke <paramref name="volume"/> setzen. Die Methode wirft nie.
    /// </summary>
    public void Update(double gameSeconds, MapStyle style, Age age, float volume)
    {
        // Angehalten (oder nie gestartet): beim Ausblenden nach dem Sieg ruft der Bildschirm noch einmal
        // Update - das Stück des Zeitalters spielte dann kurz neu an (Bugliste 2026-12-22, 4)
        if (_content == null)
            return;
        if (_einspieler)
        {
            SetVolume(volume);
            return;
        }

        bool unterAngriff = _letzterTreffer >= 0
                            && gameSeconds - _letzterTreffer < ATTACK_QUIET_SECONDS;

        if (unterAngriff)
        {
            if (!_angriff)
            {
                _angriff = true;
                Spielt(AngriffsAsset(style), volume, repeat: true);
            }
        }
        else if (_angriff)
        {
            _angriff = false;
            Spielt(StandardAsset(style, age), volume, repeat: true);
        }
        else
        {
            string wanted = StandardAsset(style, age);
            if (_asset != wanted)
                Spielt(wanted, volume, repeat: true);
        }

        SetVolume(volume);
    }

    /// <summary>
    /// Spielt einen Einsatz (Sieg/Niederlage) einmalig; er unterbricht das laufende Lied.
    /// VERTRAG: _einspieler = true, _angriff = false, das Asset ohne Wiederholung spielen.
    /// Fehlt die Datei, bleibt es still. Die Methode wirft nie.
    /// </summary>
    public void PlayEinspieler(string asset, float volume)
    {
        _einspieler = true;
        _angriff = false;
        Spielt(asset, volume, repeat: false);
    }

    /// <summary>
    /// Neue Lautstärke. VERTRAG: return, wenn !_playing oder volume == _volume. Sonst
    /// try { MediaPlayer.Volume = volume; _volume = volume; } catch (Exception) { }.
    /// Die Methode wirft nie.
    /// </summary>
    public void SetVolume(float volume)
    {
        if (!_playing || volume == _volume)
            return;
        try
        {
            MediaPlayer.Volume = volume;
            _volume = volume;
        }
        catch (Exception)
        {
        }
    }

    /// <summary>
    /// Hält die Musik an; danach darf der ContentManager die Lieder entladen. VERTRAG:
    /// return, wenn !_playing. Sonst alles zurücksetzen und MediaPlayer.Stop. Die
    /// Methode wirft nie.
    /// </summary>
    public void Stop()
    {
        _content = null;   // ab jetzt wechselt Update kein Stück mehr
        if (!_playing)
            return;
        _playing = false;
        _volume = -1f;
        _asset = null;
        _angriff = false;
        _einspieler = false;
        _letzterTreffer = -1;
        try
        {
            MediaPlayer.Stop();
        }
        catch (Exception)
        {
        }
        GameLog.Info("Spielmusik angehalten");
    }

    /// <summary>
    /// Lädt <paramref name="asset"/> (once) und spielt es mit Lautstärke <paramref name="volume"/>;
    /// <paramref name="repeat"/> schaltet die Dauerschleife. VERTRAG: try-Block; im Fehler
    /// (fehlende Datei, kein Audiogerät) _playing = false und eine Warnung, aber nie werfen.
    /// </summary>
    private void Spielt(string asset, float volume, bool repeat)
    {
        try
        {
            if (!_songs.TryGetValue(asset, out Song song))
            {
                song = _content.Load<Song>(asset);
                _songs[asset] = song;
            }
            MediaPlayer.IsRepeating = repeat;
            MediaPlayer.Volume = volume;
            MediaPlayer.Play(song);
            _asset = asset;
            _volume = volume;
            _playing = true;
            GameLog.Info($"Spielmusik: {asset} läuft ({(int)song.Duration.TotalSeconds} s)");
        }
        catch (Exception e)
        {
            // Fehlende Datei oder kein Audiogerät: still bleiben, aber merken, damit
            // nicht in jedem Bild erneut geladen und geloggt wird.
            _playing = false;
            _asset = asset;
            GameLog.Warn($"Spielmusik: {asset} nicht abspielbar - {e.Message}");
        }
    }
}