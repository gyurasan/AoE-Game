using System.Collections.Generic;
using AoE.Core.World;

namespace AgeOfEvolutions.Core.Data;

// -----------------------------------------------------------------
// Jahreszeiten (JZ3): Frost, Saat und Beeren
// -----------------------------------------------------------------
// Wunsch des Nutzers (2026-12-13): „wärend dem spiel ändert sich die jahres Zeit und im winter
// können keine Felder Bestellt werden“; Entscheidungen: Frost vernichtet die Ernte, Beeren tragen
// im Winter nicht, Ägypten nur Farben. Die Uhr (SeasonClock) liegt in AoE.Core und rechnet allein
// aus der Spielzeit; die Karte merkt sich nur, welche Jahreszeit sie zuletzt gesehen hat, damit
// der Frost genau einmal beim Winterbeginn fällt.
public partial class TileMap
{
    /// <summary>Die Jahresuhr dieser Partie (Einstellung bzw. Spielstand); Standard: aus.</summary>
    public SeasonClock Seasons { get; private set; }

    /// <summary>Das Klima der Karte: Ägypten Wüste, sonst gemäßigt mit Winter.</summary>
    public Climate Climate => Style == MapStyle.Egypten ? Climate.Desert : Climate.Temperate;

    /// <summary>Die Jahreszeit beim letzten <see cref="UpdateSeason"/>; ohne Jahreszeiten Sommer.</summary>
    public Season Season { get; private set; } = Season.Summer;

    /// <summary>Wie viel Schnee liegt (0 bis 1); in der Wüste und ohne Jahreszeiten immer 0.</summary>
    public float SnowCover { get; private set; }

    /// <summary>Ob gerade ein Winter mit seinen Regeln ist (gemäßigtes Klima).</summary>
    public bool IsHardWinter => SeasonRules.IsHardWinter(Season, Climate);

    /// <summary>Ob gesät werden darf und Felder nachwachsen.</summary>
    public bool CanSow => SeasonRules.CanSow(Season, Climate);

    /// <summary>Ob Beerenbüsche tragen.</summary>
    public bool BerriesBear => SeasonRules.BerriesBear(Season, Climate);

    /// <summary>Sekunden nach Frühlingsbeginn, bis erfrorene Felder wieder tragen (Nutzer 2026-12-25; vorher
    /// <see cref="FARM_REGROW_SECONDS"/>, mehr als der halbe Frühling fiel aus).</summary>
    public const float FARM_SPRING_SECONDS = 30f;

    /// <summary>Wie schnell Felder gerade nachwachsen (1 = normal): nach einem Winter in den ersten
    /// <see cref="FARM_SPRING_SECONDS"/> des Frühlings so schnell, dass sie danach voll sind.</summary>
    public float CropGrowth { get; private set; } = 1f;

    private float CropGrowthAt(double gameSeconds)
        => Seasons.Enabled && Climate != Climate.Desert && gameSeconds >= Seasons.YearSeconds
           && gameSeconds % Seasons.YearSeconds < FARM_SPRING_SECONDS
            ? FARM_REGROW_SECONDS / FARM_SPRING_SECONDS : 1f;

    /// <summary>
    /// Stellt die Jahresuhr und die Jahreszeit zur Spielzeit <paramref name="gameSeconds"/> ein,
    /// ohne Frost - für ein neues Spiel und einen geladenen Spielstand. Ein Stand aus dem Winter
    /// hat seine Felder schon leer gespeichert.
    /// </summary>
    public void StartSeasons(SeasonClock clock, double gameSeconds)
    {
        Seasons = clock;
        Season = clock.At(gameSeconds);
        CropGrowth = CropGrowthAt(gameSeconds);
        SnowCover = SeasonRules.HasSnow(Climate) ? clock.SnowCover(gameSeconds) : 0f;
        // Ein Stand aus dem Winter lädt mit tragendem Eis, ohne dass jemand einbricht
        if (IceHoldsAt(gameSeconds) != LakeIceHolds)
            SetLakeIce(!LakeIceHolds);
    }

    /// <summary>
    /// Rückt die Jahreszeit zur Spielzeit <paramref name="gameSeconds"/> vor. Beginnt dabei ein
    /// harter Winter, erfriert die Ernte (<see cref="Frost"/>). Rückgabe: wie viele Feldkacheln
    /// der Frost getroffen hat, -1 ohne Frost.
    /// </summary>
    public int UpdateSeason(double gameSeconds)
    {
        var now = Seasons.At(gameSeconds);
        int frozen = SeasonRules.FrostAtWinterStart(Season, now, Climate) ? Frost() : -1;
        Season = now;
        CropGrowth = CropGrowthAt(gameSeconds);
        SnowCover = SeasonRules.HasSnow(Climate) ? Seasons.SnowCover(gameSeconds) : 0f;
        return frozen;
    }

    /// <summary>
    /// Der Frost bei Winterbeginn: jede Feldkachel verliert ihr Getreide - das stehende und das
    /// nachwachsende. Sie bleibt Feld und wächst ab dem Frühling von vorn nach
    /// (<see cref="FARM_SPRING_SECONDS"/>). Rückgabe: Zahl der Feldkacheln, die Getreide trugen
    /// oder nachwuchsen.
    /// </summary>
    public int Frost()
    {
        int count = 0;
        foreach (var t in tiles)
        {
            if (t == null || !t.Farm) continue;
            bool standing = t.ResourceType == AoE.Core.Entities.Resource.Food && t.ResourceAmount > 0;
            bool growing = t.FarmRegrow > 0f && t.FarmRegrow < FARM_REGROW_SECONDS;
            if (standing || growing) count++;
            t.ResourceType = null;
            t.ResourceAmount = 0;
            // Der Countdown steht voll: im Winter ruht er (RegrowCrop), im Frühling läuft er von vorn
            t.FarmRegrow = FARM_REGROW_SECONDS;
        }
        return count;
    }

