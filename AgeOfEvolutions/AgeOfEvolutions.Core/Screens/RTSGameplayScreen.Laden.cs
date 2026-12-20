using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const int ATTACK_FRAMES = 8;

    // Windrad der Mühle: muehle_ohne_* ist die Mühle ohne gemalte Flügel, je
    // Zeitalter eine, Gebaeude/muehle_fluegel das Flügelkreuz von vorn für alle.
    // MillHubs hält je Mühlenbild die Nabe als Anteil am Bild (am Bild gemessen)
    // und den Durchmesser des Kreuzes als Anteil an seiner Breite; die Drehung in
    // Bogenmaß je Sekunde
    private static readonly Dictionary<string, (Vector2 Hub, float Size)> MillHubs = new()
    {
        ["Gebaeude/muehle_ohne"] = (new(0.566f, 0.396f), 1.0f),
        ["Gebaeude/dunkel/muehle_ohne"] = (new(0.227f, 0.45f), 1.0f),
        ["Gebaeude/feudal/muehle_ohne"] = (new(0.498f, 0.593f), 1.0f),
        ["Gebaeude/ritter/muehle_ohne"] = (new(0.494f, 0.554f), 1.0f),
        ["Gebaeude/imperial/muehle_ohne"] = (new(0.492f, 0.368f), 1.0f),
    };

    private readonly Dictionary<Texture2D, (Vector2 Hub, float Size)> _millHubs = new();

    // Fahnen auf den Gebäuden: das Fahnentuch je Gebäudebild (Mast links), am Bild
    // gemessen und um die Kontur erweitert - jedes Zeitalter malt es woanders.
    // DrawWavingFlag lässt es wehen: Ausschlag als Anteil an der Tuchhöhe, Welle in
    // Bogenmaß je Sekunde
    private static readonly Dictionary<string, Rectangle> FlagCloth = new()
    {
        ["Gebaeude/haus"] = new(64, 12, 48, 36),
        ["Gebaeude/muehle"] = new(168, 5, 37, 21),
        ["Gebaeude/muehle_ohne"] = new(168, 5, 37, 21),
        ["Gebaeude/wachturm"] = new(131, 12, 50, 40),
        ["Gebaeude/bergbaulager"] = new(236, 130, 20, 22),
        ["Gebaeude/holzfaellerlager"] = new(208, 190, 21, 18),
        ["Gebaeude/dunkel/haus"] = new(78, 13, 41, 38),
        ["Gebaeude/dunkel/muehle_ohne"] = new(166, 1, 44, 28),
        ["Gebaeude/dunkel/holzfaellerlager"] = new(11, 127, 27, 24),
        ["Gebaeude/dunkel/bergbaulager"] = new(207, 22, 49, 35),
        ["Gebaeude/feudal/haus"] = new(73, 26, 27, 20),
        ["Gebaeude/feudal/muehle_ohne"] = new(130, 4, 60, 29),
        ["Gebaeude/feudal/holzfaellerlager"] = new(237, 122, 19, 20),
        ["Gebaeude/feudal/bergbaulager"] = new(214, 16, 42, 36),
        ["Gebaeude/feudal/wachturm"] = new(130, 7, 45, 28),
        ["Gebaeude/ritter/haus"] = new(66, 26, 29, 23),
        ["Gebaeude/ritter/muehle_ohne"] = new(131, 4, 51, 27),
        ["Gebaeude/ritter/bergbaulager"] = new(236, 124, 20, 22),
        ["Gebaeude/ritter/wachturm"] = new(130, 8, 54, 28),
        ["Gebaeude/imperial/haus"] = new(76, 11, 35, 30),
        ["Gebaeude/imperial/muehle_ohne"] = new(131, 9, 49, 35),
        ["Gebaeude/imperial/holzfaellerlager"] = new(92, 9, 29, 19),
        ["Gebaeude/imperial/bergbaulager"] = new(223, 122, 33, 22),
        ["Gebaeude/imperial/wachturm"] = new(131, 7, 56, 37),
        ["Gebaeude/dunkel/kaserne"] = new(344, 103, 39, 25),
        ["Gebaeude/feudal/kaserne"] = new(336, 80, 47, 34),
        ["Gebaeude/feudal/schiessstand"] = new(335, 137, 49, 41),
        ["Gebaeude/feudal/stall"] = new(316, 46, 68, 37),
        ["Gebaeude/feudal/schmiede"] = new(321, 78, 63, 51),
        ["Gebaeude/feudal/markt"] = new(457, 104, 55, 50),
        ["Gebaeude/ritter/kaserne"] = new(327, 223, 56, 33),
        ["Gebaeude/ritter/schiessstand"] = new(338, 229, 45, 37),
        ["Gebaeude/ritter/stall"] = new(347, 139, 37, 30),
        ["Gebaeude/ritter/schmiede"] = new(334, 160, 50, 35),
        ["Gebaeude/ritter/markt"] = new(447, 66, 64, 52),
        ["Gebaeude/ritter/belagerungswerkstatt"] = new(405, 155, 72, 38),
        ["Gebaeude/ritter/kloster"] = new(327, 79, 39, 29),
        ["Gebaeude/ritter/burg"] = new(271, 12, 156, 84),
        ["Gebaeude/imperial/kaserne"] = new(342, 223, 42, 26),
        ["Gebaeude/imperial/schiessstand"] = new(336, 88, 48, 48),
        ["Gebaeude/imperial/stall"] = new(282, 38, 55, 35),
        ["Gebaeude/imperial/schmiede"] = new(317, 90, 66, 46),
        ["Gebaeude/imperial/markt"] = new(433, 85, 79, 44),
        ["Gebaeude/imperial/belagerungswerkstatt"] = new(441, 165, 68, 44),
        ["Gebaeude/imperial/universitaet"] = new(367, 158, 90, 45),
        ["Gebaeude/imperial/kloster"] = new(278, 78, 52, 42),
        ["Gebaeude/imperial/burg"] = new(270, 12, 143, 66),
        ["Gebaeude/imperial/wunder"] = new(428, 39, 163, 119),
        // Hafen: das zeitlose Bild ist zugleich das der Dunklen Zeit (2026-11-17)
        ["Gebaeude/hafen"] = new(330, 42, 54, 32),
        ["Gebaeude/dunkel/hafen"] = new(330, 42, 54, 32),
        ["Gebaeude/feudal/hafen"] = new(327, 48, 49, 33),
        ["Gebaeude/ritter/hafen"] = new(310, 97, 51, 36),
        ["Gebaeude/imperial/hafen"] = new(334, 25, 48, 30),
    };

    private readonly Dictionary<Texture2D, Rectangle> _flagCloths = new();

    // Die Abbaustufen jedes Haufenbilds (R2), in der Reihenfolge von Tile.PileStage: voll,
    // drei Viertel, halb, ein Viertel. Gleicher Zuschnitt wie das volle Bild, der Haufen
    // darin nur niedriger - er wird so an derselben Stelle kleiner.
    private static readonly string[] PileStageSuffixes = { "", "_75", "_50", "_25" };

    private Texture2D _fogNoise;   // weiches Rauschbild für den Nebel (nur grobe Oktaven)

    private Texture2D _alertDisc;

    public override void UnloadContent()
    {
        _music.Stop();            // vor dem Menü, das seine Musik neu startet
        UnloadSeasonOverlays();   // Herbst- und Schneeauflagen (JZ7)
        tileTexture?.Dispose();
        tileTexture = null;
        px?.Dispose(); px = null;
        _fogMask?.Dispose(); _fogMask = null; _fogMaskBuf = null; _fogBlur = null; _fogRaw = null; _fogTemp = null; _fogDarkRaw = null; _fogDarkBlur = null;
        _alarmSound?.Dispose(); _alarmSound = null;
        _alertDisc?.Dispose(); _alertDisc = null;   // Angriffskreis der Minikarte (AM1)
        foreach (var t in tileTex.Values) t?.Dispose();
        tileTex.Clear();
        foreach (var t in waterTex) t?.Dispose();
        waterTex = new Texture2D[0, 0];
        foreach (var t in crownTex) t?.Dispose();
        crownTex = Array.Empty<Texture2D>();
        foreach (var t in unitTex.Values) t?.Dispose();
        unitTex.Clear();
        _groundControl?.Dispose(); _groundControl = null;
        _groundLive?.Dispose(); _groundLive = null;
        _groundNoise?.Dispose(); _groundNoise = null;
        _fogNoise?.Dispose(); _fogNoise = null;
    }

    /// <summary>Lädt ein Bild aus dem Content-Verzeichnis, null wenn es fehlt.</summary>
    private Texture2D LoadOptional(string asset)
    {
        try
        {
            var tex = ScreenManager.Game.Content.Load<Texture2D>(asset);
            if (tex != null)
                _assetOf[tex] = asset;   // für die Winterkleidung (JZ7): Bild → Name
            return tex;
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
            // Das Spiel läuft ohne das Bild weiter - aber der Grund kommt ins
            // Log, sonst verschwindet das Asset unauffindbar (bekanntes
            // Pitfall, siehe docs/Bilder-einbinden.md).
            Diagnostics.GameLog.Warn("Asset fehlt: " + asset);
            return null;
        }
    }

    /// <summary>
    /// Lädt das Gebäudebild asset + colour, falls es das gibt, und merkt sich dazu
    /// sein Fahnentuch (FlagCloth), bei der Mühle die Nabe (MillHubs), seinen Kamin
    /// (ChimneyTops) und bei der Schmiede die Feuerstelle (ForgeFires). All das
    /// gehört zum Bild, nicht zum Gebäudetyp - jedes Zeitalter malt es woanders.
    /// </summary>
    private Texture2D LoadBuildingSprite(string asset, string colour)
    {
        var sprite = LoadOptional(asset + colour);
        if (sprite == null)
            return null;
        if (FlagCloth.TryGetValue(asset, out var cloth))
            _flagCloths[sprite] = cloth;
        if (MillHubs.TryGetValue(asset, out var mill))
            _millHubs[sprite] = mill;
        if (ChimneyTops.TryGetValue(asset, out var chimney))
            _chimneys[sprite] = chimney;
        if (ForgeFires.TryGetValue(asset, out var fire))
            _forgeFires[sprite] = fire;
        return sprite;
    }

    /// <summary>
    /// Die Schlagphasen zu einem Soldatenbild: asset + "_schlag1" + colour bis
    /// asset + "_schlag8" + colour (C4n). VERTRAG: ein Feld mit ATTACK_FRAMES Bildern in dieser
    /// Reihenfolge (LoadOptional je Bild); fehlt eines, null - dann schlägt die Figur wie bisher
    /// mit dem ganzen Körper aus.
    /// </summary>
    private Texture2D[] LoadAttack(string asset, string colour)
    {
        // Die acht Schlagphasen je Bild (C4n); fehlt eines, null - dann schlägt die Figur wie bisher
        // mit dem ganzen Körper aus
        var frames = new Texture2D[ATTACK_FRAMES];
        for (int i = 0; i < frames.Length; i++)
        {
            frames[i] = LoadOptional(asset + "_schlag" + (i + 1) + colour);
            if (frames[i] == null)
                return null;
        }
        return frames;
    }

    /// <summary>
    /// Die Gehphasen zu einem Bild: asset + "_lauf1" + colour bis asset + "_lauf8" + colour
    /// (C4m). VERTRAG: ein Feld mit Gait.WALK_FRAMES Bildern in dieser Reihenfolge (LoadOptional
    /// je Bild); fehlt eines, null - dann gleitet die Figur wie bisher.
    /// </summary>
    private Texture2D[] LoadWalk(string asset, string colour)
    {
        // Die acht Gehphasen je Bild (C4m); fehlt eines, null - dann gleitet die Figur wie bisher
        var frames = new Texture2D[Gait.WALK_FRAMES];
        for (int i = 0; i < frames.Length; i++)
        {
            frames[i] = LoadOptional(asset + "_lauf" + (i + 1) + colour);
            if (frames[i] == null)
                return null;
        }
        return frames;
    }

    /// <summary>
    /// Die Gehphasen zum Dorfbewohner-Standbild stand aus seinem Ordner folder (C4m):
    /// LoadWalk(folder + "dorfbewohner", colour), oder null, wenn stand null ist oder eine Phase
    /// fehlt; dann gleitet die Figur wie bisher. Gehphasen eines anderen Zeitalters passen
    /// nicht zur Kleidung und werden deshalb nicht genommen.
    /// </summary>
    private Texture2D[] VillagerWalkCycle(Texture2D stand, string folder, string colour)
        => stand != null ? LoadWalk(folder + "dorfbewohner", colour) : null;

    /// <summary>Das Bild asset im Ordner des Zeitalters age: aus Gebaeude/haus wird Gebaeude/feudal/haus.</summary>
    private static string AgeAsset(string asset, int age)
        => asset.Replace("Gebaeude/", "Gebaeude/" + AgeFolders[age] + "/");

    /// <summary>
    /// Lädt die Haufenbilder samt ihren Abbaustufen (R2): je vollem Bild, das es gibt, ein Feld
    /// mit einem Eintrag je PileStageSuffixes. Fehlt eine Stufe, steht dort das volle Bild.
    /// </summary>
    private Texture2D[][] LoadPileSprites(string[] assets) => assets
        .Select(a => (Voll: LoadOptional(a), Asset: a))
        .Where(a => a.Voll != null)
        .Select(a => PileStageSuffixes.Select(s => s.Length == 0 ? a.Voll : LoadOptional(a.Asset + s) ?? a.Voll).ToArray())
        .ToArray();

    private Texture2D _fogMask;

    private Color[]   _fogMaskBuf;

    private float[]   _fogRaw;

    private float[]   _fogDarkRaw;
}
