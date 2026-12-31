using System;
using System.Linq;
using AgeOfEvolutions.Core.Audio;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Screens;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using AgeOfEvolutions.Core.Inputs;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

/// <summary>
/// Spiele des Servers. Als Mitspieler (nur <see cref="_online"/>) spielt man wie allein, die Befehle gehen an den Server
/// (<see cref="Issue"/>). Als Zuschauer (auch <see cref="_watch"/>): ohne Nebel, ohne eigene Farbe, ohne Befehle. Die Welt kommt vom
/// <see cref="OnlineClient"/>; gezeichnet wird sie wie jedes andere Spiel. Wo die Leiste sonst den eigenen Spieler zeigt,
/// zeigt sie den gewählten (<see cref="_view"/>), und statt der Befehlstasten stehen dort alle Spieler.
/// </summary>
public partial class RTSGameplayScreen
{
    private const int WATCH_COLUMNS = 2, WATCH_CELL_WIDTH = 250, WATCH_CELL_HEIGHT = 40, WATCH_GAP = 6;

    // Die Verbindung zum Server, null im eigenen Spiel; als Mitspieler ist man auch dort Spieler 0 (MirrorWorld)
    private readonly OnlineClient _online;

    // Dieselbe Verbindung, aber nur, wer zuschaut
    private readonly OnlineClient _watch;
    private bool _watchEnded, _handedOver;

    // Wessen Vorräte, Bevölkerung und Zeitalter die obere Leiste zeigt; im eigenen Spiel immer Spieler 0
    private int _view;

    private Data.Player Viewed => players[_view];

    /// <summary>Zeigt ein Spiel des Servers. <paramref name="online"/> hat die Welt schon und gehört ab jetzt diesem Bildschirm.</summary>
    internal RTSGameplayScreen(OnlineClient online)
        : this(online.World.Sim._mapSize, online.World.Sim._mapStyle)
    {
        _online = online;
        _watch = online.World.IsPlayer ? null : online;
        sim = online.World.Sim;
        AiEnabled = false;
    }

    private void HandleWatchInput(GameTime gameTime)
    {
        var keyboard = Keyboard.GetState();
        var mouse = GameMouse.GetState();
        MoveView(keyboard, mouse, (float)gameTime.ElapsedGameTime.TotalSeconds);

        for (int i = 0; i < players.Length; i++)
            if (keyboard.IsKeyDown(FilterKeys[i]) && previousKeyboard.IsKeyUp(FilterKeys[i]))
                ViewPlayer(i);

        var at = new Vector2(mouse.X, mouse.Y);
        bool overHud = IsOverHud(mouse.Position);
        mouseGridCell = WorldToGrid(ScreenToWorld(at));
        _hover = overHud ? HoverTarget.None : WatchTargetUnder(ScreenToWorld(at));

        if (mouse.LeftButton == ButtonState.Pressed)
        {
            if (previousMouse.LeftButton == ButtonState.Released)
            {
                hudPressed = overHud;
                dragStart = overHud ? null : at;
                dragCameraStart = cameraPosition;
                isDragging = false;
            }
            else if (dragStart is { } from)
            {
                isDragging |= (at - from).Length() > DRAG_THRESHOLD;
                if (isDragging)
                {
                    cameraPosition = dragCameraStart + (at - from) / cameraZoom;
                    ClampCamera();
                }
            }
        }
        else if (previousMouse.LeftButton == ButtonState.Pressed)
        {
            if (hudPressed && overHud)
            {
                int cell = Enumerable.Range(0, players.Length).FirstOrDefault(i => WatchCell(i).Contains(mouse.Position), -1);
                if (cell >= 0)
                    ViewPlayer(cell);
                else if (_minimapRect.Contains(mouse.Position))
                    CenterCameraOnMinimapPoint(mouse.Position);
            }
            else if (dragStart != null && !isDragging && !overHud)
                WatchSelect(_hover);
            hudPressed = false;
            dragStart = null;
            isDragging = false;
        }
        // Rechts wählt im eigenen Spiel aus - hier ebenso
        if (mouse.RightButton == ButtonState.Released && previousMouse.RightButton == ButtonState.Pressed && !overHud)
            WatchSelect(_hover);

        previousMouse = mouse;
        previousKeyboard = keyboard;
    }

