namespace AoE.Core.World;

/// <summary>Herbstfarben des Laubs je Baumart (JZ7): dunkler, mittlerer und heller Ton.</summary>
public enum AutumnPalette
{
    /// <summary>Eiche (laubbaum, laubbaum2): braun bis goldbraun.</summary>
    Oak,
    /// <summary>Buche: kupfern bis orange.</summary>
    Beech,
    /// <summary>Birke: goldgelb.</summary>
    Birch,
    /// <summary>Busch- und Beerenbaum: rot.</summary>
    Red,
    /// <summary>Gras und Büschel: strohgelb.</summary>
    Straw,
}

/// <summary>
/// Jahreszeit-Bilder aus den Sommerbildern (JZ7), Bildpunkt für Bildpunkt ohne Grafikkarte: das
/// Spiel rechnet sie beim ersten Bedarf aus den geladenen Texturen und legt sie mit der Stärke
/// der Jahreszeit über das Sommerbild. Beide Ergebnisse sind dünne Auflagen - nur Laub bzw. nur
/// Schnee, alles andere durchsichtig -, so passen sie über jedes Bild mit demselben Umriss, auch
/// über eine wehende Fahne.
///
/// Alle Bilder sind RGBA, je Bildpunkt vier Bytes, Zeile für Zeile, mit vormultipliziertem Alpha
/// (so liefert MonoGame die Content-Texturen).
/// </summary>
public static class SeasonSprites
{
    private static float Smooth(float x)
    {
        x = Math.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }

    /// <summary>
    /// Wie sehr ein Bildpunkt Laub ist, von 0 bis 1: Grün überwiegt Rot und Blau. Der Anteil
    /// d = (g - max(r, b)) / g wird über 0 bis 0,12 weich zu 0 bis 1; Grau, Braun und Rot 0.
    /// Vormultipliziert oder nicht, ist gleich - es zählt nur das Verhältnis.
    /// </summary>
    public static float Leafiness(byte r, byte g, byte b)
    {
        if (g == 0) return 0f;
        float d = (g - Math.Max(r, b)) / (float)g;
        return Smooth(d / 0.12f);
    }

    private static (float R, float G, float B)[] Tones(AutumnPalette p) => p switch
    {
        AutumnPalette.Oak => new[] { (72f, 42f, 16f), (152f, 98f, 32f), (208f, 156f, 64f) },
        AutumnPalette.Beech => new[] { (96f, 36f, 12f), (186f, 88f, 26f), (236f, 150f, 58f) },
        AutumnPalette.Birch => new[] { (112f, 86f, 22f), (206f, 166f, 42f), (250f, 216f, 92f) },
        AutumnPalette.Red => new[] { (98f, 22f, 16f), (178f, 46f, 26f), (230f, 98f, 46f) },
        _ => new[] { (96f, 80f, 42f), (168f, 142f, 78f), (216f, 196f, 122f) },
    };

    // Ein fester Wert 0 bis 1 je Zelle von 8 × 8 Bildpunkten: manches Blatt färbt sich früher
    private static float Cell(int x, int y)
    {
        uint h = unchecked((uint)((x >> 3) * 73856093) ^ (uint)((y >> 3) * 19349663));
        h ^= h >> 13;
        h = unchecked(h * 0x5bd1e995);
        h ^= h >> 15;
        return (h & 0xFFFF) / 65535f;
    }

