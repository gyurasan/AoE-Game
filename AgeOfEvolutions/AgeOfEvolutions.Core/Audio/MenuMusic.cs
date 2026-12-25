using System;
using AgeOfEvolutions.Core.Diagnostics;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Media;

namespace AgeOfEvolutions.Core.Audio;

/// <summary>
/// Hintergrundmusik der Menüs außerhalb des Spiels (Nutzer 2026-11-27: „sollte im Menü als
/// hintergrund musik verwendet werden“): das Haupt-Thema <see cref="ASSET"/> in Dauerschleife
/// über den MediaPlayer. Quelle ist tools/klang/Age of Evolutions - Main Theme.mp3; im Content
/// liegt nur die Tonspur, ohne Titelbild und Liedtext:
/// <code>
/// ffmpeg -i "tools/klang/Age of Evolutions - Main Theme.mp3" -map 0:a -c:a copy -map_metadata -1
///        AgeOfEvolutions/AgeOfEvolutions.Core/Content/Sounds/MainTheme.mp3
/// </code>
/// Der BackgroundScreen - er liegt unter Hauptmenü, „Einstellungen“ und „Spiel laden“ und geht
/// erst mit dem Spielstart - startet sie, blendet sie mit seiner Übergangsblende ein und aus und
/// hält sie beim Entladen an. Im Spiel startet der RTSGameplayScreen dasselbe Lied mit einer
/// eigenen Instanz neu, leiser (<see cref="GameVolume"/>; Nutzer 2026-12-13: „solange die andere
/// Musik nicht vertig ist“). Beide wechseln nie gleichzeitig: der eine Bildschirm ist entladen,
/// bevor der andere lädt. Fehlt die Datei oder das Audiogerät, bleibt es still - die Musik darf
/// Menü und Spiel nicht umbringen.
/// </summary>
public sealed class MenuMusic
{
    /// <summary>Das Lied im Content (Content/Sounds/MainTheme.mp3, SongProcessor).</summary>
    public const string ASSET = "Sounds/MainTheme";

    /// <summary>
    /// Pegel der Menümusik. Das Stück ist laut gemastert (im Mittel −17,5 dB, Spitzen −2,3 dB)
    /// und soll unter dem Klick der Menüeinträge bleiben. Seit 2026-12-16 fest (Nutzer: die
    /// Einstellung heißt „FX Lautstärke“ und gilt nur für die Geräusche, „Musik im Spiel“ hat ihre
    /// eigene): 0,36 ist der Pegel, den die Musik vorher bei der Standardeinstellung hatte
    /// (60 % von 0,6) - mit den Standardwerten klingt alles wie bisher.
    /// </summary>
    public const float LEVEL = 0.36f;

    private Song _song;
    private bool _playing;
    // Zuletzt an den MediaPlayer gegebene Lautstärke; -1 = keine
    private float _volume = -1f;

    /// <summary>Läuft die Musik? (Start war erfolgreich, Stop noch nicht gerufen.)</summary>
    public bool Playing => _playing;

    /// <summary>
    /// Lautstärke der Menümusik für den MediaPlayer. <paramref name="fade"/> ist die
    /// TransitionAlpha des BackgroundScreen (0 unsichtbar, 1 ganz da). Die „FX Lautstärke“
    /// spielt keine Rolle - sie gilt nur für die Geräusche.
    /// VERTRAG: return LEVEL * Math.Clamp(fade, 0f, 1f);
    /// </summary>
    public static float Volume(float fade)
    {
        return LEVEL * Math.Clamp(fade, 0f, 1f);
    }

    /// <summary>
    /// Lautstärke der Musik im Spiel: die der Menümusik (<see cref="Volume"/>) mal
    /// <paramref name="musicPercent"/> (Option „Musik im Spiel“, Standard 50, auf 0 bis 100
    /// begrenzt) - allein diese Einstellung, nicht die „FX Lautstärke“.
    /// </summary>
    public static float GameVolume(int musicPercent, float fade)
    {
        return Volume(fade) * Math.Clamp(musicPercent, 0, 100) / 100f;
    }

    /// <summary>
    /// Lädt das Lied und spielt es in Dauerschleife mit der Lautstärke <paramref name="volume"/>.
    /// VERTRAG: ist _playing schon true, sofort return. Sonst in einem try-Block der Reihe nach:
    /// _song ??= content.Load&lt;Song&gt;(ASSET); MediaPlayer.IsRepeating = true;
    /// MediaPlayer.Volume = volume; MediaPlayer.Play(_song); _volume = volume; _playing = true;
    /// GameLog.Info($"Menümusik: {ASSET} läuft ({(int)_song.Duration.TotalSeconds} s)");
    /// im catch (Exception e): _playing = false;
    /// GameLog.Warn($"Menümusik: {ASSET} nicht abspielbar - {e.Message}");
    /// Die Methode wirft nie.
    /// </summary>
    public void Start(ContentManager content, float volume)
    {
        if (_playing)
            return;
        try
        {
            _song ??= content.Load<Song>(ASSET);
            MediaPlayer.IsRepeating = true;
            MediaPlayer.Volume = volume;
            MediaPlayer.Play(_song);
            _volume = volume;
            _playing = true;
            GameLog.Info($"Menümusik: {ASSET} läuft ({(int)_song.Duration.TotalSeconds} s)");
        }
        catch (Exception e)
        {
            _playing = false;
            GameLog.Warn($"Menümusik: {ASSET} nicht abspielbar - {e.Message}");
        }
    }

    /// <summary>
    /// Neue Lautstärke; der BackgroundScreen ruft das in jedem Bild.
    /// VERTRAG: return, wenn !_playing oder volume == _volume (der MediaPlayer bekommt nur
    /// Änderungen). Sonst try { MediaPlayer.Volume = volume; _volume = volume; } catch (Exception) { }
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
    /// Hält die Musik an; danach darf der ContentManager das Lied entladen.
    /// VERTRAG: return, wenn !_playing. Sonst _playing = false; _volume = -1f;
    /// try { MediaPlayer.Stop(); } catch (Exception) { } und danach GameLog.Info("Menümusik angehalten");
    /// Die Methode wirft nie.
    /// </summary>
    public void Stop()
    {
        if (!_playing)
            return;
        _playing = false;
        _volume = -1f;
        try
        {
            MediaPlayer.Stop();
        }
        catch (Exception)
        {
        }
        GameLog.Info("Menümusik angehalten");
    }
}
