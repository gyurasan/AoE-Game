using System;
using System.Collections.Generic;
using System.Linq;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Arbeitswege (Nutzer 2026-12-25): „Eigentlich sollten sie nur von Gebäude zu Gebäude führen und stellen welche die
/// Dorfbewohner wirklich häufig ablaufen. Beispiel: Bei Holz zur lagerstelle. Oder Bei Feldern zu Stadtzentrum oder
/// Mühle“, „kurze Strassen die nirgends hinführen sollten wir vermeiden“. Gezählt werden deshalb Ablieferungen, nicht
/// Tritte: Kommt oft genug Ware aus derselben Ecke zum selben Gebäude, entsteht die ganze Strecke auf einmal, in der
/// Dunklen Zeit als Trampelpfad, danach als Weg.
/// </summary>
public partial class TileMap
{
    /// <summary>So viele Ablieferungen aus derselben Ecke zum selben Gebäude machen einen Weg.</summary>
    public const int DELIVERIES_FOR_ROAD = 20;

    /// <summary>Seitenlänge einer Ecke in Kacheln: Quellen darin zählen zusammen.</summary>
    public const int WORK_BLOCK = 4;

    /// <summary>Liegt die Quelle so nah (Kacheln) am Gebäude, lohnt kein Weg.</summary>
    public const int WORK_ROAD_MIN = 3;

    /// <summary>Liegt schon ein Weg so nah (Kacheln) an der Quelle, kommt kein neuer dazu.</summary>
    public const int WORK_ROAD_NEAR = 2;

    /// <summary>So viele Sekunden vergehen, bis an jedem losen Wegende eine weitere Kachel zuwächst.</summary>
    public const float ROAD_REGROW_SECONDS = 15f;

    /// <summary>Liegt eine Quelle oder ein Feld so nah (Kacheln) am Wegende, bleibt der Weg.</summary>
    public const int WORK_ROAD_KEEP = 5;

    private float _roadRegrow;

    private readonly Dictionary<(int BlockX, int BlockY, int X, int Y), int> _deliveries = new();

    /// <summary>Die Zählerstände für den Spielstand: Ecke, linke obere Kachel des Gebäudes, Ablieferungen.</summary>
    internal IEnumerable<int[]> DeliveryCounts()
        => _deliveries.Select(d => new[] { d.Key.BlockX, d.Key.BlockY, d.Key.X, d.Key.Y, d.Value });

    internal void RestoreDeliveries(IEnumerable<int[]> counts)
    {
        _deliveries.Clear();
        foreach (var c in counts ?? Enumerable.Empty<int[]>())
            if (c is { Length: 5 })
                _deliveries[(c[0], c[1], c[2], c[3])] = c[4];
    }

    /// <summary>
    /// Wege, die ins Leere führen, wachsen langsam zu (Nutzer 2026-12-25, etwa nach dem Abholzen eines Waldes): alle
    /// <see cref="ROAD_REGROW_SECONDS"/> Sekunden verschwindet an jedem losen Ende eine Kachel, bis zur nächsten
    /// Kreuzung oder bis ans Gebäude. Straßen von Gebäude zu Gebäude haben kein loses Ende und bleiben.
    /// </summary>
    public void RegrowRoads(float dt)
    {
        _roadRegrow += dt;
        if (_roadRegrow < ROAD_REGROW_SECONDS)
            return;
        _roadRegrow = 0f;
        var ends = new List<Tile>();
        for (int x = 0; x < Width; x++)
            for (int y = 0; y < Height; y++)
                if (IsRoad(x, y) && LeadsNowhere(x, y))
                    ends.Add(GetTile(x, y));
        foreach (var tile in ends)
        {
            tile.Wear = 0f;
            tile.RoadLevel = 0;
        }
    }

    private bool IsRoad(int x, int y) => GetTile(x, y) is { } t && (t.IsPath || t.RoadLevel > 0);

