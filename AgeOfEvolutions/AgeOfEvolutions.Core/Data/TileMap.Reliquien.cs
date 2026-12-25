using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using RelicRules = AoE.Core.Economy.RelicRules;

namespace AgeOfEvolutions.Core.Data;

// Reliquien auf der Karte (F16). Ein neues Spiel legt sie nach der Kartenerzeugung aus (PlaceRelics);
// Anzahl und Plätze kommen aus AoE.Core RelicRules. Ein eigener Zufallsgenerator, damit die Karte
// selbst mit demselben TestSeed unverändert bleibt.
public partial class TileMap
{
    /// <summary>Auf der Wiking-Karte liegt eine Reliquie nur auf einem Landstück mit mindestens so
    /// vielen begehbaren Kacheln - dort kann ein Schiff einen Mönch absetzen.</summary>
    public const int RELIC_MIN_LAND = 20;

    private readonly Random _relicRng = TestSeed is int relicSeed ? new Random(relicSeed + 2) : new Random();

    /// <summary>Alle Reliquien dieser Karte: am Boden, beim Mönch oder im Kloster.</summary>
    public List<Relic> Relics { get; } = new List<Relic>();

    /// <summary>Würfelt für eine Bekehrung (0 bis unter 1), mit TestSeed wiederholbar.</summary>
    public double RollConversion() => _relicRng.NextDouble();

    /// <summary>Die Reliquie, die auf der Kachel am Boden liegt, oder null.</summary>
    public Relic RelicAt(int x, int y) => Relics.FirstOrDefault(r => r.OnGround && r.X == x && r.Y == y);

    /// <summary>
    /// Was <paramref name="playerId"/> über die Reliquien am Boden weiß, bleibt wie Gras und Wege (G14) beim
    /// letzten Anblick: auf einer sichtbaren Kachel stimmt es, im Nebel gilt der alte Stand. Auf Erkundetem
    /// (<paramref name="explored"/>, nach dem Laden) zählt einmal jede Reliquie als gesehen.
    /// </summary>
    public void UpdateKnownRelics(int playerId, bool explored = false)
    {
        foreach (var r in Relics)
        {
            if (r.OnGround && (IsTileVisible(r.X, r.Y, playerId) || explored && IsTileExplored(r.X, r.Y, playerId)))
                r.Seen[playerId] = new Point(r.X, r.Y);
            else if (r.Seen[playerId] is { } old && IsTileVisible(old.X, old.Y, playerId)
                     && (!r.OnGround || old != new Point(r.X, r.Y)))
                r.Seen[playerId] = null;
        }
    }

    /// <summary>Die Kacheln, auf denen <paramref name="playerId"/> Reliquien am Boden weiß.</summary>
    public IEnumerable<Point> KnownRelics(int playerId)
        => Relics.Where(r => r.Seen[playerId] != null).Select(r => r.Seen[playerId].Value);

    /// <summary>Kann hier eine Reliquie liegen? Begehbares Land (kein Eis, das taut) ohne Gebäude, Feld,
    /// Rohstoff und andere Reliquie.</summary>
    public bool FreeForRelic(int x, int y)
    {
        var t = GetTile(x, y);
        return t != null && t.Type != TileType.Water && IsWalkable(x, y) && string.IsNullOrEmpty(t.Building)
               && !t.Farm && t.ResourceType == null && t.Animal == null && RelicAt(x, y) == null;
    }

    /// <summary>
    /// Legt die Reliquien einer neuen Karte aus.
    /// VERTRAG:
    /// - Relics wird geleert; count = RelicRules.CountFor(Width, Height).
    /// - Landstücke: jede Kachel (x, y) mit IsWalkable und Type ungleich TileType.Water gehört zu genau
    ///   einem zu Fuß zusammenhängenden Stück, WalkReach(new Point(x, y), int.MaxValue). Alle Stücke
    ///   sammeln, jedes nur einmal (besuchte Kacheln merken, nicht je Kachel neu rechnen).
    /// - Erlaubt sind: auf der Wiking-Karte (Style == MapStyle.Wiking) die Kacheln aller Stücke mit
    ///   mindestens RELIC_MIN_LAND Kacheln; sonst nur die Kacheln des größten Stücks (dort liegen beide
    ///   Dörfer). Ohne ein Stück: Ende, Relics bleibt leer.
    /// - Plätze = RelicRules.ChoosePlaces(Width, Height, frei, StartPosition(0), StartPosition(1), count,
    ///   _relicRng) mit frei(x, y) = die Kachel ist erlaubt und FreeForRelic(x, y).
    /// - Je Platz eine neue Relic mit X und Y (Carrier und Home null), in der Reihenfolge der Plätze.
    /// </summary>
    public void PlaceRelics()
    {
        Relics.Clear();
        // Alle zu Fuß zusammenhängenden Landstücke, jedes einmal
        var seen = new HashSet<Point>();
        var lands = new List<HashSet<Point>>();
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                var start = new Point(x, y);
                if (seen.Contains(start) || GetTile(x, y)?.Type == TileType.Water || !IsWalkable(x, y))
                    continue;
                var land = WalkReach(start, int.MaxValue);
                seen.UnionWith(land);
                lands.Add(land);
            }
        if (lands.Count == 0)
            return;

