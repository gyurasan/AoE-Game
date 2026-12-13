using AgeOfEvolutions.Core.Localization;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using AoE.Core.World;

namespace AgeOfEvolutions.Core.Screens;

// -----------------------------------------------------------------
// Jahreszeiten an Bäumen, Büschen und Gebäuden (JZ7)
// -----------------------------------------------------------------
// Wunsch des Nutzers (2026-12-13): „Auch die Farben der Bäume und wiesen ändert sich und es fählt
// schnee“. Die Tiefenschicht zeichnet Bäume, Gebäude und Figuren in einem Zug - ein eigener Shader
// je Bild ginge nur mit vielen Batch-Wechseln. Darum rechnet das Spiel aus jedem Sommerbild bei
// Bedarf zwei dünne Auflagen (SeasonSprites in AoE.Core): Herbstlaub und Schnee, beide sonst
// durchsichtig. Gezeichnet wird das Sommerbild wie immer, darüber die Auflage mit der Stärke der
// Jahreszeit (SeasonLook). Laubbäume werden im Winter kahl: die Bilder <art>_kahl aus Qwen-Image
// (tools/bilder, Gruppe jz_baeume) liegen deckungsgleich auf dem Sommerbaum und werden überblendet.
//
// Die Auflagen entstehen erst, wenn eine Jahreszeit sie braucht, höchstens
// SEASON_VARIANTS_PER_FRAME je Bild - Schnee und Laub kommen ohnehin über Sekunden.
public partial class RTSGameplayScreen
{
    private const int SEASON_VARIANTS_PER_FRAME = 2;

    private enum SeasonOverlay { Autumn, Snow }

    // Wie tief der Schnee auf Dächern liegt, in Welteinheiten (SeasonSprites.SnowOverlay depth):
    // Dächer sind große, schräge Flächen - eine Kappe nur am First sähe nach Raureif aus
    private const float ROOF_SNOW_DEPTH = 3.2f;
    private const float PILE_SNOW_DEPTH = 1.6f;
    private const float TUFT_GONE_AT_SNOW = 0.4f;   // ab dieser Schneedecke sind die Grasbüschel weg

    private readonly Dictionary<(Texture2D, SeasonOverlay), Texture2D> _seasonOverlays = new();
    private readonly Queue<(Texture2D Tex, SeasonOverlay Kind, float Unit, AutumnPalette Palette, float Depth)> _seasonOverlayQueue = new();
    private readonly HashSet<(Texture2D, SeasonOverlay)> _seasonOverlayQueued = new();

    // Kahle Laubbäume je Eintrag in _treeSprites (null: Nadelbaum, Palme oder Bild fehlt) und ihre
    // liegende Krone (Fällstufe 1, aus faellen.py); kahle Beerenbüsche je Eintrag in _berrySprites
    private Texture2D[] _treeBareSprites = Array.Empty<Texture2D>();
    private Texture2D[] _treeBareFelled = Array.Empty<Texture2D>();
    private AutumnPalette[] _treePalettes = Array.Empty<AutumnPalette>();
    private Texture2D[] _berryBareSprites = Array.Empty<Texture2D>();
    // Dürres Gras (JZ7, Gruppe jz_bueschel): ersetzt die grünen Büschel, sobald die Bäume kahl
    // sind - Ende Herbst, im Winter (unter dem Schnee ohnehin weg) und nach der Schneeschmelze,
    // bis das Laub wieder austreibt
    private static readonly string[] TuftWinterAssets = { "Gras/bueschel_winter", "Gras/bueschel_winter2" };
    private Texture2D[] _tuftWinterSprites = Array.Empty<Texture2D>();

    // Was man in diesem Bild von der Jahreszeit sieht: einmal je Draw gerechnet
    private SeasonLook _look;
    // Die Schichten des gerade gezeichneten Baums (TreeLayers), wiederverwendet statt je Baum neu
    private readonly List<(Texture2D Tex, float Alpha)> _treeLayers = new(4);

    /// <summary>Die Herbstfarbe einer Baumart aus ihrem Bildnamen.</summary>
    internal static AutumnPalette TreePalette(string asset) => asset switch
    {
        _ when asset.Contains("birke") => AutumnPalette.Birch,
        _ when asset.Contains("buche") => AutumnPalette.Beech,
        _ when asset.Contains("buschbaum") => AutumnPalette.Red,
        _ => AutumnPalette.Oak,
    };

