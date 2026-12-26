using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Microsoft.Xna.Framework;
using Xunit;
using Building = AgeOfEvolutions.Core.Data.Building;
using Unit = AgeOfEvolutions.Core.Data.Unit;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>Befehle als Daten (Netzwerkspiel, Etappe 1d): was der Server annimmt und was er ablehnt.</summary>
public class CommandTests
{
    private readonly GameSimulation _sim = Neu();

    private static GameSimulation Neu()
    {
        // Feste Karte: auf manchen Zufallskarten ist um das Stadtzentrum kein Bauplatz frei
        var sim = new GameSimulation(MapSize.Test);
        TestSaat.Mit(4711, () => sim.NewWorld(64, 64, 2, StartingCapital.Reich, 0));
        sim.EnterWorld();
        for (int i = 0; i < 2; i++)
            sim.tileMap.UpdateFogOfWarForPlayer(i, sim.units);
        return sim;
    }

    private Building Zentrum(int owner) => _sim.TownCenterOf(owner);
    private List<Unit> Leute(int owner) => _sim.units.Where(u => u.OwnerId == owner && u.Core is Villager).ToList();
    private static int[] Ids(params Unit[] units) => units.Select(u => u.NetId).ToArray();
    private int Vorrat(int owner, Resource r) => _sim.players[owner].Resources[r];
    private string[] Meldungen(int owner) => _sim.TakeEvents().OfType<SimEvent.HudMessage>().Where(m => m.Owner == owner).Select(m => m.Text).ToArray();

    private void Aufdecken(int owner) => _sim.tileMap.RevealTo(owner);

    private Unit Neue(UnitType typ, int owner, Vector2 kachel)
    {
        var u = _sim.tileMap.AddUnit(typ, (int)kachel.X, (int)kachel.Y, owner);
        _sim.players[owner].AddUnit(u);
        return u;
    }

