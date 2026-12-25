using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Bildpixel der Wegbilder je Welteinheit (C16): eine Kachel zeigt TileSize · ROAD_TEXELS
    // Bildpixel, ein 1328 px breites Wegbild reicht für gut zehn Kacheln
    private const int ROAD_TEXELS = 15;

    private Color[] _roadMapData;

    private Color[] _roadDrawData;

    /// <summary>
    /// Ob auf Kachel (x, y) ein Weg gezeichnet wird (C16).
    /// VERTRAG: true genau dann, wenn tileMap.GetTile(x, y) nicht null ist, RoadLevel &gt;= 1, Type
    /// TileType.Grassland oder TileType.Sand, kein Gebäude (string.IsNullOrEmpty(Building)), kein
    /// Feld (Farm false) und kein fester Rohstoff: ResourceType null oder Food.IsWild() - ein
    /// wanderndes Tier unterbricht den Weg nicht.
    /// </summary>
    internal bool RoadDrawnAt(int x, int y)
    {
        // Kachel außerhalb der Karte: kein Weg
        var tile = tileMap.GetTile(x, y);
        if (tile == null)
            return false;
        // Wegkachel: Stufe 1 oder höher, Gras oder Sand, ohne Gebäude, Feld und
        // festen Rohstoff - ein wanderndes Tier unterbricht den Weg nicht
        return tile.RoadLevel >= 1
               && (tile.Type == TileType.Grassland || tile.Type == TileType.Sand)
               && string.IsNullOrEmpty(tile.Building)
               && !tile.Farm
               && (tile.ResourceType == null || tile.Food.IsWild());
    }

    /// <summary>
    /// Die Wegkarte zum Hochladen (C16): das Gesehene (_roadMapData), dazu für zwei nur schräg
    /// benachbarte Wegkacheln eine Kachel dazwischen - der Wege-Shader verbindet nur gerade
    /// Nachbarn, sonst bekäme ein schräg ausgetretener Pfad Lücken.
    /// VERTRAG: _roadDrawData neu anlegen, falls null oder nicht so lang wie _roadMapData; dann
    /// Array.Copy(_roadMapData, _roadDrawData, Länge). Weg(x, y): innerhalb der Karte und
    /// _roadMapData[y * Width + x].R &gt; 127; frei(x, y): _roadMapData[...].G &lt; 128 (kein Gebäude).
    /// Für jede Wegkachel (x, y), y außen und x innen aufsteigend, und zuerst dy = 1, dann dy = -1:
    /// ist (x + 1, y + dy) Weg, aber weder (x + 1, y) noch (x, y + dy), dann in _roadDrawData R = 255
    /// bei (x + 1, y), falls frei, sonst bei (x, y + dy), falls frei, sonst nichts. Geprüft wird nur
    /// gegen _roadMapData (nie gegen schon Aufgefülltes). Keine Arrays oder Listen je Kachel anlegen
    /// (läuft alle 0,25 s über die ganze Karte). Rückgabe _roadDrawData.
    /// </summary>
    internal Color[] RoadDrawData()
    {
        // Die Wegkarte zum Hochladen: das Gesehene, dazu die schrägen Lücken
        if (_roadDrawData == null || _roadDrawData.Length != _roadMapData.Length)
            _roadDrawData = new Color[_roadMapData.Length];
        Array.Copy(_roadMapData, _roadDrawData, _roadMapData.Length);

        int w = tileMap.Width, h = tileMap.Height;
        // Wegkachel: rot im Gesehenen
        bool Weg(int x, int y)
            => x >= 0 && y >= 0 && x < w && y < h && _roadMapData[y * w + x].R > 127;
        // Freie Kachel: kein Gebäude (grün im Gesehenen)
        bool frei(int x, int y)
            => x >= 0 && y >= 0 && x < w && y < h && _roadMapData[y * w + x].G < 128;

        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                if (!Weg(x, y))
                    continue;
                // Schräg benachbarte Wegkachel: eine der beiden Kantenkacheln
                // auffüllen, damit der Shader die Diagonale verbindet
                for (int s = 0; s < 2; s++)
                {
                    int dy = s == 0 ? 1 : -1;
                    if (!Weg(x + 1, y + dy))
                        continue;
                    if (Weg(x + 1, y) || Weg(x, y + dy))
                        continue;
                    if (frei(x + 1, y))
                        _roadDrawData[(y) * w + (x + 1)].R = 255;
                    else if (frei(x, y + dy))
                        _roadDrawData[(y + dy) * w + (x)].R = 255;
                }
            }
        }
        return _roadDrawData;
    }

    /// <summary>
    /// Die Wege als eigener Durchgang über dem Boden (C16), Aussehen je Weg-Stufe.
    /// VERTRAG: stufe = tileMap.CurrentRoadLevel; nichts, wenn _roadEffect oder _roadMap null ist oder
    /// stufe &lt; 1. road = RoadTextureFor(stufe); p = _roadEffect.Parameters, alles per ?.SetValue:
    /// MapTiles = new Vector2(tileMap.Width, tileMap.Height); RoadTexture = road; NoiseTexture =
    /// _groundNoise; RoadScale = road.Width &lt;= 64 ? 1f : tileMap.TileSize * ROAD_TEXELS / (float)road.Width;
    /// je Stufe HalfWidth, Curb, Ruts, Crown, Fray und Tint (Vector3):
    /// - 1 (Pflasterstraße mit Randsteinen): 0.24f, 1f, 0f, 0f, 0.4f, (0.80f, 0.79f, 0.74f);
    /// - 2 (Erdweg mit Fahrspuren, ausgefranst): 0.27f, 0f, 1f, 0f, 1f, (1f, 1f, 1f);
    /// - 3 und höher (gewölbter Schotter): 0.30f, 0.35f, 0f, 1f, 0.2f, (0.88f, 0.87f, 0.83f);
    /// VergeColor = new Vector3(0.42f, 0.36f, 0.26f). Dann spriteBatch.Begin(SpriteSortMode.Immediate,
    /// BlendState.AlphaBlend, SamplerState.PointClamp, null, null, _roadEffect); spriteBatch.Draw(_roadMap,
    /// TileScreenRect(0, 0, tileMap.Width, tileMap.Height), Color.White); spriteBatch.End();
    /// ReleaseTextureUnits().
    /// </summary>
    private void DrawRoads(SpriteBatch spriteBatch)
    {
        // Die erreichte Weg-Stufe; in der Dunklen Zeit (Stufe 0) gibt es keine Wege
        int stufe = tileMap.CurrentRoadLevel;
        if (_roadEffect == null || _roadMap == null || stufe < 1)
            return;

        var road = RoadTextureFor(stufe);
        var p = _roadEffect.Parameters;
        p["MapTiles"]?.SetValue(new Vector2(tileMap.Width, tileMap.Height));
        p["RoadTexture"]?.SetValue(road);
        p["NoiseTexture"]?.SetValue(_groundNoise);
        p["RoadScale"]?.SetValue(road.Width <= 64 ? 1f : tileMap.TileSize * ROAD_TEXELS / (float)road.Width);

        // Aussehen je Stufe: Breite, Randsteine, Fahrspuren, Krone, Ausfransung, Ton
        var (halfWidth, curb, ruts, crown, fray, tint) = stufe switch
        {
            1 => (0.24f, 1f, 0f, 0f, 0.4f, new Vector3(0.80f, 0.79f, 0.74f)),
            2 => (0.27f, 0f, 1f, 0f, 1f, new Vector3(1f, 1f, 1f)),
            _ => (0.30f, 0.35f, 0f, 1f, 0.2f, new Vector3(0.88f, 0.87f, 0.83f)),
        };
        p["HalfWidth"]?.SetValue(halfWidth);
        p["Curb"]?.SetValue(curb);
        p["Ruts"]?.SetValue(ruts);
        p["Crown"]?.SetValue(crown);
        p["Fray"]?.SetValue(fray);
        p["Tint"]?.SetValue(tint);
        p["VergeColor"]?.SetValue(new Vector3(0.42f, 0.36f, 0.26f));

        spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, _roadEffect);
        spriteBatch.Draw(_roadMap, TileScreenRect(0, 0, tileMap.Width, tileMap.Height), Color.White);
        spriteBatch.End();
        ReleaseTextureUnits();
    }
}
