using System.Collections.Generic;
using System.Linq;
using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using AoE.Tests.AI;
using Xunit;

namespace AoE.Tests;

/// <summary>Nutzer 2026-12-26: Überlegene Armeen standen still. Eine Übermacht zieht weiter, Normal vergisst den Gegner nicht.</summary>
public class UebermachtTests
{
    private const int GROSSE_WELLE = 26;

    private readonly FakeWorld _w = new();
    private readonly AiContext _ctx = new(1);
    private readonly ArmyCommander _army = new(AiProfile.Sparta);

    /// <summary>Ein Takt der Armeeführung; wer einen Laufbefehl bekam, steht danach dort.</summary>
    private void Takt(int zahl = 1)
    {
        for (; zahl > 0; zahl--)
        {
            int from = _w.Log.Count;
            _ctx.Time += 0.5;
            _army.Tick(_w, _w, _ctx);
            foreach (var teile in _w.Log.Skip(from).Where(l => l.StartsWith("move(")).Select(l => l[5..^1].Split(',')).ToList())
                Setze(int.Parse(teile[0]), int.Parse(teile[1]), int.Parse(teile[2]));
        }
    }

    private void Setze(int id, int x, int y, UnitStateKind state = UnitStateKind.Idle)
    {
        int k = _w.AllUnits.FindIndex(u => u.Id == id);
        var u = _w.AllUnits[k];
        _w.AllUnits[k] = new UnitSnapshot { Id = u.Id, Owner = u.Owner, Kind = u.Kind, State = state, X = x, Y = y, Health = 40, MaxHealth = 40 };
    }

    private void Marschiere(int soldaten)
    {
        _w.AddBuilding(BuildingType.TownCenter, 4, 4, complete: true);
        _w.AddEnemy(new EnemyInfo(56, 56, IsBuilding: true, Health: 500));
        for (int i = 0; i < soldaten; i++)
        {
            int id = _w.AddSoldier(8 + i % 5, 8 + i / 5, UnitKind.Militia);
            Setze(id, 8 + i % 5, 8 + i / 5);
        }
        for (int i = 0; i < 300 && _army.Anchor.X < 28; i++) Takt();
        Assert.Equal(ArmyPhase.March, _army.Phase);
    }

    private void Feinde(int zahl, int health = 40)
    {
        for (int i = 0; i < zahl; i++)
            _w.AddEnemy(new EnemyInfo(_army.Anchor.X + 5 + i % 4, _army.Anchor.Y - 2 + i / 4, IsBuilding: false, Health: health, Kind: UnitKind.Militia));
    }

    [Fact]
    public void Wenige_Feinde_halten_eine_grosse_Welle_nicht_auf()
    {
        Marschiere(GROSSE_WELLE);
        var vorher = _army.Anchor;
        Feinde(4);
        int from = _w.Log.Count;
        Takt(60);
        Assert.NotEqual(ArmyPhase.Engage, _army.Phase);
        Assert.True(_army.Anchor.X > vorher.X, $"die Welle blieb bei {_army.Anchor} stehen");
        Assert.Contains(_w.Log.Skip(from), l => l.StartsWith("attack("));   // einige stellen die Feinde
    }

    [Fact]
    public void Gegen_ein_ebenbuertiges_Heer_kaempft_die_ganze_Welle()
    {
        Marschiere(GROSSE_WELLE);
        Feinde(16);
        Takt();
        Assert.Equal(ArmyPhase.Engage, _army.Phase);
    }

    [Fact]
    public void Verluste_mit_Nachschub_beenden_die_Belagerung_einer_Uebermacht_nicht()
    {
        Marschiere(66);
        foreach (int id in _army.Wave.OrderBy(i => i).Skip(20).ToList()) Setze(id, 0, 0, UnitStateKind.Dead);
        Takt(4);
        Assert.NotEqual(ArmyPhase.Retreat, _army.Phase);
    }

    [Fact]
    public void Verluste_gegen_ein_starkes_Heer_fuehren_weiter_zum_Rueckzug()
    {
        Marschiere(66);
        foreach (int id in _army.Wave.OrderBy(i => i).Skip(20).ToList()) Setze(id, 0, 0, UnitStateKind.Dead);
        Feinde(20);
        Takt();
        Assert.Equal(ArmyPhase.Retreat, _army.Phase);
    }