        // Wiking: jedes Landstück, auf dem ein Schiff einen Mönch absetzen kann; sonst das größte
        var allowed = new HashSet<Point>();
        if (Style == MapStyle.Wiking)
        {
            foreach (var land in lands)
                if (land.Count >= RELIC_MIN_LAND)
                    allowed.UnionWith(land);
        }
        else
            allowed = lands.MaxBy(l => l.Count);

        var places = RelicRules.ChoosePlaces(Width, Height,
            (x, y) => allowed.Contains(new Point(x, y)) && FreeForRelic(x, y),
            StartPosition(0), StartPosition(1), RelicRules.CountFor(Width, Height), _relicRng);
        foreach (var (x, y) in places)
            Relics.Add(new Relic { X = x, Y = y });
    }

    /// <summary>
    /// Die Reliquie fällt zu Boden (Träger gestorben, Schiff gesunken, Kloster zerstört).
    /// VERTRAG:
    /// - Ist die Kachel unter <paramref name="at"/> auf der Karte frei, bleibt die Reliquie genau
    ///   dort, auch auf einem kleinen Landstück.
    /// - Sonst wählt Regel 2 die nächste freie Kachel, deren zu Fuß zusammenhängendes Landstück mit
    ///   WalkReach(new Point(x, y), RELIC_MIN_LAND) mindestens RELIC_MIN_LAND Kacheln hat. Gibt es
    ///   keine solche, wählt Regel 3 die nächste freie Kachel ohne Größenbedingung.
    /// - Abstand ist der quadrierte Abstand der Kachelmitte zu <paramref name="at"/>; bei Gleichstand
    ///   gewinnt die zuerst gefundene Kachel (y außen, x innen).
    /// - Gibt es keine freie Kachel, die Kachel unter at (WorldToGrid), auf die Karte begrenzt.
    /// - relic.X und relic.Y sind diese Kachel; war relic.Carrier nicht null, dessen Relic = null; danach
    ///   relic.Carrier = null und relic.Home = null. Erst suchen, dann setzen.
    /// </summary>
    public void DropRelic(Relic relic, Vector2 at)
    {
        var cell = WorldToGrid(at);
        int cellX = (int)cell.X, cellY = (int)cell.Y;
        int bestX = Math.Clamp(cellX, 0, Width - 1), bestY = Math.Clamp(cellY, 0, Height - 1);
        bool atFree = cellX >= 0 && cellX < Width && cellY >= 0 && cellY < Height
                      && FreeForRelic(cellX, cellY);
        if (!atFree)
        {
            var smallLands = new HashSet<Point>();
            float bestLarge = float.MaxValue, bestAny = float.MaxValue;
            int largeX = bestX, largeY = bestY, anyX = bestX, anyY = bestY;
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < Width; x++)
                {
                    float d = Vector2.DistanceSquared(GridToWorld(new Vector2(x, y)), at);
                    if (d >= bestLarge && d >= bestAny)
                        continue;
                    if (!FreeForRelic(x, y))
                        continue;
                    if (d < bestAny)
                    {
                        bestAny = d;
                        anyX = x;
                        anyY = y;
                    }
                    if (d >= bestLarge)
                        continue;
                    var p = new Point(x, y);
                    // Kleine Landstücke einmal merken, damit WalkReach nicht erneut läuft.
                    if (smallLands.Contains(p))
                        continue;
                    var land = WalkReach(p, RELIC_MIN_LAND);
                    if (land.Count >= RELIC_MIN_LAND)
                    {
                        bestLarge = d;
                        largeX = x;
                        largeY = y;
                    }
                    else
                        smallLands.UnionWith(land);
                }
            if (bestLarge < float.MaxValue)
            {
                bestX = largeX;
                bestY = largeY;
            }
            else if (bestAny < float.MaxValue)
            {
                bestX = anyX;
                bestY = anyY;
            }
        }
        relic.X = bestX;
        relic.Y = bestY;
        if (relic.Carrier != null)
            relic.Carrier.Relic = null;
        relic.Carrier = null;
        relic.Home = null;
    }
}
