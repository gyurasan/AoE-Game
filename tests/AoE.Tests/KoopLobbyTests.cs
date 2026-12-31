using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Net;
using Xunit;

namespace AoE.Tests;

/// <summary>Wie die Plätze beim Anlegen und im Warteraum auf Teams kommen (docs/Plan-Koop.md).</summary>
public class KoopLobbyTests
{
    private static int[] TeamsVon(RoomDraft d) => Enumerable.Range(0, d.Seats).Where(i => d.SlotAt(i).Kind != SlotKind.Closed).Select(i => d.SlotAt(i).Team).ToArray();

    [Fact]
    public void Vorgabe_ist_Menschen_gegen_KI()
    {
        var d = new RoomDraft("x", MapStyle.Europa, MapSize.World, new AgeOfEvolutionsSettings());
        Assert.Equal(TeamMode.HumansAgainstAi, Teams.ModeOf(d.Slots));
        d.NextSlot(2);                      // offen für einen Menschen
        Assert.Equal(new[] { 1, 2, 1 }, TeamsVon(d));
        d.NextSlot(2);                      // nun eine KI
        Assert.Equal(new[] { 1, 2, 2 }, TeamsVon(d));
        d.NextTeams();
        Assert.Equal(TeamMode.EveryoneAlone, Teams.ModeOf(d.Slots));
        d.NextSlot(3);
        Assert.Equal(new[] { 0, 0, 0, 0 }, TeamsVon(d));
        d.NextTeams();
        Assert.Equal(new[] { 1, 2, 2, 1 }, TeamsVon(d));
    }

    [Fact]
    public void Eigene_Verteilung_bleibt_beim_Umschalten_erhalten()
    {
        var d = new RoomDraft("x", MapStyle.Europa, MapSize.World, new AgeOfEvolutionsSettings());
        d.NextSlot(2);
        d.NextTeam(2);                      // 1 -> 2
        d.NextTeam(1);                      // 2 -> 3
        Assert.Equal(TeamMode.Custom, Teams.ModeOf(d.Slots));
        d.NextSlot(1);                      // andere Stufe, dasselbe Team
        Assert.Equal(new[] { 1, 3, 2 }, TeamsVon(d).ToArray());
        d.NextTeam(1);
        d.NextTeam(1);
        Assert.Equal(0, d.SlotAt(1).Team);  // nach 4 kommt „ohne Team“
        var leer = d.SlotAt(7);
        d.NextTeam(7);
        Assert.Equal(leer, d.SlotAt(7));    // ein leerer Platz lässt sich nicht verteilen
    }

    [Fact]
    public void Gegen_niemanden_gibt_es_kein_Spiel()
    {
        var d = new RoomDraft("x", MapStyle.Europa, MapSize.World, new AgeOfEvolutionsSettings());
        Assert.True(d.IsValid);
        for (int i = 0; i < 4; i++) d.NextTeam(1);   // 2, 3, 4, ohne, 1
        Assert.Equal(1, d.SlotAt(1).Team);
        Assert.False(d.IsValid);
        d.NextSlot(2);                      // ein Platz ist offen: die Teams klärt der Warteraum
        Assert.True(d.IsValid);
        Assert.False(Teams.HaveOpponents(d.Slots));
    }
}
