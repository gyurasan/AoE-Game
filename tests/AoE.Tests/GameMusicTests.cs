using System;
using System.IO;
using AgeOfEvolutions.Core.Audio;
using AgeOfEvolutions.Core.Data;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Spielmusik je Karte und Zeitalter (docs/Musikliste.md): die Stückauswahl für die
/// drei Karten und vier Zeitalter plus die Angriffsstücke, und dass ohne Datei oder
/// Audiogerät alles still bleibt, statt das Spiel zu stürzen (wie MenuMusicTests).
/// Ob die Stücke im echten Spiel laufen und mit dem Aufstieg/Angriff wechseln, prüft
/// das Spiel selbst (Logzeile „Spielmusik: … läuft“).
/// </summary>
public class GameMusicTests
{
    // Standardstück je Karte und Zeitalter (docs/Musikliste.md, Abschnitt A)
    [Theory]
    [InlineData(MapStyle.Europa, Age.Dark, "Sounds/Europa_1_Dunkel")]
    [InlineData(MapStyle.Europa, Age.Feudal, "Sounds/Europa_2_Feudal")]
    [InlineData(MapStyle.Europa, Age.Castle, "Sounds/Europa_3_Ritter")]
    [InlineData(MapStyle.Europa, Age.Imperial, "Sounds/Europa_4_Imperial")]
    [InlineData(MapStyle.Egypten, Age.Dark, "Sounds/Aegypten_1_Dunkel")]
    [InlineData(MapStyle.Egypten, Age.Feudal, "Sounds/Aegypten_2_Feudal")]
    [InlineData(MapStyle.Egypten, Age.Castle, "Sounds/Aegypten_3_Ritter")]
    [InlineData(MapStyle.Egypten, Age.Imperial, "Sounds/Aegypten_4_Imperial")]
    [InlineData(MapStyle.Wiking, Age.Dark, "Sounds/Wiking_1_Dunkel")]
    [InlineData(MapStyle.Wiking, Age.Feudal, "Sounds/Wiking_2_Feudal")]
    [InlineData(MapStyle.Wiking, Age.Castle, "Sounds/Wiking_3_Ritter")]
    [InlineData(MapStyle.Wiking, Age.Imperial, "Sounds/Wiking_4_Imperial")]
    public void StandardAsset_Ist_Das_Stueck_Von_Karte_Und_Zeitalter(MapStyle style, Age age, string expected)
    {
        Assert.Equal(expected, GameMusic.StandardAsset(style, age));
    }

    // Angriffsstück je Karte (docs/Musikliste.md, Abschnitt B)
    [Theory]
    [InlineData(MapStyle.Europa, "Sounds/Angriff_Europa")]
    [InlineData(MapStyle.Egypten, "Sounds/Angriff_Aegypten")]
    [InlineData(MapStyle.Wiking, "Sounds/Angriff_Wiking")]
    public void AngriffsAsset_Ist_Das_Stueck_Von_Karte(MapStyle style, string expected)
    {
        Assert.Equal(expected, GameMusic.AngriffsAsset(style));
    }

    // Ein ContentManager auf einen Ordner, den es nicht gibt: jedes Laden scheitert
    private static ContentManager OhneContent() =>
        new ContentManager(new GameServiceContainer(),
            Path.Combine(Path.GetTempPath(), "aoe-ohne-musik-" + Guid.NewGuid().ToString("N")));

    [Fact]
    public void Start_Ohne_Datei_Bleibt_Still()
    {
        var music = new GameMusic();

        var fehler = Record.Exception(() => music.Start(OhneContent(), 0.5f, MapStyle.Europa, Age.Dark));

        Assert.Null(fehler);
        Assert.False(music.Playing);
    }

    [Fact]
    public void Update_Ohne_Start_Wirft_Nicht()
    {
        var music = new GameMusic();

        var fehler = Record.Exception(() => music.Update(0, MapStyle.Wiking, Age.Castle, 0.5f));

        Assert.Null(fehler);
        Assert.False(music.Playing);
    }

    [Fact]
    public void NotifyHit_Und_Einspieler_Ohne_Datei_Werfen_Nicht()
    {
        var music = new GameMusic();

        var fehler = Record.Exception(() =>
        {
            music.NotifyHit(3.0);
            music.PlayEinspieler(GameMusic.SIEG, 0.5f);
            music.PlayEinspieler(GameMusic.NIEDERLAGE, 0.5f);
        });

        Assert.Null(fehler);
    }

    [Fact]
    public void Lautstaerke_Und_Stop_Ohne_Start_Werfen_Nicht()
    {
        var music = new GameMusic();

        Assert.Null(Record.Exception(() => music.SetVolume(0.3f)));
        Assert.Null(Record.Exception(() => music.Stop()));
        Assert.False(music.Playing);
    }

    // Bugliste 2026-12-22, 4: beim Ausblenden nach dem Sieg lief Update noch einmal nach Stop
    // und startete das Stück des Zeitalters neu
    [Fact]
    public void Update_Nach_Stop_Waehlt_Kein_Stueck()
    {
        var music = new GameMusic();
        music.Start(OhneContent(), 0.5f, MapStyle.Egypten, Age.Feudal);
        music.Stop();

        music.Update(10, MapStyle.Egypten, Age.Imperial, 0.5f);

        Assert.NotEqual(GameMusic.StandardAsset(MapStyle.Egypten, Age.Imperial), music.Asset);
        Assert.False(music.Playing);
    }

    [Fact]
    public void Stop_Nach_Gescheitertem_Start_Wirft_Nicht()
    {
        var music = new GameMusic();
        music.Start(OhneContent(), 0.5f, MapStyle.Egypten, Age.Feudal);

        Assert.Null(Record.Exception(() => music.Stop()));
        Assert.False(music.Playing);
    }
}