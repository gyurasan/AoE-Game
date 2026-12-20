using System;
using System.Linq;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const int PANEL_TILE = 256;   // so viele Bildschirmpunkte misst eine Kachel des Leistenbilds

    /// <summary>
    /// Zeichnet eine Leistenflaeche im Stoff des Zeitalters von Spieler 0. Fehlt das Bild,
    /// bleibt die Flaeche wie bisher einfarbig braun. Das kachelbare Bild wird in Kacheln
    /// von PANEL_TILE x PANEL_TILE Bildschirmpunkten ab der linken oberen Ecke gelegt; am
    /// rechten und unteren Rand wird die letzte Kachel abgeschnitten, nicht gestaucht.
    /// </summary>
    private void DrawPanel(SpriteBatch spriteBatch, Rectangle area)
    {
        var tex = _panelTex[(int)AgeOf(0)];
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
        string name = UnitName(slot.Unit, 0);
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