    // --- Eis, das trägt -------------------------------------------------------------
    // Nutzer 2026-12-13: „wenn der See gefroren ist können die Dorfbewohner darüber laufen nehm ich
    // an. Sonst bitte auch noch gleich machen. Bleibt er dort wenns taut stirbt er einfach“

    /// <summary>
    /// Ab dieser Eisdecke (<see cref="SeasonClock.IceCover"/>, 0 bis 1) trägt ein zugefrorener See
    /// (<see cref="FreezingLakeTiles"/>): Landeinheiten gehen darüber, Schiffe frieren fest. Taut
    /// das Eis im Frühling wieder darunter, bricht es - wer dann noch darauf steht, ertrinkt. Im
    /// Standardjahr (Eisbildung über 80 s, ein Drittel des Winters) trägt es 40 s nach
    /// Winterbeginn und bricht 40 s nach Frühlingsbeginn.
    /// </summary>
    public const float ICE_HOLDS = 0.5f;

    // Die Seen, die ganz zufrieren - einmal je Karte, wenn das Eis zum ersten Mal trägt
    private bool[] _freezingLake;

    /// <summary>Ob das Eis der Seen gerade trägt (gemäßigtes Klima, Winter bis Anfang Frühling).</summary>
    public bool LakeIceHolds { get; private set; }

    /// <summary>Gehört die Kachel zu einem See, der im Winter ganz zufriert?</summary>
    public bool IsFreezingLake(int x, int y)
    {
        if (x < 0 || y < 0 || x >= Width || y >= Height) return false;
        _freezingLake ??= FreezingLakeTiles();
        return _freezingLake[y * Width + x];
    }

    /// <summary>Liegt auf der Kachel gerade Eis, das trägt?</summary>
    public bool IsFrozenLake(int x, int y) => LakeIceHolds && IsFreezingLake(x, y);

    /// <summary>
    /// Gleicht das Eis mit der Spielzeit ab: trägt es neu, werden die Seekacheln begehbar; bricht
    /// es, wieder Wasser. Rückgabe: true genau in dem Aufruf, in dem das Eis bricht - dann ertrinkt
    /// im Spielbildschirm, wer noch auf dem See steht.
    /// </summary>
    public bool UpdateLakeIce(double gameSeconds)
    {
        bool holds = IceHoldsAt(gameSeconds);
        if (holds == LakeIceHolds) return false;
        SetLakeIce(holds);
        return !holds;
    }

    private bool IceHoldsAt(double gameSeconds)
        => Seasons is { Enabled: true } clock && SeasonRules.HasSnow(Climate) && clock.IceCover(gameSeconds) >= ICE_HOLDS;

    private void SetLakeIce(bool holds)
    {
        LakeIceHolds = holds;
        _freezingLake ??= FreezingLakeTiles();
        for (int i = 0; i < _freezingLake.Length; i++)
            if (_freezingLake[i])
                tiles[i % Width, i / Width].Walkable = holds;
        _navDirty = true;   // das Wegegitter liest die Begehbarkeit neu (Land und Wasser bleiben)
    }

    /// <summary>So groß darf ein Gewässer höchstens sein (in Kacheln), damit es im Winter ganz
    /// zufriert (JZ6) - größere und das Meer frieren nur am Ufer. Das Eis eines solchen Sees trägt
    /// (<see cref="ICE_HOLDS"/>).</summary>
    public const int LAKE_MAX_TILES = 1200;

    /// <summary>
    /// Welche Wasserkacheln zu einem See gehören, der im Winter ganz zufriert (JZ6), je Kachel
    /// y * Width + x.
    /// VERTRAG: true genau für die Wasserkacheln eines Gewässers (Wasserkacheln, über die vier
    /// Nachbarn verbunden), das höchstens <see cref="LAKE_MAX_TILES"/> Kacheln hat und den
    /// Kartenrand nicht berührt; alles andere false. Rechnet nur aus den Kacheltypen - die
    /// ändern sich im Spiel nicht, ein Aufruf je Karte genügt.
    /// </summary>
    public bool[] FreezingLakeTiles()
    {
        var lake = new bool[Width * Height];
        var seen = new bool[Width * Height];
        var body = new List<int>();
        var stack = new Stack<int>();
        for (int start = 0; start < lake.Length; start++)
        {
            if (seen[start] || GetTile(start % Width, start / Width)?.Type != TileType.Water)
                continue;
            body.Clear();
            bool edge = false;
            seen[start] = true;
            stack.Push(start);
            while (stack.Count > 0)
            {
                int i = stack.Pop();
                body.Add(i);
                int x = i % Width, y = i / Width;
                if (x == 0 || y == 0 || x == Width - 1 || y == Height - 1)
                    edge = true;
                foreach (var (nx, ny) in new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) })
                {
                    if (nx < 0 || ny < 0 || nx >= Width || ny >= Height)
                        continue;
                    int n = ny * Width + nx;
                    if (seen[n] || GetTile(nx, ny)?.Type != TileType.Water)
                        continue;
                    seen[n] = true;
                    stack.Push(n);
                }
            }
            if (!edge && body.Count <= LAKE_MAX_TILES)
                foreach (int i in body)
                    lake[i] = true;
        }
        return lake;
    }
}