    private Vector2 FreieKachel(int owner, int size = 1, int abstand = 0)
    {
        var tc = Zentrum(owner);
        for (int r = 3 + abstand; r < 40; r++)
            for (int dx = -r; dx <= r; dx++)
                for (int dy = -r; dy <= r; dy++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r) continue;
                    int x = tc.X + dx, y = tc.Y + dy;
                    if (_sim.tileMap.CanPlaceBuilding(x, y, size) && _sim.tileMap.IsTileExplored(x, y, owner)
                        && _sim.CanPlace(owner, BuildingType.House, new Vector2(x, y))
                        && _sim.tileMap.GetTile(x, y).ResourceType == null)
                        return new Vector2(x, y);
                }
        throw new InvalidOperationException("keine freie Kachel");
    }

    [Fact]
    public void Laufbefehl_gilt_nur_fuer_eigene_lebende_Einheiten()
    {
        var ich = Leute(0)[0];
        var fremd = Leute(1)[0];
        var ziel = FreieKachel(0);
        var vorher = (fremd.State, fremd.TargetPosition);

        Assert.Equal(1, _sim.Apply(new Command.Order(0, Ids(ich, fremd, ich), (int)ziel.X, (int)ziel.Y)));
        Assert.Equal(AoE.Core.Entities.UnitState.Moving, ich.State);
        Assert.Equal(vorher, (fremd.State, fremd.TargetPosition));
        Assert.Equal(0, _sim.Apply(new Command.Order(0, Ids(fremd), (int)ziel.X, (int)ziel.Y)));

        ich.State = AoE.Core.Entities.UnitState.Dead;
        Assert.Equal(0, _sim.Apply(new Command.Order(0, Ids(ich), (int)ziel.X, (int)ziel.Y)));
    }

    [Theory]
    [InlineData(-1, 5)]
    [InlineData(5, -1)]
    [InlineData(64, 5)]
    [InlineData(5, 64)]
    [InlineData(int.MaxValue, int.MinValue)]
    public void Ziele_neben_der_Karte_werden_abgelehnt(int x, int y)
    {
        var ich = Leute(0)[0];
        Assert.Equal(0, _sim.Apply(new Command.Order(0, Ids(ich), x, y)));
        Assert.Equal(0, _sim.Apply(new Command.Build(0, BuildingType.House, x, y, Ids(ich))));
        Assert.Equal(0, _sim.Apply(new Command.BuildWall(0, BuildingType.PalisadeWall, 5, 5, x, y, Ids(ich))));
        Assert.Equal(0, _sim.Apply(new Command.BuildWall(0, BuildingType.PalisadeWall, x, y, 5, 5, Ids(ich))));
        Assert.Empty(_sim._waitingWalls);
    }

    [Fact]
    public void Unsinn_aendert_nichts_und_wirft_nicht()
    {
        var b = Zentrum(0).NetId;
        var unfug = new Command[]
        {
            null!, new Command.AdvanceAge(-1), new Command.AdvanceAge(99),
            new Command.Order(0, null!, 5, 5), new Command.Order(0, new[] { -1, 0, int.MaxValue }, 5, 5),
            new Command.AttackUnit(0, Ids(Leute(0)[0]), -7), new Command.AttackBuilding(0, null!, b),
            new Command.Heal(0, null!, 0), new Command.ToggleSiege(0, null!),
            new Command.SetFormation(0, (FormationLayout)77),
            new Command.Build(0, (BuildingType)999, 5, 5, null!), new Command.BuildWall(0, BuildingType.House, 5, 5, 9, 5, null!),
            new Command.Demolish(0, 123456), new Command.Train(0, 123456, UnitType.Villager), new Command.Train(0, b, (UnitType)999),
            new Command.CancelTraining(0, 123456, UnitType.Villager, 5), new Command.CancelTraining(0, b, UnitType.Villager, int.MinValue, int.MinValue, int.MaxValue),
            new Command.Research(0, b, (Tech)999), new Command.Research(0, 123456, Tech.Loom),
            new Command.Trade(0, b, Resource.Wood, true, 5), new Command.Trade(0, 123456, (Resource)99, true, int.MaxValue),
        };
        string vorher = SaveGameStore.Serialize(_sim.CaptureWorld());
        foreach (var c in unfug)
            Assert.True(_sim.Apply(c) == 0, $"{c} wurde angenommen");
        Assert.Equal(vorher, SaveGameStore.Serialize(_sim.CaptureWorld()));
    }

    [Fact]
    public void Angriff_auf_eine_Einheit_nur_wenn_ich_sie_sehe()
    {
        var soldat = Neue(UnitType.Militia, 0, FreieKachel(0));
        var feind = Leute(1)[0];
        Assert.Equal(0, _sim.Apply(new Command.AttackUnit(0, Ids(soldat), feind.NetId)));
        Assert.Null(soldat.UnitTarget);

        Aufdecken(0);
        Assert.Equal(1, _sim.Apply(new Command.AttackUnit(0, Ids(soldat), feind.NetId)));
        Assert.Same(feind, soldat.UnitTarget);
        Assert.Equal(0, _sim.Apply(new Command.AttackUnit(0, Ids(soldat), Leute(0)[0].NetId)));
    }

    [Fact]
    public void Angriff_auf_ein_Gebaeude_nur_wenn_ich_es_kenne()
    {
        var soldat = Neue(UnitType.Militia, 0, FreieKachel(0));
        var ziel = Zentrum(1);
        Assert.Equal(0, _sim.Apply(new Command.AttackBuilding(0, Ids(soldat), ziel.NetId)));
        Aufdecken(0);
        Assert.Equal(1, _sim.Apply(new Command.AttackBuilding(0, Ids(soldat), ziel.NetId)));
        Assert.Equal(0, _sim.Apply(new Command.AttackBuilding(0, Ids(soldat), Zentrum(0).NetId)));
    }

    [Fact]
    public void Heilen_nur_eigene_Patienten_mit_eigenen_Moenchen()
    {
        var platz = FreieKachel(0);
        var moench = Neue(UnitType.Monk, 0, platz);
        var patient = Leute(0)[0];
        Assert.Equal(0, _sim.Apply(new Command.Heal(0, Ids(moench), patient.NetId)));   // gesund
        patient.Health = 1;
        Assert.Equal(0, _sim.Apply(new Command.Heal(1, Ids(moench), patient.NetId)));
        Assert.Equal(1, _sim.Apply(new Command.Heal(0, Ids(moench, patient), patient.NetId)));
        Assert.Same(patient, moench.HealTarget);
        var fremd = Leute(1)[0];
        fremd.Health = 1;
        Assert.Equal(0, _sim.Apply(new Command.Heal(0, Ids(moench), fremd.NetId)));
    }

    [Fact]
    public void Tribok_baut_auf_und_sagt_es_seinem_Besitzer()
    {
        var tribok = Neue(UnitType.Trebuchet, 1, FreieKachel(1));
        var mann = Leute(1)[0];
        Assert.Equal(0, _sim.Apply(new Command.ToggleSiege(0, Ids(tribok))));
        Assert.Equal(0, _sim.Apply(new Command.ToggleSiege(1, Ids(mann))));
        _sim.TakeEvents();
        Assert.Equal(1, _sim.Apply(new Command.ToggleSiege(1, Ids(mann, tribok))));
        Assert.True(tribok.Deploying);
        Assert.Equal(new[] { "Der Tribok baut auf" }, Meldungen(1));
        _sim.Apply(new Command.ToggleSiege(1, Ids(tribok)));
        Assert.False(tribok.Deploying);
        Assert.Equal(new[] { "Der Tribok fährt zusammen" }, Meldungen(1));
    }

    [Fact]
    public void Bauen_bezahlt_der_Befehlende_mit_seinen_Leuten()
    {
        var ort = FreieKachel(1, 3);
        int holz0 = Vorrat(0, Resource.Wood), holz1 = Vorrat(1, Resource.Wood);
        var bauer = Leute(1)[0];
        Assert.Equal(1, _sim.Apply(new Command.Build(1, BuildingType.House, (int)ort.X, (int)ort.Y, Ids(bauer, Leute(0)[0]))));
        var haus = _sim.tileMap.Buildings[^1];
        Assert.Equal(1, haus.OwnerId);
        Assert.Same(haus, bauer.BuildSite);
        Assert.Null(Leute(0)[0].BuildSite);
        Assert.Equal(holz0, Vorrat(0, Resource.Wood));
        Assert.True(Vorrat(1, Resource.Wood) < holz1);
        // derselbe Platz noch einmal, zu frühes Zeitalter, leere Kasse
        _sim.TakeEvents();
        Assert.Equal(0, _sim.Apply(new Command.Build(1, BuildingType.House, (int)ort.X, (int)ort.Y, Ids(bauer))));
        Assert.Equal(new[] { "Hier kann nicht gebaut werden" }, Meldungen(1));
        ort = FreieKachel(1, 4);
        Assert.Equal(0, _sim.Apply(new Command.Build(1, BuildingType.Castle, (int)ort.X, (int)ort.Y, Ids(bauer))));
        _sim.players[1].Resources.Add(Resource.Wood, -Vorrat(1, Resource.Wood));
        Assert.Equal(0, _sim.Apply(new Command.Build(1, BuildingType.House, (int)ort.X, (int)ort.Y, Ids(bauer))));
        Assert.StartsWith("Fehlende Rohstoffe", Meldungen(1).Last());
    }

    [Fact]
    public void Im_Nebel_wird_nicht_gebaut()
    {
        var ort = FreieKachel(1, 3);
        Assert.False(_sim.tileMap.IsTileExplored((int)ort.X, (int)ort.Y, 0));
        Assert.Equal(0, _sim.Apply(new Command.Build(0, BuildingType.House, (int)ort.X, (int)ort.Y, Ids(Leute(0)[0]))));
    }

    [Fact]
    public void Mauer_gehoert_dem_der_sie_zieht()
    {
        Aufdecken(1);
        var from = FreieKachel(1);
        int gebaeude = _sim.tileMap.Buildings.Count;
        int teile = _sim.Apply(new Command.BuildWall(1, BuildingType.PalisadeWall, (int)from.X, (int)from.Y, (int)from.X + 1, (int)from.Y, Ids(Leute(1)[0])));
        Assert.InRange(teile, 1, 2);
        Assert.All(_sim.tileMap.Buildings.Skip(gebaeude), b => Assert.Equal(1, b.OwnerId));
        Assert.All(_sim._waitingWalls, w => Assert.Equal(1, w.Owner));
        Assert.Equal(teile, _sim.tileMap.Buildings.Count - gebaeude + _sim._waitingWalls.Count);
    }

    [Fact]
    public void Wartende_Mauerstuecke_kommen_nur_einmal()
    {
        Aufdecken(1);
        var from = FreieKachel(1);
        var mann = Leute(1)[0];
        mann.Position = _sim.GridToWorld(from);
        for (int i = 0; i < 3; i++)
            _sim.Apply(new Command.BuildWall(1, BuildingType.PalisadeWall, (int)from.X, (int)from.Y, (int)from.X + 1, (int)from.Y, Ids(mann)));
        Assert.Single(_sim._waitingWalls, w => w.Cell == from);
    }

    [Fact]
    public void Ausbilden_abbrechen_und_forschen_nur_im_eigenen_Gebaeude()
    {
        var tc = Zentrum(1);
        int nahrung = Vorrat(1, Resource.Food);
        Assert.Equal(0, _sim.Apply(new Command.Train(0, tc.NetId, UnitType.Villager)));
        Assert.Equal(0, _sim.Apply(new Command.Train(1, tc.NetId, UnitType.Militia)));
        Assert.Equal(1, _sim.Apply(new Command.Train(1, tc.NetId, UnitType.Villager)));
        Assert.Equal(1, tc.Training.Count);
        Assert.True(Vorrat(1, Resource.Food) < nahrung);
        Assert.Equal(0, _sim.Apply(new Command.CancelTraining(0, tc.NetId, UnitType.Villager, 1)));
        Assert.Equal(1, _sim.Apply(new Command.CancelTraining(1, tc.NetId, UnitType.Villager, 9)));
        Assert.Equal(nahrung, Vorrat(1, Resource.Food));
        Assert.Equal(0, _sim.Apply(new Command.Research(0, tc.NetId, Tech.Loom)));
        Assert.False(tc.Research.IsBusy);
    }

    [Fact]
    public void Fehlende_Rohstoffe_melden_sich_nur_beim_Befehlenden()
    {
        _sim.players[1].Resources.Add(Resource.Food, -Vorrat(1, Resource.Food));
        _sim.TakeEvents();
        Assert.Equal(0, _sim.Apply(new Command.Train(1, Zentrum(1).NetId, UnitType.Villager)));
        var meldungen = _sim.TakeEvents().OfType<SimEvent.HudMessage>().ToList();
        Assert.Equal(1, Assert.Single(meldungen).Owner);
    }

    [Fact]
    public void Aufstieg_und_Abriss_gehoeren_dem_Befehlenden()
    {
        _sim.players[1].Resources.Add(Resource.Food, 5000);
        _sim.players[1].Resources.Add(Resource.Gold, 5000);
        Assert.Equal(1, _sim.Apply(new Command.AdvanceAge(1)));
        Assert.True(_sim.players[1].Ages.IsResearching);
        Assert.False(_sim.players[0].Ages.IsResearching);
        Assert.Equal(0, _sim.Apply(new Command.AdvanceAge(1)));

        var ort = FreieKachel(1, 3);
        _sim.Apply(new Command.Build(1, BuildingType.House, (int)ort.X, (int)ort.Y, Array.Empty<int>()));
        var haus = _sim.tileMap.Buildings[^1];
        Assert.Equal(0, _sim.Apply(new Command.Demolish(0, haus.NetId)));
        Assert.Contains(haus, _sim.tileMap.Buildings);
        Assert.Equal(1, _sim.Apply(new Command.Demolish(1, haus.NetId)));
        Assert.DoesNotContain(haus, _sim.tileMap.Buildings);
        Assert.Equal(0, _sim.Apply(new Command.Demolish(1, Zentrum(1).NetId)));   // das letzte Stadtzentrum bleibt
    }

    [Fact]
    public void Handel_nur_am_eigenen_fertigen_Markt()
    {
        var ort = FreieKachel(1, 5);
        var markt = _sim.tileMap.AddBuilding((int)ort.X, (int)ort.Y, GameSimulation.BuildingName(BuildingType.Market), 1, BuildingRules.SizeOf(BuildingType.Market));
        _sim.players[1].Resources.Add(Resource.Gold, 1000);
        int gold = Vorrat(1, Resource.Gold);
        Assert.Equal(0, _sim.Apply(new Command.Trade(0, markt.NetId, Resource.Wood, true, 1)));
        Assert.Equal(2, _sim.Apply(new Command.Trade(1, markt.NetId, Resource.Wood, true, 2)));
        Assert.True(Vorrat(1, Resource.Gold) < gold);
    }

    [Fact]
    public void Aufstellung_gilt_je_Spieler()
    {
        Assert.Equal(1, _sim.Apply(new Command.SetFormation(1, FormationLayout.Verteidigung)));
        Assert.Equal(FormationLayout.Verteidigung, _sim.FormationOf(1));
        Assert.Equal(FormationLayout.Angriff, _sim.FormationOf(0));
    }

    [Fact]
    public void Wer_besiegt_ist_befiehlt_nichts_mehr()
    {
        _sim.players[1].Defeated = true;
        Assert.Equal(0, _sim.Apply(new Command.Train(1, Zentrum(1).NetId, UnitType.Villager)));
    }

    [Fact]
    public async Task Befehle_aus_anderen_Faeden_wirken_im_naechsten_Schritt()
    {
        var tc = Zentrum(1);
        await Task.WhenAll(Enumerable.Range(0, 4).Select(_ => Task.Run(() => _sim.Enqueue(new Command.Train(1, tc.NetId, UnitType.Villager)))));
        Assert.Equal(0, tc.Training.Count);
        _sim.Step(0.05f);
        Assert.True(tc.Training.Count > 0);
    }
}
