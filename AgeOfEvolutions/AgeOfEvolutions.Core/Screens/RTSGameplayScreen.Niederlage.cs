using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Audio;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Age = AoE.Core.Economy.Age;
using BuildingType = AoE.Core.Entities.BuildingType;
using MarketPrices = AoE.Core.Economy.MarketPrices;
using Resource = AoE.Core.Entities.Resource;
using ResourcePool = AoE.Core.Economy.ResourcePool;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Spielende (Niederlage): sichert zu, dass der End-Screen nur ein
    // einziges Mal aufgebaut wird, auch wenn CheckDefeat() mehrere Frames
    // hintereinander denselben Zustand sieht.
    private bool _gameOverShown;

    /// <summary>
    /// Niederlage, Kernregel — der erste Treffer zählt:
    /// (1) Kein eigenes Stadtzentrum mehr (fertig ODER im Bau): das TC ist das
    ///     einzige Gebäude, das neue Dorfbewohner produziert, und ein zweites
    ///     lässt sich nicht bauen (PlaceBuildingFor sperrt das) — der Verlust
    ///     ist endgültig.
    /// (2) Dead-End: weder ein lebender Dorfbewohner noch ein Soldat, kein eigenes
    ///     Gebäude bildet gerade aus, kein fertiges eigenes Gebäude kann eine Einheit
    ///     aus Products bezahlen, die es im Zeitalter <paramref name="age"/> schon gibt,
    ///     und auch der Markt hilft nicht (kein fertiger Markt, oder weder eine Reliquie
    ///     in einem eigenen Kloster noch genug Gold für ein Los Nahrung nach Verkauf
    ///     von Holz und Stein). Dann ist nichts mehr zu tun: niemand sammelt, baut,
    ///     repariert oder kämpft, und keine Produktion ist möglich.
    /// Reine Logik, ohne MonoGame, damit die Regel in tools/spielablauf und
    /// tests/AoE.Tests ohne ScreenManager geprüft werden kann.
    /// <paramref name="resources"/> ist der ResourcePool des Spielers,
    /// <paramref name="market"/> die Marktkurse (null = kein Handel möglich).
    /// Rückgabe-Vertrag: [0,1] = Owner-Id des Verlierers, oder -1 wenn niemand
    /// verloren hat.
    /// </summary>
    internal static int DefeatRule(IEnumerable<Unit> units, IEnumerable<Building> buildings, int playerId,
                                   ResourcePool resources, MarketPrices market, Age age, IEnumerable<Relic> relics)
    {
        bool hasTC = false, hasMarket = false, training = false, affordable = false;
        foreach (var b in buildings)
        {
            if (b.OwnerId != playerId) continue;
            if (b.Core.BuildingType == BuildingType.TownCenter) hasTC = true;
            if (b.Core.BuildingType == BuildingType.Market && b.IsComplete) hasMarket = true;
            if (b.Training.Count > 0) training = true;
            if (b.IsComplete && resources != null && Products.Any(p => p.Building == b.Core.BuildingType && p.From <= age && resources.HasEnough(p.Cost))) affordable = true;
        }

        // (1) Kein Dorfzentrum = verloren.
        if (!hasTC)
            return playerId;

        // (2) Dead-End: erst die eigenen Einheiten zählen.
        int dorf = 0, soldaten = 0;
        foreach (var u in units)
        {
            if (u.OwnerId != playerId) continue;
            if (u.Type == UnitType.Villager) dorf++;
            else soldaten++;
        }
        if (dorf > 0 || soldaten > 0)
            return -1;   // Es lebt noch etwas → weiter.
        if (training || affordable) return -1;   // Kosten der laufenden Ausbildung sind schon bezahlt.

        // Kein Dorf und keine Soldaten: geht ein neuer Dorfbewohner noch?
        if (resources != null && resources[Resource.Food] >= VillagerCost[Resource.Food])
            return -1;   // Ja, direkt ausbilden.

        if (hasMarket && relics != null && relics.Any(r => r.Home != null && r.Home.OwnerId == playerId)) return -1;   // Gold für Nahrung kommt von selbst.
        // Oder über den Markt: Holz/Stein verkaufen → Gold → ein Los Nahrung.
        if (hasMarket && market != null && resources != null)
        {
            int gold = resources[Resource.Gold]
                + (resources[Resource.Wood] / MarketPrices.LOT) * market.SellGain(Resource.Wood)
                + (resources[Resource.Stone] / MarketPrices.LOT) * market.SellGain(Resource.Stone);
            if (gold >= market.BuyCost(Resource.Food))
                return -1;   // Ja, über den Markt auffrischen.
        }

        return playerId;   // Echte Sackgasse → verloren.
    }

    /// <summary>
    /// Niederlag-Prüfung im Frame: ruft die Kernregel für beide Spieler
    /// auf und zeigt bei Treffer den End-Screen (nur wenn ScreenManager
    /// vorhanden ist, sonst bricht Headless-Tests ab). Einmal pro Spiel —
    /// _gameOverShown sichert das.
    /// </summary>
    internal void CheckDefeat()
    {
        if (_gameOverShown) return;

        // Der erste Treffer zählt.
        int loser = DefeatRule(units, tileMap.Buildings, 0, player1.Resources, tileMap.Market, player1.Ages.Current, tileMap.Relics);
        if (loser < 0) loser = DefeatRule(units, tileMap.Buildings, 1, player2.Resources, tileMap.Market, player2.Ages.Current, tileMap.Relics);
        if (loser < 0) return;

        _gameOverShown = true;
        int winnerId  = loser == 0 ? 1 : 0;
        Winner = winnerId;
        var winnerName = (winnerId == 0 ? player1 : player2).Name;
        var loserName  = (loser   == 0 ? player1 : player2).Name;

        // Musik: der Sieg- bzw. Niederlage-Einspieler unterbricht das laufende Lied
        // (docs/Musikliste.md, optional). Fehlt die Datei, bleibt es still.
        _music.PlayEinspieler(winnerId == 0 ? GameMusic.SIEG : GameMusic.NIEDERLAGE, GameMusicVolume());

        try
        {
            ShowHudMessage(Lang.F("{0} hat verloren - {1} gewonnen!", loserName, winnerName));
            ScreenManager?.AddScreen(EndScreen(winnerId), null);
        }
        catch (System.Exception ex)
        {
            // Headless-Tests haben keinen ScreenManager — die Regel selbst
            // hat schon funktioniert; nur die Anzeige fehlt.
            System.Diagnostics.Debug.WriteLine($"[CheckDefeat] Anzeige fehlte: {ex.Message}");
        }
    }

    /// <summary>Der Bildschirm am Spielende: Siegbild, wenn Spieler 0 gewonnen hat, sonst das der Niederlage.</summary>
    internal GameOverScreen EndScreen(int winnerId)
    {
        var winnerName = (winnerId == 0 ? player1 : player2).Name;
        var loserName  = (winnerId == 0 ? player2 : player1).Name;
        // Ohne Dorfzentrum oder in der Sackgasse (DefeatRule 1 und 2): der Text nennt den wahren Grund
        bool hasTownCenter = tileMap.Buildings.Any(b => b.OwnerId != winnerId && b.Core.BuildingType == BuildingType.TownCenter);
        return new GameOverScreen(
            Lang.F("{0} gewonnen!", winnerName),
            hasTownCenter
                ? Lang.F("{0} hat keine Leute mehr und kann keine neuen ausbilden.", loserName)
                : Lang.F("{0}s Dorfzentrum ist zerstört - ein zweites ließ sich nicht bauen.", loserName),
            winnerId == 0);
    }
}