    /// <summary>
    /// Lädt die Winterbilder zu den geladenen Bäumen und Beerenbüschen (JZ7). Fehlt ein Bild,
    /// bleibt die Art im Winter belaubt (mit Herbstfarbe und Schnee).
    /// </summary>
    private void LoadSeasonSprites((Texture2D Tex, string Asset, float Height, bool Conifer)[] trees)
    {
        bool europe = _mapStyle != Data.MapStyle.Egypten;
        _treeBareSprites = Array.ConvertAll(trees, t => europe && !t.Conifer ? SameSize(LoadOptional(t.Asset + "_kahl"), t.Tex) : null);
        _treeBareFelled = Array.ConvertAll(trees, t => europe && !t.Conifer ? LoadOptional(t.Asset + "_kahl_gefaellt") : null);
        _treePalettes = Array.ConvertAll(trees, t => TreePalette(t.Asset));
        _berryBareSprites = Array.ConvertAll(BerryAssets, a => europe ? LoadOptional(a + "_kahl") : null);
        _tuftWinterSprites = europe
            ? Array.FindAll(Array.ConvertAll(TuftWinterAssets, LoadOptional), t => t != null)
            : Array.Empty<Texture2D>();
    }

    // --- Winterkleidung (JZ7) -------------------------------------------------------------

    // Name jedes über LoadOptional geladenen Bilds - daraus folgt der Name seines Winterbilds
    private readonly Dictionary<Texture2D, string> _assetOf = new();

    // Sommerbild → dasselbe Bild in Winterkleidung, nur für Figuren, deren Bilder alle eins haben
    private readonly Dictionary<Texture2D, Texture2D> _winterClothes = new();

    /// <summary>
    /// Lädt die Winterkleidung (Nutzer 2026-12-13: „soldaten und dorfbewohner müssen sich natürlich
    /// den witterungen entsprechend kleiden“) - nur mit Jahreszeiten und Schnee (nicht in Ägypten).
    /// VERTRAG:
    /// - je Figur (Dorfbewohner je Zeitalter und Spieler mit Stand-, Geh- und allen Arbeitsbildern;
    ///   Soldat je Typ und Spieler mit Stand-, Geh- und Schlagbildern) WinterClothes.CompleteSet:
    ///   zu jedem Bild WinterAsset(Name) gleicher Größe, sonst bleibt die ganze Figur im Sommer;
    /// - fehlende Winterbilder laden still (kein „Asset fehlt“ im Log - sie sind die Regel, solange
    ///   nicht alle gemalt sind).
    /// </summary>
    private void LoadWinterClothes()
    {
        _winterClothes.Clear();
        if (!tileMap.Seasons.Enabled || !SeasonRules.HasSnow(tileMap.Climate))
            return;
        var cache = new Dictionary<string, Texture2D>();
        Texture2D Winter(Texture2D summer)
        {
            if (!_assetOf.TryGetValue(summer, out var asset) || WinterClothes.WinterAsset(asset) is not { } name)
                return null;
            if (!cache.TryGetValue(name, out var tex))
                cache[name] = tex = LoadQuiet(name);
            return tex;
        }
        void Dress(IEnumerable<Texture2D> figure)
        {
            if (WinterClothes.CompleteSet(figure, Winter, t => (t.Width, t.Height)) is { } set)
                foreach (var (summer, winter) in set)
                    _winterClothes[summer] = winter;
        }
        foreach (var ((age, owner), stand) in _villagerSprites)
        {
            var figure = new List<Texture2D> { stand };
            if (_villagerWalk.TryGetValue((age, owner), out var walk))
                figure.AddRange(walk);
            foreach (var (key, frames) in _villagerWork)
                if (key.Age == age && key.Owner == owner)
                    figure.AddRange(frames);
            Dress(figure);
        }
        foreach (var ((type, owner), stand) in _unitSprites)
        {
            var figure = new List<Texture2D> { stand };
            if (_unitWalk.TryGetValue((type, owner), out var walk))
                figure.AddRange(walk);
            if (_unitAttack.TryGetValue((type, owner), out var attack))
                figure.AddRange(attack);
            Dress(figure);
        }
        if (_winterClothes.Count > 0)
            Diagnostics.GameLog.Info($"Winterkleidung: {_winterClothes.Count} Bilder");
    }

