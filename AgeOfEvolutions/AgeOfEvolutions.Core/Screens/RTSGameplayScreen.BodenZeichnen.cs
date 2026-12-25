using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private Texture2D _grassTex;

    private Texture2D _sandTex;

    private Texture2D _snowTex, _iceTex, _leafTex, _slushTex, _lakeMap;

    // Ziel * Quelle * 2: die Tönung des Grases, 0,5 lässt den Boden, wie er ist
    private static readonly BlendState MultiplyTwice = new()
    {
        ColorSourceBlend = Blend.DestinationColor, ColorDestinationBlend = Blend.SourceColor,
        AlphaSourceBlend = Blend.Zero, AlphaDestinationBlend = Blend.One,
    };

    private const int GROUND_TEXELS = 10;   // Bildpixel der Bodenbilder je Welteinheit

    // Bildpixel der Grasbilder je Welteinheit: mehr als bei Sand und Wasser - die Halme
    // sollen neben Bäumen und Figuren klein bleiben, das Bild wiederholt sich dafür öfter
    private const int GRASS_TEXELS = 20;

    private Texture2D _groundControl;     // Steuerbild: Sand, Wasser, Tiefe (BuildGroundControl)

    /// <summary>
    /// Bodenkacheln: Gras, Sand und Wasser aus den großen Bodenbildern, sonst die
    /// gezeichneten Kacheltexturen, am Wasser die Uferlinie. Unter Bäumen, Stein
    /// und Gold liegt Gras, wenn sie als Sprites geladen sind - DrawTree (in der
    /// Tiefenschicht) und DrawPile (in DrawTileMap) stellen sie darauf; der dunkle Waldboden zeigte
    /// neben einzelnen Bäumen sein Kachelquadrat. Draw ruft das in einem eigenen
    /// SpriteBatch mit SamplerState.LinearWrap auf: die Bodenbilder sind
    /// kachelbar, und das treibende Wasser greift über den Bildrand hinaus.
    /// </summary>
    private void DrawGround(SpriteBatch spriteBatch)
    {
        // Schnee auf den Feldern nur, wenn er auch sonst liegt (Jahreszeit-Shader da)
        float fieldSnow = SeasonGroundShaded ? _look.Snow : 0f;
        for (int x = 0; x < tileMap.Width; x++)
        {
            for (int y = 0; y < tileMap.Height; y++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null) continue;
                // Gras, Sand, Wasser und Wege (C16) hat DrawGroundShaded schon gezeichnet
                if (GroundShaded && !tile.Farm) continue;

                var rect = TileScreenRect(x, y);
                if (!rect.Intersects(screenBounds)) continue;

                bool grassUnder = tile.Type == TileType.Grassland || PileSprites(tile.Type).Length > 0
                                  || (tile.Type == TileType.Forest && _treeSprites.Length > 0);
                if (tile.Type == TileType.Water && _waterGroundTex != null)
                    DrawWater(spriteBatch, x, y, rect);
                else if (tile.Farm && _soilTex != null && _wheatTex != null)
                {
                    DrawField(spriteBatch, tile, rect);
                    // Jahreszeiten (JZ6): Schnee auf dem Acker, die Furchen scheinen durch
                    if (fieldSnow > 0f && _soilSnowTex != null)
                        spriteBatch.Draw(_soilSnowTex, rect, FieldPart(tile, _soilSnowTex.Width, _soilSnowTex.Height),
                                         Color.White * fieldSnow);
                    else if (fieldSnow > 0f)
                        DrawGroundImage(spriteBatch, _snowTex, x, y, rect, alpha: fieldSnow * 0.85f);
                }
                else if (tile.RoadLevel >= 1)
                {
                    // Wege (C12): Feldweg, befestigt oder gepflastert je Stufe
                    EnsureRoadTextures();
                    var weg = tile.RoadLevel switch { 2 => _road2Tex, 3 => _road3Tex, _ => _road1Tex };
                    if (weg != null)
                        DrawGroundImage(spriteBatch, weg, x, y, rect);
                }
                else if (tile.Type == TileType.Sand && _sandTex != null)
                    DrawGroundImage(spriteBatch, _sandTex, x, y, rect);
                else if (grassUnder && _grassTex != null)
                    DrawGroundImage(spriteBatch, _grassTex, x, y, rect);
                else if (GetTileTexture(tile) is { } tex)
                    spriteBatch.Draw(tex, rect, Color.White);
                if (tile.Type == TileType.Water)
                    DrawShore(spriteBatch, x, y, rect);
            }
        }
    }

    /// <summary>
    /// Gras, Sand und Wasser in einem Zug mit dem Bodenshader: das Steuerbild über
    /// die ganze Karte gelegt, der Shader rechnet daraus jeden Bildpunkt. Felder
    /// legt DrawGround danach darüber.
    /// </summary>
    private void DrawGroundShaded(SpriteBatch spriteBatch)
    {
        var p = _groundEffect.Parameters;
        p["MapTiles"]?.SetValue(new Vector2(tileMap.Width, tileMap.Height));
        p["Time"]?.SetValue(animationTime);
        // DetailScale gilt für Sand, Wasser und Erde: deshalb Breite des Sandbilds (1024), nicht des Grasbilds (1328)
        p["DetailScale"]?.SetValue(tileMap.TileSize * GROUND_TEXELS / (float)_sandTex.Width);
        // Gras bekommt seinen eigenen, feineren Maßstab (GRASS_TEXELS) mit der Breite des Grasbilds
        p["GrassScale"]?.SetValue(tileMap.TileSize * GRASS_TEXELS / (float)_grassTex.Width);
        p["LiveTexture"]?.SetValue(_groundLive);
        p["GrassTexture"]?.SetValue(_grassTex);
        p["SandTexture"]?.SetValue(_sandTex);
        // Dünen und Kies nur, wenn beide Bilder da sind - sonst bleibt der Sand wie bisher
        bool variety = _sandDuneTex != null && _sandGravelTex != null;
        p["SandVariety"]?.SetValue(variety ? 1f : 0f);
        p["DuneTexture"]?.SetValue(_sandDuneTex ?? _sandTex);
        p["GravelTexture"]?.SetValue(_sandGravelTex ?? _sandTex);
        // Fehlt ein Bild, steht das Grundgras dafür
        p["DryGrassTexture"]?.SetValue(_dryGrassTex ?? _grassTex);
        p["LushGrassTexture"]?.SetValue(_lushGrassTex ?? _grassTex);
        p["FlowerGrassTexture"]?.SetValue(_flowerGrassTex ?? _grassTex);
        p["TallGrassTexture"]?.SetValue(_tallGrassTex ?? _grassTex);
        p["BareEarthTexture"]?.SetValue(_bareEarthTex ?? _dryGrassTex ?? _grassTex);
        p["NoiseTexture"]?.SetValue(_groundNoise);

        spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.Opaque, SamplerState.LinearClamp,
                          null, null, _groundEffect);
        spriteBatch.Draw(_groundControl, MapRectWithMargin, SourceWithMargin(_groundControl), Color.White);
        spriteBatch.End();
        // Texture Units freigeben, siehe ReleaseTextureUnits
        ReleaseTextureUnits();
    }

    // Das Laubbild (Boden/laub) zeigt nur rund 20 Blätter über die ganze Breite - in der
    // Bilddichte des Grases wäre jedes Blatt so groß wie ein Kopf; so oft öfter wiederholt
    private const float LEAF_TEX_REPEAT = 3f;

    /// <summary>
    /// Die Jahreszeit auf dem Boden (JZ6), zwei Durchgänge von Effects/Jahreszeit über dem
    /// Steuerbild, wie DrawGroundShaded über die ganze Karte.
    /// VERTRAG:
    /// - nichts, wenn SeasonGroundShaded false ist oder CurrentSeasonLook.IsPlain (Sommer, aus);
    /// - Technik Toenung mit MultiplyTwice nur bei Green, Autumn oder Dry über 0; Technik Decke
    ///   mit BlendState.AlphaBlend nur bei Snow, Ice oder Litter über 0;
    /// - Parameter per ?.SetValue: MapTiles, je Bild Scale = TileSize * GROUND_TEXELS / Bildbreite
    ///   (fehlt es: 1; das Laubbild dazu mal LEAF_TEX_REPEAT), die sechs Werte aus SeasonLook, HasIce/HasLeaves/HasSlush 1 oder 0,
    ///   LiveTexture = _groundLive, LakeTexture = _lakeMap, NoiseTexture = _groundNoise, die vier
    ///   Bilder (fehlende als null);
    /// - nach jedem Durchgang ReleaseTextureUnits (C16: die Techniken legen das Rauschbild an
    ///   verschiedene Units).
    /// </summary>
    private void DrawSeasonGround(SpriteBatch spriteBatch)
    {
        if (!SeasonGroundShaded)
            return;
        var look = CurrentSeasonLook;
        if (look.IsPlain)
            return;
        var p = _seasonEffect.Parameters;
        float Scale(Texture2D t) => t == null ? 1f : tileMap.TileSize * GROUND_TEXELS / (float)t.Width;
        p["MapTiles"]?.SetValue(new Vector2(tileMap.Width, tileMap.Height));
        p["SnowScale"]?.SetValue(Scale(_snowTex));
        p["IceScale"]?.SetValue(Scale(_iceTex));
        p["LeafScale"]?.SetValue(Scale(_leafTex) * LEAF_TEX_REPEAT);
        p["SlushScale"]?.SetValue(Scale(_slushTex));
        p["Green"]?.SetValue(look.Green);
        p["Autumn"]?.SetValue(look.Autumn);
        p["Dry"]?.SetValue(look.Dry);
        p["Snow"]?.SetValue(look.Snow);
        p["Ice"]?.SetValue(look.Ice);
        p["Litter"]?.SetValue(look.Litter);
        p["HasIce"]?.SetValue(_iceTex != null ? 1f : 0f);
        p["HasLeaves"]?.SetValue(_leafTex != null ? 1f : 0f);
        p["HasSlush"]?.SetValue(_slushTex != null ? 1f : 0f);
        p["LiveTexture"]?.SetValue(_groundLive);
        p["LakeTexture"]?.SetValue(_lakeMap);
        p["NoiseTexture"]?.SetValue(_groundNoise);
        p["SnowTexture"]?.SetValue(_snowTex);
        p["IceTexture"]?.SetValue(_iceTex);
        p["LeafTexture"]?.SetValue(_leafTex);
        p["SlushTexture"]?.SetValue(_slushTex);

        var rect = MapRectWithMargin;
        if (look.Green > 0f || look.Autumn > 0f || look.Dry > 0f)
        {
            _seasonEffect.CurrentTechnique = _seasonEffect.Techniques["Toenung"];
            spriteBatch.Begin(SpriteSortMode.Immediate, MultiplyTwice, SamplerState.LinearClamp, null, null, _seasonEffect);
            spriteBatch.Draw(_groundControl, rect, SourceWithMargin(_groundControl), Color.White);
            spriteBatch.End();
            ReleaseTextureUnits();
        }
        if (look.Snow > 0f || look.Ice > 0f || look.Litter > 0f)
        {
            _seasonEffect.CurrentTechnique = _seasonEffect.Techniques["Decke"];
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, _seasonEffect);
            spriteBatch.Draw(_groundControl, rect, SourceWithMargin(_groundControl), Color.White);
            spriteBatch.End();
            ReleaseTextureUnits();
        }
    }
}
