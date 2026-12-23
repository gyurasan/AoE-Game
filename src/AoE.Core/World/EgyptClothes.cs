namespace AoE.Core.World;

/// <summary>
/// Ägyptische Kleidung der Menschen (Nutzer 2026-12-22: „die gebäude sind zwar egyptisch aber die Soldaten und
/// dorfbewohner sehen nicht so aus“): auf der Ägypten-Karte trägt jede Figur ihren ägyptischen Bildsatz unter
/// <see cref="FOLDER"/> - je Figur ganz oder gar nicht (<see cref="WinterClothes.CompleteSet{T}"/>), sonst bleibt
/// sie europäisch. Belagerungswaffen und Schiffe haben keinen.
/// </summary>
public static class EgyptClothes
{
    /// <summary>Ordner des ägyptischen Bildsatzes im Content.</summary>
    public const string FOLDER = "Einheiten/aegypten/";

    /// <summary>
    /// Das ägyptische Bild zu einem Figurenbild: "Einheiten/" + rest wird FOLDER + rest
    /// (Einheiten/feudal/dorfbewohner_holz1_rot wird Einheiten/aegypten/feudal/dorfbewohner_holz1_rot).
    /// VERTRAG: null, wenn asset null ist, nicht genau (Groß-/Kleinschreibung zählt) mit "Einheiten/" beginnt,
    /// danach nichts mehr kommt oder schon mit FOLDER beginnt.
    /// </summary>
    public static string? EgyptAsset(string? asset)
    {
        if (asset is null ||
            !asset.StartsWith("Einheiten/", System.StringComparison.Ordinal) ||
            asset.StartsWith(FOLDER, System.StringComparison.Ordinal))
        {
            return null;
        }

        var rest = asset.Substring("Einheiten/".Length);
        return rest.Length == 0 ? null : FOLDER + rest;
    }
}
