using System;
using System.IO;
using AgeOfEvolutions.Core.Audio;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Menümusik (Nutzer 2026-11-27): Lautstärke aus Option „Lautstärke“ und Übergangsblende des
/// BackgroundScreen, und ohne Datei oder Audiogerät bleibt es still, statt das Menü zu stürzen.
/// Ob das Lied im echten Spiel läuft und mit dem Spielstart aufhört, prüft
/// tools/ollama-agent/checks/mm_menumusik.py beim Start der Exe.
/// </summary>
public class MenuMusicTests
{
    // Seit 2026-12-16 fest: die „FX Lautstärke“ gilt nur für Geräusche (Nutzer: „Musik im Spiel hat
    // eine eigene Einstellung … umbenennen in FX Lautstärke“)
    [Theory]
    [InlineData(1f, MenuMusic.LEVEL)]
    [InlineData(0.5f, 0.5f * MenuMusic.LEVEL)]
    [InlineData(0f, 0f)]
    // Außerhalb des Bereichs wird begrenzt, nicht hochgerechnet
    [InlineData(1.5f, MenuMusic.LEVEL)]
    [InlineData(-0.5f, 0f)]
    public void Volume_Ist_Pegel_Mal_Blende(float fade, float expected)
    {
        Assert.Equal(expected, MenuMusic.Volume(fade), 5);
    }

    [Fact]
    public void Pegel_wie_vorher_bei_der_Standardeinstellung()
    {
        // vorher: 60 % „Lautstärke“ mal 0,6
        Assert.Equal(0.36f, MenuMusic.LEVEL, 5);
    }

    // Musik im Spiel (Nutzer 2026-12-13): Menümusik mal „Musik im Spiel“, Standard 50 %
    [Theory]
    [InlineData(50, 1f, 0.5f * MenuMusic.LEVEL)]
    [InlineData(100, 1f, MenuMusic.LEVEL)]
    [InlineData(0, 1f, 0f)]
    [InlineData(50, 0.5f, 0.25f * MenuMusic.LEVEL)]
    [InlineData(150, 1f, MenuMusic.LEVEL)]
    [InlineData(-10, 1f, 0f)]
    public void GameVolume_Ist_Menuemusik_Mal_Musik_Im_Spiel(int music, float fade, float expected)
    {
        Assert.Equal(expected, MenuMusic.GameVolume(music, fade), 5);
    }

    [Fact]
    public void Pegel_Bleibt_Unter_Voll()
    {
        Assert.InRange(MenuMusic.LEVEL, 0.1f, 0.9f);
    }

    [Fact]
    public void Start_Ohne_Datei_Bleibt_Still()
    {
        var music = new MenuMusic();
        var content = new ContentManager(new GameServiceContainer(),
            Path.Combine(Path.GetTempPath(), "aoe-ohne-content-" + Guid.NewGuid().ToString("N")));

        var fehler = Record.Exception(() => music.Start(content, 0.5f));

        Assert.Null(fehler);
        Assert.False(music.Playing);
    }

    [Fact]
    public void Lautstaerke_Und_Stop_Ohne_Start_Werfen_Nicht()
    {
        var music = new MenuMusic();

        Assert.Null(Record.Exception(() => music.SetVolume(0.3f)));
        Assert.Null(Record.Exception(() => music.Stop()));
        Assert.False(music.Playing);
    }

    [Fact]
    public void Stop_Nach_Gescheitertem_Start_Wirft_Nicht()
    {
        var music = new MenuMusic();
        var content = new ContentManager(new GameServiceContainer(), "gibt-es-nicht");
        music.Start(content, 0.5f);

        Assert.Null(Record.Exception(() => music.Stop()));
        Assert.False(music.Playing);
    }
}
