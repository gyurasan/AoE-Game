using System;
using System.IO;
using System.Linq;
using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Xunit;
using DataPlayer = AgeOfEvolutions.Core.Data.Player;

namespace AoE.Tests;

/// <summary>Mehr als zwei Spieler: Spielstand, Bevölkerung, Aufstieg, Treffer und Sicht je Spieler.</summary>
public class MehrSpielerTests
{
    private const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    private static readonly (int X, int Y)[] Ecken = { (3, 3), (40, 40), (40, 3), (3, 40) };

    private static DataPlayer[] Spieler(int anzahl)
        => Enumerable.Range(0, anzahl).Select(i => new DataPlayer(i, "Spieler " + i, i % 2 == 0 ? "Briten" : "Azteken")).ToArray();

    /// <summary>Eine leere Karte mit einem Stadtzentrum und einem Dorfbewohner je Spieler.</summary>
    private static TileMap Karte(int anzahl)
    {
        var map = new TileMap(48, 48, 32, MapSettings.Default, MapStyle.Europa);
        map.Units.Clear();
        foreach (var b in map.Buildings.ToList())
            map.RemoveBuilding(b);
        for (int i = 0; i < anzahl; i++)
        {
            map.AddBuilding(Ecken[i].X, Ecken[i].Y, "Stadtzentrum", i);
            map.AddUnit(UnitType.Villager, Ecken[i].X + 4, Ecken[i].Y + 1, i);
        }
        return map;
    }

    private static RTSGameplayScreen Bildschirm(TileMap map, DataPlayer[] spieler)
    {
        var screen = new RTSGameplayScreen();
        foreach (var (name, wert) in new (string, object)[]
                 { ("tileMap", map), ("players", spieler), ("units", map.Units), ("gatherWorld", new TileMapGatherWorld(map)) })
            typeof(RTSGameplayScreen).GetField(name, F)!.SetValue(screen, wert);
        return screen;
    }

    private static object? Rufe(RTSGameplayScreen screen, string name, params object[] args)
        => typeof(RTSGameplayScreen).GetMethods(F).First(m => m.Name == name && m.GetParameters().Length == args.Length)
            .Invoke(screen, args);

    [Fact]
    public void Spielstand_mit_vier_Spielern_ergibt_nach_dem_Laden_denselben_Stand()
    {
        var map = Karte(4);
        var spieler = Spieler(4);
        spieler[2].Resources.Add(AoE.Core.Entities.Resource.Gold, 321);
        spieler[3].Techs.Restore(spieler[3].Techs.ToState());
        for (int i = 0; i < 4; i++)
            map.UpdateFogOfWarForPlayer(i, map.Units);

        string json = SaveGameStore.Serialize(SaveGameMapper.Capture(map, spieler, MapSize.Test));
        var (geladen, neu) = SaveGameMapper.RestoreAll(SaveGameStore.Deserialize(json));

        Assert.Equal(new[] { 0, 1, 2, 3 }, neu.Select(p => p.Id));
        Assert.Equal(spieler[2].Resources[AoE.Core.Entities.Resource.Gold], neu[2].Resources[AoE.Core.Entities.Resource.Gold]);
        Assert.Equal(new[] { 0, 1, 2, 3 }, geladen.Buildings.Select(b => b.OwnerId));
        Assert.True(geladen.IsTileExplored(Ecken[3].X, Ecken[3].Y, 3), "Spieler 3 kennt seine Startzone nicht mehr");
        Assert.False(geladen.IsTileExplored(Ecken[3].X, Ecken[3].Y, 2), "Spieler 2 kennt die Startzone von Spieler 3");
        Assert.Equal(json, SaveGameStore.Serialize(SaveGameMapper.Capture(geladen, neu, MapSize.Test)));
    }

    [Fact]
    public void Spielstand_braucht_zwei_bis_acht_Spieler()
    {
        var map = Karte(1);
        Assert.Throws<InvalidDataException>(() => SaveGameMapper.RestoreAll(SaveGameMapper.Capture(map, Spieler(1), MapSize.Test)));
        Assert.Throws<InvalidDataException>(() => SaveGameMapper.RestoreAll(SaveGameMapper.Capture(map, Spieler(9), MapSize.Test)));
        Assert.Equal(8, SaveGameMapper.RestoreAll(SaveGameMapper.Capture(map, Spieler(8), MapSize.Test)).Players.Length);
    }

