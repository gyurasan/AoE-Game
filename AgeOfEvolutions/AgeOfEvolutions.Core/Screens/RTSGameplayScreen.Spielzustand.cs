using System;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Kurzer Hinweis oben in der Mitte, etwa „Nicht genug Nahrung"
    private string hudMessage;

    private const float HUD_MESSAGE_SECONDS = 2.5f;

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
        if (_online != null)
            return;   // die Regeln dieses Spiels bestimmt der Server
        sim._populationCap = Math.Max(1, s.PopulationCap);
        sim._unitSpeed = Math.Max(0.1f, s.UnitSpeed / 100f);
        sim._gatherSpeed = Math.Max(0.1f, s.GatherSpeed / 100f);
        sim._productionSpeed = Math.Max(0.1f, s.ProductionSpeed / 100f);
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
}