    /// <summary>Wie LoadOptional, aber ohne Eintrag im Log, wenn das Bild fehlt.</summary>
    private Texture2D LoadQuiet(string asset)
    {
        try
        {
            return ScreenManager.Game.Content.Load<Texture2D>(asset);
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
            return null;
        }
    }

    /// <summary>
    /// Das Bild, das die Einheit bei diesem Wetter trägt: <paramref name="figure"/> oder dasselbe in
    /// Winterkleidung, sobald WinterClothes.Wears(Schnee, Einheit) - jede Einheit bei ihrer eigenen
    /// Schneehöhe, so zieht sich das Dorf nach und nach um und im Frühling wieder aus.
    /// </summary>
    private Texture2D DressedForWeather(Data.Unit unit, Texture2D figure)
        => _winterClothes.Count > 0 && WinterClothes.Wears(_look.Snow, unit.Core.Id)
           && _winterClothes.TryGetValue(figure, out var warm) ? warm : figure;

    // Ein Winterbild muss so groß sein wie sein Sommerbild, sonst passte es nicht darüber
    private static Texture2D SameSize(Texture2D bare, Texture2D summer)
        => bare != null && bare.Width == summer.Width && bare.Height == summer.Height ? bare : null;

    /// <summary>
    /// Die Auflage <paramref name="kind"/> zu <paramref name="tex"/>, oder null, solange sie noch
    /// nicht gerechnet ist - dann kommt sie in die Warteschlange (BuildSeasonOverlays).
    /// <paramref name="unit"/>: Bildpunkte je Welteinheit (für die Dicke der Schneekappe).
    /// </summary>
    private Texture2D SeasonOverlayOf(Texture2D tex, SeasonOverlay kind, float unit, AutumnPalette palette = AutumnPalette.Oak,
                                      float depth = 1f)
    {
        if (tex == null)
            return null;
        if (_seasonOverlays.TryGetValue((tex, kind), out var done))
            return done;
        if (_seasonOverlayQueued.Add((tex, kind)))
            _seasonOverlayQueue.Enqueue((tex, kind, unit, palette, depth));
        return null;
    }

    /// <summary>Rechnet bis zu SEASON_VARIANTS_PER_FRAME wartende Auflagen (aus Draw aufgerufen).</summary>
    private void BuildSeasonOverlays()
    {
        for (int n = 0; n < SEASON_VARIANTS_PER_FRAME && _seasonOverlayQueue.Count > 0; n++)
        {
            var (tex, kind, unit, palette, depth) = _seasonOverlayQueue.Dequeue();
            var src = new Color[tex.Width * tex.Height];
            tex.GetData(src);
            var dst = new Color[src.Length];
            var s = MemoryMarshal.AsBytes(src.AsSpan());
            var d = MemoryMarshal.AsBytes(dst.AsSpan());
            if (kind == SeasonOverlay.Autumn)
                SeasonSprites.AutumnOverlay(s, d, tex.Width, tex.Height, palette);
            else
                SeasonSprites.SnowOverlay(s, d, tex.Width, tex.Height, unit, depth);
            var overlay = new Texture2D(graphicsDevice, tex.Width, tex.Height);
            overlay.SetData(dst);
            _seasonOverlays[(tex, kind)] = overlay;
        }
    }

    private void UnloadSeasonOverlays()
    {
        foreach (var t in _seasonOverlays.Values)
            t.Dispose();
        _seasonOverlays.Clear();
        _seasonOverlayQueue.Clear();
        _seasonOverlayQueued.Clear();
    }

