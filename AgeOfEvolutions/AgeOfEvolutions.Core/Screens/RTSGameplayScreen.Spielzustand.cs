using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Kurzer Hinweis oben in der Mitte, etwa „Nicht genug Nahrung"
    private string hudMessage;

    private const float HUD_MESSAGE_SECONDS = 2.5f;

    private float _gatherSpeed = 1f;

    private int _populationCap = AoE.Core.Economy.Population.DEFAULT_LIMIT;

    internal Data.Player PlayerOf(Unit unit) => unit.OwnerId == 0 ? player1 : player2;

    /// <summary>Das Hauptzentrum eines Spielers: sein erstes fertiges Stadtzentrum, ohne fertiges die erste
    /// Baustelle, sonst null.</summary>
    internal Building TownCenterOf(int ownerId)
        => tileMap.Buildings.FirstOrDefault(b => b.OwnerId == ownerId && b.IsComplete
                                               && b.Core.BuildingType == BuildingType.TownCenter)
           ?? tileMap.Buildings.FirstOrDefault(b => b.OwnerId == ownerId
                                               && b.Core.BuildingType == BuildingType.TownCenter);

    /// <summary>Steigt der Besitzer gerade in diesem Gebäude auf? Nur das Hauptzentrum ist damit
    /// beschäftigt, weitere Stadtzentren arbeiten weiter.</summary>
    internal bool IsAdvancing(Building b)
        => (b.OwnerId == 0 ? player1 : player2).Ages.IsResearching
           && b.Core.BuildingType == BuildingType.TownCenter && b == TownCenterOf(b.OwnerId);

    /// <summary>Darf der Besitzer das Gebäude abreißen? Ein Stadtzentrum nur, solange ein anderes fertig ist.</summary>
    internal bool CanDemolish(Building b)
        => b.Core.BuildingType != BuildingType.TownCenter
           || tileMap.Buildings.Any(o => o != b && o.OwnerId == b.OwnerId && o.IsComplete
                                         && o.Core.BuildingType == BuildingType.TownCenter);

    /// <summary>
    /// Liest die Menü-Einstellungen (Hauptmenü → Einstellungen) in die
    /// Einstellbaren-Spielwerte-Felder ein. Aufruf in LoadContent, WÄHREND die
    /// Welt noch steht: ohne ScreenManager oder Dienst (headless-Tools) bleibt
    /// alles bei den Default-Werten, also genau dem bisherischen Verhalten.
    /// </summary>
    private void ApplyStoredGameSettings()
    {
        try
        {
            if (ScreenManager?.Game is null)
                return;
            var manager = ScreenManager.Game.Services
                .GetService<AgeOfEvolutions.Core.Settings.SettingsManager<AgeOfEvolutions.Core.Settings.AgeOfEvolutionsSettings>>();
            _settingsManager = manager;
            if (manager?.Settings is { } settings)
                ApplyGameSettings(settings);
        }
        catch (Exception)
        {
            // Kein ScreenManager, kein Dienst, kaputtes settings.json: der
            // bisherige Stand (Defaults) bleibt — das Spiel startet trotzdem.
        }
    }

    /// <summary>
    /// Setzt die Einstellbaren-Spielwerte aus einer Settings-Instanz. Reine
    /// Zuweisung, keine Welt — internal, damit tools/spielablauf und tests mit
    /// Reflection gezielt Stufen prüfen können (z. B. dass 150 % Tempo auch
    /// 1,5-mal so schnell ist).
    /// </summary>
    internal void ApplyGameSettings(AgeOfEvolutions.Core.Settings.AgeOfEvolutionsSettings s)
    {
        ApplyVolumeSettings(s);
        // 0 Defense, 1 Normal, 2 This is Sparta (ältere Einstellungen: 3 Extrem = Sparta)
        _aiProfile = AoE.Core.Ai.AiProfile.ForLevel(s.AiDifficulty);
        _capital = s.StartingCapital switch
        {
            0 => AoE.Core.Economy.StartingCapital.Arm,
            2 => AoE.Core.Economy.StartingCapital.Reich,
            _ => AoE.Core.Economy.StartingCapital.Normal,
        };
        _populationCap = Math.Max(1, s.PopulationCap);
        _unitSpeed = Math.Max(0.1f, s.UnitSpeed / 100f);
        _gatherSpeed = Math.Max(0.1f, s.GatherSpeed / 100f);
        _productionSpeed = Math.Max(0.1f, s.ProductionSpeed / 100f);
        _seasonYearMinutes = Math.Max(0, s.SeasonYearMinutes);
    }

    // Die Einstellungen des Spiels (Dienst), gemerkt in ApplyStoredGameSettings: die Lautstärken liest
    // Update daraus in jedem Bild neu; alles andere gilt ab dem nächsten Spiel
    private AgeOfEvolutions.Core.Settings.SettingsManager<AgeOfEvolutions.Core.Settings.AgeOfEvolutionsSettings> _settingsManager;

    private void ShowHudMessage(string text)
    {
        hudMessage = text;
        hudMessageTimer = HUD_MESSAGE_SECONDS;
    }

    /// <summary>
    /// Rückt die Jahreszeit zur Spielzeit vor (JZ3). Beginnt ein Winter, erfriert die Ernte auf
    /// allen Feldern; trug eines Getreide, sagt es die Leiste.
    /// </summary>
    internal void UpdateSeasons()
    {
        var before = tileMap.Season;
        // JZ6: festhalten, wie das Getreide vor dem Frost stand - es welkt danach noch sichtbar
        if (AoE.Core.World.SeasonRules.FrostAtWinterStart(tileMap.Season, tileMap.Seasons.At(_gameSeconds), tileMap.Climate))
            RememberWheatBeforeFrost();
        else if (_frostWheat != null && _gameSeconds - _frostAt >= FROST_WITHER_SECONDS)
            _frostWheat = null;
        if (tileMap.UpdateSeason(_gameSeconds) > 0)
            ShowHudMessage(Lang.T("Frost – die Ernte ist erfroren. Gesät wird erst wieder im Frühling"));
        // Eis, das trägt: im Winter über den See, bricht es im Frühling, ertrinkt, wer noch darauf steht
        if (tileMap.UpdateLakeIce(_gameSeconds))
            DrownOnBrokenIce();
        else if (before == AoE.Core.World.Season.Winter && tileMap.Season == AoE.Core.World.Season.Spring
                 && tileMap.LakeIceHolds && units.Any(u => u.OwnerId == 0 && OnLake(u)))
            ShowHudMessage(Lang.T(ICE_THAW_MESSAGE));
    }

    /// <summary>Warnung bei Frühlingsbeginn, wenn eigene Einheiten auf dem Eis stehen.</summary>
    internal const string ICE_THAW_MESSAGE = "Das Eis taut – runter vom See, bevor es bricht";

    /// <summary>Hinweis, warum im Winter keine Farm geht, mit der Zeit bis zum Frühling (JZ3).</summary>
    private string WinterFarmMessage()
    {
        double rest = tileMap.Seasons.SecondsUntil(AoE.Core.World.Season.Spring, _gameSeconds);
        var span = TimeSpan.FromSeconds(Math.Ceiling(double.IsFinite(rest) ? rest : 0));
        return Lang.F("Im Winter wird nicht gesät – Frühling in {0}:{1:00}", (int)span.TotalMinutes, span.Seconds);
    }
}