    /// <summary>
    /// Die Herbstauflage: jedes Laub-Bildpunkt (<see cref="Leafiness"/>) in den Tönen der
    /// Palette, nach seiner Helligkeit vom dunklen über den mittleren zum hellen Ton, mit
    /// Alpha = Laubanteil * (0,75 + 0,25 * Zellwert) * Alpha der Quelle. Rinde, Beeren und alles
    /// Nicht-Grüne bleiben durchsichtig (0, 0, 0, 0). <paramref name="dst"/> hat die Größe der Quelle.
    /// </summary>
    public static void AutumnOverlay(ReadOnlySpan<byte> src, Span<byte> dst, int width, int height, AutumnPalette palette)
    {
        Check(src, dst, width, height);
        var t = Tones(palette);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int i = (y * width + x) * 4;
                byte a = src[i + 3];
                float leaf = a == 0 ? 0f : Leafiness(src[i], src[i + 1], src[i + 2]);
                if (leaf <= 0f)
                {
                    dst[i] = dst[i + 1] = dst[i + 2] = dst[i + 3] = 0;
                    continue;
                }
                float af = a / 255f;
                // Helligkeit ohne Alpha: Laub liegt etwa zwischen 0,08 und 0,5
                float luma = (0.299f * src[i] + 0.587f * src[i + 1] + 0.114f * src[i + 2]) / 255f / af;
                float s = Smooth((luma - 0.06f) / 0.44f);
                var (lo, hi, k) = s < 0.5f ? (t[0], t[1], s * 2f) : (t[1], t[2], (s - 0.5f) * 2f);
                float alpha = leaf * (0.75f + 0.25f * Cell(x, y)) * af;
                dst[i] = (byte)Math.Clamp(MathF.Round((lo.R + (hi.R - lo.R) * k) * alpha), 0f, 255f);
                dst[i + 1] = (byte)Math.Clamp(MathF.Round((lo.G + (hi.G - lo.G) * k) * alpha), 0f, 255f);
                dst[i + 2] = (byte)Math.Clamp(MathF.Round((lo.B + (hi.B - lo.B) * k) * alpha), 0f, 255f);
                dst[i + 3] = (byte)Math.Clamp(MathF.Round(alpha * 255f), 0f, 255f);
            }
        }
    }

    /// <summary>
    /// Die Schneeauflage: Schnee liegt oben auf allem, was nach oben frei ist. Je Spalte zählt
    /// <c>oben</c> die deckenden Bildpunkte (Alpha über 127) seit dem letzten durchsichtigen
    /// darüber, <c>unten</c> die deckenden darunter (bis 2 * unit). Schnee
    /// s = (1 - smoothstep(1 * unit, 2,5 * unit, oben)) * smoothstep(0,8 * unit, 1,6 * unit, unten):
    /// voll auf der obersten Weltlänge, auslaufend bis 2,5 - auf dünnen Zweigen (weniger als
    /// 0,8 Welteinheiten dick) keiner. Dazu auf hellem Laub (Laubanteil mal Helligkeit über
    /// 0,32) Flocken mit 0,45 * Zellwert. Farbe bläulich weiß (236, 241, 248), unten in der
    /// Kappe etwas dunkler; Alpha = s * Alpha der Quelle. <paramref name="unit"/>: Bildpunkte je
    /// Welteinheit (das Bild ist so viel größer, als es im Spiel bei Zoom 1 steht).
    /// <paramref name="depth"/> streckt die Kappe (voll bis depth, auslaufend bis 2,5 * depth
    /// Welteinheiten): 1 für Bäume und Büsche, mehr für Gebäude, deren Dächer große Flächen sind.
    /// </summary>
    public static void SnowOverlay(ReadOnlySpan<byte> src, Span<byte> dst, int width, int height, float unit, float depth = 1f)
    {
        Check(src, dst, width, height);
        unit = MathF.Max(unit, 0.25f);
        int maxBelow = (int)MathF.Ceiling(2f * unit);
        var below = new int[height];
        for (int x = 0; x < width; x++)
        {
            // Deckende Bildpunkte darunter je Zeile, von unten gezählt
            int run = 0;
            for (int y = height - 1; y >= 0; y--)
            {
                below[y] = run;
                run = src[(y * width + x) * 4 + 3] > 127 ? Math.Min(run + 1, maxBelow) : 0;
            }
            int above = 0;
            for (int y = 0; y < height; y++)
            {
                int i = (y * width + x) * 4;
                byte a = src[i + 3];
                if (a <= 127)
                {
                    above = 0;
                    dst[i] = dst[i + 1] = dst[i + 2] = dst[i + 3] = 0;
                    continue;
                }
                above++;
                float cap = (1f - Smooth((above - depth * unit) / (1.5f * depth * unit))) * Smooth((below[y] + 1 - 0.8f * unit) / (0.8f * unit));
                float af = a / 255f;
                float luma = (0.299f * src[i] + 0.587f * src[i + 1] + 0.114f * src[i + 2]) / 255f / af;
                float flake = Leafiness(src[i], src[i + 1], src[i + 2]) * Smooth((luma - 0.32f) / 0.12f) * 0.45f * Cell(x + 3, y + 5);
                float s = MathF.Max(cap, flake);
                if (s <= 0.01f)
                {
                    dst[i] = dst[i + 1] = dst[i + 2] = dst[i + 3] = 0;
                    continue;
                }
                float shade = 1f - 0.12f * Smooth(above / (2.5f * depth * unit));
                float alpha = s * af;
                dst[i] = (byte)Math.Clamp(MathF.Round(236f * shade * alpha), 0f, 255f);
                dst[i + 1] = (byte)Math.Clamp(MathF.Round(241f * shade * alpha), 0f, 255f);
                dst[i + 2] = (byte)Math.Clamp(MathF.Round(248f * shade * alpha), 0f, 255f);
                dst[i + 3] = (byte)Math.Clamp(MathF.Round(alpha * 255f), 0f, 255f);
            }
        }
    }

    private static void Check(ReadOnlySpan<byte> src, Span<byte> dst, int width, int height)
    {
        if (width <= 0 || height <= 0 || src.Length != width * height * 4 || dst.Length != src.Length)
            throw new ArgumentException($"Bild {width} x {height} passt nicht zu {src.Length} bzw. {dst.Length} Bytes");
    }
}

