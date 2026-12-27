using System;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using AgeOfEvolutions.Core.Inputs;
using AgeOfEvolutions.Core.Simulation;
using MarketPrices = AoE.Core.Economy.MarketPrices;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>Hinweis einer Markttaste (F8) mit dem gerade gültigen Preis eines Loses.</summary>
    private string MarketHint(Resource good, bool buy)
    {
        var m = tileMap.Market;
        int batch = TRADE_BATCH * MarketPrices.LOT;
        return buy
            ? Lang.F("100 {0} für {1} Gold   Shift: {2}   jeder Kauf macht {0} teurer", GameSimulation.ResourceName(good), m.BuyCost(good), batch)
            : Lang.F("100 {0} für {1} Gold   Shift: {2}   jeder Verkauf macht {0} billiger", GameSimulation.ResourceName(good), m.SellGain(good), batch);
    }

    /// <summary>Das Rohstoffsymbol der oberen Leiste, oder null, wenn das Bild fehlt.</summary>
    private Texture2D ResourceIconOf(Resource resource)
    {
        int i = Array.FindIndex(ResourceIcons, e => e.Res == resource);
        return i >= 0 ? _resourceIconTex[i] : null;
    }

    /// <summary>
    /// Pfeil unten rechts auf einer Markttaste (F8): grün nach oben fürs Kaufen, rot nach unten
    /// fürs Verkaufen - ein Dreieck aus waagrechten Linien auf einem Schaft, schwarz umrandet.
    /// </summary>
    private void DrawTradeArrow(SpriteBatch sb, Rectangle r, bool up)
    {
        int h = Math.Max(5, r.Height / 7);          // Höhe der Spitze, bei 60 px Taste 8
        int stem = Math.Max(3, h * 3 / 4);          // Höhe des Schafts
        int stemW = Math.Max(3, h * 3 / 4);
        int right = r.Right - 5, bottom = r.Bottom - 5;
        int cx = right - h;                         // Mitte des Pfeils
        int top = bottom - h - stem;
        var fill = up ? new Color(96, 226, 96) : new Color(238, 84, 64);
        void Shape(int dx, int dy, Color c)
        {
            for (int i = 0; i < h; i++)
            {
                int half = up ? i : h - 1 - i;
                int rowY = up ? top + i : top + stem + i;
                sb.Draw(px, new Rectangle(cx - half + dx, rowY + dy, 2 * half + 1, 1), c);
            }
            int stemY = up ? top + h : top;
            sb.Draw(px, new Rectangle(cx - stemW / 2 + dx, stemY + dy, stemW, stem), c);
        }
        foreach (var (dx, dy) in new[] { (-1, 0), (1, 0), (0, -1), (0, 1) })
            Shape(dx, dy, Color.Black);
        Shape(0, 0, fill);
    }

    private void DrawCommandButton(SpriteBatch sb, CommandButton b, Point cursor)
    {
        var r = b.Rect;
        bool active = b.Type.HasValue && placing == b.Type.Value
            || b.Formation.HasValue && b.Formation.Value == _selectedFormation
            || _fullSelection != null && b.Hotkey != null && selectedUnits.Count > 0
               && b.Name == sim.UnitName(selectedUnits[0].Type, 0);
        bool hover = r.Contains(cursor);
        bool pressed = hover && GameMouse.GetState().LeftButton == ButtonState.Pressed;
        sb.Draw(px, new Rectangle(r.Left - 1, r.Top - 1, r.Width + 2, r.Height + 2),
                active ? new Color(120, 92, 40) : new Color(38, 28, 16));
        var face = active
            ? new Color(150, 118, 55)
            : pressed ? new Color(96, 76, 46)
            : hover   ? new Color(140, 116, 76)
                      : new Color(118, 94, 58);
        sb.Draw(px, r, face);
        if (b.Icon != null)
        {
            // Symbol bis auf einen schmalen Rand; beim Zeigen heller, gedrückt dunkler
            var inner = new Rectangle(r.Left + 3, r.Top + 3, r.Width - 6, r.Height - 6);
            var tint = pressed ? new Color(170, 170, 170)
                     : hover || active ? Color.White
                                       : new Color(222, 222, 222);
            if (b.IconOnDark)
            {
                // Rohstoffsymbol (F8): dunkles Feld wie bei den gemalten Symbolen, das Bild darin
                // mittig mit seinem Seitenverhältnis, nicht auf das Quadrat gestreckt
                sb.Draw(px, inner, new Color(46, 32, 22));
                float scale = Math.Min(inner.Width / (float)b.Icon.Width, inner.Height / (float)b.Icon.Height) * 0.84f;
                int w = (int)(b.Icon.Width * scale), h = (int)(b.Icon.Height * scale);
                sb.Draw(b.Icon, new Rectangle(inner.Center.X - w / 2, inner.Center.Y - h / 2, w, h), tint);
            }
            else
                sb.Draw(b.Icon, inner, tint);
            // Tastenbuchstabe oben links, mit Schatten lesbar auf dem Bild. Die
            // Formationstasten haben kein Kürzel: ihr Name läge quer über der oberen
            // Reihe des Symbols (wer vorn steht) und ragte in die Nachbartaste — er
            // steht beim Zeigen in der Leiste, die gewählte Taste trägt den Goldrahmen
            if (!string.IsNullOrEmpty(b.Hotkey) || !b.Formation.HasValue)
            {
                var at = new Vector2(r.Left + 5, r.Top + 2);
                string key = b.Hotkey ?? ButtonLabel(b);
                sb.DrawString(ScreenManager.Font, key, at + new Vector2(1, 1), Color.Black);
                sb.DrawString(ScreenManager.Font, key, at, active ? new Color(255, 228, 120) : Color.White);
            }
            if (b.TradeArrow != 0)
                DrawTradeArrow(sb, r, b.TradeArrow > 0);
            if (active)
            {
                // Setzmodus: goldener Rahmen um die Taste
                var gold = new Color(255, 215, 0);
                sb.Draw(px, new Rectangle(r.Left, r.Top, r.Width, 2), gold);
                sb.Draw(px, new Rectangle(r.Left, r.Bottom - 2, r.Width, 2), gold);
                sb.Draw(px, new Rectangle(r.Left, r.Top, 2, r.Height), gold);
                sb.Draw(px, new Rectangle(r.Right - 2, r.Top, 2, r.Height), gold);
            }
            return;
        }
        if (!string.IsNullOrEmpty(b.Hotkey))
        {
            var at = new Vector2(r.Left + 5, r.Top + 2);
            sb.DrawString(ScreenManager.Font, b.Hotkey, at + new Vector2(1, 1), Color.Black);
            sb.DrawString(ScreenManager.Font, b.Hotkey, at, active ? new Color(255, 228, 120) : Color.White);
        }
        else
        {
            string label = ButtonLabel(b);
            var labelSize = ScreenManager.Font.MeasureString(label);
            sb.DrawString(ScreenManager.Font, label,
                new Vector2(r.Left + (r.Width - labelSize.X) / 2f, r.Top + 4),
                active ? new Color(255, 228, 120) : Color.White);
        }
        // Unterkante des Namens auf die Unterkante der Taste - mit festen
        // 13 px ragte die gut 20 px hohe Schrift unten hinaus
        string shownName = Lang.T(b.Name);
        var nameSize = ScreenManager.Font.MeasureString(shownName);
        sb.DrawString(ScreenManager.Font, shownName,
            new Vector2(r.Left + (r.Width - nameSize.X) / 2f, r.Bottom - nameSize.Y),
            active ? new Color(240, 210, 140) : new Color(214, 200, 170));
        if (active)
        {
            // gewählte Formation: goldener Rahmen um die Taste (wie im Setzmodus,
            // nur hier ohne Symbol)
            var gold = new Color(255, 215, 0);
            sb.Draw(px, new Rectangle(r.Left, r.Top, r.Width, 2), gold);
            sb.Draw(px, new Rectangle(r.Left, r.Bottom - 2, r.Width, 2), gold);
            sb.Draw(px, new Rectangle(r.Left, r.Top, 2, r.Height), gold);
            sb.Draw(px, new Rectangle(r.Right - 2, r.Top, 2, r.Height), gold);
        }
    }

    /// <summary>Der Tastentext: das Kürzel, wie es ist; trägt die Taste ihren Namen als Text
    /// (Auswahl-Filter, Aufstellung), der übersetzte Name.</summary>
    private static string ButtonLabel(CommandButton b) => b.Label == b.Name ? Lang.T(b.Label) : b.Label;
}
