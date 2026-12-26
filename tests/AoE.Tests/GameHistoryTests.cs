using AgeOfEvolutions.Server;
using Xunit;

namespace AoE.Tests;

/// <summary>Verlauf und Chronik eines Spiels für die Weboberfläche.</summary>
public class GameHistoryTests
{
    private static PlayerOverview Spieler(int owner, int bevoelkerung, int zeitalter = 0, bool raus = false)
        => new(owner, "S" + owner, "#000000", null, true, 0, raus, "Zeitalter " + zeitalter, zeitalter, bevoelkerung, 10, 0, 2, 0, 0, 1, 1, 2, 3, 4);

    [Fact]
    public void Misst_alle_zehn_Sekunden_und_behaelt_den_ganzen_Verlauf()
    {
        var h = new GameHistory();
        for (int s = 0; s <= 4 * 3600; s++)
            h.Add(s, new[] { Spieler(0, s), Spieler(1, 5) });
        var v = h.View();
        Assert.InRange(v.Seconds.Length, GameHistory.MAX_SAMPLES / 2, GameHistory.MAX_SAMPLES);
        Assert.Equal(0, v.Seconds[0]);
        Assert.InRange(v.Seconds[^1], 4 * 3600 - 100, 4 * 3600);
        Assert.Single(v.Seconds.Zip(v.Seconds.Skip(1), (a, b) => b - a).Distinct());
        Assert.Equal(v.Seconds, v.Players[0].Population.Select(n => (double)n));
        Assert.All(v.Players[1].Resources, n => Assert.Equal(10, n));
        Assert.Empty(v.Chronicle);
    }

    [Fact]
    public void Chronik_nennt_Zeitalter_und_Niederlagen_einmal_und_bleibt_begrenzt()
    {
        var h = new GameHistory();
        h.Add(1, new[] { Spieler(0, 5, zeitalter: 1), Spieler(1, 5) });
        h.Add(2, new[] { Spieler(0, 5, zeitalter: 2), Spieler(1, 5, raus: true) });
        h.Add(3, new[] { Spieler(0, 5, zeitalter: 2), Spieler(1, 5, raus: true) });
        Assert.Equal(new[] { new ChronicleEntry(2, 0, ChronicleKind.Age, "Zeitalter 2"), new ChronicleEntry(2, 1, ChronicleKind.Defeat, "ausgeschieden") }, h.View().Chronicle);
        for (int i = 0; i < 500; i++)
            h.Note(i, 0, ChronicleKind.Landmark, "Burg");
        Assert.Equal(GameHistory.MAX_ENTRIES, h.View().Chronicle.Length);
        Assert.Equal(499, h.View().Chronicle[^1].Seconds);
    }
}
