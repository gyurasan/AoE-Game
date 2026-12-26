using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using SeasonLook = AoE.Core.World.SeasonLook;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private double _underAttackLastSound = -1e9;

    private static readonly float UNDER_ATTACK_FLASH_SECONDS = 2.5f;

    private static readonly double UNDER_ATTACK_SOUND_COOLDOWN = 3.0;

    private static readonly Color[] IsoCol = // Index: (int)TileType
    {
        new Color(104, 148, 68),    // Grasland
        new Color(92, 140, 186),    // Wasser
        new Color(52, 98, 44),      // Wald
        new Color(146, 132, 110),   // Stein
        new Color(212, 190, 82),    // Gold
        new Color(196, 176, 124),   // Sand
        new Color(224, 228, 234),   // Schnee
        new Color(150, 150, 156),   // Fels
        new Color(122, 104, 86),    // Mauer
        new Color(122, 104, 86),    // Basis
    };

    private static readonly Color IsoSheep = new Color(216, 148, 178);  // Herde auf der Minimap

    private static readonly Color IsoFarm  = new Color(96, 132, 58);    // Saatfeld

    private static readonly Color IsoBuilding = new Color(200, 186, 160); // Gebäudekachel

    // Abstand der Minimap zur Unterkante der Leiste; der 2-px-Rahmen liegt darin.
    // Seitenlänge 80 % mehr als die frühere 192-px-Minimap, siehe MinimapRect.
    private const int MINIMAP_MARGIN = 4;

    private const int MINIMAP_SIZE = 346;

    private const float ALERT_OPACITY = 0.75f;

    private static readonly Color AlertColor = new Color(235, 45, 35);

    /// <summary>
    /// Unsere Seite (Spieler 0) ist gerade getroffen: Warnung oben in der
    /// Leiste — der obere Balken blinkt kurz rot, und ein kurzes Warnsignal
    /// erklingt (alle <see cref="UNDER_ATTACK_SOUND_COOLDOWN"/> Sekunden
    /// höchstens einmal, damit im Dauerfeuer nicht jeder Schlag neu piept).
    /// </summary>
    private void RaiseUnderAttack(double now)
    {
        _underAttackTimer = UNDER_ATTACK_FLASH_SECONDS;
        if (_underAttackSoundReady && now - _underAttackLastSound >= UNDER_ATTACK_SOUND_COOLDOWN)
        {
            _underAttackLastSound = now;
            // Die Warnung spielt in der „FX Lautstärke“ - dem Maximum aller Geräusche, bei 0 still
            try { _alarmSound.Play(Math.Clamp(_soundVolume, 0f, 1f), 0f, 0f); }
            catch { /* kein Audio-Gerät: die Warnung bleibt sichtbar */ }
        }
    }

    /// <summary>
    /// Die Farbe einer Kachel auf der Minikarte in der Jahreszeit (JZ6): Wiese herbstlich, dürr
    /// oder frisch, Schnee auf Land, Eis auf den Seen, die ganz zufrieren. Gebäude, Felsen und
    /// Gold bleiben, wie sie sind.
    /// </summary>
    private Color SeasonMinimapColour(Color c, Data.Tile tile, int x, int y, SeasonLook look)
    {
        if (look.IsPlain || !string.IsNullOrEmpty(tile.Building))
            return c;
        var schnee = new Color(232, 237, 242);
        switch (tile.Type)
        {
            case TileType.Water:
                _lakeTiles ??= tileMap.FreezingLakeTiles();
                return _lakeTiles[y * tileMap.Width + x] ? Color.Lerp(c, new Color(200, 222, 234), look.Ice) : c;
            case TileType.Grassland:
                c = Color.Lerp(c, new Color(170, 148, 72), look.Autumn * 0.55f + look.Dry * 0.5f);
                c = Color.Lerp(c, new Color(118, 188, 78), look.Green * 0.3f);
                return Color.Lerp(c, schnee, look.Snow * 0.85f);
            case TileType.Forest:
                c = Color.Lerp(c, new Color(150, 108, 52), look.Autumn * (1f - look.Bare) * 0.35f);
                return Color.Lerp(c, schnee, look.Snow * 0.45f);
            case TileType.Sand:
                return Color.Lerp(c, schnee, look.Snow * 0.7f);
            default:
                return c;
        }
    }

    // --- Minimap (C6) -----------------------------------------------------------
    // Dieselbe Ansicht wie die Spielkarte - Draufsicht, Norden oben: der
    // Kartenpunkt (x, y) in Kacheln liegt im Feld r bei
    //     px = r.Left + x * r.Width / mapW ,  py = r.Top + y * r.Height / mapH
    // Oben links die Ecke (0, 0), unten rechts (mapW, mapH).

    /// <summary>
    /// Feld der Minimap rechts unten: MINIMAP_SIZE Pixel bei jeder Kartengröße,
    /// unten bündig in der Leiste und nach oben über sie hinaus - 80 % größer als
    /// die frühere, die in die 200-px-Leiste passen musste. Je Kachel sind das
    /// Bruchteile von Pixeln; DrawMinimap setzt jede Kachel aus ihren Eckpunkten
    /// zusammen, lückenlos. MinimapPanel ist die Fläche dahinter.
    /// </summary>
    private Rectangle MinimapRect()
    {
        int mapMax = Math.Max(tileMap.Width, tileMap.Height);
        int w = MINIMAP_SIZE * tileMap.Width / mapMax, h = MINIMAP_SIZE * tileMap.Height / mapMax;
        return new Rectangle(screenBounds.Width - w - 12, screenBounds.Height - MINIMAP_MARGIN - h, w, h);
    }

    /// <summary>
    /// Die erhöhte Fläche hinter der Minimap bis zum Fensterrand: sieht aus wie die
    /// Leiste und zählt für Klicks zu ihr (IsOverHud), auch wo sie über die Leiste
    /// hinausragt.
    /// </summary>
    private Rectangle MinimapPanel()
    {
        var r = MinimapRect();
        int rand = MINIMAP_MARGIN + 6;
        return new Rectangle(r.Left - rand, r.Top - rand, screenBounds.Width - r.Left + rand,
                             screenBounds.Height - r.Top + rand);
    }

    /// <summary>Kartenpunkt (Kacheln) → Bildschirmkoordinaten innerhalb der Minimap.</summary>
    private Vector2 MinimapPoint(float x, float y, Rectangle r)
        => new Vector2(r.Left + x * r.Width / tileMap.Width,
                       r.Top + y * r.Height / tileMap.Height);

    /// <summary>
    /// Zeichnet die Minimap: dunkler Grund, erkundetes Gelände, eigene Einheiten
    /// weiß, fremde in ihrer Farbe (nur in Sicht), Kameraausschnitt als weißer Rahmen.
    /// </summary>
    private void DrawMinimap(SpriteBatch sb, Rectangle r)
    {
        sb.Draw(px, new Rectangle(r.Left - 2, r.Top - 2, r.Width + 4, r.Height + 4),
                new Color(30, 22, 12));
        sb.Draw(px, r, new Color(12, 12, 12));

        int mapW = tileMap.Width, mapH = tileMap.Height;
        var look = CurrentSeasonLook;
        for (int y = 0; y < mapH; y++)
        {
            for (int x = 0; x < mapW; x++)
            {
                if (!tileMap.IsTileExplored(x, y, 0))
                    continue;
                var tile = tileMap.GetTile(x, y);
                Color c = string.IsNullOrEmpty(tile.Building) ? IsoCol[(int)tile.Type] : IsoBuilding;
                if (tile.Food == FoodSource.Sheep && tile.ResourceAmount > 0)
                    c = IsoSheep;
                else if (tile.Farm && tile.ResourceAmount > 0)
                    c = IsoFarm;
                c = SeasonMinimapColour(c, tile, x, y, look);
                if (!tileMap.IsTileVisible(x, y, 0))
                    c = new Color(c.R * 96 / 255, c.G * 96 / 255, c.B * 96 / 255);
                // Aus den Eckpunkten der Kachel - schließt lückenlos an die Nachbarn an
                var a = MinimapPoint(x, y, r);
                var b = MinimapPoint(x + 1, y + 1, r);
                sb.Draw(px, new Rectangle((int)a.X, (int)a.Y, (int)b.X - (int)a.X, (int)b.Y - (int)a.Y), c);
            }
        }

        if (_watch != null)
            DrawMinimapBuildings(sb, r);

        // Einheiten - Position ist die Mitte der Figur in Weltpixeln. Fremde
        // nur in Sicht, sonst verriete die Minimap, was der Nebel verbirgt.
        // Im Test-Modus (--test) gibt es keinen Nebel: alle Einheiten zählen.
        float ts = tileMap.TileSize;
        foreach (var u in units)
        {
            float ux = u.Position.X / ts, uy = u.Position.Y / ts;
            if (u.OwnerId != 0 && !Data.TileMap.TestNoFog
                && !tileMap.IsTileVisible((int)ux, (int)uy, 0))
                continue;
            var p = MinimapPoint(ux, uy, r);
            sb.Draw(px, new Rectangle((int)p.X - 1, (int)p.Y - 1, 3, 3),
                    u.OwnerId == 0 && _watch == null ? Color.White : Data.PlayerColours.Of(players[u.OwnerId].Colour));
        }

        // Reliquien am Boden (F16)
        DrawMinimapRelics(sb, r);
        // Angriffsorte (AM1): über Gelände und Einheiten, unter dem Kameraausschnitt
        DrawAttackAlerts(sb, r);

        // Kameraausschnitt: der Kartenbereich zwischen den beiden Leisten
        float gx0 = MathHelper.Clamp(-cameraPosition.X / ts, 0f, mapW);
        float gx1 = MathHelper.Clamp((-cameraPosition.X + screenBounds.Width / cameraZoom) / ts, 0f, mapW);
        float gy0 = MathHelper.Clamp((-cameraPosition.Y + HUD_TOP_HEIGHT / cameraZoom) / ts, 0f, mapH);
        float gy1 = MathHelper.Clamp((-cameraPosition.Y + (screenBounds.Height - HUD_BOTTOM_HEIGHT) / cameraZoom) / ts, 0f, mapH);
        var topLeft = MinimapPoint(gx0, gy0, r);
        var bottomRight = MinimapPoint(gx1, gy1, r);
        DrawMinimapFrame(sb, new Rectangle((int)topLeft.X, (int)topLeft.Y,
                                           (int)bottomRight.X - (int)topLeft.X,
                                           (int)bottomRight.Y - (int)topLeft.Y), Color.White);

        _minimapRect = r;
    }

    /// <summary>Rahmen aus vier 1-px-Linien, innen am Rechteck entlang.</summary>
    private void DrawMinimapFrame(SpriteBatch sb, Rectangle f, Color color)
    {
        sb.Draw(px, new Rectangle(f.Left, f.Top, f.Width, 1), color);
        sb.Draw(px, new Rectangle(f.Left, f.Bottom - 1, f.Width, 1), color);
        sb.Draw(px, new Rectangle(f.Left, f.Top, 1, f.Height), color);
        sb.Draw(px, new Rectangle(f.Right - 1, f.Top, 1, f.Height), color);
    }

    /// <summary>
    /// Die Angriffsorte auf der Minikarte (AM1, Nutzer 2026-11-27: „Wird man angegriffen sollte
    /// auf der Minikarte angezeigt werden wo der Angriff stattfindet“, „darf etwas dicker sein der
    /// rote kreis und leicht pulsierend“): je Ort ein roter, leicht durchsichtiger Kreis um seine
    /// Mitte, der leicht pulsiert - über Gelände und Einheiten, unter dem Kameraausschnitt; er
    /// blendet aus, wenn keine Treffer mehr kommen.
    /// VERTRAG: disc = AlertDiscTexture(); origin = new Vector2(disc.Width / 2f, disc.Height / 2f);
    /// foreach spot in _attackAlerts.Spots: a = AoE.Core.Combat.AttackAlerts.Alpha(spot,
    /// _gameSeconds); ist a nicht größer als 0f, weiter mit dem nächsten; c = MinimapPoint(spot.X,
    /// spot.Y, r); scale = ALERT_RADIUS * AoE.Core.Combat.AttackAlerts.Pulse(spot, _gameSeconds) /
    /// origin.X; sb.Draw(disc, c, null, AlertColor * (ALERT_OPACITY * a), 0f, origin, scale,
    /// SpriteEffects.None, 0f).
    /// </summary>
    private void DrawAttackAlerts(SpriteBatch sb, Rectangle r)
    {
        var disc = AlertDiscTexture();
        var origin = new Vector2(disc.Width / 2f, disc.Height / 2f);
        foreach (var spot in _attackAlerts.Spots)
        {
            float a = AoE.Core.Combat.AttackAlerts.Alpha(spot, _gameSeconds);
            if (a <= 0f)
                continue;
            var c = MinimapPoint(spot.X, spot.Y, r);
            float scale = ALERT_RADIUS * AoE.Core.Combat.AttackAlerts.Pulse(spot, _gameSeconds) / origin.X;
            sb.Draw(disc, c, null, AlertColor * (ALERT_OPACITY * a), 0f, origin, scale, SpriteEffects.None, 0f);
        }
    }
}
