using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Xunit;
using Player = AgeOfEvolutions.Core.Data.Player;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>
/// NetId (Netzwerkspiel, Etappe 1): jede Einheit, jedes Gebäude und jedes Tier trägt eine
/// kompakte, eindeutige Nummer, die die Welt vergibt, nie wiederverwendet und im Spielstand
/// mitführt. Ältere Spielstände ohne NetIds und doppelte Nummern repariert das Laden.
/// </summary>
public class NetIdTests
{
    private static TileMap NeueKarte() => new(40, 30, 32, MapSettings.ForSize(MapSize.Test));

    /// <summary>Alle NetIds der Welt: Einheiten, Gebäude, Tiere auf den Kacheln.</summary>
    private static List<int> AlleNetIds(TileMap map)
    {
        var ids = new List<int>();
        ids.AddRange(map.Units.Select(u => u.NetId));
        ids.AddRange(map.Units.Where(u => u.IsShip).SelectMany(s => s.Passengers).Select(p => p.NetId));
        ids.AddRange(map.Buildings.Select(b => b.NetId));
        for (int y = 0; y < map.Height; y++)
            for (int x = 0; x < map.Width; x++)
                if (map.GetTile(x, y)?.Animal is { } a)
                    ids.Add(a.NetId);
        return ids;
    }

    private static (TileMap Map, Player P1, Player P2) Laden(SaveGame save)
        => SaveGameMapper.Restore(SaveGameStore.Deserialize(SaveGameStore.Serialize(save)));

    [Fact]
    public void NeueKarte_JedesObjektHatEineEigeneNetId()
    {
        var map = NeueKarte();
        var ids = AlleNetIds(map);

        Assert.NotEmpty(map.Units);
        Assert.NotEmpty(map.Buildings);
        Assert.All(ids, id => Assert.True(id > 0));
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.True(map.NextNetId > ids.Max());
    }

    [Fact]
    public void NeueObjekte_BekommenFortlaufendeNummern()
    {
        var map = NeueKarte();
        int naechste = map.NextNetId;

        var dorfbewohner = map.AddVillager(1, 1, 0);
        var soldat = map.AddUnit(UnitType.Militia, 2, 1, 0);
        var haus = map.AddBuilding(5, 5, "Haus", 0, 2);

        Assert.Equal(naechste, dorfbewohner.NetId);
        Assert.Equal(naechste + 1, soldat.NetId);
        Assert.Equal(naechste + 2, haus.NetId);
        Assert.Equal(naechste + 3, map.NextNetId);
    }

    [Fact]
    public void Spielstand_BehaeltNetIdsUndNaechsteNummer()
    {
        var map = NeueKarte();
        var p1 = new Player(0, "Spieler", "Briten");
        var p2 = new Player(1, "Gegner", "Azteken");
        map.AddUnit(UnitType.Militia, 3, 3, 0);
        var vorher = AlleNetIds(map);

        var (geladen, _, _) = Laden(SaveGameMapper.Capture(map, p1, p2, MapSize.Test));

        Assert.Equal(vorher, AlleNetIds(geladen));
        Assert.Equal(map.NextNetId, geladen.NextNetId);
        // Nach dem Laden geht die Zählung dort weiter, wo sie stand - keine Nummer doppelt
        Assert.Equal(map.NextNetId, geladen.AddVillager(1, 1, 0).NetId);
    }

    [Fact]
    public void AlterSpielstandOhneNetIds_BekommtEindeutigeNummern()
    {
        var map = NeueKarte();
        var save = SaveGameMapper.Capture(map, new Player(0, "Spieler", "Briten"), new Player(1, "Gegner", "Azteken"), MapSize.Test);
        // So sah ein Spielstand vor den NetIds aus: überall 0
        save.NextNetId = 0;
        foreach (var u in save.Units) u.NetId = 0;
        foreach (var b in save.Buildings) b.NetId = 0;
        foreach (var t in save.Tiles.Where(t => t.Animal is not null)) t.Animal.NetId = 0;

        var (geladen, _, _) = Laden(save);
        var ids = AlleNetIds(geladen);

        Assert.All(ids, id => Assert.True(id > 0));
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.True(geladen.NextNetId > ids.Max());
    }

    [Fact]
    public void DoppelteNetIdsImSpielstand_WerdenNeuVergeben()
    {
        var map = NeueKarte();
        var save = SaveGameMapper.Capture(map, new Player(0, "Spieler", "Briten"), new Player(1, "Gegner", "Azteken"), MapSize.Test);
        Assert.True(save.Units.Count >= 2);
        int erste = save.Units[0].NetId;
        save.Units[1].NetId = erste;

        var (geladen, _, _) = Laden(save);
        var ids = AlleNetIds(geladen);

        Assert.Equal(erste, geladen.Units[0].NetId);   // die erste behält ihre Nummer
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.True(geladen.NextNetId > ids.Max());
    }
}
