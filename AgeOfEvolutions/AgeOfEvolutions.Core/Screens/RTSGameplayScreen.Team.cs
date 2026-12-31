using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Inputs;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using AgeOfEvolutions.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

/// <summary>Mit Verbündeten online (docs/Plan-Koop.md): Textnachrichten (Enter) und Rohstoffe schicken (Tab).</summary>
public partial class RTSGameplayScreen
{
    private const int GIFT = 100, GIFT_BATCH = 500, GIFT_NAME_WIDTH = 190, GIFT_CELL_WIDTH = 120, GIFT_ROW = 38, TALK_LINES = 6;
    private const double TALK_SECONDS = 15, HINT_SECONDS = 15;
    private static readonly Resource[] GiftGoods = { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone };

    private TextEntry _typing;      // die Nachricht, solange man schreibt
    private bool _gifts;            // das Feld zum Schicken ist offen
    private bool _keysMuted;        // die Tasten der Nachricht sind noch unten, sie dürfen nichts befehlen
    private KeyboardState _teamKeys;
    private DateTime? _hintUntil;   // so lange steht nach dem Anpfiff oben, wer im Team ist und welche Tasten es gibt

    /// <summary>Verbündete, die noch mitspielen.</summary>
    private List<int> Allies()
        => _online == null || _watch != null ? new List<int>()
         : Enumerable.Range(1, players.Length - 1).Where(i => sim.Allied(i, 0) && !players[i].Defeated).ToList();

    private void OnTeamText(object sender, TextInputEventArgs e)
    {
        if (IsActive)
            _typing?.Type(e.Character);
    }

    /// <summary>Esc verwirft eine angefangene Nachricht oder schließt das Feld zum Schicken, statt das Menü zu öffnen.</summary>
    private bool CloseTeamInput()
    {
        if (_typing == null && !_gifts)
            return false;
        _keysMuted |= _typing != null;
        _typing = null;
        _gifts = false;
        return true;
    }

    /// <summary>
    /// Enter und Tab. Rückgabe: die Tasten, die danach noch dem Spiel gelten - beim Schreiben keine, sonst baute und
    /// bildete jeder Buchstabe etwas aus.
    /// </summary>
    private KeyboardState TeamKeys(KeyboardState keyboard)
    {
        bool Pressed(Keys key) => keyboard.IsKeyDown(key) && _teamKeys.IsKeyUp(key);
        bool hasTeam = _online != null && _watch == null && Enumerable.Range(1, players.Length - 1).Any(i => sim.Allied(i, 0));
        if (hasTeam && Pressed(Keys.Enter))
        {
            if (_typing == null)
                _typing = new TextEntry(Protocol.MAX_CHAT);
            else
            {
                _online.Say(_typing.Text);
                _typing = null;
                _keysMuted = true;
            }
        }
        else if (_typing == null && Pressed(Keys.Tab))
            _gifts = !_gifts && Allies().Count > 0;
        _teamKeys = keyboard;
        if (keyboard.GetPressedKeyCount() == 0)
            _keysMuted = false;
        return _typing != null || _keysMuted ? default : keyboard;
    }

    // ---- Rohstoffe schicken ----

    private Rectangle GiftPanel()
        => new(10, HUD_TOP_HEIGHT + 50, GIFT_NAME_WIDTH + GiftGoods.Length * GIFT_CELL_WIDTH + 20, (Allies().Count + 1) * GIFT_ROW + 16);

    private Rectangle GiftCell(int row, int good)
    {
        var panel = GiftPanel();
        return new Rectangle(panel.X + 10 + GIFT_NAME_WIDTH + good * GIFT_CELL_WIDTH, panel.Y + 8 + (row + 1) * GIFT_ROW, GIFT_CELL_WIDTH - 6, GIFT_ROW - 6);
    }

    private bool IsOverGifts(Point p) => _gifts && GiftPanel().Contains(p);

    private void ClickGifts(Point p, bool shift)
    {
        var allies = Allies();
        for (int row = 0; row < allies.Count; row++)
            for (int good = 0; good < GiftGoods.Length; good++)
                if (GiftCell(row, good).Contains(p))
                {
                    Issue(new Command.SendResources(0, allies[row], GiftGoods[good], shift ? GIFT_BATCH : GIFT));
                    return;
                }
    }

    // ---- Zeichnen ----

    private void DrawTeam(SpriteBatch sb)
    {
        if (_online == null || _watch != null)
            return;
        var allies = Allies();
        if (allies.Count == 0)
            _gifts = false;
        if (_gifts)
            DrawGifts(sb, allies);
        DrawTalk(sb);
    }

