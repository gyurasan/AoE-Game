using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using AgeOfEvolutions.Core.Simulation;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Büschel je Kachel: ein Raster von 4 x 4 Plätzen, je Platz ein Büschel mit der Wahrscheinlichkeit
    // TallGrassAt - so dicht, dass vor jeder Figur im hohen Gras Halme stehen und ihre Beine verdecken
    private const int TUFTS_PER_TILE = 16;

    private readonly List<DepthEntry> _depth = new();

    /// <summary>
    /// Sortiert die stehenden Objekte nach ihrer Sohle und zeichnet sie in
    /// dieser Ordnung. Wird von Draw zwischen DrawTileMap und DrawFog
    /// gerufen — damit Nebel über allen Objekten liegt, und die UI darüber.
    ///
    /// Arten-Reihenfolge bei gleicher Sohle (gleiche Bildschirm-y):
    ///   Bäume (0) < Tiere (2) < Gebäude (3) < Figuren (4)
    ///
    /// Sohlen je Art:
    ///   Bäume (TREE):       Stammfuß (Kronenmitte + halbe Krone) = Kachelboden
    ///   Tiere (ANIMAL):     Hufe (DrawAnimal: tileBottom - tileH/4 + Versatz)
    ///   Gebäude (BUILDING): untere Kachelkante der Grundfläche
    ///   Figuren (UNIT):     Füße (screenPos.Y)
    /// </summary>
    private void DrawUnits(SpriteBatch spriteBatch)
    {
        var list = _depth;
        list.Clear();

        // — Stille Objekte: Bäume (Sohle = Stammfuß) und lebende Tiere
        // (Sohle = Hufe). Flache Objekte (Stein-/Goldhaufen, Fleisch,
        // Felder) stehen NICHT hier — sie liegen am Boden und verdecken
        // nichts, was hinter ihnen steht; sie kommen im Bodendurchlauf
        // (DrawTileMap) davor. —
        // Bäume ragen bis zu drei Kacheln nach oben und eine zur Seite,
        // deshalb unten 4 und seitlich 2 Kacheln Zugabe - der Rest der Karte
        // kann nicht ins Bild reichen.
        var oben = ScreenToWorld(Vector2.Zero) / tileMap.TileSize;
        var unten = ScreenToWorld(new Vector2(screenBounds.Right, screenBounds.Bottom)) / tileMap.TileSize;
        int x0 = Math.Max(0, (int)MathF.Floor(oben.X) - 2);
        int x1 = Math.Min(tileMap.Width - 1, (int)unten.X + 2);
        int y0 = Math.Max(0, (int)MathF.Floor(oben.Y) - 1);
        int y1 = Math.Min(tileMap.Height - 1, (int)unten.Y + 4);
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null) continue;

                if (tile.Type == TileType.Forest)
                {
                    if (_treeSprites.Length > 0)
                    {
                        // Baumbilder geladen: jeder Baum ein eigener Eintrag, nach seinem
                        // eigenen Stammfuß einsortiert.
                        for (int k = 0; k < TreeSpots.Length; k++)
                        {
                            list.Add(new DepthEntry
                            {
                                Depth = WorldToScreen(TreeSpot(x, y, k).Foot).Y,
                                Kind = 1, X = x, Y = y, Spot = k,
                            });
                        }
                    }
                    else
                    {
                        // Ohne Baumbilder: ein Eintrag für die ganze Kachel (gezeichnete Kronen),
                        // Sohle: unterer Rand der Kachel.
                        var rect = TileScreenRect(x, y);
                        list.Add(new DepthEntry
                        {
                            Depth = rect.Bottom,
                            Kind = 0, X = x, Y = y,
                        });
                    }
                }
                else
                {
                    var animals = AnimalSprites(tile.Food);
                    // Lebende Tiere: mit Hufen in der Tiefenschicht.
                    // Erlegte (Slaughtered) zeigen nur das Fleisch — das liegt
                    // flach am Boden und gehört in DrawTileMap, nicht hier.
                    bool live = (tile.Animal is null)
                               || (!tile.Animal.Slaughtered);
                    // Lebende nur, wenn sie gerade sichtbar sind.
                    if (animals is { Length: > 0 } && live
                        && tileMap.IsTileVisible(x, y, 0))
                    {
                        // Sohle = Hufe (AnimalFoot)
                        list.Add(new DepthEntry
                        {
                            Depth = AnimalFoot(tile, x, y).Y,
                            Kind = 2, X = x, Y = y, Tile = tile,
                        });
                    }
                }
            }

        // — Hohes Gras und Beerenbüsche (G13, B2) —
        // Büschel nur, wenn sie groß genug gezeichnet werden (sonst nur Punkte)
        bool buschel = _tuftSprites.Length > 0 && TUFT_HEIGHT * 0.9f * cameraZoom >= TUFT_MIN_PIXELS;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                var tile = tileMap.GetTile(x, y);
                if (tile == null) continue;
                if (buschel)
                {
                    // Im Nebel die Büschel, wie man sie zuletzt gesehen hat - ein unsichtbares
                    // Tier drückt sie nicht weg (G14)
                    float hoch = SeenTallGrassAt(x, y);
                    if (hoch > 0f)
                    {
                        for (int k = 0; k < TUFTS_PER_TILE; k++)
                        {
                            var spot = TuftSpot(x, y, k);
                            if (spot.Chance < hoch && !PileCovers(spot.Foot, x, y))
                            {
                                list.Add(new DepthEntry
                                {
                                    Depth = WorldToScreen(spot.Foot).Y,
                                    Kind = 5, X = x, Y = y, Spot = k,
                                });
                            }
                        }
                    }
                }
                // Beerenbusch mit Vorrat: ein Eintrag, Sohle = Fuß (BerryFoot)
                if (tile.Food == FoodSource.Berries && tile.ResourceType == Resource.Food && _berrySprites.Length > 0)
                {
                    list.Add(new DepthEntry
                    {
                        Depth = BerryFoot(x, y).Y,
                        Kind = 6, X = x, Y = y,
                    });
                }
            }

        // — Gebäude —
        foreach (var b in tileMap.Buildings)
        {
            // Sohle: untere Kachelkante der Grundfläche
            var rect = TileScreenRect(b.X, b.Y, b.Width, b.Height);
            list.Add(new DepthEntry
            {
                Depth = rect.Bottom,
                Kind = 3, Building = b,
            });
        }

        // — Einstürzende Gebäude und Trümmer (A2): Sohle wie beim Gebäude —
        foreach (var c in _collapses)
        {
            var rect = TileScreenRect(c.X, c.Y, c.Width, c.Height);
            list.Add(new DepthEntry { Depth = rect.Bottom, Kind = 7, Collapse = c });
        }

        // — Reliquien am Boden (F16), wo Spieler 0 sie kennt —
        foreach (var spot in tileMap.KnownRelics(0))
            list.Add(new DepthEntry { Depth = RelicFoot(spot.X, spot.Y).Y, Kind = 8, X = spot.X, Y = spot.Y });

        // — Figuren —
        foreach (var unit in units)
        {
            if (unit.OwnerId != 0)
            {
                var cell = tileMap.WorldToGrid(unit.Position);
                if (!tileMap.IsTileVisible((int)cell.X, (int)cell.Y, 0))
                    continue;
            }
            list.Add(new DepthEntry
            {
                Depth = WorldToScreen(unit.Position).Y,
                Kind = 4, Unit = unit,
            });
        }

        // Sortiere: aufsteigende Sohle (kleine Sohle = weiter oben = zuerst).
        // Bei gleicher Sohle: Bäume < Tiere < Gebäude < Figuren. Bei gleicher
        // Art entscheidet Seq (die Kartenreihenfolge). List.Sort ist nicht
        // stabil - ohne Seq tauschten sich überlappende Bäume derselben Zeile
        // von Bild zu Bild, weil die Teilung der Sortierung von allen anderen
        // Einträgen abhängt (Haufen gibt es hier nicht mehr).
        for (int i = 0; i < list.Count; i++)
        {
            var entry = list[i];
            entry.Seq = i;
            list[i] = entry;
        }
        list.Sort((first, second) =>
        {
            int byDepth = first.Depth.CompareTo(second.Depth);
            if (byDepth != 0) return byDepth;
            int byKind = first.Kind.CompareTo(second.Kind);
            if (byKind != 0) return byKind;
            return first.Seq.CompareTo(second.Seq);
        });

        // — Zeichnen in Reihenfolge —
        var margin = new Rectangle(screenBounds.X - 32, screenBounds.Y - 32,
                                   screenBounds.Width + 64, screenBounds.Height + 64);
        foreach (var obj in list)
        {
            DrawInColourOf(spriteBatch, obj.Kind switch
            {
                3 => obj.Building.OwnerId,
                4 => obj.Unit.OwnerId,
                7 => obj.Collapse.Owner,
                _ => 0,
            });
            switch (obj.Kind)
            {
                case 0: // gezeichnete Kronen ohne Baumbilder
                {
                    // DrawCrowns cullt selbst (pixelbasiert, mit Erreichung)
                    DrawCrowns(spriteBatch, obj.X, obj.Y);
                    break;
                }
                case 1: // ein Baum
                {
                    // DrawTree cullt selbst
                    DrawTree(spriteBatch, obj.X, obj.Y, obj.Spot, HoverWantsTile(obj.X, obj.Y));
                    break;
                }
                case 5: // Grasbüschel
                {
                    DrawGrassTuft(spriteBatch, obj.X, obj.Y, obj.Spot);
                    break;
                }
                case 6: // Beerenbusch
                {
                    DrawBerryBush(spriteBatch, obj.X, obj.Y, HoverWantsTile(obj.X, obj.Y));
                    break;
                }
                case 2: // Tier
                {
                    DrawAnimal(spriteBatch, obj.Tile, obj.X, obj.Y, AnimalSprites(obj.Tile.Food),
                               HoverWantsTile(obj.X, obj.Y));
                    break;
                }
                case 8: // Reliquie (F16)
                {
                    DrawRelic(spriteBatch, obj.X, obj.Y, HoverWantsTile(obj.X, obj.Y));
                    break;
                }
                case 7: // Einsturz und Trümmer (A2)
                {
                    DrawCollapse(spriteBatch, obj.Collapse);
                    break;
                }
                case 3: // Gebäude
                {
                    DrawBuilding(spriteBatch, obj.Building, HoverWantsBuilding(obj.Building));
                    break;
                }
                case 4: // Figur
                {
                    var unit = obj.Unit;
                    var screenPos = WorldToScreen(unit.Position);
                    var size = (int)(24 * cameraZoom);
                    if (!margin.Contains((int)screenPos.X, (int)screenPos.Y))
                        continue;

                    var tex = unitTex.GetValueOrDefault(unit.Type);
                    var tint = unit.OwnerId == 0 ? Color.White : new Color(255, 180, 180);
                    bool unitHover = _hover.Kind == HoverKind.Unit && ReferenceEquals(_hover.Unit, unit);
                    if (unit.IsShip)
                    {
                        DrawShip(spriteBatch, unit, screenPos, unitHover);
                        break;
                    }
                    if (unit.Type == UnitType.Villager
                        && _villagerSprites.TryGetValue((sim.AgeOf(unit.OwnerId), unit.OwnerId), out var figure))
                    {
                        DrawVillager(spriteBatch, unit, figure, screenPos, size, unitHover);
                    }
                    else if (_siegeSprites.TryGetValue((unit.Type, unit.OwnerId), out var siegeFigure))
                    {
                        // Rammbock, Katapult, Tribok (F15): rollen statt zu wippen
                        DrawSiege(spriteBatch, unit, siegeFigure, screenPos, unitHover);
                    }
                    else if (_unitSprites.TryGetValue(FigureOf(unit), out var soldierFigure))
                    {
                        // Soldaten (P1): wie Dorfbewohner gezeichnet, mit ihrem Bild
                        // und ihrer Größe aus SoldierSprites (der Späher zu Pferd)
                        var scale = SoldierSprites.First(s => s.Unit == unit.Type).Scale;
                        DrawVillager(spriteBatch, unit, soldierFigure, screenPos, (int)(size * scale), unitHover);
                    }
                    else if (tex != null)
                    {
                        spriteBatch.Draw(tex, screenPos - new Vector2(size / 2, size), null, tint, 0f, Vector2.Zero, cameraZoom, SpriteEffects.None, 0f);
                        if (unitHover)
                            spriteBatch.Draw(tex, screenPos - new Vector2(size / 2, size), null, HoverLift, 0f, Vector2.Zero, cameraZoom, SpriteEffects.None, 0f);
                    }
                    else
                    {
                        spriteBatch.Draw(px, screenPos - new Vector2(6, 6), null, tint, 0f, Vector2.Zero, 12 * cameraZoom, SpriteEffects.None, 0f);
                    }
                    // Im hohen Gras steckt die Figur bis zur Hüfte: Halme vor den Beinen
                    DrawGrassAroundFeet(spriteBatch, unit.Position, unit.Id.GetHashCode());
                    break;
                }
            }
        }

        DrawInColourOf(spriteBatch, NO_COLOUR);

        // Lebensbalken der Gebäude über allen Bildern der Tiefenschicht -
        // das ausgewählte Gebäude und jedes fertige, beschädigte; fremde nur,
        // wenn Spieler 0 sie gerade sieht.
        foreach (var b in tileMap.Buildings)
        {
            bool show = b == selectedBuilding
                        || (b.IsComplete && b.Health < b.MaxHealth
                            && (b.OwnerId == 0 || tileMap.IsTileVisible(b.X, b.Y, 0)));
            if (show)
                DrawBuildingHealth(spriteBatch, b);
        }
        // Mönche heilen: grüne Kreuze über den Patienten (F16)
        DrawHealing(spriteBatch);
        DrawConverting(spriteBatch);
        // — UI über den Figuren: Auswahlrahmen und Lebensbalken —
        foreach (var obj in list)
        {
            if (obj.Kind != 4) continue;
            var unit = obj.Unit;
            var screenPos = WorldToScreen(unit.Position);
            var size = (int)(24 * cameraZoom);
            if (!margin.Contains((int)screenPos.X, (int)screenPos.Y)) continue;

            // Schiffe und Belagerungswaffen: Rahmen und Balken über die ganze Trefferfläche
            // (ShipWorldRect, SiegeWorldRect)
            int sizeY = size;
            if (unit.IsShip || GameSimulation.IsSiegeType(unit.Type))
            {
                var area = UnitWorldRect(unit);
                size = (int)(area.Width * cameraZoom);
                sizeY = (int)(area.Height * cameraZoom);
                screenPos = WorldToScreen(new Vector2(area.Center.X, area.Bottom));
            }
            if (unit.IsSelected)
            {
                var ringRect = new Rectangle((int)(screenPos.X - size / 2), (int)(screenPos.Y - sizeY), size, sizeY);
                int line = Math.Max(1, (int)cameraZoom);
                // Gelb: die gewählte Gruppe, der nächste Befehl gilt nur ihr
                var ringColor = InActiveGroup(unit) ? new Color(255, 220, 40) : new Color(80, 255, 80);
                spriteBatch.Draw(px, new Rectangle(ringRect.X, ringRect.Y, size, line), null, ringColor);
                spriteBatch.Draw(px, new Rectangle(ringRect.X, ringRect.Bottom - line, size, line), null, ringColor);
                spriteBatch.Draw(px, new Rectangle(ringRect.X, ringRect.Y, line, sizeY), null, ringColor);
                spriteBatch.Draw(px, new Rectangle(ringRect.Right - line, ringRect.Y, line, sizeY), null, ringColor);
            }

            if (unit.Health < unit.MaxHealth || unit.IsSelected)
            {
                int barHeight = Math.Max(3, (int)(3 * cameraZoom));
                var barRect = new Rectangle((int)(screenPos.X - size / 2), (int)(screenPos.Y - sizeY) - barHeight - 2,
                                            size, barHeight);
                spriteBatch.Draw(px, barRect, null, new Color(20, 20, 20));
                var healthWidth = (int)(barRect.Width * ((float)unit.Health / unit.MaxHealth));
                spriteBatch.Draw(px, new Rectangle(barRect.X, barRect.Y, healthWidth, barHeight), null, Color.Green);
            }
            DrawFaithBar(spriteBatch, unit, screenPos, size, sizeY);
        }
    }
}
