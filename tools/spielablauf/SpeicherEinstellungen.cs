using AgeOfEvolutions.Core.Settings;

// Eigene Datei: als Typ mitten zwischen den Prüffunktionen von Program.cs brach er den Build
// (CS8803 - Anweisungen der obersten Ebene müssen vor Typdeklarationen stehen).

/// <summary>Einstellungen nur im Speicher: die Prüfung schreibt nicht in die echte settings.json.</summary>
sealed class SpeicherEinstellungen : ISettingsStorage
{
    public AgeOfEvolutionsSettings Gespeichert;
    public string SettingsFileName { get; set; } = "settings.json";
    public void SaveSettings<T>(T settings) where T : new()
        => Gespeichert = System.Text.Json.JsonSerializer.Deserialize<AgeOfEvolutionsSettings>(System.Text.Json.JsonSerializer.Serialize(settings));
    public T LoadSettings<T>() where T : new() => new T();
    public bool SettingsExist() => false;
}