    private void DrawGifts(SpriteBatch sb, List<int> allies)
    {
        var (font, panel, cursor) = (ScreenManager.Font, GiftPanel(), GameMouse.GetState().Position);
        sb.Draw(px, panel, new Color(30, 20, 10) * 0.92f);
        DrawMinimapFrame(sb, panel, MenuStyle.Gold);
        Text(sb, font, Lang.F("Rohstoffe schicken: Klick {0}, mit Umschalt {1}", GIFT, GIFT_BATCH), new Rectangle(panel.X + 10, panel.Y + 8, panel.Width - 20, GIFT_ROW), MenuStyle.Gold);
        for (int row = 0; row < allies.Count; row++)
        {
            var ally = players[allies[row]];
            var first = GiftCell(row, 0);
            sb.Draw(px, new Rectangle(panel.X + 10, first.Y + 4, 8, first.Height - 8), PlayerColours.Of(ally.Colour));
            Text(sb, font, ally.Name, new Rectangle(panel.X + 26, first.Y, GIFT_NAME_WIDTH - 24, first.Height), Color.White);
            for (int good = 0; good < GiftGoods.Length; good++)
            {
                var cell = GiftCell(row, good);
                bool enough = players[0].Resources[GiftGoods[good]] >= GIFT;
                sb.Draw(px, cell, new Color(100, 60, 30) * (cell.Contains(cursor) && enough ? 1f : 0.7f));
                Text(sb, font, GameSimulation.ResourceName(GiftGoods[good]), new Rectangle(cell.X + 8, cell.Y, cell.Width - 12, cell.Height), enough ? Color.White : Color.Gray);
            }
        }
    }

    /// <summary>Die letzten Nachrichten über der unteren Leiste, beim Schreiben auch die älteren, darunter die eigene Zeile.</summary>
    private void DrawTalk(SpriteBatch sb)
    {
        var font = ScreenManager.Font;
        int line = font.LineSpacing + 2, width = Math.Min(760, screenBounds.Width - 20);
        int y = screenBounds.Height - HUD_BOTTOM_HEIGHT - 12 - line;
        if (_typing != null)
        {
            var box = new Rectangle(10, y - 2, width, line + 4);
            sb.Draw(px, box, new Color(30, 20, 10) * 0.92f);
            string caret = (int)(animationTime * 2) % 2 == 0 ? "|" : "";
            string shown = Lang.F("An das Team: {0}", _typing.Text) + caret;
            // Man soll sehen, was man gerade tippt: Zu Langes verliert vorn
            while (shown.Length > 1 && font.MeasureString(shown).X > width - 16)
                shown = shown[1..];
            sb.DrawString(font, shown, new Vector2(box.X + 8, box.Y + 2), Color.White);
        }
        y -= line + 6;
        foreach (var said in _online.Talk.Reverse().Where(t => _typing != null || (DateTime.UtcNow - t.At).TotalSeconds < TALK_SECONDS).Take(TALK_LINES))
        {
            string name = said.Name.Length == 0 ? "" : said.Name + ": ";
            var colour = said.Owner >= 0 && said.Owner < players.Length ? PlayerColours.Of(players[said.Owner].Colour) : Color.White;
            float nameWidth = name.Length == 0 ? 0 : font.MeasureString(name).X;
            foreach (string part in Enumerable.Reverse(Wrap(font, said.Text, width - 16 - nameWidth)))
            {
                sb.Draw(px, new Rectangle(10, y, width, line), new Color(30, 20, 10) * 0.6f);
                sb.DrawString(font, part, new Vector2(18 + nameWidth, y), Color.White);
                y -= line;
            }
            if (name.Length > 0)
                sb.DrawString(font, name, new Vector2(18, y + line), colour);
        }
    }

    private static List<string> Wrap(SpriteFont font, string text, float width)
    {
        var lines = new List<string>();
        string line = "";
        foreach (char c in text)
        {
            if (line.Length > 0 && font.MeasureString(line + c).X > width)
            {
                lines.Add(line);
                line = "";
            }
            line += c;
        }
        lines.Add(line);
        return lines;
    }

    private static void Text(SpriteBatch sb, SpriteFont font, string text, Rectangle room, Color colour)
    {
        while (text.Length > 3 && font.MeasureString(text).X > room.Width)
            text = text[..^1];
        sb.DrawString(font, text, new Vector2(room.X, room.Y + (room.Height - font.LineSpacing) / 2f), colour);
    }

    /// <summary>Die Namen aller im Team dieses Spielers.</summary>
    private string TeamNames(int owner)
        => string.Join(", ", Enumerable.Range(0, players.Length).Where(i => sim.Allied(i, owner)).Select(i => sim.PlayerLabel(i)));
}
