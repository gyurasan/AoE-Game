using System.Reflection;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Screens;
using Xunit;

namespace AoE.Tests;

/// <summary>Die Lobby kommt mit 100 Spielen klar: blättern, suchen, und die Auswahl bleibt auf ihrem Spiel.</summary>
public class VieleSpieleTests
{
    private const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance;

    [Fact]
    public void Der_Ausschnitt_folgt_der_Auswahl_und_verlaesst_die_Liste_nie()
    {
        Assert.Equal(0, MenuWindow.First(5, 11, 4, 0));        // alles passt
        Assert.Equal(0, MenuWindow.First(100, 11, 10, 0));
        Assert.Equal(1, MenuWindow.First(100, 11, 11, 0));     // rückt nur so weit wie nötig
        Assert.Equal(89, MenuWindow.First(100, 11, 99, 1));
        Assert.Equal(40, MenuWindow.First(100, 11, 40, 89));
        Assert.Equal(40, MenuWindow.First(100, 11, -1, 40));   // Auswahl steht bei „Neues Spiel“
        Assert.Equal(40, MenuWindow.First(100, 11, 100, 40));  // oder bei „Zurück“
        Assert.Equal(9, MenuWindow.First(20, 11, -1, 89));     // die Liste ist geschrumpft
        for (int room = 1; room < 15; room++)
            for (int chosen = 0; chosen < 100; chosen++)
                Assert.InRange(chosen - MenuWindow.First(100, room, chosen, 50), 0, room - 1);
    }

    private static RoomSummary Raum(int id) => new(id, $"Spiel {id}", id % 10 == 0 ? RoomState.Open : RoomState.Running, 0, 0, 1, 2, 0);

    private static object? Ruf(OnlineScreen m, string name) => typeof(OnlineScreen).GetMethod(name, F)!.Invoke(m, null);
    private static T Feld<T>(OnlineScreen m, string name) => (T)typeof(OnlineScreen).GetField(name, F)!.GetValue(m)!;
    private static IList<MenuEntry> Eintraege(OnlineScreen m) => (IList<MenuEntry>)typeof(MenuScreen).GetProperty("MenuEntries", F)!.GetValue(m)!;
    private static int Auswahl(OnlineScreen m) => (int)typeof(MenuScreen).GetProperty("SelectedEntry", F)!.GetValue(m)!;
    private static void Waehle(OnlineScreen m, int i) => typeof(MenuScreen).GetMethod("SelectEntry", F)!.Invoke(m, new object[] { i });

    private static void Zeige(OnlineScreen m, OnlineClient c, IEnumerable<RoomSummary> raeume)
    {
        typeof(OnlineClient).GetProperty("Rooms")!.SetValue(c, raeume.ToArray());
        Ruf(m, "ShowLobby");
    }

    [Fact]
    public void Hundert_Spiele_lassen_sich_durchsuchen_und_die_Auswahl_bleibt_stehen()
    {
        var maske = new OnlineScreen("127.0.0.1:1", "");
        using var client = new OnlineClient(new Uri("ws://127.0.0.1:1/ws"), "Joe");
        typeof(OnlineScreen).GetField("_client", F)!.SetValue(maske, client);

        Zeige(maske, client, Enumerable.Range(1, 8).Select(Raum));
        Assert.Equal(1 + 8 + 2, Eintraege(maske).Count);      // wenige: kein Suchfeld

        Zeige(maske, client, Enumerable.Range(1, 100).Select(Raum));
        Assert.Equal(2 + 100 + 2, Eintraege(maske).Count);
        Assert.StartsWith("Beitreten: Spiel 10 ", Eintraege(maske)[2].Text);
        Assert.StartsWith("Zuschauen: Spiel 1 ", Eintraege(maske)[12].Text);

        // Drei Spiele davor enden: Die Auswahl zeigt weiter auf dasselbe
        int gewaehlt = Enumerable.Range(0, 104).First(i => Eintraege(maske)[i].Text.StartsWith("Zuschauen: Spiel 57 "));
        Waehle(maske, gewaehlt);
        Zeige(maske, client, Enumerable.Range(4, 97).Select(Raum));
        Assert.StartsWith("Zuschauen: Spiel 57 ", Eintraege(maske)[Auswahl(maske)].Text);

        // Suchen: Das Feld bleibt gewählt, auch wenn nichts gefunden wird
        Waehle(maske, 1);
        var suche = Feld<TextEntry>(maske, "_search");
        var erster = typeof(MenuScreen).GetField("firstShown", F)!;
        erster.SetValue(maske, 40);
        Ruf(maske, "ShowLobby");
        Assert.Equal(40, erster.GetValue(maske));             // eine neue Liste vom Server blättert nicht zurück
        suche.Paste("SPIEL 5");
        Ruf(maske, "ShowLobby");
        Assert.Equal(0, erster.GetValue(maske));              // eine neue Suche zeigt die ersten Treffer
        Assert.Equal(2 + 11 + 2, Eintraege(maske).Count);     // 5 und 50 bis 59
        Assert.Equal(1, Auswahl(maske));
        suche.Paste("xyz");
        Ruf(maske, "ShowLobby");
        Assert.Equal(2 + 0 + 2, Eintraege(maske).Count);
        Assert.Equal(1, Auswahl(maske));
        suche.Clear();
        Ruf(maske, "ShowLobby");
        Assert.Equal(2 + 97 + 2, Eintraege(maske).Count);
    }
}