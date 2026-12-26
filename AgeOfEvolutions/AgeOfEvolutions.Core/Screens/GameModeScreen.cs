using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;

namespace AgeOfEvolutions.Screens;

/// <summary>
/// Die erste Frage nach „Neues Spiel“ (Nutzer 2026-12-26: „Online Spielen unter neues Spiel als submenü wo man entscheiden kann ob
/// offline oder online“): Offline fragt weiter nach den Gegnern, Online geht zur Anmeldung am Server. Karte und Land aus dem Hauptmenü
/// gelten für beides.
/// </summary>
internal sealed class GameModeScreen : MenuScreen
{
    public GameModeScreen(MapSize mapSize, MapStyle land)
        : base(Lang.T("Neues Spiel"))
    {
        var offline = new MenuEntry(Lang.T("Offline"));
        offline.Selected += (_, _) => ScreenManager.AddScreen(new NewGameScreen(mapSize, land), ControllingPlayer);
        var online = new MenuEntry(Lang.T("Online"));
        online.Selected += (_, _) => ScreenManager.AddScreen(new OnlineScreen(mapSize: mapSize, land: land), ControllingPlayer);
        var back = new MenuEntry(Lang.T("Zurück"));
        back.Selected += OnCancel;
        MenuEntries.Add(offline);
        MenuEntries.Add(online);
        MenuEntries.Add(back);
    }
}