    /// <summary>
    /// Die Schichten eines Baums in dieser Jahreszeit, von unten nach oben, je (Bild, Deckkraft)
    /// - alle gleich groß, damit sie Streifen für Streifen im Wind übereinander passen.
    /// VERTRAG (b = _look.Bare, nur wenn ein kahles Bild da ist, sonst 0):
    /// - b &gt; 0: kahler Baum mit b, darauf seine Schneeauflage mit b * Snow;
    /// - b &lt; 1: belaubter Baum mit 1 - b, darauf seine Herbstauflage (nur Laubbäume) mit
    ///   (1 - b) * Autumn und - ist er kahl nicht zu haben oder ein Nadelbaum - seine
    ///   Schneeauflage mit (1 - b) * Snow;
    /// - Deckkraft 0 fällt weg, ebenso eine Auflage, die noch nicht gerechnet ist.
    /// </summary>
    private List<(Texture2D Tex, float Alpha)> TreeLayers(int sprite)
    {
        var (tex, height, conifer) = _treeSprites[sprite];
        var layers = _treeLayers;
        layers.Clear();
        float unit = tex.Height / height;
        var bare = sprite < _treeBareSprites.Length ? _treeBareSprites[sprite] : null;
        bool palm = _mapStyle == Data.MapStyle.Egypten;
        float b = bare != null ? _look.Bare : 0f;
        void Add(Texture2D t, float a)
        {
            if (t != null && a > 0.004f)
                layers.Add((t, a));
        }
        if (b > 0f)
        {
            Add(bare, b);
            if (_look.Snow > 0f)
                Add(SeasonOverlayOf(bare, SeasonOverlay.Snow, unit), b * _look.Snow);
        }
        if (b < 1f)
        {
            Add(tex, 1f - b);
            if (!conifer && !palm && _look.Autumn > 0f)
                Add(SeasonOverlayOf(tex, SeasonOverlay.Autumn, unit, _treePalettes[sprite]), (1f - b) * _look.Autumn);
            if (_look.Snow > 0f && (conifer || bare == null))
                Add(SeasonOverlayOf(tex, SeasonOverlay.Snow, unit), (1f - b) * _look.Snow);
        }
        return layers;
    }

    /// <summary>Das Bild, dessen Umriss den Schatten des Baums wirft: kahl, sobald er mehr kahl als belaubt ist.</summary>
    private Texture2D TreeShadowTex(int sprite)
    {
        var bare = sprite < _treeBareSprites.Length ? _treeBareSprites[sprite] : null;
        return bare != null && _look.Bare >= 0.5f ? bare : _treeSprites[sprite].Tex;
    }

    /// <summary>
    /// Die liegende Krone eines gefällten Laubbaums im Winter kahl (JZ7), sonst das übliche Bild.
    /// Nur Fällstufe 1 (gefällt) zeigt die Krone; Stamm und Stumpf sind in jeder Jahreszeit gleich.
    /// </summary>
    private Texture2D SeasonFelled(int sprite, int stage, Texture2D fell)
    {
        if (stage != 1 || _look.Bare < 0.5f || sprite >= _treeBareFelled.Length)
            return fell;
        return _treeBareFelled[sprite] is { } bare && bare.Width == fell.Width && bare.Height == fell.Height ? bare : fell;
    }