/// <summary>
/// Winterkleidung der Figuren (JZ7, Nutzer 2026-12-13: „soldaten und dorfbewohner müssen sich
/// natürlich den witterungen entsprechend kleiden“): wie das Winterbild zu einem Figurenbild heißt,
/// wann eine Einheit es trägt und wann eine Figur überhaupt wechseln darf. Reine Logik; das Spiel
/// lädt und zeichnet (RTSGameplayScreen.Jahreszeiten).
/// </summary>
public static class WinterClothes
{
    /// <summary>Unter so viel Schnee zieht sich die erste Einheit um, ab so viel die letzte.</summary>
    public const float DRESS_FROM_SNOW = 0.25f, DRESS_ALL_SNOW = 0.75f;

    /// <summary>
    /// Das Winterbild zu einem Figurenbild in Spielerfarbe: vor die Farbe "_winter" -
    /// Einheiten/feudal/dorfbewohner_holz1_blau wird Einheiten/feudal/dorfbewohner_holz1_winter_blau.
    /// Null, wenn der Name nicht auf _blau oder _rot endet oder schon ein Winterbild ist.
    /// </summary>
    public static string? WinterAsset(string? asset)
    {
        if (string.IsNullOrEmpty(asset)) return null;
        foreach (var colour in new[] { "_blau", "_rot" })
        {
            if (!asset.EndsWith(colour, StringComparison.Ordinal)) continue;
            string body = asset[..^colour.Length];
            if (body.Length == 0 || body.EndsWith("_winter", StringComparison.Ordinal)) return null;
            return body + "_winter" + colour;
        }
        return null;
    }

    /// <summary>
    /// Ob die Einheit mit dem Schlüssel <paramref name="unitKey"/> bei der Schneedecke
    /// <paramref name="snow"/> (0 bis 1) Winterkleidung trägt. Jede Einheit hat ihre eigene
    /// Schwelle zwischen <see cref="DRESS_FROM_SNOW"/> und <see cref="DRESS_ALL_SNOW"/> - so zieht
    /// sich das Dorf nach und nach um, während der Schnee fällt, statt alle im selben Bild; die
    /// Schwelle ist fest je Einheit, sie wechselt also nicht hin und her.
    /// </summary>
    public static bool Wears(float snow, int unitKey)
    {
        if (!(snow > DRESS_FROM_SNOW)) return false;
        uint h = unchecked((uint)unitKey * 2654435761u);
        h ^= h >> 15;
        float share = (h & 0xFFFF) / 65535f;
        return snow > DRESS_FROM_SNOW + (DRESS_ALL_SNOW - DRESS_FROM_SNOW) * share;
    }

    /// <summary>
    /// Die Winterbilder einer ganzen Figur - alle ihre Bilder (Stand, Gang, Schlag, Arbeit) - oder
    /// null, wenn auch nur eines fehlt oder nicht genau so groß ist wie sein Sommerbild: sonst trüge
    /// die Figur beim Gehen Sommer- und beim Hacken Winterkleidung, oder sie spränge im Bild.
    /// <paramref name="winterOf"/> liefert das Winterbild zu einem Sommerbild (null: keins),
    /// <paramref name="size"/> die Größe eines Bilds. Mehrfach genannte Bilder zählen einmal.
    /// </summary>
    public static Dictionary<T, T>? CompleteSet<T>(IEnumerable<T> figure, Func<T, T?> winterOf, Func<T, (int W, int H)> size)
        where T : class
    {
        var set = new Dictionary<T, T>(ReferenceEqualityComparer.Instance);
        foreach (var summer in figure)
        {
            if (summer == null || set.ContainsKey(summer)) continue;
            if (winterOf(summer) is not { } winter || size(winter) != size(summer)) return null;
            set[summer] = winter;
        }
        return set.Count > 0 ? set : null;
    }
}
