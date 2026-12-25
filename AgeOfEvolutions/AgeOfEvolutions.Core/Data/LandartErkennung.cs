using System.Collections.Generic;
using System.Text.Json;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Erkennt die Landart eines Spielstands am Boden (Nutzer 2026-12-25: „Der Speicher Eintrag zeigt karte
/// Europa ist aber Viking“). Bis zum 2026-12-23 ging die Landart beim Laden verloren; wer danach wieder
/// speicherte, bekam einen Stand ohne Landart, und der gilt als Europa.
/// Gemessen an je 40 Karten je Landart und Größe: Wasser Wiking 65 bis 87 %, sonst höchstens 23 %;
/// Sand Ägypten 33 bis 73 %, sonst höchstens 10 %.
/// </summary>
internal static class LandartErkennung
{
    private const float WIKING_WASSER = 0.45f;
    private const float AEGYPTEN_SAND = 0.25f;

    /// <summary>Die Landart aus den Kacheln eines gelesenen Spielstands.</summary>
    public static MapStyle AusKacheln(IReadOnlyCollection<TileSave> kacheln)
    {
        int wasser = 0, sand = 0;
        if (kacheln == null)
            return MapStyle.Europa;
        foreach (var k in kacheln)
        {
            var boden = k.GroundType ?? k.Type;
            if (boden == TileType.Water) wasser++;
            else if (boden == TileType.Sand) sand++;
        }
        return AusAnteilen(kacheln.Count, wasser, sand);
    }

    /// <summary>Dasselbe aus dem rohen JSON-Feld „Tiles“, für die Liste der Spielstände.</summary>
    public static MapStyle AusKacheln(JsonElement kacheln)
    {
        if (kacheln.ValueKind != JsonValueKind.Array)
            return MapStyle.Europa;
        int anzahl = 0, wasser = 0, sand = 0;
        foreach (var k in kacheln.EnumerateArray())
        {
            anzahl++;
            if (k.ValueKind != JsonValueKind.Object)
                continue;
            // Ohne den Boden der Erzeugung (ältere Stände) gilt der Typ; Wiese wird dort weggespart
            if (!k.TryGetProperty("GroundType", out var boden) && !k.TryGetProperty("Type", out boden))
                continue;
            if (boden.ValueKind != JsonValueKind.String)
                continue;
            if (boden.ValueEquals(nameof(TileType.Water))) wasser++;
            else if (boden.ValueEquals(nameof(TileType.Sand))) sand++;
        }
        return AusAnteilen(anzahl, wasser, sand);
    }

    private static MapStyle AusAnteilen(int anzahl, int wasser, int sand)
    {
        if (anzahl == 0) return MapStyle.Europa;
        if (wasser > anzahl * WIKING_WASSER) return MapStyle.Wiking;
        return sand > anzahl * AEGYPTEN_SAND ? MapStyle.Egypten : MapStyle.Europa;
    }
}
