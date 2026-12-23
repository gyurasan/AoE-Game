using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private void DrawTileMap(SpriteBatch spriteBatch)
    {
        // Den Boden hat DrawGround schon gezeichnet, hier kommt alles darauf.

        // Nahrungskacheln (Schafe, Beeren, Fische) und Getreidefelder als Objekte.
        // Farm-Kacheln bleiben sichtbar, auch wenn ihr Vorschot geerntet ist: sie
        // wachsen nach und werden mit zunehmendem Fortschritt heller gezeichnet.
        for (int x = 0; x < tileMap.Width; x++)
        {
            for (int y = 0; y < tileMap.Height; y++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null) continue;
                bool isFarm = tile.Farm;
                bool isFood = tile.ResourceType == Resource.Food;
                if (!isFarm && !isFood) continue;

                var rect = TileScreenRect(x, y);
                if (!rect.Intersects(screenBounds)) continue;

                // Fische schwimmen im Wasser, das der erste Durchlauf schon
                // gezeichnet hat — Gras-Grund nur unter Schaf und Beerenbusch.
                // Eine Farm hat ihren eigenen Erdfleck; darunter nur ein neutraler
                // dunkler Grund, damit die Halme absetzen.
                bool isFish = tile.Food == FoodSource.Fish;
                bool isSheep = tile.Food == FoodSource.Sheep;
                if (isFarm && _soilTex != null && _wheatTex != null)
                    continue;
                // Schafe und Rehe mit Bild stehen in der Zeilenschicht (DrawAnimal)
                if (AnimalSprites(tile.Food).Length > 0)
                    continue;
                // Ein Raubtier ohne Bild wird nicht als Beerenbusch gezeichnet (RT)
                if (tile.Food.IsPredator())
                    continue;
                // Beerenbüsche mit Bild stehen in der Tiefenschicht (DrawBerryBush)
                if (tile.Food == FoodSource.Berries && _berrySprites.Length > 0)
                    continue;
                if (isFarm)
                    spriteBatch.Draw(px, rect, new Color(70, 55, 30));
                else if (GroundShaded)
                {
                    // Der Grund kommt schon aus dem Bodenshader - ein Grasquadrat
                    // darüber stünde als Flicken in der Wiese
                }
                else if (!isFish && _grassTex != null)
                    DrawGroundImage(spriteBatch, _grassTex, x, y, rect);
                else if (!isFish && tileTex.TryGetValue(TileType.Grassland, out var grass))
                    spriteBatch.Draw(grass, rect, Color.White);

                // Fischschwärme zieht der Bodenshader unter der Wasseroberfläche
                if (isFish && GroundShaded)
                    continue;

                var objTex = isFarm ? BuildFarmTextureCached()
                           : isFish ? BuildFishTextureCached()
                           : isSheep ? BuildSheepTextureCached()
                           : BuildBerryTextureCached();

                // Wachstumsanzeige: Farm-Kachel mit Vorrat zeigt helles Weizenfeld;
                // geerntete (Vorrat 0) dunkle Erde — die Nachwachst-Zeit (100 s)
                // ist sichtbar an der Dunkelheit; ein heller werdendes Feld
                // bedeutet wachsendes Getreide.
                Color tint = Color.White;
                if (isFarm)
                {
                    bool full = tile.ResourceType == Resource.Food && tile.ResourceAmount > 0;
                    tint = full ? new Color(255, 240, 180) : new Color(80, 60, 30);
                }
                if (objTex != null)
                    spriteBatch.Draw(objTex, rect, tint);
            }
        }

        // Flache Objekte im Boden (Stein- und Goldhaufen, Fleisch erlegter
        // Tiere): sie liegen flach auf dem Boden, man läuft darüber — deshalb
        // nehmen sie nicht an der Tiefenordnung teil und verdecken nichts,
        // was hinter ihnen steht. Zeilenweise wie der Boden gezeichnet; die
        // Felder haben ihre eigene Zeile im Nahrungsdurchlauf.
        CollectMinedTiles();
        for (int y = 0; y < tileMap.Height; y++)
        {
            for (int x = 0; x < tileMap.Width; x++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null) continue;
                if (PileSprites(tile.Type).Length > 0)
                {
                    DrawPile(spriteBatch, x, y, PileSprites(tile.Type), HoverWantsTile(x, y));
                }
                else if (MeatOnGround(tile, x, y))
                {
                    // Das Fleisch liegt am Boden (DrawAnimal zeichnet es ruhig
                    // an der Stelle, Schatten inklusive)
                    DrawAnimal(spriteBatch, tile, x, y, AnimalSprites(tile.Food), HoverWantsTile(x, y));
                }
            }
        }

        // Der Auswahlrahmen liegt unter allen Bildern - vorn und an den
        // Seiten bleibt er sichtbar, das Bild überdeckt, was dahinter liegt.
        // Die Lebensbalken zeichnet DrawUnits über alle Bilder der
        // Tiefenschicht. (Bisher lagen sie hier UNTER Bäumen und Gebäuden,
        // die erst danach in DrawUnits kommen.)
        foreach (var b in tileMap.Buildings)
        {
            if (b == selectedBuilding)
                DrawBuildingSelection(spriteBatch, b);
        }
    }

    /// <summary>
    /// Bodenkachel aus einem großen kachelbaren Bodenbild (Gras, Sand, Wasser):
    /// die Kachel (x, y) zeigt ihren eigenen Ausschnitt, GROUND_TEXELS Bildpixel
    /// je Welteinheit - die KI-Bilder sind grob gepixelt, bei einem Bildpixel je
    /// Welteinheit wurden die Halme riesig. Die Bilder wiederholen sich alle acht
    /// Kacheln. Gespiegelt statt wiederholt zeigte das Gras an jeder Spiegelkante
    /// einen Streifen, wo die Halmspitzen aufeinanderstießen. drift verschiebt den
    /// Ausschnitt um so viele Bildpixel; über den Bildrand hinaus geht das nur im
    /// Bodendurchgang mit wiederholender Abtastung (DrawGround).
    /// </summary>
    private void DrawGroundImage(SpriteBatch spriteBatch, Texture2D image, int x, int y, Rectangle rect,
                                 Vector2 drift = default, float alpha = 1f)
    {
        int ts = tileMap.TileSize * GROUND_TEXELS, size = image.Width;
        var source = new Rectangle((x * ts + (int)drift.X) % size, (y * ts + (int)drift.Y) % size, ts, ts);
        spriteBatch.Draw(image, rect, source, Color.White * alpha);
    }

    /// <summary>
    /// Wasser aus dem Wasserbild in zwei Lagen, die langsam in verschiedene
    /// Richtungen treiben: die Kräusel wandern und überlagern sich wie auf einem
    /// See im Wind. Beide Lagen hängen nur an animationTime, nicht an der Kachel -
    /// über Kachelgrenzen hinweg bleibt das Bild so lückenlos.
    /// </summary>
    private void DrawWater(SpriteBatch spriteBatch, int x, int y, Rectangle rect)
    {
        int size = _waterGroundTex.Width;
        float t = animationTime;
        DrawGroundImage(spriteBatch, _waterGroundTex, x, y, rect, new Vector2(t * 6f, t * 2f));
        DrawGroundImage(spriteBatch, _waterGroundTex, x, y, rect,
                        new Vector2(size / 2 + t * 2f, size / 3 + t * 5f), 0.4f);
    }

    /// <summary>
    /// Ufer: an jeder Kante, hinter der Land liegt, eine hellere
    /// Flachwasserkante mit Schaumlinie. So sieht man, wo das Wasser aufhört,
    /// ohne eigene Uferkacheln.
    /// </summary>
    private void DrawShore(SpriteBatch spriteBatch, int x, int y, Rectangle rect)
    {
        int shallow = Math.Max(2, rect.Width / 6);
        int foam = Math.Max(1, rect.Width / 32);
        // Halbdurchsichtig, damit die Wellen des Wasserbilds durchscheinen - deckend
        // war die Kante neben ihnen ein flaches hellblaues Band
        var shallowColor = new Color(80, 145, 200) * 0.55f;
        var foamColor = new Color(205, 228, 240) * 0.8f;

        if (IsLand(x, y - 1))   // oben
        {
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Y, rect.Width, shallow), shallowColor);
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Y, rect.Width, foam), foamColor);
        }
        if (IsLand(x, y + 1))   // unten
        {
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Bottom - shallow, rect.Width, shallow), shallowColor);
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Bottom - foam, rect.Width, foam), foamColor);
        }
        if (IsLand(x - 1, y))   // links
        {
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Y, shallow, rect.Height), shallowColor);
            spriteBatch.Draw(px, new Rectangle(rect.X, rect.Y, foam, rect.Height), foamColor);
        }
        if (IsLand(x + 1, y))   // rechts
        {
            spriteBatch.Draw(px, new Rectangle(rect.Right - shallow, rect.Y, shallow, rect.Height), shallowColor);
            spriteBatch.Draw(px, new Rectangle(rect.Right - foam, rect.Y, foam, rect.Height), foamColor);
        }
    }

    private bool IsLand(int x, int y)
    {
        var tile = tileMap.GetTile(x, y);
        return tile != null && tile.Type != TileType.Water;
    }

    private Color GetTileColor(AgeOfEvolutions.Core.Data.Tile tile)
    {
        return tile.Type switch
        {
            TileType.Water => Color.Blue,
            TileType.Forest => new Color(34, 139, 34),
            TileType.Mountain => new Color(105, 105, 105),
            TileType.GoldMine => Color.Gold,
            TileType.Base => Color.Peru,
            _ => new Color(22, 79, 45) // Grass
        };
    }
}
