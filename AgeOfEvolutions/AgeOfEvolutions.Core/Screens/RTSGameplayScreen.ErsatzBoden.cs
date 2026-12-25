using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Wasser: mehrere Varianten zu je WATER_FRAMES Animationsbildern [Variante, Frame]
    private const int WATER_VARIANTS = 3;

    private const int CROWN_VARIANTS = 3;

    private Texture2D _road1Tex;   // Pflasterstraße aus Stein und Zement (Feudalzeit; ohne Bild prozedural)

    private Texture2D _road2Tex;   // Erde, Schlamm und Kies (Ritterzeit)

    private Texture2D _road3Tex;   // verdichteter Schotter (Imperialzeit)

    /// <summary>
    /// Erzeugt prozedurale Pixel-Art-Texturen für alle Kacheltypen + Wasserframes.
    /// Ruft sich in LoadContent, nachdem graphicsDevice verfügbar ist.
    /// </summary>
    private void BuildAoETextures()
    {
        var gd = graphicsDevice;
        px = new Texture2D(gd, 1, 1);
        px.SetData(new[] { Color.White });

        tileTex[TileType.Grassland] = BuildGrassTexture(gd);
        tileTex[TileType.Sand] = BuildSandTexture(gd);
        tileTex[TileType.Rock] = BuildRockTexture(gd);
        // Wald: dunkler Boden als Kachel, die Baumkronen zeichnet DrawCrowns als
        // eigene Figuren darüber – nur so dürfen sie über Kachelgrenzen ragen
        tileTex[TileType.Forest] = BuildForestFloorTexture(gd);
        crownTex = new Texture2D[CROWN_VARIANTS];
        for (int v = 0; v < CROWN_VARIANTS; v++)
            crownTex[v] = BuildCrownTexture(gd, v);
        tileTex[TileType.Mountain] = BuildMountainTexture(gd);
        tileTex[TileType.GoldMine] = BuildGoldTexture(gd);
        tileTex[TileType.Snow] = BuildSandTexture(gd); // Snow ≈ Sand-Optik

        // Wasser in mehreren Varianten zu je vier Frames (Animation)
        waterTex = new Texture2D[WATER_VARIANTS, WATER_FRAMES];
        for (int v = 0; v < WATER_VARIANTS; v++)
            for (int f = 0; f < WATER_FRAMES; f++)
                waterTex[v, f] = BuildWaterTexture(gd, f, v);
        tileTex[TileType.Water] = waterTex[0, 0];
        tileTex[TileType.Base] = BuildGrassTexture(gd); // Startzone = Gras
        tileTex[TileType.Wall] = BuildRockTexture(gd);

        // Einheiten-Sprites (24x24). Basisfarbe blau; Spieler 2 wird beim Zeichnen rot getönt.
        var unitBase = new Color(70, 110, 190);
        unitTex[UnitType.Villager] = BuildVillagerTexture(gd, unitBase);
        unitTex[UnitType.SpearMan] = BuildSpearManTexture(gd, unitBase);
        unitTex[UnitType.Archer] = BuildArcherTexture(gd, unitBase);
        unitTex[UnitType.Cavalry] = BuildCavalryTexture(gd, unitBase);
    }

    private Texture2D BuildGrassTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        b.FillRect(0, 0, 32, 32, new Color(76, 141, 48));
        b.Noise(new Color(76, 141, 48), 10, _texRng, 0.6f);
        // Einzelne helle Grashalme
        for (int i = 0; i < 14; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            b.Set(x, y, new Color(100, 170, 60));
            if (_texRng.NextDouble() < 0.4) b.Set(x, y - 1, new Color(90, 155, 52));
        }
        // Einzelne dunklere Flecken (Erde)
        for (int i = 0; i < 5; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            b.Set(x, y, new Color(60, 110, 40));
            b.Set(x + 1, y, new Color(65, 118, 44));
        }
        return b.Build(gd);
    }

    /// <summary>
    /// Das Wegbild zur Weg-Stufe level (C12/C16): 1 Pflasterstraße aus Stein und Zement
    /// (Feudalzeit), 2 Erde, Schlamm und Kies (Ritterzeit), 3 verdichteter Schotter
    /// (Imperialzeit). DrawRoads legt es auf alle Wege.
    /// VERTRAG: level &lt; 1: null. Sonst zuerst EnsureRoadTextures() (fehlende Bilder
    /// zeichnet das Spiel prozedural), dann level 2 → _road2Tex, level 3 und höher →
    /// _road3Tex, sonst _road1Tex.
    /// </summary>
    private Texture2D RoadTextureFor(int level)
    {
        // In der Dunklen Zeit (Stufe 0) gibt es noch keine Wege
        if (level < 1)
            return null;
        // Fehlende Bilder zeichnet das Spiel prozedural
        EnsureRoadTextures();
        return level switch
        {
            2 => _road2Tex,
            _ => level >= 3 ? _road3Tex : _road1Tex,
        };
    }

    /// <summary>
    /// Weg-Stufenbilder (C12): Feldweg, befestigter Weg, gepflasterter Weg —
    /// kachelbare Bilder. Fehlt ein Bild, zeichnet das Spiel es prozedural
    /// (wie Gras).
    /// </summary>
    private void EnsureRoadTextures()
    {
        var gd = ScreenManager.Game.GraphicsDevice;
        if (_road1Tex == null)
            _road1Tex = BuildRoadTexture(gd, 1);
        if (_road2Tex == null)
            _road2Tex = BuildRoadTexture(gd, 2);
        if (_road3Tex == null)
            _road3Tex = BuildRoadTexture(gd, 3);
    }

    /// <summary>
    /// Ersatzbild der Weg-Stufe stufe (C16), wenn ihr Wegbild fehlt - 32×32, kachelbar,
    /// in der Reihenfolge der Zeitalter: 1 Pflasterstraße (Feudalzeit), 2 Erde mit Schlamm
    /// und Kies (Ritterzeit), 3 verdichteter Schotter (Imperialzeit). Der Bodenshader legt es
    /// einmal je Kachel; ein Rand um das Bild zeichnete dort ein Gitter.
    /// VERTRAG: b = new TextureBuilder(32, 32), am Ende return b.Build(gd).
    /// - stufe == 1: Zement new Color(176, 174, 166) als Fläche (FillRect 0, 0, 32, 32), darauf
    ///   4 × 4 Steine wie bisher beim Pflaster (Reihe ry, Spalte rx, jede zweite Reihe um 4 versetzt,
    ///   7 × 7 Pixel, hell new Color(188, 186, 180) oder dunkler new Color(152, 152, 148) mit
    ///   derselben Regel wie bisher), danach b.Noise(new Color(150, 150, 148), 8, _texRng, 0.3f).
    /// - sonst Grund, hell und dunkel: stufe 2 new Color(128, 106, 70), new Color(150, 126, 88),
    ///   new Color(92, 74, 50); stufe 3 new Color(150, 146, 136), new Color(184, 180, 170),
    ///   new Color(112, 108, 100). FillRect mit dem Grund, b.Noise(grund, 10, _texRng, 0.5f), dann
    ///   Steinchen wie bisher (Zufallslage, zu 55 % hell, zu 50 % ein zweites Pixel rechts davon,
    ///   (x + 1) % 32) - stufe 2: 20, stufe 3: 60 Stück.
    /// - KEIN Rahmen (die bisherige kante-Schleife entfällt).
    /// </summary>
    private Texture2D BuildRoadTexture(GraphicsDevice gd, int stufe)
    {
        var b = new TextureBuilder(32, 32);
        if (stufe == 1)
        {
            // Pflasterstraße: Zement als Fläche, darauf 4 × 4 Steine
            b.FillRect(0, 0, 32, 32, new Color(176, 174, 166));
            for (int ry = 0; ry < 4; ry++)
                for (int rx = 0; rx < 4; rx++)
                {
                    int ox = (ry % 2) * 4;
                    int px = (rx * 8 + ox) % 32, py = ry * 8;
                    bool koppelHell = (rx + ry) % 2 == 0 || _texRng.NextDouble() < 0.35;
                    b.FillRect(px, py, 7, 7, koppelHell ? new Color(188, 186, 180) : new Color(152, 152, 148));
                }
            b.Noise(new Color(150, 150, 148), 8, _texRng, 0.3f);
            return b.Build(gd);
        }
        // Erde mit Schlamm und Kies (Ritterzeit) bzw. verdichteter Schotter (Imperialzeit)
        var grund = stufe == 2 ? new Color(128, 106, 70) : new Color(150, 146, 136);
        var hell = stufe == 2 ? new Color(150, 126, 88) : new Color(184, 180, 170);
        var dunk = stufe == 2 ? new Color(92, 74, 50) : new Color(112, 108, 100);
        b.FillRect(0, 0, 32, 32, grund);
        b.Noise(grund, 10, _texRng, 0.5f);
        int anzahl = stufe == 2 ? 20 : 60;
        for (int i = 0; i < anzahl; i++)
        {
            int x = _texRng.Next(32), y = _texRng.Next(32);
            bool h = _texRng.NextDouble() < 0.55;
            b.Set(x, y, h ? hell : dunk);
            if (_texRng.NextDouble() < 0.5)
                b.Set((x + 1) % 32, y, h ? hell : dunk);
        }
        return b.Build(gd);
    }

    /// <summary>
    /// Waldboden: dunkel und leicht verrauscht. Die Bäume stehen nicht in der
    /// Kacheltextur – eine Textur kann nicht über ihren Rand hinaus zeichnen,
    /// und abgeschnittene Kronen zeigten das Kachelraster.
    /// </summary>
    private Texture2D BuildForestFloorTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        b.FillRect(0, 0, 32, 32, new Color(38, 72, 30));
        b.Noise(new Color(38, 72, 30), 8, new Random(4711), 0.7f);
        return b.Build(gd);
    }

    /// <summary>
    /// Getreidefeld: ein dunklerer Erdfleck mit mehreren senkrechten
    /// Getreidehalmen in Goldgelb. Wird bei voller Ernte hell, bei leerer
    /// Kachel (RegrowCrop) dunkel — die Geometrie bleibt, nur die Farbe wechselt.
    /// </summary>
    private Texture2D BuildFarmTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        // Gras/Erde-Grund (dunkler als Wiese, heller als ein gepflügtes Feld)
        b.FillRect(0, 0, 32, 32, new Color(110, 85, 50));
        b.Noise(new Color(110, 85, 50), 6, _texRng, 0.3f);
        // Getreidehalme: 4–5 senkrechte, mit Ähren an der Spitze
        var stalk = new Color(170, 145, 65);
        var head = new Color(210, 185, 85);
        int[] xs = { 6, 11, 16, 21, 27 };
        foreach (int sx in xs)
        {
            b.FillRect(sx, 12, 2, 16, stalk);
            b.FillRect(sx - 1, 10, 4, 3, head);
            b.FillRect(sx, 9, 2, 2, new Color(230, 215, 115));
        }
        // Erdfurchen zwischen den Halmen
        for (int x = 2; x < 30; x++)
            if ((x + 1) % 5 == 0) b.Set(x, 26, new Color(70, 55, 30));
        return b.Build(gd);
    }
}
