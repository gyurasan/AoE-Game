using System;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Settings;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Screens;

/// <summary>
/// Die Frage nach „Neues Spiel“ → „Offline“ (Nutzer 2026-12-25: „das gefragt wird wenn man ein Spiel startet (lokal) wieviele
/// Gegner es haben soll“): 1 bis 7 Gegner, darunter „Zurück“. Die Wahl startet das Spiel und wird gemerkt.
/// Passen so viele Spieler nicht auf die gewählte Karte, startet „Kontinent“ - der Eintrag sagt es vorher.
/// </summary>
internal class NewGameScreen : MenuScreen
{
    private readonly MapSize mapSize;
    private readonly MapStyle land;

    public NewGameScreen(MapSize mapSize, MapStyle land)
        : base(Lang.T("Wie viele Gegner?"))
    {
        this.mapSize = mapSize;
        this.land = land;
        for (int opponents = 1; opponents < Player.MAX_PLAYERS; opponents++)
        {
            int chosen = opponents;
            var entry = new MenuEntry(EntryText(mapSize, opponents));
            entry.Selected += (sender, e) => Start(chosen, e.PlayerIndex);
            MenuEntries.Add(entry);
        }
        var back = new MenuEntry(Lang.T("Zurück"));
        back.Selected += OnCancel;
        MenuEntries.Add(back);
    }

    /// <summary>„3 Gegner“, und wenn dafür eine größere Karte nötig ist, welche.</summary>
    internal static string EntryText(MapSize mapSize, int opponents)
    {
        string text = Lang.F("{0} Gegner", opponents);
        var size = MapSizes.ForPlayers(mapSize, opponents + 1);
        return size == mapSize ? text : text + " - " + Lang.F("Karte: {0}", Lang.T(MapSizes.Name(size)));
    }

    private SettingsManager<AgeOfEvolutionsSettings> Settings
        => ScreenManager.Game.Services.GetService<SettingsManager<AgeOfEvolutionsSettings>>();

    public override void LoadContent()
    {
        base.LoadContent();
        // Die Auswahl steht auf der Zahl vom letzten Mal
        SelectEntry(Math.Clamp(Settings?.Settings.Opponents ?? 1, 1, Player.MAX_PLAYERS - 1) - 1);
    }

    private void Start(int opponents, PlayerIndex playerIndex)
    {
        if (Settings is { } settings)
        {
            settings.Settings.Opponents = opponents;
            settings.Save();
        }
        // Über den Ladebildschirm: das Menü blendet aus, bevor die Karte entsteht
        LoadingScreen.Load(ScreenManager, true, ControllingPlayer ?? playerIndex,
                           new RTSGameplayScreen(MapSizes.ForPlayers(mapSize, opponents + 1), land, opponents + 1));
    }
}
