using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const int PANEL_TILE = 256;   // so viele Bildschirmpunkte misst eine Kachel des Leistenbilds

    // Zierde der oberen Leiste je Karte (Nutzer 2026-12-23, tools/bilder/leiste_zuschnitt.py): Borte an der
    // Unterkante, Wappen in der Mitte. Die Borte ragt TRIM_BELOW Punkte ins Spielfeld
    private const int TRIM_HEIGHT = 18, TRIM_BELOW = 9, CREST_HEIGHT = 95, CREST_TOP = 2;

    private Texture2D _trimTex, _crestTex;

    private void LoadTopBarTrim()
    {
        string land = _mapStyle switch
        {
            MapStyle.Egypten => "aegypten",
            MapStyle.Wiking => "wiking",
            _ => "europa",
        };
        _trimTex = LoadOptional("Leiste/borte_" + land);
        _crestTex = LoadOptional("Leiste/wappen_" + land);
    }

    /// <summary>Die Zierborte an der Unterkante der oberen Leiste, von links gekachelt; ohne Bild nichts.</summary>
    private void DrawTopTrim(SpriteBatch spriteBatch)
    {
        if (_trimTex == null)
            return;
        int width = Math.Max(1, _trimTex.Width * TRIM_HEIGHT / _trimTex.Height);
        for (int x = 0; x < screenBounds.Width; x += width)
            spriteBatch.Draw(_trimTex, new Rectangle(x, HUD_TOP_HEIGHT + TRIM_BELOW - TRIM_HEIGHT, width, TRIM_HEIGHT), Color.White);
    }

    /// <summary>
    /// Wo das Wappen in der Mitte der oberen Leiste steht. VERTRAG: Höhe CREST_HEIGHT, Breite im Seitenverhältnis des
    /// Bilds, waagrecht mittig, oben CREST_TOP; Rectangle.Empty, wenn links davon bis <paramref name="left"/> (Ende
    /// der Rohstoffe) oder rechts bis <paramref name="right"/> (Beginn der Jahreszeit) kein Platz bleibt.
    /// </summary>
    internal static Rectangle CrestRect(int texWidth, int texHeight, int screenWidth, float left, float right)
    {
        int width = texWidth * CREST_HEIGHT / texHeight;
        var rect = new Rectangle((screenWidth - width) / 2, CREST_TOP, width, CREST_HEIGHT);
        return rect.Left < left || rect.Right > right ? Rectangle.Empty : rect;
    }

    /// <summary>
    /// Wo der Hinweis der oberen Leiste steht. VERTRAG: ohne Wappen (Rectangle.Empty) mittig auf Höhe
    /// <paramref name="barY"/>; sonst rechts neben dem Wappen, wenn er dort mit 12 Punkten Luft bis
    /// <paramref name="right"/> passt; sonst mittig unter dem Wappen (Below = true, mit dunkler Plakette).
    /// </summary>
    internal static (Vector2 Position, bool Below) TopTextSpot(Vector2 size, Rectangle crest, int screenWidth, float right, float barY)
    {
        var middle = new Vector2((screenWidth - size.X) / 2f, barY);
        if (crest.IsEmpty)
            return (middle, false);
        if (crest.Right + 12 + size.X + 12 <= right)
            return (new Vector2(crest.Right + 12, barY), false);
        return (new Vector2(middle.X, crest.Bottom + 6), true);
    }

    /// <summary>
    /// Zeichnet eine Leistenflaeche im Stoff des Zeitalters von Spieler 0. Fehlt das Bild,
    /// bleibt die Flaeche wie bisher einfarbig braun. Das kachelbare Bild wird in Kacheln
    /// von PANEL_TILE x PANEL_TILE Bildschirmpunkten ab der linken oberen Ecke gelegt; am
    /// rechten und unteren Rand wird die letzte Kachel abgeschnitten, nicht gestaucht.
    /// </summary>
    private void DrawPanel(SpriteBatch spriteBatch, Rectangle area)
    {
        var tex = _panelTex[(int)sim.AgeOf(_view)];
        if (tex == null)
        {
            spriteBatch.Draw(px, area, new Color(94, 76, 48));
            return;
        }
        for (var y = area.Top; y < area.Bottom; y += PANEL_TILE)
        {
            for (var x = area.Left; x < area.Right; x += PANEL_TILE)
            {
                var w = Math.Min(PANEL_TILE, area.Right - x);
                var h = Math.Min(PANEL_TILE, area.Bottom - y);
                var source = new Rectangle(0, 0, tex.Width * w / PANEL_TILE, tex.Height * h / PANEL_TILE);
                spriteBatch.Draw(tex, new Rectangle(x, y, w, h), source, Color.White);
            }
        }
    }

    /// <summary>
    /// Das dunkle Infofeld der unteren Leiste zwischen Befehlstasten und Minimap: linke Kante
    /// des Texts und seine Breite. Rechts neben der breitesten Tastenreihe (24 px Abstand, ohne
    /// Tasten ab x = 10), bis 24 px vor der Minimap.
    /// </summary>
    private (int Left, float Width) InfoArea()
    {
        if (_watch != null)
        {
            int right = WatchCell(players.Length - 1).Right + 24;
            return (right, MinimapRect().Left - 24 - right);
        }
        int left = (_buttons.Count > 0 ? _buttons.Max(b => b.Rect.Right) : 10) + 24;
        return (left, MinimapRect().Left - 24 - left);
    }

    /// <summary>
    /// Zeichnet ein Warteschlangen-Feld: Rahmen und Fläche wie eine Befehlstaste (beim Zeigen
    /// heller), das Symbol der Einheit (ohne Symbol die ersten drei Buchstaben ihres Namens),
    /// oben rechts die Anzahl, wenn es mehr als eine ist, und im Feld der gerade ausgebildeten
    /// (First 0) unten ein Fortschrittsbalken - rot, solange die Ausbildung auf Platz wartet.
    /// Beim Zeigen zusätzlich ein heller Rahmen, 2 px.
    /// </summary>
    private void DrawQueueSlot(SpriteBatch sb, QueueSlot slot, Point cursor)
    {
        var r = slot.Rect;
        bool hover = r.Contains(cursor);
        sb.Draw(px, new Rectangle(r.Left - 1, r.Top - 1, r.Width + 2, r.Height + 2), new Color(38, 28, 16));
        sb.Draw(px, r, hover ? new Color(140, 116, 76) : new Color(118, 94, 58));
        var font = ScreenManager.Font;
        string name = sim.UnitName(slot.Unit, 0);
        if (_nameIcons.TryGetValue(name, out var icon))
        {
            sb.Draw(icon, new Rectangle(r.Left + 2, r.Top + 2, r.Width - 4, r.Height - 4),
                    hover ? Color.White : new Color(222, 222, 222));
        }
        else
        {
            string shown = Lang.T(name);
            string kurz = shown.Length > 3 ? shown[..3] : shown;
            var kurzSize = font.MeasureString(kurz);
            sb.DrawString(font, kurz, new Vector2(r.Left + (r.Width - kurzSize.X) / 2f, r.Top + (r.Height - kurzSize.Y) / 2f),
                          new Color(214, 200, 170));
        }

        // Anzahl oben rechts, mit Schatten lesbar auf dem Bild
        if (slot.Count > 1)
        {
            string text = slot.Count.ToString();
            var at = new Vector2(r.Right - 4 - font.MeasureString(text).X, r.Top + 1);
            sb.DrawString(font, text, at + new Vector2(1, 1), Color.Black);
            sb.DrawString(font, text, at, Color.White);
        }

        // Die gerade ausgebildete: Fortschritt als Balken am unteren Rand
        if (slot.First == 0 && selectedBuilding is { } b)
        {
            var bar = new Rectangle(r.Left + 3, r.Bottom - 7, r.Width - 6, 4);
            sb.Draw(px, bar, Color.Black * 0.65f);
            sb.Draw(px, new Rectangle(bar.X, bar.Y, (int)(bar.Width * MathHelper.Clamp(b.Training.Progress, 0f, 1f)), bar.Height),
                    b.Training.IsBlocked ? LimitColor : new Color(96, 220, 96));
        }

        // Beim Zeigen ein heller Rahmen - das Symbol füllt das Feld fast ganz, eine hellere
        // Fläche allein sähe man kaum
        if (hover)
        {
            var hell = new Color(255, 228, 120);
            sb.Draw(px, new Rectangle(r.Left, r.Top, r.Width, 2), hell);
            sb.Draw(px, new Rectangle(r.Left, r.Bottom - 2, r.Width, 2), hell);
            sb.Draw(px, new Rectangle(r.Left, r.Top, 2, r.Height), hell);
            sb.Draw(px, new Rectangle(r.Right - 2, r.Top, 2, r.Height), hell);
        }
    }
}