    /// <summary>
    /// Ein Gras-Büschel in der Jahreszeit (JZ7). Rückgabe: die Herbstauflage (Palette Stroh, im
    /// Herbst und in der Dürre) mit ihrer Deckkraft oder null; der Faktor für die Deckkraft des
    /// ganzen Büschels - schon bei <see cref="TUFT_GONE_AT_SNOW"/> Schnee 0, halb durchsichtig
    /// stünden sie als Tupfen im Schnee; und das dürre Büschel (nach <paramref name="look"/>) mit
    /// seinem Anteil: so kahl wie die Bäume (<see cref="SeasonLook.Bare"/>), ohne Winterbilder 0.
    /// </summary>
    private (Texture2D Overlay, float OverlayAlpha, float Fade, Texture2D Dry, float DryShare) TuftSeason(Texture2D tex, int look)
    {
        if (_look.IsPlain)
            return (null, 0f, 1f, null, 0f);
        float fade = 1f - MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(_look.Snow / TUFT_GONE_AT_SNOW, 0f, 1f));
        float autumn = MathF.Max(_look.Autumn, _look.Dry);
        var overlay = autumn > 0f ? SeasonOverlayOf(tex, SeasonOverlay.Autumn, tex.Height / TUFT_HEIGHT, AutumnPalette.Straw) : null;
        var dry = _tuftWinterSprites.Length > 0 && _look.Bare > 0f
            ? _tuftWinterSprites[(look >> 5 & 0x7FFFFFF) % _tuftWinterSprites.Length]
            : null;
        return (overlay, autumn * 0.85f, fade, dry, dry != null ? _look.Bare : 0f);
    }

    /// <summary>
    /// Der Beerenbusch in der Jahreszeit (JZ7): trägt er nicht (Winter), steht er kahl da (falls
    /// das Bild da ist) und bekommt Schnee; im Herbst färbt sich sein Laub rot.
    /// Rückgabe: das Grundbild und bis zu einer Auflage mit Deckkraft.
    /// </summary>
    private (Texture2D Tex, Texture2D Overlay, float OverlayAlpha) BerrySeason(int index, Texture2D tex, float unit)
    {
        if (_look.IsPlain)
            return (tex, null, 0f);
        if (!tileMap.BerriesBear && index < _berryBareSprites.Length && _berryBareSprites[index] is { } bare)
            tex = bare;
        if (_look.Snow > 0f)
            return (tex, SeasonOverlayOf(tex, SeasonOverlay.Snow, unit), _look.Snow);
        if (_look.Autumn > 0f && tileMap.BerriesBear)
            return (tex, SeasonOverlayOf(tex, SeasonOverlay.Autumn, unit, AutumnPalette.Red), _look.Autumn * 0.8f);
        return (tex, null, 0f);
    }

    /// <summary>Die Schneeauflage eines Gebäudebilds mit ihrer Deckkraft, oder null (JZ7).</summary>
    private Texture2D BuildingSnow(Texture2D sprite, Rectangle area) => SnowCap(sprite, area, ROOF_SNOW_DEPTH);

    /// <summary>Schnee auf einem Stein- oder Goldhaufen (JZ7): flacher als auf Dächern, die Brocken sind rund.</summary>
    private Texture2D PileSnow(Texture2D sprite, Rectangle area) => SnowCap(sprite, area, PILE_SNOW_DEPTH);

    /// <summary>
    /// Die Schneeauflage eines Bilds, das auf <paramref name="area"/> (Bildschirm) gezeichnet wird,
    /// oder null ohne Schnee. <paramref name="depth"/>: wie tief die Kappe liegt (Welteinheiten).
    /// </summary>
    private Texture2D SnowCap(Texture2D sprite, Rectangle area, float depth)
    {
        if (_look.Snow <= 0f || area.Width <= 0 || sprite == null)
            return null;
        // Bildpunkte je Welteinheit: das Bild steht area.Width / cameraZoom Welteinheiten breit
        float unit = sprite.Width * cameraZoom / area.Width;
        return SeasonOverlayOf(sprite, SeasonOverlay.Snow, unit, depth: depth);
    }

    // --- Erfrorenes Getreide (JZ6) --------------------------------------------------------

    // Nach dem Frost steht das Getreide noch so lange (Spielsekunden): in den ersten
    // FROST_BROWN_SECONDS wird es grau-braun, ab FROST_FADE_FROM verschwindet es
    internal const float FROST_WITHER_SECONDS = 8f;
    private const float FROST_BROWN_SECONDS = 1.5f;
    private const float FROST_FADE_FROM = 2f;
    private static readonly Color FrostWithered = new(150, 128, 100);

    private Dictionary<(int X, int Y), float> _frostWheat;   // Deckkraft je Feldkachel vor dem Frost
    private double _frostAt;

    /// <summary>Merkt sich vor dem Frost, wie dicht das Getreide auf jeder Feldkachel stand.</summary>
    private void RememberWheatBeforeFrost()
    {
        _frostWheat = new Dictionary<(int, int), float>();
        _frostAt = _gameSeconds;
        for (int x = 0; x < tileMap.Width; x++)
            for (int y = 0; y < tileMap.Height; y++)
                if (tileMap.GetTile(x, y) is { Farm: true } tile && WheatLook(tile).Growth is > 0f and var g)
                    _frostWheat[(x, y)] = g;
    }

    /// <summary>
    /// Das erfrorene Getreide einer Feldkachel kurz nach dem Frost, oder null.
    /// VERTRAG: null, wenn die Kachel vor dem letzten Frost kein Getreide trug oder der Frost
    /// <see cref="FROST_WITHER_SECONDS"/> oder länger her ist. Sonst die Deckkraft von vorher,
    /// ab <see cref="FROST_FADE_FROM"/> s weich bis 0 bei FROST_WITHER_SECONDS, und ein Ton, der
    /// in den ersten <see cref="FROST_BROWN_SECONDS"/> s von Weiß (das Bild wie es ist) zu
    /// grau-braun wechselt. Nur Aussehen: das Getreide ist mit dem Frost schon weg.
    /// </summary>
    internal (float Growth, Color Tint)? FrostWither(int x, int y)
    {
        if (_frostWheat == null || !_frostWheat.TryGetValue((x, y), out float g0))
            return null;
        float t = (float)(_gameSeconds - _frostAt);
        if (t < 0f || t >= FROST_WITHER_SECONDS)
            return null;
        float braun = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp(t / FROST_BROWN_SECONDS, 0f, 1f));
        float weg = MathHelper.SmoothStep(0f, 1f, MathHelper.Clamp((t - FROST_FADE_FROM) / (FROST_WITHER_SECONDS - FROST_FADE_FROM), 0f, 1f));
        return (g0 * (1f - weg), Color.Lerp(Color.White, FrostWithered, braun));
    }

    // --- Wetter und Anzeige (JZ9) -------------------------------------------------------

    private const int WEATHER_CELL = 120;          // Bildschirmpunkte je Zelle der Flocken
    private const int WEATHER_FLAKES_PER_CELL = 7;  // bei voller Stärke

    private Texture2D[] _seasonIcons = Array.Empty<Texture2D>();

    private void LoadSeasonIcons()
        => _seasonIcons = Array.ConvertAll(new[] { "fruehling", "sommer", "herbst", "winter" },
                                           n => LoadOptional("Icons/jahreszeit_" + n));

    /// <summary>
    /// Wie stark es schneit und wie viel Laub fällt, je 0 bis 1 (JZ9).
    /// VERTRAG: ohne Jahreszeiten oder in der Wüste (0, 0). Schnee nur im Winter: 1 im ersten
    /// Fünftel, über das zweite Fünftel auf 0,35 abnehmend, dann 0,35. Laub nur im Herbst:
    /// 4 * Bare * (1 - Bare) - am meisten, wenn die Bäume halb kahl sind.
    /// </summary>
    internal (float Snow, float Leaves) WeatherStrength()
    {
        var clock = tileMap.Seasons;
        if (!clock.Enabled || !SeasonRules.HasSnow(tileMap.Climate))
            return (0f, 0f);
        var season = clock.At(_gameSeconds);
        float p = clock.Progress(_gameSeconds);
        float snow = 0f, leaves = 0f;
        if (season == Season.Winter)
        {
            float k = Math.Clamp((p - 0.2f) / 0.2f, 0f, 1f);
            snow = 1f - 0.65f * k * k * (3f - 2f * k);
        }
        else if (season == Season.Autumn)
        {
            float b = clock.LeafLoss(_gameSeconds);
            leaves = 4f * b * (1f - b);
        }
        return (snow, leaves);
    }

    private static uint WeatherHash(int a, int b, int c)
    {
        uint h = unchecked((uint)a * 73856093u ^ (uint)b * 19349663u ^ (uint)c * 83492791u);
        h ^= h >> 13;
        h = unchecked(h * 0x5bd1e995u);
        return h ^ (h >> 15);
    }

    /// <summary>
    /// Fallender Schnee und Laub über der Karte (JZ9), unter dem Nebel. Ohne Zustand: jede Flocke
    /// folgt aus ihrer Zelle, ihrer Nummer und der Zeit. Die Zellen hängen an der Kamera, so ziehen
    /// die Flocken beim Verschieben mit der Karte. Sie treiben mit <see cref="Wind.Direction"/>,
    /// eine Böe (<see cref="Wind.Gust"/> an der Lage der Zelle) schiebt sie ein Stück weiter.
    /// </summary>
    private void DrawWeather(SpriteBatch spriteBatch)
    {
        var (snow, leaves) = WeatherStrength();
        if (snow <= 0f && leaves <= 0f)
            return;
        float t = animationTime;
        var anchor = cameraPosition * cameraZoom;
        int ox = (int)MathF.Floor(anchor.X / WEATHER_CELL), oy = (int)MathF.Floor(anchor.Y / WEATHER_CELL);
        float fx = anchor.X - ox * WEATHER_CELL, fy = anchor.Y - oy * WEATHER_CELL;
        int cols = screenBounds.Width / WEATHER_CELL + 2, rows = screenBounds.Height / WEATHER_CELL + 2;
        int flakes = (int)MathF.Ceiling(WEATHER_FLAKES_PER_CELL * snow);
        int leafCount = (int)MathF.Ceiling(3 * leaves);
        float size = Math.Clamp(1.6f * cameraZoom, 1.5f, 4f);
        for (int cy = -1; cy < rows; cy++)
        {
            for (int cx = -1; cx < cols; cx++)
            {
                int wx = cx - ox, wy = cy - oy;   // Zelle in Kartenlage
                float baseX = cx * WEATHER_CELL + fx, baseY = cy * WEATHER_CELL + fy;
                // Böe an der Zelle (Kacheln): stetig in der Zeit, so springt keine Flocke
                float gust = Wind.Gust(new Vector2(wx, wy) * (WEATHER_CELL / (cameraZoom * tileMap.TileSize)), t);
                var push = Wind.Direction * (gust * 14f);
                for (int i = 0; i < flakes; i++)
                {
                    uint h = WeatherHash(wx, wy, i);
                    float speed = 18f + (h & 31);                         // Bildpunkte je Sekunde
                    float drift = 8f + (h >> 1 & 15);                     // mit dem Wind, Bildpunkte je Sekunde
                    float y = ((h >> 5 & 127) / 127f * WEATHER_CELL + t * (speed + Wind.Direction.Y * drift)) % WEATHER_CELL + push.Y;
                    float x = ((h >> 12 & 127) / 127f * WEATHER_CELL + t * Wind.Direction.X * drift) % WEATHER_CELL
                              + MathF.Sin(t * 0.9f + (h >> 19 & 63)) * 6f + push.X;
                    float a = (0.55f + (h >> 25 & 15) / 40f) * MathF.Min(1f, snow * 1.5f);
                    float s = size * (0.7f + (h >> 29 & 3) * 0.2f);
                    spriteBatch.Draw(px, new Vector2(baseX + x, baseY + y), null, new Color(244, 248, 255) * a,
                                     0f, Vector2.Zero, s, SpriteEffects.None, 0f);
                }
                for (int i = 0; i < leafCount; i++)
                {
                    uint h = WeatherHash(wx, wy, 1000 + i);
                    float speed = 10f + (h & 15);
                    float drift = 16f + (h >> 1 & 15);                    // Blätter treiben weiter als Flocken
                    float y = ((h >> 5 & 127) / 127f * WEATHER_CELL + t * (speed + Wind.Direction.Y * drift)) % WEATHER_CELL + push.Y;
                    float x = ((h >> 12 & 127) / 127f * WEATHER_CELL + t * Wind.Direction.X * drift) % WEATHER_CELL
                              + MathF.Sin(t * 1.4f + (h >> 19 & 63)) * 10f + push.X * 2f;
                    var farbe = (h >> 25 & 3) switch
                    {
                        0 => new Color(196, 98, 34), 1 => new Color(214, 160, 52), 2 => new Color(150, 64, 30), _ => new Color(176, 128, 50),
                    };
                    float dreh = t * (1.5f + (h >> 27 & 3)) + (h >> 19 & 63);
                    spriteBatch.Draw(px, new Vector2(baseX + x, baseY + y), null, farbe * MathF.Min(1f, leaves * 2f),
                                     dreh, new Vector2(0.5f, 0.5f), new Vector2(size * 1.8f, size), SpriteEffects.None, 0f);
                }
            }
        }
    }

    /// <summary>
    /// Die Jahreszeit in der oberen Leiste (JZ9): Symbol, Name und wann die nächste beginnt -
    /// orange, wenn in weniger als einer Minute der Frost kommt. Rechtsbündig an
    /// <paramref name="right"/>; ohne Jahreszeiten nichts. Rückgabe: die linke Kante.
    /// </summary>
    private float DrawSeasonHud(SpriteBatch spriteBatch, float right, float textY)
    {
        var clock = tileMap.Seasons;
        var font = ScreenManager.Font;
        if (!clock.Enabled || font == null)
            return right;
        var season = clock.At(_gameSeconds);
        var next = SeasonClock.Next(season);
        double rest = clock.SecondsUntilNext(_gameSeconds);
        var span = TimeSpan.FromSeconds(Math.Ceiling(rest));
        string text = $"{Lang.T(SeasonRules.Name(season))} · {Lang.T(SeasonRules.Name(next))} in {(int)span.TotalMinutes}:{span.Seconds:00}";
        bool frost = next == Season.Winter && SeasonRules.HasWinter(tileMap.Climate) && rest < 60;
        var size = font.MeasureString(text);
        float x = right - size.X;
        spriteBatch.DrawString(font, text, new Vector2(x, textY), frost ? Color.Orange : Color.White);
        var icon = (int)season < _seasonIcons.Length ? _seasonIcons[(int)season] : null;
        if (icon != null)
        {
            int h = RESOURCE_ICON_SIZE;
            int w = h * icon.Width / icon.Height;
            x -= w + 6;
            spriteBatch.Draw(icon, new Rectangle((int)x, (HUD_TOP_HEIGHT - h) / 2, w, h), Color.White);
        }
        return x;
    }
}