    /// <summary>
    /// Ein loses Wegende: höchstens ein Nachbar ist Weg, kein Gebäude grenzt an, und im Umkreis von
    /// <see cref="WORK_ROAD_KEEP"/> Kacheln gibt es weder Quelle noch Feld. Eine einzelne Kachel ohne Nachbarn bleibt nur
    /// zwischen zwei Gebäuden. Ältere Wege hängen teils nur über Eck zusammen: führt der Weg schräg zu einer anderen
    /// Kachel weiter als der des einen Nachbarn, ist hier kein Ende.
    /// </summary>
    private bool LeadsNowhere(int x, int y)
    {
        int next = (IsRoad(x + 1, y) ? 1 : 0) + (IsRoad(x - 1, y) ? 1 : 0) + (IsRoad(x, y + 1) ? 1 : 0) + (IsRoad(x, y - 1) ? 1 : 0);
        if (next > 1)
            return false;
        int corners = 0;
        for (int dx = -1; dx <= 1; dx += 2)
            for (int dy = -1; dy <= 1; dy += 2)
                if (IsRoad(x + dx, y + dy) && !IsRoad(x + dx, y) && !IsRoad(x, y + dy))
                    corners++;
        next += corners;
        if (next > 1 || Buildings.Count(b => InRing(b, x, y)) >= 2 - next)
            return false;
        for (int sx = x - WORK_ROAD_KEEP; sx <= x + WORK_ROAD_KEEP; sx++)
            for (int sy = y - WORK_ROAD_KEEP; sy <= y + WORK_ROAD_KEEP; sy++)
                if (GetTile(sx, sy) is { } t && (t.Farm || (t.Animal == null && t.ResourceType != null && t.ResourceAmount > 0)))
                    return false;
        return true;
    }

    /// <summary>Macht die Kachel zum Trampelpfad und hebt sie mindestens auf die Weg-Stufe <paramref name="level"/> (0 = nur Pfad).</summary>
    public void LayPath(int x, int y, int level)
    {
        if (GetTile(x, y) is not { } tile || tile.Type == TileType.Water)
            return;
        tile.Wear = Math.Max(tile.Wear, ROAD_WEAR_MIN);
        tile.RoadLevel = Math.Max(tile.RoadLevel, level);
    }

    /// <summary>
    /// Ein Dorfbewohner hat Ware von der Quelle (sourceX, sourceY) bei <paramref name="to"/> abgeliefert. Nach
    /// <see cref="DELIVERIES_FOR_ROAD"/> Ablieferungen aus derselben Ecke entsteht der Weg von der Quelle bis an das
    /// Gebäude; vorhandene Wege nutzt er mit. Keiner entsteht, wenn die Quelle nah am Gebäude liegt oder ein Weg schon
    /// an ihr vorbeiführt. Rückgabe: die Zahl der Kacheln, die neu Pfad oder Weg wurden.
    /// </summary>
    public int NoteDelivery(Building to, int sourceX, int sourceY, int level)
    {
        var key = (sourceX / WORK_BLOCK, sourceY / WORK_BLOCK, to.X, to.Y);
        int count = _deliveries.GetValueOrDefault(key) + 1;
        if (count < DELIVERIES_FOR_ROAD)
        {
            _deliveries[key] = count;
            return 0;
        }
        _deliveries.Remove(key);

        int gapX = Math.Max(0, Math.Max(to.X - sourceX, sourceX - (to.X + to.Width - 1)));
        int gapY = Math.Max(0, Math.Max(to.Y - sourceY, sourceY - (to.Y + to.Height - 1)));
        if (Math.Max(gapX, gapY) <= WORK_ROAD_MIN)
            return 0;
        for (int x = sourceX - WORK_ROAD_NEAR; x <= sourceX + WORK_ROAD_NEAR; x++)
            for (int y = sourceY - WORK_ROAD_NEAR; y <= sourceY + WORK_ROAD_NEAR; y++)
                if (GetTile(x, y) is { } t && (t.IsPath || t.RoadLevel > 0))
                    return 0;

        // Beginn: die nächsten freien Kacheln um die Quelle (ein Feld und ein Baum tragen selbst keinen Weg)
        var starts = new List<(int X, int Y)>();
        for (int r = 1; r <= WORK_ROAD_MIN && starts.Count == 0; r++)
            for (int x = sourceX - r; x <= sourceX + r; x++)
                for (int y = sourceY - r; y <= sourceY + r; y++)
                    if (Math.Max(Math.Abs(x - sourceX), Math.Abs(y - sourceY)) == r && CanCarryRoad(x, y))
                        starts.Add((x, y));

        int laid = 0;
        foreach (var (x, y) in RoadRoute(starts, new List<Building> { to }, to))
        {
            var tile = GetTile(x, y);
            if (!tile.IsPath && tile.RoadLevel == 0) laid++;
            LayPath(x, y, level);
        }
        return laid;
    }
}
