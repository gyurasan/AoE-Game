using System;
using System.Linq;
using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Screens;
using Xunit;
using DataPlayer = AgeOfEvolutions.Core.Data.Player;

namespace AoE.Tests;

/// <summary>Die Frage nach der Gegnerzahl beim Start, die Karte dazu und die Spielerfarben.</summary>
public class GegnerzahlTests
{
    private const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance | BindingFlags.Static;

    private static string[] Eintraege(MapSize karte, string maske = "NewGameScreen")
    {
        var frage = Activator.CreateInstance(typeof(RTSGameplayScreen).Assembly.GetType("AgeOfEvolutions.Screens." + maske)!, karte, MapStyle.Europa)!;
        var liste = (System.Collections.IEnumerable)typeof(MenuScreen).GetField("menuEntries", F)!.GetValue(frage)!;
        return liste.Cast<object>().Select(e => (string)e.GetType().GetProperty("Text")!.GetValue(e)!).ToArray();
    }

    [Fact]
    public void Neues_Spiel_fragt_zuerst_ob_offline_oder_online()
        => Assert.Equal(new[] { "Offline", "Online", "Zurück" }, Eintraege(MapSize.Standard, "GameModeScreen"));

    [Fact]
    public void Der_Start_fragt_nach_einem_bis_sieben_Gegnern()
    {
        Assert.Equal(new[] { "1 Gegner", "2 Gegner", "3 Gegner", "4 Gegner", "5 Gegner", "6 Gegner", "7 Gegner", "Zurück" },
                     Eintraege(MapSize.World));
        // Auf „Standard“ passen vier Spieler - für mehr nennt der Eintrag die größere Karte
        Assert.Equal(new[] { "3 Gegner", "4 Gegner - Karte: Kontinent", "7 Gegner - Karte: Kontinent" },
                     new[] { 2, 3, 6 }.Select(i => Eintraege(MapSize.Standard)[i]));
    }

    [Theory]
    [InlineData(MapSize.Standard, 4, MapSize.Standard)]
    [InlineData(MapSize.Standard, 5, MapSize.Continent)]
    [InlineData(MapSize.World, 8, MapSize.World)]
    public void Die_Karte_passt_zur_Spielerzahl(MapSize gewaehlt, int spieler, MapSize karte)
        => Assert.Equal(karte, MapSizes.ForPlayers(gewaehlt, spieler));

    [Theory]
    [InlineData(MapSize.Standard, 2, 2)]
    [InlineData(MapSize.Standard, 8, 4)]
    [InlineData(MapSize.Continent, 8, 8)]
    public void Das_Spiel_nimmt_die_gewaehlte_Zahl(MapSize karte, int gewuenscht, int erwartet)
        => Assert.Equal(erwartet, typeof(RTSGameplayScreen).GetField("_playerCount", F)!
            .GetValue(new RTSGameplayScreen(karte, MapStyle.Europa, gewuenscht)));

    [Fact]
    public void Ohne_Wahl_gibt_es_einen_Gegner()
        => Assert.Equal(1, new AgeOfEvolutionsSettings().Opponents);

    [Fact]
    public void Jeder_Spieler_hat_seine_eigene_Farbe()
    {
        var alle = Enumerable.Range(0, DataPlayer.MAX_PLAYERS).ToList();
        Assert.Equal(8, alle.Select(PlayerColours.Name).Distinct().Count());
        Assert.Equal(8, alle.Select(PlayerColours.Of).Distinct().Count());
        Assert.Equal(6, alle.Skip(PlayerColours.FIRST_RECOLOURED).Select(PlayerColours.Recolour).Distinct().Count());
    }
}