    [Fact]
    public void Bildschirm_speichert_und_laedt_alle_Spieler()
    {
        var map = Karte(3);
        map.StartSeasons(new AoE.Core.World.SeasonClock(1200f), 0);
        var stand = (SaveGame)Rufe(Bildschirm(map, Spieler(3)), "CaptureSave")!;
        Assert.Equal(3, stand.Players.Count);

        var neu = new RTSGameplayScreen();
        Rufe(neu, "RestoreWorld", stand);
        Assert.Equal(new[] { "Spieler 0", "Spieler 1", "Spieler 2" }, ((DataPlayer[])typeof(RTSGameplayScreen).GetField("players", F)!.GetValue(neu)!).Select(p => p.Name));
    }

    [Fact]
    public void Bevoelkerungsgrenze_gilt_fuer_jeden_Spieler()
    {
        var spieler = Spieler(4);
        Rufe(Bildschirm(Karte(4), spieler), "UpdatePopulationLimits");
        Assert.All(spieler, p => Assert.Equal(spieler[0].PopulationLimit, p.PopulationLimit));
        Assert.True(spieler[0].PopulationLimit > 0);
    }

    [Fact]
    public void Jeder_Spieler_steigt_fuer_sich_auf()
    {
        var spieler = Spieler(4);
        var screen = Bildschirm(Karte(4), spieler);
        foreach (var r in Enum.GetValues<AoE.Core.Entities.Resource>())
            spieler[3].Resources.Add(r, 5000);
        Assert.True(spieler[3].Ages.TryStart(spieler[3].Resources));
        for (int i = 0; i < 1000 && spieler[3].Ages.Current == Age.Dark; i++)
            Rufe(screen, "UpdateAges", 1f);
        Assert.Equal(Age.Feudal, spieler[3].Ages.Current);
        Assert.All(spieler.Take(3), p => Assert.Equal(Age.Dark, p.Ages.Current));
    }

    [Fact]
    public void Treffer_zaehlen_nur_fuer_den_Getroffenen()
    {
        var screen = Bildschirm(Karte(4), Spieler(4));
        typeof(RTSGameplayScreen).GetField("_gameSeconds", F)!.SetValue(screen, 42.0);
        Rufe(screen, "RegisterDamageTaken", 2, Vector2.Zero, false);
        Assert.Equal(42.0, Rufe(screen, "LastDamageReceivedAt", 2));
        Assert.All(new[] { 0, 1, 3 }, o => Assert.Equal(0.0, Rufe(screen, "LastDamageReceivedAt", o)));
    }

    private static void Stadtzentrum_weg(TileMap map, int owner)
        => map.RemoveBuilding(map.Buildings.First(b => b.OwnerId == owner));

    private static int? Sieger(RTSGameplayScreen screen)
        => (int?)typeof(RTSGameplayScreen).GetProperty("Winner", F)!.GetValue(screen);

    [Fact]
    public void Wer_verliert_scheidet_aus_und_der_Letzte_gewinnt()
    {
        var map = Karte(4);
        var spieler = Spieler(4);
        foreach (var u in map.Units) spieler[u.OwnerId].AddUnit(u);
        map.AddBuilding(25, 3, "Haus", 2);
        var screen = Bildschirm(map, spieler);
        for (int o = 0; o < 4; o++) screen.ActivateAi(new AoE.Core.Ai.EconomyAi(), o);

        Rufe(screen, "CheckDefeat");
        Assert.All(spieler, p => Assert.False(p.Defeated));

        Stadtzentrum_weg(map, 2);
        Rufe(screen, "CheckDefeat");
        Assert.Equal(new[] { false, false, true, false }, spieler.Select(p => p.Defeated));
        Assert.DoesNotContain(map.Units, u => u.OwnerId == 2);
        Assert.DoesNotContain(map.Buildings, b => b.OwnerId == 2);
        Assert.Equal(0, spieler[2].PopulationCount);
        Assert.Equal(new[] { 0, 1, 3 }, screen.Agents.Keys.OrderBy(o => o));
        Assert.Null(Sieger(screen));

        // Zwei auf einmal. Spielen nur Computer (--both), geht es auch ohne Spieler 0 bis zum Letzten weiter
        screen.BothSidesAi = true;
        Stadtzentrum_weg(map, 0);
        Stadtzentrum_weg(map, 1);
        Rufe(screen, "CheckDefeat");
        Assert.Equal(3, Sieger(screen));
        Assert.True(map.IsTileVisible(47, 24, 0));
        Assert.False(map.IsTileVisible(47, 24, 3));
    }