    [Fact]
    public void Ein_Hindernis_haelt_den_Marsch_nicht_auf()
    {
        Marschiere(GROSSE_WELLE);
        // ein See quer vor der Welle, breiter als Schritt und Ausweichkacheln zusammen
        var a = _army.Anchor;
        for (int x = a.X + 1; x <= a.X + 12; x++)
            for (int y = a.Y - 12; y <= a.Y + 12; y++)
                if (_w.AllUnits.All(u => u.X != x || u.Y != y)) _w.BlockWalk(x, y);
        for (int i = 0; i < 200 && _army.Anchor.X <= a.X + 12; i++) Takt();
        Assert.True(_army.Anchor.X > a.X + 12 || _army.Phase == ArmyPhase.Siege, $"die Welle steht bei {_army.Anchor}, See ab {a}");
    }

    private static (FakeWorld W, List<int> Soldaten) NormalesDorf()
    {
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 3, 3, complete: true);
        return (w, Enumerable.Range(0, 6).Select(_ => w.AddSoldier(8, 8)).ToList());
    }

    [Fact]
    public void Normal_greift_an_was_es_frueher_gesehen_hat()
    {
        var (w, soldaten) = NormalesDorf();
        var ai = new EconomyAi(AiProfile.Standard);
        var ctx = new AiContext(1);
        w.AddEnemy(new EnemyInfo(30, 30, IsBuilding: true, Health: 550));
        ai.Tick(w, w, 0.5f, ctx);
        w.ClearEnemies();
        w.Log.Clear();
        for (int i = 0; i < 2 * AiProfile.Standard.RaidCooldownSeconds + 40; i++) ai.Tick(w, w, 0.5f, ctx);   // bis nach der Wellenpause
        Assert.Contains($"attack({soldaten[0]},30,30)", w.Log);
    }

    [Fact]
    public void Normal_vergisst_Zerstoertes_und_Ausgeschiedene()
    {
        var w = new FakeWorld();
        w.AddSoldier(30, 32);
        var m = new FoeMemory();
        m.Update(w, new[] { new EnemyInfo(30, 30, true, 100), new EnemyInfo(50, 50, true, 100, Owner: 2), new EnemyInfo(60, 60, true, 100, Owner: 3) });
        w.Defeated.Add(2);
        m.Update(w, new EnemyInfo[0]);
        Assert.Equal((60, 60), (m.Nearest(0, 0)!.Value.X, m.Nearest(0, 0)!.Value.Y));
    }

    [Theory]
    [InlineData(Age.Dark, 30)]
    [InlineData(Age.Feudal, 30)]
    [InlineData(Age.Castle, 34)]
    [InlineData(Age.Imperial, 34)]
    public void Normal_greift_erst_ab_der_Ritterzeit_das_Dorfzentrum_vor_dem_Haus_an(Age age, int ziel)
    {
        // Das Haus steht näher und schießt nicht; bis zur Feudalzeit bleibt es deshalb das Ziel
        var (w, soldaten) = NormalesDorf();
        w.Age = age;
        w.AddEnemy(new EnemyInfo(30, 30, IsBuilding: true, Health: 550));
        w.AddEnemy(new EnemyInfo(34, 34, IsBuilding: true, Health: 500, IsTownCenter: true, IsArmed: true));
        new EconomyAi(AiProfile.Standard).Tick(w, w, 0.5f, new AiContext(1));
        Assert.Contains($"attack({soldaten[0]},{ziel},{ziel})", w.Log);
    }

    [Fact]
    public void Das_naechste_gemerkte_Dorfzentrum_zaehlt()
    {
        // Scheidet der Besitzer aus, zählt das nächste
        var w = new FakeWorld();
        var m = new FoeMemory();
        Assert.Null(m.NearestTownCenter(0, 0));
        m.Update(w, new[] { new EnemyInfo(10, 10, true, 100), new EnemyInfo(50, 50, true, 100, IsTownCenter: true), new EnemyInfo(30, 30, true, 100, IsTownCenter: true, Owner: 2) });
        Assert.Equal(30, m.NearestTownCenter(0, 0)!.Value.X);
        w.Defeated.Add(2);
        m.Update(w, new EnemyInfo[0]);
        Assert.Equal(50, m.NearestTownCenter(0, 0)!.Value.X);
    }

    [Fact]
    public void Normal_schickt_einen_Spaeher_wenn_es_keinen_Gegner_kennt()
    {
        var (w, soldaten) = NormalesDorf();
        w.MarkNotExplored(40, 40);
        new EconomyAi(AiProfile.Standard).Tick(w, w, 0.5f, new AiContext(1));
        Assert.Single(w.Log, l => l.StartsWith("move(") && l.EndsWith(",40,40)") && soldaten.Any(s => l.StartsWith($"move({s},")));
    }
}
