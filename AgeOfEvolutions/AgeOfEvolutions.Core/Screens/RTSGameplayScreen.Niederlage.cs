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
    /// (1) Kein eigenes Stadtzentrum mehr (fertig ODER im Bau): nur dort entstehen
    ///     Dorfbewohner.
    /// (2) Sackgasse: kein lebender Dorfbewohner und kein Weg zu einem neuen. Soldaten
    ///     zählen nicht (Nutzer 2026-12-25). Ein Weg zu neuen braucht ein fertiges
    ///     Stadtzentrum und dazu eines davon: ein Dorfbewohner oder Fischerboot in
    ///     Ausbildung oder bezahlbar, ein lebendes Fischerboot mit fertigem Hafen
    ///     (es bringt Nahrung), oder ein fertiger Markt mit einer Reliquie in einem
    ///     eigenen Kloster oder mit genug Gold für ein Los Nahrung nach Verkauf von
    ///     Holz und Stein.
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
        bool hasTC = false, readyTC = false, hasMarket = false, hasDock = false, coming = false;
        foreach (var b in buildings)
        {
            if (b.OwnerId != playerId) continue;
            var type = b.Core.BuildingType;
            if (type == BuildingType.TownCenter)
            {
                hasTC = true;
                readyTC |= b.IsComplete;
            }
            if (type == BuildingType.Market && b.IsComplete) hasMarket = true;
            if (type == BuildingType.Dock && b.IsComplete) hasDock = true;
            // Ein Dorfbewohner oder ein Fischerboot kommt noch: schon bezahlt oder bezahlbar
            if (b.Training.Units.Any(BringsPeople)) coming = true;
            if (b.IsComplete && resources != null && Products.Any(p => p.Building == type && BringsPeople(p.Unit) && p.From <= age && resources.HasEnough(p.Cost))) coming = true;
        }

        // (1) Kein Dorfzentrum = verloren.
        if (!hasTC)
            return playerId;

        // (2) Sackgasse: Soldaten zählen nicht, nur wer arbeitet oder Nahrung bringt.
        bool fishing = false;
        foreach (var u in units)
        {
            if (u.OwnerId != playerId) continue;
            if (u.Type == UnitType.Villager) return -1;   // Es arbeitet noch jemand → weiter.
            if (u.Type == UnitType.FishingBoat) fishing = true;
        }
        if (!readyTC) return playerId;   // Niemand baut die Baustelle fertig.
        if (coming || (fishing && hasDock)) return -1;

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

    /// <summary>Einheiten, mit denen es weitergeht: Dorfbewohner, und Fischerboote für deren Nahrung.</summary>
    private static bool BringsPeople(UnitType type) => type is UnitType.Villager or UnitType.FishingBoat;

    // Wer zuletzt ausgeschieden ist: die Meldung am Spielende nennt ihn
    private int _lastDefeated = -1;

    /// <summary>
    /// Niederlage im Frame: Wen die Kernregel trifft, der scheidet aus. Sind danach noch mindestens zwei übrig,
    /// geht es ohne ihn weiter (<see cref="Eliminate"/>). Der Letzte gewinnt - bei zwei Spielern also sofort der
    /// andere -, und der End-Screen kommt (nur mit ScreenManager, in Tests ohne Fenster fehlt er).
    /// Verliert der Spieler am Bildschirm (Spieler 0, außer mit <see cref="BothSidesAi"/>), ist das Spiel immer zu
    /// Ende, auch ohne Sieger: Die Computergegner spielen es nicht unter sich aus (Nutzer 2026-12-25).
    /// Einmal pro Spiel - _gameOverShown sichert das.
    /// </summary>
    internal void CheckDefeat()
    {
        if (_gameOverShown) return;

        for (int i = 0; i < players.Length; i++)
        {
            var player = players[i];
            if (player.Defeated
                || DefeatRule(units, tileMap.Buildings, i, player.Resources, tileMap.Market, player.Ages.Current, tileMap.Relics) < 0)
                continue;
            player.Defeated = true;
            _lastDefeated = i;
            if (players.Count(p => !p.Defeated) == 1)
            {
                EndGame(System.Array.FindIndex(players, p => !p.Defeated));
                return;
            }
            if (i == 0 && !BothSidesAi)
            {
                EndGame(null);
                return;
            }
            Eliminate(i);
        }
    }

    /// <summary>
    /// Ein Spieler scheidet aus, die anderen spielen weiter: Seine KI hört auf, seine übrigen Einheiten und
    /// Gebäude fallen, und er sieht ab jetzt die ganze Karte.
    /// </summary>
    private void Eliminate(int owner)
    {
        ActivateAi(null, owner);
        foreach (var u in units.Where(u => u.OwnerId == owner).ToList())
            if (units.Contains(u))
                DestroyUnit(u);
        foreach (var b in tileMap.Buildings.Where(b => b.OwnerId == owner).ToList())
            DestroyBuilding(b);
        tileMap.RevealTo(owner);
        ShowHudMessage(Lang.F("{0} ist ausgeschieden", PlayerLabel(owner)));
    }

    /// <summary>Das Spiel ist zu Ende. <paramref name="winnerId"/> null: Der Spieler hat verloren, mehrere Gegner sind noch übrig.</summary>
    private void EndGame(int? winnerId)
    {
        _gameOverShown = true;
        Winner = winnerId;

        // Musik: der Sieg- bzw. Niederlage-Einspieler unterbricht das laufende Lied
        // (docs/Musikliste.md, optional). Fehlt die Datei, bleibt es still.
        _music.PlayEinspieler(winnerId == 0 ? GameMusic.SIEG : GameMusic.NIEDERLAGE, GameMusicVolume());

        try
        {
            ShowHudMessage(winnerId is { } winner
                ? Lang.F("{0} hat verloren - {1} gewonnen!", PlayerLabel(_lastDefeated), PlayerLabel(winner))
                : Lang.T("Du hast verloren"));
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
    internal GameOverScreen EndScreen(int? winner)
    {
        if (winner is not { } winnerId)
            return new GameOverScreen(Lang.T("Du hast verloren"), DefeatReason(0), false);

        string title = Lang.F("{0} gewonnen!", PlayerLabel(winnerId));
        if (players.Length > 2)
            return new GameOverScreen(title, Lang.F("{0} ist als Einziger übrig.", PlayerLabel(winnerId)), winnerId == 0);

        return new GameOverScreen(title, DefeatReason(1 - winnerId), winnerId == 0);
    }

    /// <summary>Warum <paramref name="owner"/> verloren hat - ohne Dorfzentrum oder in der Sackgasse (DefeatRule 1 und 2).</summary>
    private string DefeatReason(int owner)
        => tileMap.Buildings.Any(b => b.OwnerId == owner && b.Core.BuildingType == BuildingType.TownCenter)
            ? Lang.F("{0} hat keine Dorfbewohner mehr und kann keine neuen ausbilden.", players[owner].Name)
            : Lang.F("{0} hat kein Dorfzentrum mehr.", players[owner].Name);
}