    private HoverTarget WatchTargetUnder(Vector2 world)
    {
        var point = world.ToPoint();
        var unit = units.Where(u => UnitWorldRect(u).Contains(point)).MaxBy(u => u.Position.Y);
        if (unit != null)
            return HoverTarget.Of(unit);
        return BuildingUnder(world) is { } building ? HoverTarget.Of(building) : HoverTarget.None;
    }

    private void WatchSelect(HoverTarget target)
    {
        ClearSelection();
        selectedBuilding = target.Building;
        if (target.Unit is not { } unit)
            return;
        unit.IsSelected = true;
        selectedUnits.Add(unit);
    }

    /// <summary>Zeigt oben die Zahlen dieses Spielers und fliegt zu seiner Stadt.</summary>
    private void ViewPlayer(int owner)
    {
        _view = owner;
        var town = sim.TownCenterOf(owner) ?? tileMap.Buildings.FirstOrDefault(b => b.OwnerId == owner);
        if (town != null)
            LookAt(new Vector2(town.X + town.Width / 2f, town.Y + town.Height / 2f) * tileMap.TileSize);
        else if (units.FirstOrDefault(u => u.OwnerId == owner) is { } unit)
            LookAt(unit.Position);
    }

    private void LookAt(Vector2 world)
    {
        cameraPosition = FieldCenter - world;
        ClampCamera();
    }

    /// <summary>Ist das Spiel zu Ende oder die Verbindung weg, geht es zurück ins Hauptmenü - mit einem Satz dazu.</summary>
    private void CheckOnlineEnd()
    {
        // Wer mit seinem ganzen Team ausscheidet, ist fertig, auch wenn andere weiterspielen. Spielt noch ein Verbündeter, sieht er ihm zu
        bool lost = _watch == null && sim.TeamDefeated(0);
        // Beim Verlassen trennt UnloadContent selbst: kein Abbruch, sonst sperrte ein leerer Hinweis sechs Sekunden das Menü
        if (_watchEnded || IsExiting || _online.State is not (OnlineState.Over or OnlineState.Closed) && !lost)
            return;
        _watchEnded = true;
        if (_online.State == OnlineState.Closed)
        {
            LoadingScreen.Load(ScreenManager, false, null, new BackgroundScreen(), new MainMenuScreen(),
                               new MessageBoxScreen(_online.Message ?? "", false, TimeSpan.FromSeconds(6), true));
            return;
        }
        // Das Ende könnte hinter dem Pausenmenü liegen: Das schließt sich dann
        foreach (var screen in ScreenManager.GetScreens())
            if (screen != this)
                screen.ExitScreen();
        if (_watch == null && (lost || _online.Winner != null))
        {
            _music.PlayEinspieler(_online.Winner is { } won && sim.Allied(won, 0) ? GameMusic.SIEG : GameMusic.NIEDERLAGE, GameMusicVolume());
            ScreenManager.AddScreen(EndScreen(_online.Winner), null);
            return;
        }
        if (_online.Winner != null)
            _music.PlayEinspieler(GameMusic.SIEG, GameMusicVolume());
        string title = _online.Winner is { } winner && winner >= 0 && winner < players.Length
            ? Lang.F("{0} gewonnen!", TeamNames(winner)) : Lang.T("Spiel beendet");
        ScreenManager.AddScreen(new GameOverScreen(title, "", true), null);
    }

    /// <summary>Nach einem Abbruch ist der Client mit einer neuen Welt zurück: Ein neuer Bildschirm zeigt sie.</summary>
    private void CheckReturned()
    {
        if (_handedOver || _watchEnded || IsExiting || _online.State != OnlineState.Playing || _online.World.Sim == sim)
            return;
        _handedOver = true;   // die Verbindung gehört jetzt dem neuen Bildschirm
        LoadingScreen.Load(ScreenManager, true, ControllingPlayer, new RTSGameplayScreen(_online));
    }

