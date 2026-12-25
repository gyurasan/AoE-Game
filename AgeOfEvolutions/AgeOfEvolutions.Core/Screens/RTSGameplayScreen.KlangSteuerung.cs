using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Audio;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Geräusche der Spielwelt (tools/klang): Werkzeugschläge, Hiebe, Schüsse, Tod und
    // Einsturz. Man hört, was im Bild und knapp daneben geschieht, und nur, was Spieler 0
    // gerade sieht - im Nebel bleibt es still.
    private SoundBoard _sounds;

    // Jedes Geräusch, das EmitSound auslöst, mit Ort - nur tools/spielablauf setzt die
    // Liste, im Spiel bleibt sie null
    internal List<(string Name, Vector2 Position)> SoundLog = null;

    // Außerhalb des Bildausschnitts klingt ein Geräusch über so viele Kacheln aus
    private const float SOUND_FADE_TILES = 8f;

    // Wie weit ein Geräusch am Bildrand zur Seite rückt (1 = ganz auf einen Lautsprecher)
    private const float SOUND_PAN_WIDTH = 0.7f;

    // Die Welt klingt nach dem Zoom (Nutzer 2026-12-06): ganz hineingezoomt so laut wie
    // bisher, ganz herausgezoomt nur noch dieser Anteil (erst 10 %, dann „5% statt 10% wären
    // besser“) - dazwischen je Mausrad-Rastung gleich viel lauter (ZoomLoudness)
    private const float SOUND_ZOOM_FAR = 0.05f;

    // Musik im Spiel in Prozent der Menümusik (Einstellung „Musik im Spiel“, Standard 50)
    private int _musicPercent = 50;

    // --- Musik im Spiel ---------------------------------------------------------
    // Nutzer 2026-12-13: „Ich würde gerne die Menü Musik (solange die andere Musik nicht
    // vertig ist) auch im Spiel laufen lassen. Aber per default mit 50% der Menü Lautstärke.“
    // Seitdem die eigene Spielmusik je Karte und Zeitalter (docs/Musikliste.md): GameMusic
    // spielt das Standardstück der laufenden Zeit, solange man getroffen wird das
    // Angriffsstück der Karte, und zum Spielende den Sieg-/Niederlage-Einspieler. Das
    // Haupt-Thema bleibt dem Menü vorbehalten (MenuMusic).

    /// <summary>Sekunden, in denen die Musik nach dem Laden einblendet.</summary>
    internal const float MUSIC_FADE_IN_SECONDS = 3f;

    private float _musicFade;

    /// <summary>
    /// Aktuelle Spielmusik-Lautstärke: die der Menümusik mal „Musik im Spiel“
    /// (MenuMusic.GameVolume) mal der Einblend-Transition - die „FX Lautstärke“ zählt hier
    /// nicht (Nutzer 2026-12-16). UpdateMusic und der End-Einspieler (CheckDefeat) teilen sich sie.
    /// </summary>
    private float GameMusicVolume()
    {
        return MenuMusic.GameVolume(_musicPercent, _musicFade * TransitionAlpha);
    }

    /// <summary>
    /// Blendet die Musik nach dem Laden über <see cref="MUSIC_FADE_IN_SECONDS"/> ein und
    /// beim Verlassen des Spiels mit dem Bildschirm (TransitionAlpha) aus; GameMusic.Update
    /// wählt nebenbei das Stück: Standard je Karte und Zeitalter, Angriff unter Beschuss.
    /// </summary>
    private void UpdateMusic(float dt)
    {
        _musicFade = Math.Min(1f, _musicFade + Math.Max(0f, dt) / MUSIC_FADE_IN_SECONDS);
        _music.Update(_gameSeconds, _mapStyle, player1.Ages.Current, GameMusicVolume());
    }

    /// <summary>
    /// Lautstärken aus den Einstellungen (Nutzer 2026-12-16: „Die Sound (nicht die Musik) lässt sich
    /// zwar im Menü umstellen, hat aber scheinbar keine Wirkung“ - das Spiel las sie nur beim Laden;
    /// dann: „Musik im Spiel hat eine eigene Einstellung … umbenennen in FX Lautstärke“).
    /// VERTRAG: _soundVolume = SoundVolume („FX Lautstärke“, auf 0 bis 100 begrenzt) / 100;
    /// _musicPercent = MusicVolume („Musik im Spiel“, 0 bis 100); ist _sounds geladen,
    /// _sounds.MasterVolume = _soundVolume - das Maximum aller Geräusche, auch der Angriffswarnung;
    /// die Musik (GameMusicVolume) liest allein _musicPercent.
    /// </summary>
    internal void ApplyVolumeSettings(AgeOfEvolutions.Core.Settings.AgeOfEvolutionsSettings s)
    {
        _soundVolume = Math.Clamp(s.SoundVolume, 0, 100) / 100f;
        _musicPercent = Math.Clamp(s.MusicVolume, 0, 100);
        if (_sounds != null)
            _sounds.MasterVolume = _soundVolume;
    }

    /// <summary>Update: die Lautstärken der gemerkten Einstellungen übernehmen (ohne Dienst nichts).</summary>
    private void FollowVolumeSettings()
    {
        if (_settingsManager?.Settings is { } s)
            ApplyVolumeSettings(s);
    }

    /// <summary>
    /// Die Spielregeln melden ein Geräusch der Spielwelt an <paramref name="worldPos"/>
    /// (Weltpixel); hörbar macht es <see cref="PlaySound"/>, sobald der Bildschirm die
    /// Ereignisse darstellt.
    /// </summary>
    internal void EmitSound(string name, Vector2 worldPos)
        => Emit(new Simulation.SimEvent.Sound(name, worldPos));

    /// <summary>
    /// Ein Geräusch der Spielwelt an <paramref name="worldPos"/> (Weltpixel) hörbar machen.
    /// VERTRAG: zuerst SoundLog?.Add((name, worldPos)) - immer, auch ohne Ton. Dann nur,
    /// wenn _sounds nicht null ist und Spieler 0 die Kachel unter worldPos gerade sieht
    /// (WorldToGrid, dann tileMap.IsTileVisible(x, y, 0)): Lautstärke und Lage aus SoundMix
    /// mit dem Bildausschnitt ScreenToWorld(Vector2.Zero) bis
    /// ScreenToWorld(new Vector2(screenBounds.Width, screenBounds.Height)) und der
    /// Ausklingstrecke SOUND_FADE_TILES * tileMap.TileSize, die Lautstärke dann mal
    /// ZoomLoudness(cameraZoom, MinZoom, MaxZoom); ist sie größer 0,
    /// _sounds.Play(name, Lautstärke, Lage, _gameSeconds).
    /// </summary>
    internal void PlaySound(string name, Vector2 worldPos)
    {
        // Immer merken, auch ohne Ton - tools/spielablauf prüft die Liste
        SoundLog?.Add((name, worldPos));

        // Nur, wenn das SoundBoard geladen ist und Spieler 0 die Kachel gerade sieht
        if (_sounds == null)
            return;
        var grid = WorldToGrid(worldPos);
        if (!tileMap.IsTileVisible((int)grid.X, (int)grid.Y, 0))
            return;

        // Bildausschnitt in Weltkoordinaten und Ausklingstrecke in Weltpixeln
        var viewMin = ScreenToWorld(Vector2.Zero);
        var viewMax = ScreenToWorld(new Vector2(screenBounds.Width, screenBounds.Height));
        float fade = SOUND_FADE_TILES * tileMap.TileSize;
        var (volume, pan) = SoundMix(worldPos, viewMin, viewMax, fade);
        // Herausgezoomt leiser: ganz nah voll, ganz fern SOUND_ZOOM_FAR
        volume *= ZoomLoudness(cameraZoom, MinZoom, MaxZoom);
        if (volume > 0f)
            _sounds.Play(name, volume, pan, _gameSeconds);
    }

    /// <summary>
    /// Lautstärkefaktor der Weltgeräusche nach dem Zoom: ganz hineingezoomt voll, ganz
    /// herausgezoomt <see cref="SOUND_ZOOM_FAR"/>. Der Zoom wächst je Mausrad-Rastung um einen
    /// festen Faktor (ZOOM_STEP), darum zählt der Logarithmus - jede Rastung macht gleich viel
    /// lauter bzw. leiser.
    /// VERTRAG: ist maxZoom nicht größer als minZoom, 1. Sonst t = 0, wenn zoom &lt;= minZoom;
    /// t = 1, wenn zoom &gt;= maxZoom; dazwischen t = ln(zoom / minZoom) / ln(maxZoom / minZoom).
    /// Rückgabe SOUND_ZOOM_FAR + (1 - SOUND_ZOOM_FAR) * t.
    /// </summary>
    internal static float ZoomLoudness(float zoom, float minZoom, float maxZoom)
    {
        if (maxZoom <= minZoom)
            return 1f;
        float t;
        if (zoom <= minZoom)
            t = 0f;
        else if (zoom >= maxZoom)
            t = 1f;
        else
            t = MathF.Log(zoom / minZoom) / MathF.Log(maxZoom / minZoom);
        return SOUND_ZOOM_FAR + (1f - SOUND_ZOOM_FAR) * t;
    }

    /// <summary>
    /// Wie laut und von wo man ein Geräusch an <paramref name="worldPos"/> hört, wenn der
    /// Bildausschnitt die Welt von <paramref name="viewMin"/> (oben links) bis
    /// <paramref name="viewMax"/> (unten rechts) zeigt.
    /// VERTRAG: d = Abstand von worldPos zum Rechteck viewMin bis viewMax (0, wenn worldPos
    /// darin liegt; sonst der Abstand zum nächsten Punkt des Rechtecks). Volume = 1 - d / fade,
    /// auf 0 bis 1 begrenzt. Pan = (worldPos.X - Mitte des Rechtecks in X) / (halbe Breite
    /// des Rechtecks), auf -1 bis 1 begrenzt, mal SOUND_PAN_WIDTH; ist die Breite nicht
    /// größer 0, ist Pan 0.
    /// </summary>
    internal static (float Volume, float Pan) SoundMix(Vector2 worldPos, Vector2 viewMin, Vector2 viewMax, float fade)
    {
        // Echter Abstand zum Rechteck, auch schräg vor einer Ecke
        float dx = Math.Max(0f, Math.Max(viewMin.X - worldPos.X, worldPos.X - viewMax.X));
        float dy = Math.Max(0f, Math.Max(viewMin.Y - worldPos.Y, worldPos.Y - viewMax.Y));
        float d = MathF.Sqrt(dx * dx + dy * dy);

        // Lautstärke: 1 im Bild, auf 0 nach fade Weltpixeln
        float volume = Math.Clamp(1f - d / fade, 0f, 1f);

        // Lage: Mitte des Bilds 0, Ränder -1 bis 1, auf SOUND_PAN_WIDTH begrenzt
        float width = viewMax.X - viewMin.X;
        float pan = width > 0f
            ? Math.Clamp((worldPos.X - (viewMin.X + viewMax.X) / 2f) / (width / 2f), -1f, 1f) * SOUND_PAN_WIDTH
            : 0f;
        return (volume, pan);
    }
}