    [Fact]
    public void Verliert_der_Spieler_ist_das_Spiel_zu_Ende_ohne_Sieger()
    {
        var map = Karte(4);
        var spieler = Spieler(4);
        var screen = Bildschirm(map, spieler);
        bool Ende() => (bool)typeof(RTSGameplayScreen).GetProperty("GameOver", F)!.GetValue(screen)!;

        Stadtzentrum_weg(map, 1);
        Rufe(screen, "CheckDefeat");
        Assert.False(Ende());

        Stadtzentrum_weg(map, 0);
        Rufe(screen, "CheckDefeat");
        Assert.True(Ende());
        Assert.Null(Sieger(screen));
        Assert.Equal(new[] { true, true, false, false }, spieler.Select(p => p.Defeated));
        var bild = Rufe(screen, "EndScreen", (object?)null)!;
        Assert.False((bool)typeof(GameOverScreen).GetProperty("Victory", F)!.GetValue(bild)!);
    }

    [Fact]
    public void Im_Netzwerkspiel_spielen_die_uebrigen_Menschen_weiter()
    {
        var map = Karte(3);
        var spieler = Spieler(3);
        var screen = Bildschirm(map, spieler);
        screen.EndsWithViewer = false;

        Stadtzentrum_weg(map, 0);
        Rufe(screen, "CheckDefeat");
        Assert.True(spieler[0].Defeated);
        Assert.False((bool)typeof(RTSGameplayScreen).GetProperty("GameOver", F)!.GetValue(screen)!);

        Stadtzentrum_weg(map, 1);
        Rufe(screen, "CheckDefeat");
        Assert.Equal(2, Sieger(screen));
    }

    [Fact]
    public void Verlieren_alle_zugleich_gewinnt_der_Letzte_in_der_Reihe()
    {
        var map = Karte(3);
        var screen = Bildschirm(map, Spieler(3));
        screen.BothSidesAi = true;
        for (int o = 0; o < 3; o++) Stadtzentrum_weg(map, o);
        Rufe(screen, "CheckDefeat");
        Assert.Equal(2, Sieger(screen));
    }

    [Fact]
    public void Spielstand_merkt_sich_wer_ausgeschieden_ist()
    {
        var map = Karte(3);
        var spieler = Spieler(3);
        spieler[1].Defeated = true;
        string json = SaveGameStore.Serialize(SaveGameMapper.Capture(map, spieler, MapSize.Test));
        var (geladen, neu) = SaveGameMapper.RestoreAll(SaveGameStore.Deserialize(json));
        Assert.Equal(new[] { false, true, false }, neu.Select(p => p.Defeated));
        Assert.True(geladen.IsTileVisible(47, 24, 1));
        Assert.False(geladen.IsTileVisible(47, 24, 0));
    }

    [Fact]
    public void Die_KI_sieht_wem_ein_Gebaeude_gehoert()
    {
        var map = Karte(3);
        map.AddBuilding(10, 3, "Haus", 2);
        map.UpdateFogOfWarForPlayer(0, map.Units);
        var screen = Bildschirm(map, Spieler(3));
        var welt = new AgeOfEvolutions.Core.AI.AiBridge(screen) { Owner = 0 };
        Assert.Equal(new[] { 2 }, welt.VisibleEnemies().Where(e => e.IsBuilding).Select(e => e.Owner));
    }

    [Fact]
    public void Jeder_Spieler_kennt_die_Reliquien_in_seiner_Sicht()
    {
        var map = Karte(4);
        map.Relics.Add(new Relic { X = Ecken[3].X + 5, Y = Ecken[3].Y + 1 });
        for (int o = 0; o < 4; o++)
        {
            map.UpdateFogOfWarForPlayer(o, map.Units);
            map.UpdateKnownRelics(o);
        }
        Assert.Equal(new[] { 0, 0, 0, 1 }, Enumerable.Range(0, 4).Select(o => map.KnownRelics(o).Count()));
    }
}
