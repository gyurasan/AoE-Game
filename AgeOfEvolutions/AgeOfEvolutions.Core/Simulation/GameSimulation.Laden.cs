namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>Das Bild asset im Ordner des Zeitalters age: aus Gebaeude/haus wird Gebaeude/feudal/haus.</summary>
    internal static string AgeAsset(string asset, int age)
        => asset.Replace("Gebaeude/", "Gebaeude/" + AgeFolders[age] + "/");

    /// <summary>
    /// Das Bild asset im ägyptischen Satz des Zeitalters age (AG, Nutzer 2026-12-21: „in Egypt als Wunder eine
    /// Pyramide … und die Gebäude mehr nach egypten aussehen“): aus Gebaeude/haus wird Gebaeude/aegypten/feudal/haus.
    /// </summary>
    internal static string EgyptAsset(string asset, int age)
        => asset.Replace("Gebaeude/", "Gebaeude/aegypten/" + AgeFolders[age] + "/");

    /// <summary>
    /// Der Name, unter dem Tür, Fahne und Kamin des im Zeitalter age gezeichneten Gebäudebilds stehen: auf der
    /// Ägypten-Karte EgyptAsset, sonst AgeAsset.
    /// </summary>
    internal string StyleAgeAsset(string asset, int age)
        => _mapStyle == Data.MapStyle.Egypten ? EgyptAsset(asset, age) : AgeAsset(asset, age);
}
