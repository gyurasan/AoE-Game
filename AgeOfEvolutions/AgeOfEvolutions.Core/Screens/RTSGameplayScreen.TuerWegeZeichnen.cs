using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Die Türwege-Rechtecke in Welt-Pixeln (T16): für jedes Gebäude, an dessen Tür eine
    /// Straße herangelegt ist (DoorRoadOf), ein Rechteck in der Türspalte von der Unterkante
    /// des Gebäudes bis zur Türschwelle, so breit wie das Wegband, das der Wegeschader auf der
    /// erreichten Wegstufe zeichnet - so läuft der Weg nahtlos unter dem Gebäude hindurch bis
    /// an die Tür.
    /// VERTRAG:
    /// - Leere Liste, wenn tileMap.CurrentRoadLevel &lt; 1.
    /// stufe = tileMap.CurrentRoadLevel; halbeBandbreite = je Stufe { 1 => 0.24f, 2 => 0.27f,
    /// _ => 0.30f } (dieselbe halbe Bandbreite wie DrawRoads).
    /// Für jedes Gebäude in tileMap.Buildings, in dieser Reihenfolge: door = DoorRoadOf(b);
    /// null, dann kein Rechteck. Sonst ts = tileMap.TileSize; x = door.DoorTile.X,
    /// y = door.DoorTile.Y:
    /// - links = (x + 0.5f - halbeBandbreite) * ts, breite = 2f * halbeBandbreite * ts,
    /// - oben = y * ts (Unterkante des Gebäudes), hoehe =
    ///   Math.Max(door.Depth, (0.5f - halbeBandbreite) * ts) (mindestens bis an die
    ///   Bandkante des Wegetils in der Türzeile, damit sich beides berührt),
    /// - alle Ränder gerundet zur ganzen Zahl, als Rectangle aufgenommen.
    /// Reine Logik ohne Grafiken: tools/spielablauf läuft ohne Renderer.
    /// </summary>
    internal List<Rectangle> DoorRoadRects()
    {
        var list = new List<Rectangle>();
        // Keine Wege, keine Türwege
        if (tileMap.CurrentRoadLevel < 1)
            return list;
        // Halbe Bandbreite auf der erreichten Wegstufe, wie DrawRoads
        float halbe = tileMap.CurrentRoadLevel switch
        {
            1 => 0.24f,
            2 => 0.27f,
            _ => 0.30f,
        };
        int ts = tileMap.TileSize;
        foreach (var b in tileMap.Buildings)
        {
            if (sim.DoorRoadOf(b) is not { } door)
                continue;
            int x = (int)door.DoorTile.X, y = (int)door.DoorTile.Y;
            int links = (int)Math.Round((x + 0.5f - halbe) * ts);
            int breite = (int)Math.Round(2f * halbe * ts);
            int oben = y * ts;
            int hoehe = (int)Math.Ceiling(Math.Max(door.Depth, (0.5f - halbe) * ts));
            list.Add(new Rectangle(links, oben, breite, hoehe));
        }
        return list;
    }

    /// <summary>
    /// Die Türwege unter den Gebäuden zeichnen (T16): je Türspalte, in der eine Straße bis an
    /// die Tür herangeführt ist, ein Stück des Wegbilds von der Unterkante des Gebäudes bis an
    /// die Türschwelle - der Weg führt an die Tür. Farbe und Breite wie die erreichte Stufe in
    /// DrawRoads.
    /// VERTRAG:
    /// - nichts, wenn _roadEffect oder _roadMap null ist, tileMap.CurrentRoadLevel &lt; 1 oder
    ///   DoorRoadRects() leer ist.
    /// stufe = tileMap.CurrentRoadLevel; road = RoadTextureFor(stufe); null, dann nichts.
    /// Tint = je Stufe { 1 => (0.80f, 0.79f, 0.74f), 2 => (1f, 1f, 1f), _ =>
    /// (0.88f, 0.87f, 0.83f) } - identisch mit DrawRoads.
    /// Maßstab = road.Width &lt;= 64 ? 1f : ROAD_TEXELS (Texturel pro Welt-Pixel, siehe
    /// RoadScale in DrawRoads); für jedes Rechteck r aus DoorRoadRects() (Welt-Pixel): Quellrechteck
    /// ((int)(r.X * Maßstab) % road.Width, (int)(r.Y * Maßstab) % road.Height,
    /// Math.Min(r.Width * Maßstab, road.Width), Math.Min(r.Height * Maßstab, road.Height)) -
    /// der Stoff setzt sich exakt fort, als hätte der Shader ihn abgetastet;
    /// Ziel = r über WorldToScreen auf den Bildschirm gebracht (Ecken abgerundet wie
    /// TileScreenRect), außerhalb von screenBounds nichts; SpriteBatch.Draw(road, Ziel,
    /// Quellrechteck, Tint).
    /// Davor spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
    /// SamplerState.LinearWrap) - das Quellrechteck darf über den Bildrand des kachelbaren
    /// Wegbilds hinausreichen -, danach spriteBatch.End() und ReleaseTextureUnits().
    /// </summary>
    private void DrawDoorRoad(SpriteBatch spriteBatch)
    {
        // Keine Wege, nichts zu malen; ohne Wege-Effekt nichts zu sehen
        if (_roadEffect == null || _roadMap == null)
            return;
        int stufe = tileMap.CurrentRoadLevel;
        if (stufe < 1)
            return;
        var road = RoadTextureFor(stufe);
        if (road == null)
            return;
        var rects = DoorRoadRects();
        if (rects.Count == 0)
            return;

        // Der Wegton der Wegstufe, wie in DrawRoads
        var tint = stufe switch
        {
            1 => new Color(0.80f, 0.79f, 0.74f),
            2 => new Color(1f, 1f, 1f),
            _ => new Color(0.88f, 0.87f, 0.83f),
        };
        // Texturel pro Welt-Pixel: prozedurale 32er-Weg 1:1, sonst ROAD_TEXELS
        float maßstab = road.Width <= 64f ? 1f : ROAD_TEXELS;

        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearWrap);
        foreach (var r in rects)
        {
            // r liegt in Welt-Pixeln; gezeichnet wird ohne Kameramatrix, also selbst
            // auf den Bildschirm bringen - sonst landen die Stücke fest auf dem
            // Bildschirm verstreut im Gras, statt unter den Türen
            var oben = WorldToScreen(new Vector2(r.Left, r.Top));
            var unten = WorldToScreen(new Vector2(r.Right, r.Bottom));
            int left = (int)MathF.Floor(oben.X), top = (int)MathF.Floor(oben.Y);
            var ziel = new Rectangle(left, top, (int)MathF.Floor(unten.X) - left, (int)MathF.Floor(unten.Y) - top);
            if (!ziel.Intersects(screenBounds))
                continue;
            // Der Stoff bleibt an der Welt verankert, wie im Wege-Shader
            int sw = Math.Min(road.Width, Math.Max(1, (int)(r.Width * maßstab)));
            int sh = Math.Min(road.Height, Math.Max(1, (int)(r.Height * maßstab)));
            int sx = (int)(r.X * maßstab) % road.Width;
            int sy = (int)(r.Y * maßstab) % road.Height;
            spriteBatch.Draw(road, ziel, new Rectangle(sx, sy, sw, sh), tint);
        }
        spriteBatch.End();
        ReleaseTextureUnits();
    }
}