    /// <summary>Oben in der Mitte: wessen Verbindung abgebrochen ist, die eigene oder die eines Mitspielers.</summary>
    private void DrawLost(SpriteBatch sb)
    {
        if (_online == null)
            return;
        string[] lines = _online.IsReconnecting
            ? new[] { Lang.T("Verbindung zum Server verloren, es wird neu verbunden …") }
            : _online.Players.Where(p => p.AiLevel == null && !p.Defeated && p.Name != _online.Name && (p.Deputy || !p.Connected))
                .Select(p => p.Deputy ? Lang.F("{0} fehlt, eine KI spielt so lange weiter", p.Name)
                                      : Lang.F("{0} hat die Verbindung verloren, nach 1 Minute übernimmt eine KI", p.Name)).ToArray();
        if (_watch == null && players[0].Defeated && !sim.TeamDefeated(0))
            lines = lines.Prepend(Lang.T("Dein Volk ist besiegt, dein Team spielt weiter")).ToArray();
        if (_online.HasBegun && Allies().Count > 0 && (_hintUntil ??= DateTime.UtcNow.AddSeconds(HINT_SECONDS)) > DateTime.UtcNow)
            lines = lines.Prepend(Lang.F("Dein Team: {0}   Enter: Nachricht   Tab: Rohstoffe schicken", TeamNames(0))).ToArray();
        if (lines.Length == 0)
            return;
        var font = ScreenManager.Font;
        int width = (int)lines.Max(l => font.MeasureString(l).X) + 40, height = lines.Length * font.LineSpacing + 20;
        var box = new Rectangle((screenBounds.Width - width) / 2, HUD_TOP_HEIGHT + 50, width, height);
        sb.Draw(px, box, new Color(30, 20, 10) * 0.9f);
        DrawMinimapFrame(sb, box, MenuStyle.Gold);
        for (int i = 0; i < lines.Length; i++)
            sb.DrawString(font, lines[i], new Vector2(box.Center.X - font.MeasureString(lines[i]).X / 2, box.Y + 10 + i * font.LineSpacing), Color.White);
    }

    /// <summary>Vor dem gemeinsamen Anfang: auf wen noch gewartet wird, dann 3, 2, 1.</summary>
    private void DrawKickoff(SpriteBatch sb)
    {
        if (_online is null or { HasBegun: true } || _online.Kickoff is not { } kickoff)
            return;
        bool waits = kickoff.Missing.Length > 0;
        string title = waits ? Lang.T("Warten auf die Mitspieler") : kickoff.Countdown.ToString();
        string text = waits ? Lang.F("Es fehlen: {0}   höchstens noch {1} s", string.Join(", ", kickoff.Missing), kickoff.SecondsLeft)
                            : Lang.T("Gleich geht es los");
        var font = ScreenManager.Font;
        float titleScale = waits ? 1.4f : 4f;
        var (big, small) = (font.MeasureString(title) * titleScale, font.MeasureString(text));
        float width = Math.Max(big.X, small.X) + 80, height = big.Y + small.Y + 60;
        var box = new Rectangle((int)((screenBounds.Width - width) / 2), (int)((screenBounds.Height - height) / 2), (int)width, (int)height);
        sb.Draw(px, box, new Color(30, 20, 10) * 0.9f);
        DrawMinimapFrame(sb, box, MenuStyle.Gold);
        sb.DrawString(font, title, new Vector2(box.Center.X - big.X / 2, box.Y + 20), MenuStyle.Gold, 0f, Vector2.Zero, titleScale, SpriteEffects.None, 0f);
        sb.DrawString(font, text, new Vector2(box.Center.X - small.X / 2, box.Bottom - 20 - small.Y), Color.White);
    }

    // ---- Leiste ----

    private Rectangle WatchCell(int player)
        => new(10 + player / 4 * (WATCH_CELL_WIDTH + WATCH_GAP),
               screenBounds.Height - HUD_BOTTOM_HEIGHT + 10 + player % 4 * (WATCH_CELL_HEIGHT + WATCH_GAP),
               WATCH_CELL_WIDTH, WATCH_CELL_HEIGHT);

