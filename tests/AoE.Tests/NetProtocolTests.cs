using Xunit;
using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using AoE.Core.Economy;
using AoE.Core.Entities;
using FormationLayout = AoE.Core.Ai.FormationLayout;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>Das Protokoll des Netzwerkspiels: Bytes hin und zurück, und was mit Unsinn geschieht.</summary>
public class NetProtocolTests
{
    [Fact]
    public void Zahlen_und_Texte_kommen_heil_an()
    {
        var w = new PacketWriter(MessageType.Command);
        int[] zahlen = { 0, 1, -1, 63, 64, -64, -65, 1000, int.MaxValue, int.MinValue };
        foreach (int z in zahlen) w.Int(z);
        w.UInt(uint.MaxValue);
        w.Long(long.MinValue);
        w.Text("Grüße 🏰");
        w.Ints(zahlen);
        var r = new PacketReader(w.ToArray());
        Assert.Equal((byte)MessageType.Command, r.Byte());
        foreach (int z in zahlen) Assert.Equal(z, r.Int());
        Assert.Equal(uint.MaxValue, r.UInt());
        Assert.Equal(long.MinValue, r.Long());
        Assert.Equal("Grüße 🏰", r.Text());
        Assert.Equal(zahlen, r.Ints());
        r.End();
    }

    public static TheoryData<Command> Befehle => new()
    {
        new Command.Order(3, new[] { 5, 9, 2000 }, 17, 4),
        new Command.AttackUnit(3, new[] { 5 }, 77),
        new Command.AttackBuilding(3, new[] { 5 }, 78),
        new Command.Heal(3, new[] { 5, 6 }, 79),
        new Command.ToggleSiege(3, new[] { 5 }),
        new Command.SetFormation(3, FormationLayout.Verteidigung),
        new Command.Build(3, BuildingType.Market, 10, 11, new[] { 1, 2 }),
        new Command.BuildWall(3, BuildingType.PalisadeWall, 1, 2, 30, 4, Array.Empty<int>()),
        new Command.Demolish(3, 90),
        new Command.Train(3, 91, UnitType.FishingBoat),
        new Command.CancelTraining(3, 91, UnitType.Archer, 5, 1),
        new Command.Research(3, 92, Tech.Sanctity),
        new Command.AdvanceAge(3),
        new Command.Trade(3, 93, Resource.Stone, true, 4),
        new Command.SendResources(3, 1, Resource.Gold, 100),
    };

    [Theory]
    [MemberData(nameof(Befehle))]
    public void Jeder_Befehl_kommt_heil_an_und_gehoert_dem_Absender(Command befehl)
    {
        byte[] bytes = CommandCodec.Write(befehl);
        var gelesen = CommandCodec.Read(6, bytes);
        Assert.Equal(6, gelesen.Owner);   // der Server bestimmt den Besitzer, nicht die Nachricht
        Assert.Equal(befehl.GetType(), gelesen.GetType());
        foreach (var p in befehl.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.Name != "Owner"))
            Assert.Equal(p.GetValue(befehl), p.GetValue(gelesen));

        // Jede Kürzung und jedes angehängte Byte ist ein Protokollfehler, nie etwas anderes
        for (int n = 0; n < bytes.Length; n++)
            Assert.Throws<ProtocolException>(() => CommandCodec.Read(6, bytes.AsSpan(0, n)));
        Assert.Throws<ProtocolException>(() => CommandCodec.Read(6, bytes.Append((byte)0).ToArray()));
    }

    [Fact]
    public void Alle_Befehle_sind_dabei()
        => Assert.Equal(typeof(Command).GetNestedTypes().Where(t => t.IsSubclassOf(typeof(Command))).Select(t => t.Name).Order(),
                        Befehle.AsEnumerable<object[]>().Select(b => b[0].GetType().Name).Order());

    [Fact]
    public void Zufaellige_Bytes_werfen_nur_Protokollfehler()
    {
        var zufall = new Random(4711);
        for (int i = 0; i < 20_000; i++)
        {
            var bytes = new byte[zufall.Next(1, 40)];
            zufall.NextBytes(bytes);
            foreach (var (typ, lies) in new (MessageType, Action)[]
                     {
                         (MessageType.Command, () => CommandCodec.Read(0, bytes)),
                         (MessageType.Snapshot, () => new SnapshotDecoder(new int[10 * TileField.Count]).Apply(bytes)),
                         (MessageType.Events, () => NetEvent.Decode(bytes)),
                         (MessageType.GameStart, () => GameStart.Decode(bytes)),
                         (MessageType.Hello, () => Json.Read<Hello>(bytes)),
                     })
            {
                bytes[0] = (byte)typ;
                try { lies(); }
                catch (ProtocolException) { }
            }
        }
    }

    [Fact]
    public void Zahlenreihen_gehen_als_Unterschied()
    {
        int[] a = { 1, 2, 3 }, b = { 1, 5, 3, 0, 7 }, c = { 9 };
        var stand = Array.Empty<int>();
        foreach (var ziel in new[] { a, b, c, Array.Empty<int>() })
        {
            byte[]? m = IntDelta.Encode(MessageType.PrivateState, stand, ziel);
            Assert.NotNull(m);
            Assert.Equal(ziel, IntDelta.Decode(MessageType.PrivateState, stand, m));
            stand = ziel;
        }
        Assert.Null(IntDelta.Encode(MessageType.PrivateState, a, (int[])a.Clone()));
    }

    private static Entity Einheit(int id, params int[] f) => new(EntityKind.Unit, id, f.Concat(new int[UnitField.Count - f.Length]).ToArray());

    [Fact]
    public void Schnappschuesse_tragen_nur_den_Unterschied()
    {
        var schreiber = new SnapshotEncoder(4);
        var leser = new SnapshotDecoder(new int[4 * TileField.Count]);
        var kacheln = new int[4 * TileField.Count];
        SnapshotInfo Schick(int[] sichtbar, params Entity[] welt)
            => leser.Apply(schreiber.Encode(1, 1.5, welt.ToList(), e => e.NetId == 7, sichtbar, kacheln));

        Schick(Array.Empty<int>(), Einheit(9, 100, 200), Einheit(7, 1), Einheit(8, 2));
        Assert.Equal(new[] { 7, 8, 9 }, leser.Entities.Keys.Order());
        Assert.Equal(200, leser.Entities[9].Fields[UnitField.Y]);

        // Stillstand kostet fast nichts, ein Schritt wenig
        Assert.InRange(schreiber.Encode(2, 1.6, new() { Einheit(9, 100, 200), Einheit(7, 1), Einheit(8, 2) }, _ => false, Array.Empty<int>(), kacheln).Length, 1, 8);
        kacheln[2 * TileField.Count + TileField.Amount] = 50;
        var info = Schick(new[] { 0, 1 }, Einheit(9, 101, 200));
        Assert.Equal(101, leser.Entities[9].Fields[UnitField.X]);
        Assert.Equal(new[] { 7 }, info.Gone);     // gesehen, wie es verschwand
        Assert.Equal(new[] { 8 }, info.Hidden);   // liegt nur im Nebel
        Assert.Empty(info.ChangedTiles);          // Kachel 2 sieht er nicht
        Assert.Equal(new[] { 2 }, Schick(new[] { 2, 3 }, Einheit(9, 101, 200)).ChangedTiles);
        Assert.Equal(kacheln, leser.Tiles);
    }
}