    private void DrawWatchCells(SpriteBatch sb, Point cursor)
    {
        var font = ScreenManager.Font;
        for (int i = 0; i < players.Length; i++)
        {
            var (r, p) = (WatchCell(i), players[i]);
            bool chosen = i == _view;
            sb.Draw(px, r, chosen ? new Color(100, 60, 30) * 0.95f : new Color(30, 20, 10) * (r.Contains(cursor) ? 0.95f : 0.75f));
            if (chosen)
                DrawMinimapFrame(sb, r, MenuStyle.Gold);
            float fade = p.Defeated ? 0.45f : 1f;
            sb.Draw(px, new Rectangle(r.X + 4, r.Y + 4, 8, r.Height - 8), PlayerColours.Of(p.Colour) * fade);

            string right = p.Defeated ? Lang.T("besiegt") : p.PopulationCount.ToString();
            float scale = 0.8f, rightWidth = font.MeasureString(right).X * scale;
            float y = r.Y + (r.Height - font.LineSpacing * scale) / 2f;
            sb.DrawString(font, right, new Vector2(r.Right - 8 - rightWidth, y), Color.White * fade, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
            // Das Zeitalter als ein bis vier Punkte vor der Bevölkerung
            float ages = r.Right - 16 - rightWidth;
            if (!p.Defeated)
                for (int a = 0; a <= (int)p.Ages.Current; a++)
                    sb.Draw(px, new Rectangle((int)ages - 8 - a * 9, r.Center.Y - 3, 6, 6), PanelEdge[(int)p.Ages.Current]);

            string name = $"{i + 1}  {p.Name}";
            float room = ages - 40 - (r.X + 18);
            while (name.Length > 4 && font.MeasureString(name).X * scale > room)
                name = name[..^1];
            sb.DrawString(font, name, new Vector2(r.X + 18, y), (chosen ? MenuStyle.Gold : Color.White) * fade, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
        }
    }

    /// <summary>Der Text im Infofeld beim Zuschauen: was ausgewählt ist und wem es gehört.</summary>
    internal string WatchInfo()
    {
        if (selectedBuilding is { } b)
        {
            string text = $"{Lang.T(b.Type)} - {sim.PlayerLabel(b.OwnerId)}   " + Lang.F("{0}/{1} LP", b.Health, b.MaxHealth);
            if (!b.IsComplete)
                text += "   " + Lang.F("Bau {0} %", (int)(b.Construction.Progress * 100));
            else if (sim.IsAdvancing(b) && players[b.OwnerId].Ages is { Target: { } target } ages)
                text += "   " + Lang.F("Aufstieg in die {0} {1} %", Lang.T(AgeRules.NameOf(target)), (int)(ages.Progress * 100));
            return text;
        }
        if (selectedUnits.Count > 0)
        {
            var u = selectedUnits[0];
            string text = $"{Lang.T(sim.UnitName(u.Type, u.OwnerId))} - {sim.PlayerLabel(u.OwnerId)}   " + Lang.F("{0}/{1} LP", u.Health, u.MaxHealth);
            if (u.CarryingAmount > 0)
                text += "   " + Lang.F("trägt {0} {1}", u.CarryingAmount, GameSimulation.ResourceName(u.Job.Resource));
            if (u.BuildSite is { IsComplete: false } site)
                text += "   " + Lang.F("baut {0} {1} %", Lang.T(site.Type), (int)(site.Construction.Progress * 100));
            if (u.IsShip && u.Passengers.Count > 0)
                text += "   " + Lang.F("an Bord: {0}", u.Passengers.Count);
            return text;
        }
        return Lang.T("Du schaust zu   Klick auf Einheit oder Gebäude: Auskunft   Ziehen: Karte   Klick auf einen Spieler oder 1 bis 8: zu seiner Stadt   Esc: Menü");
    }

    /// <summary>Gebäude auf der Minikarte in der Farbe ihres Spielers: Ein Zuschauer gehört zu keinem.</summary>
    private void DrawMinimapBuildings(SpriteBatch sb, Rectangle r)
    {
        foreach (var b in tileMap.Buildings)
        {
            var (from, to) = (MinimapPoint(b.X, b.Y, r), MinimapPoint(b.X + b.Width, b.Y + b.Height, r));
            sb.Draw(px, new Rectangle((int)from.X, (int)from.Y, Math.Max(2, (int)to.X - (int)from.X), Math.Max(2, (int)to.Y - (int)from.Y)),
                    PlayerColours.Of(players[b.OwnerId].Colour));
        }
    }
}
