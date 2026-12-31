using System.Collections.Concurrent;
using System.Diagnostics;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using AoE.Core.Ai;
using AoE.Core.Economy;
using GameOver = AgeOfEvolutions.Net.GameOver;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Server;

/// <summary>Ein Mitspieler: ein Mensch (<paramref name="Human"/>) oder eine KI der Stufe <paramref name="AiLevel"/>.</summary>
public sealed record Seat(int Owner, string Name, int? AiLevel, Session? Human, int Team);

/// <summary>Der Stand eines laufenden Spiels für die Statusseite.</summary>
public sealed record GameInfo(double GameSeconds, double TickMsAverage, double TickMsP95, double TickMsMax, PlayerInfo[] Players);

/// <summary>
/// Ein laufendes Spiel: rechnet seine <see cref="GameSimulation"/> in einem eigenen Faden mit festem Takt und verschickt, was jeder
/// sehen darf. Nur dieser Faden fasst die Simulation an; alles von außen kommt über den Eingang (<c>_inbox</c>).
/// Ein Fehler beendet dieses Spiel, nicht den Server.
/// </summary>
public sealed class RunningGame
{
    public const int TICKS_PER_SECOND = 20;
    private const float DT = 1f / TICKS_PER_SECOND;

    // Wer mitspielt, bekommt jeden Schritt: Sein Befehl soll sofort zu sehen sein
    private const int SPECTATOR_EVERY = 2;     // 10 je Sekunde
    private const int TILES_EVERY = 10;        // 2 je Sekunde
    private const int PLAYERS_EVERY = 20;      // 1 je Sekunde
    private const int TERRAIN_EVERY = 100;     // für den Admin höchstens alle 5 s

    /// <summary>Warten bei einem Client mehr Bytes, kommt er nicht nach: Er bekommt vorerst keine Schnappschüsse.</summary>
    private const int SLOW_CLIENT_BYTES = 48 * 1024;

    /// <summary>Die Stufe der KI, die jemanden vertritt, der noch lädt oder die Verbindung verloren hat (Normal).</summary>
    private const int DEPUTY_LEVEL = 1;

    /// <summary>Forschungen, die man den Soldaten und Pfeilen eines Volkes ansieht. Alle anderen bleiben Mitspielern verborgen.</summary>
    private static readonly HashSet<int> VisibleTechs =
        new[] { UnitLine.Militia, UnitLine.Archer, UnitLine.Skirmisher, UnitLine.Spearman, UnitLine.Scout, UnitLine.Knight }
            .SelectMany(l => l.Upgrades).Append(Tech.Fletching).Select(t => (int)t).ToHashSet();

    private static readonly Resource[] Goods = { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone };

    private sealed class Client(Session session, PlayerFeed feed)
    {
        public readonly Session Session = session;
        public readonly PlayerFeed Feed = feed;
        public bool TilesDue = true;
    }

    private readonly RoomSettings _settings;
    private readonly IReadOnlyList<Seat> _seats;
    private readonly bool _hasHumans;
    private readonly ServerOptions _options;
    private readonly ILogger _log;
    private readonly string _name;
    private readonly Action<string?> _ended;
    private readonly ConcurrentQueue<Action> _inbox = new();
    private readonly List<Client> _clients = new();
    private readonly Dictionary<int, PlayerFeed> _feeds = new();   // je Mensch, auch solange er getrennt ist
    private readonly double[] _tickMs = new double[60 * TICKS_PER_SECOND];
    private GameSimulation _sim = null!;
    private WorldFeed _world = null!;
    private long _ticks;
    private volatile bool _stop;
    private volatile GameInfo? _info;
    private readonly int _room;
    private volatile GameOverview? _overview;
    private volatile TerrainOverview? _terrain;
    private volatile HistoryView? _historyView;
    private readonly GameHistory _history = new();
    private readonly HashSet<int> _landmarks = new();
    private long _overviewTick = -TICKS_PER_SECOND, _terrainTick = -TERRAIN_EVERY;
    private bool _adminWatches;
    private readonly HashSet<int> _loaded = new(), _deputies = new();   // Plätze: wer geladen hat und wen eine KI vertritt
    private readonly Dictionary<int, TimeSpan> _lostAt = new();   // Plätze ohne Verbindung und seit wann
    private bool _begun, _joined;
    private volatile bool _finished;

    // So viele Textnachrichten nimmt der Server von einem Spieler in dieser Zeit an
    private const int CHAT_LIMIT = 6, CHAT_WINDOW_MS = 10_000;
    private readonly Dictionary<int, Queue<long>> _said = new();

    /// <param name="ended">Ruft der Faden des Spiels zuletzt auf; mit einem Satz für die Spieler, wenn es an einem Fehler lag.</param>
    public RunningGame(int room, RoomSettings settings, IReadOnlyList<Seat> seats, ServerOptions options, ILogger log, Action<string?> ended)
    {
        _settings = settings;
        _seats = seats;
        _hasHumans = seats.Any(s => s.Human != null);
        _options = options;
        _log = log;
        _room = room;
        _name = $"Raum {room}";
        _ended = ended;
    }

    /// <summary>null, solange die Karte noch entsteht.</summary>
    public GameInfo? Info => _info;

    public void Start() => new Thread(Run) { IsBackground = true, Name = _name }.Start();

    public void Stop() => _stop = true;

    /// <summary>Der Admin beendet das Spiel: Alle erfahren es, einen Sieger gibt es nicht.</summary>
    public void End() => _inbox.Enqueue(() =>
    {
        Broadcast(Json.Write(MessageType.GameOver, new GameOver(null, null)));
        _stop = true;
    });

    // ---- von außen, aus jedem Faden ----

    /// <summary>Jemand kommt dazu oder zurück; Mitspieler auf ihren Platz, alle anderen als Zuschauer.</summary>
    public void Attach(Session session) => _inbox.Enqueue(() =>
    {
        _clients.RemoveAll(c => c.Session == session);
        int owner = OwnerOf(session);
        if (owner < 0 || !_feeds.TryGetValue(owner, out var feed))
        {
            feed = new PlayerFeed(_world, owner);
            if (owner >= 0)
                _feeds[owner] = feed;
        }
        session.Send(feed.Start());
        _clients.Add(new Client(session, feed));
        _joined = true;
    });

    /// <summary>Der Rechner zeigt die Karte. War das Spiel schon ohne ihn angefangen, gibt die KI den Platz zurück.</summary>
    public void Loaded(Session session)
    {
        int owner = OwnerOf(session);
        if (owner >= 0)
            _inbox.Enqueue(() =>
            {
                _loaded.Add(owner);
                if (_deputies.Remove(owner) && !_sim.players[owner].Defeated)
                    _sim.ActivateAi(null!, owner);
            });
    }

    /// <summary><paramref name="gone"/>: Er hat das Spiel verlassen und kommt nicht wieder - als Mitspieler gibt er damit auf.</summary>
    public void Detach(Session session, bool gone) => _inbox.Enqueue(() =>
    {
        _clients.RemoveAll(c => c.Session == session);
        if (gone && OwnerOf(session) is >= 0 and var owner)
            _sim.Surrender(owner);
    });

    /// <summary>Ein Befehl als Bytes. Unlesbares ist eine <see cref="ProtocolException"/> und trennt den Absender.</summary>
    public void Command(Session session, byte[] message)
    {
        int owner = OwnerOf(session);
        var command = CommandCodec.Read(Math.Max(owner, 0), message);
        if (owner >= 0)
            _inbox.Enqueue(() =>
            {
                if (_begun)   // niemand befiehlt vor den anderen
                    _sim.Enqueue(command);
            });
    }

    /// <summary>Eine Textnachricht: Lesen können sie nur Mitspieler desselben Teams, auch wer daraus schon ausgeschieden ist.</summary>
    public void Chat(Session session, string? text)
    {
        int owner = OwnerOf(session);
        string line = Lobby.CleanLine(text, Protocol.MAX_CHAT);
        if (owner < 0 || line.Length == 0)
            return;
        _inbox.Enqueue(() =>
        {
            if (!_said.TryGetValue(owner, out var times))
                _said[owner] = times = new Queue<long>();
            long now = Environment.TickCount64;
            while (times.TryPeek(out long old) && now - old > CHAT_WINDOW_MS)
                times.Dequeue();
            if (times.Count >= CHAT_LIMIT)
            {
                session.Send(MessageType.ChatLine, new ChatLine(owner, "", "Zu viele Nachrichten, warte einen Moment"));
                return;
            }
            times.Enqueue(now);
            byte[] message = Json.Write(MessageType.ChatLine, new ChatLine(owner, _seats[owner].Name, line));
            foreach (var c in _clients)
                if (OwnerOf(c.Session) is >= 0 and var reader && _sim.Allied(owner, reader))
                    c.Session.Send(message);
        });
    }

    public void Autopilot(Session session, int? level)
    {
        int owner = OwnerOf(session);
        if (owner >= 0)
            _inbox.Enqueue(() =>
            {
                if (_sim.players[owner].Defeated)
                    return;
                if (level is { } l)
                    AddAi(owner, l);
                else
                    _sim.ActivateAi(null!, owner);
            });
    }

    /// <summary>Zuschauer sehen alles. Bei Spielen mit Menschen darf das nur der Admin und wer selbst mitgespielt und aufgegeben hat -
    /// solange aus seinem Team noch jemand spielt, auch der nicht: Er könnte ihm die Karte verraten.</summary>
    public bool MayWatch(Session session) => session.IsAdmin || _seats.All(s => s.Human == null)
        || OwnerOf(session) is >= 0 and var owner && _seats.All(s => s.Owner == owner || s.Team != _seats[owner].Team || _sim.players[s.Owner].Defeated);

    /// <summary>Alle Namen des Teams, das gewonnen hat; null: niemand.</summary>
    private string? WinnerNames() => _sim.Winner == null ? null : string.Join(", ", _seats.Where(s => _sim.Won(s.Owner)).Select(s => s.Name));

    /// <summary>Der Stand für den Admin, höchstens eine Sekunde alt; nach dem Ende der letzte. null: Das Spiel entsteht noch.</summary>
    public async Task<GameOverview?> OverviewAsync()
    {
        await InGame(() =>
        {
            if (_ticks - _overviewTick >= TICKS_PER_SECOND)
                TakeOverview(ended: false);
        });
        return _overview;
    }

    public async Task<TerrainOverview?> TerrainAsync()
    {
        await InGame(() =>
        {
            if (_ticks - _terrainTick >= TERRAIN_EVERY)
                TakeTerrain();
        });
        return _terrain;
    }

    public async Task<HistoryView?> HistoryAsync()
    {
        await InGame(() => _historyView = _history.View());
        return _historyView;
    }

    /// <summary>Führt etwas im Faden des Spiels aus und wartet darauf. Rechnet der nicht mehr, bleibt der letzte Stand.</summary>
    private async Task InGame(Action action)
    {
        if (_finished)
            return;
        var done = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _inbox.Enqueue(() =>
        {
            _adminWatches = true;
            action();
            done.SetResult();
        });
        await Task.WhenAny(done.Task, Task.Delay(TimeSpan.FromSeconds(1)));
    }

    private void TakeTerrain()
    {
        _terrainTick = _ticks;
        _terrain = GameOverview.TerrainOf(_sim);
    }

    /// <summary>Verlauf und Chronik fortschreiben, einmal je Sekunde.</summary>
    private void TakeHistory(PlayerOverview[] players)
    {
        double now = _sim.GameSeconds;
        bool first = _landmarks.Count == 0;
        var standing = new HashSet<int>();
        foreach (var b in _sim.tileMap.Buildings)
        {
            if (!b.IsComplete || !GameOverview.IsLandmark(b.Core.BuildingType))
                continue;
            standing.Add(b.NetId);
            if (_landmarks.Add(b.NetId) && !first)
                _history.Note(now, b.OwnerId, ChronicleKind.Landmark, GameSimulation.BuildingName(b.Core.BuildingType));
        }
        _landmarks.IntersectWith(standing);
        _history.Add(now, players);
    }

    private PlayerOverview[] TakePlayers() => _seats.Select(s => GameOverview.PlayerOf(_sim, s)).ToArray();

    private void TakeOverview(bool ended)
    {
        _overviewTick = _ticks;
        var seasons = _sim.tileMap.Seasons;
        _overview = new GameOverview(_room, _settings.Name, MapStyles.Name((MapStyle)_settings.MapStyle), MapSizes.Name((MapSize)_settings.MapSize),
            _sim.GameSeconds, ended, ended ? WinnerNames() : null,
            seasons.Enabled ? seasons.At(_sim.GameSeconds).ToString() : null, seasons.Year(_sim.GameSeconds), TakePlayers(), GameOverview.WorldOf(_sim));
    }

    private int OwnerOf(Session session) => _seats.FirstOrDefault(s => s.Human == session)?.Owner ?? PlayerFeed.SPECTATOR;

    // ---- der Faden des Spiels ----

    private void Run()
    {
        string? error = null;
        try
        {
            Build();
            WaitForAll();
            Loop();
            TakeOverview(ended: true);
            TakeTerrain();
            TakeHistory(TakePlayers());
            _historyView = _history.View();
        }
        catch (Exception ex)
        {
            _log.LogError(ex, "{Room}: Das Spiel ist an einem Fehler gescheitert", _name);
            error = "Das Spiel ist wegen eines Fehlers auf dem Server zu Ende";
        }
        finally
        {
            _finished = true;
            _ended(error);
        }
    }

    private void Build()
    {
        var size = (MapSize)_settings.MapSize;
        // 16:9 wie die meisten Bildschirme: Alle spielen auf derselben Karte
        var (width, height) = MapSizes.Dimensions(size, 16f / 9f);
        _sim = new GameSimulation(size, (MapStyle)_settings.MapStyle)
        {
            EndsWithViewer = false,
            RemoteOrders = true,
            _unitSpeed = _settings.UnitSpeed / 100f,
            _gatherSpeed = _settings.GatherSpeed / 100f,
            _productionSpeed = _settings.ProductionSpeed / 100f,
            _populationCap = _settings.PopulationCap,
        };
        _sim.NewWorld(width, height, _seats.Count, (StartingCapital)_settings.Capital, _settings.YearMinutes);
        foreach (var seat in _seats)
            _sim.players[seat.Owner].Team = seat.Team;
        _sim.EnterWorld();
        foreach (var seat in _seats)
        {
            _sim.players[seat.Owner].Name = seat.Name;
            _sim.tileMap.UpdateFogOfWarForPlayer(seat.Owner, _sim.units);
            if (seat.AiLevel is { } level)
                AddAi(seat.Owner, level);
        }
        _world = new WorldFeed(_sim);
    }

    private void AddAi(int owner, int level)
    {
        _sim.ActivateAi(new EconomyAi(AiProfile.ForLevel(level)), owner);
        _sim.Agents[owner].Shift((float)owner / _seats.Count);
    }

    /// <summary>Die Spielzeit steht, bis alle Menschen geladen haben, dann zählt es für alle zugleich herunter (Nutzer 2026-12-27).</summary>
    private void WaitForAll()
    {
        var humans = _seats.Where(s => s.Human != null).ToList();
        var clock = Stopwatch.StartNew();
        TimeSpan? kickoff = null;
        byte[] last = [];
        while (!_stop && humans.Count > 0)
        {
            while (_inbox.TryDequeue(out var action))
                action();
            var now = clock.Elapsed;
            var missing = humans.Where(s => !_loaded.Contains(s.Owner) && !_sim.players[s.Owner].Defeated).ToList();
            if (kickoff == null && (missing.Count == 0 || now >= _options.LoadLimit))
            {
                foreach (var seat in missing)
                {
                    _log.LogInformation("{Room}: {Name} lädt noch, eine KI vertritt", _name, seat.Name);
                    AddAi(seat.Owner, DEPUTY_LEVEL);
                    _deputies.Add(seat.Owner);
                }
                kickoff = humans.Count(s => !_sim.players[s.Owner].Defeated) > 1 ? now + _options.Countdown : now;
            }
            if (kickoff <= now)
                break;
            // Wer dazukommt, braucht die Welt, sonst öffnet sein Spiel nicht
            if (_joined)
                Publish(new List<SimEvent>());
            byte[] state = Json.Write(MessageType.Kickoff, kickoff is { } at
                ? new Kickoff([], 0, (int)Math.Ceiling((at - now).TotalSeconds))
                : new Kickoff(missing.Select(s => s.Name).ToArray(), (int)Math.Ceiling((_options.LoadLimit - now).TotalSeconds), 0));
            if (_joined || !state.AsSpan().SequenceEqual(last))
                Broadcast(state);
            _joined = false;
            last = state;
            Thread.Sleep(20);
        }
        _begun = true;
    }

    /// <summary>Wer die Verbindung verloren hat, wird nach einer Weile von einer KI vertreten; mit <see cref="Loaded"/> bekommt er sein Volk zurück.</summary>
    private void ReplaceLost(TimeSpan now)
    {
        foreach (var seat in _seats.Where(s => s.Human != null && !_sim.players[s.Owner].Defeated && !_deputies.Contains(s.Owner)))
            if (seat.Human!.IsConnected)
                _lostAt.Remove(seat.Owner);
            else if (!_lostAt.TryGetValue(seat.Owner, out var since))
                _lostAt[seat.Owner] = now;
            else if (now - since >= _options.DeputyAfter)
            {
                _log.LogInformation("{Room}: {Name} ist nicht zurück, eine KI vertritt", _name, seat.Name);
                AddAi(seat.Owner, DEPUTY_LEVEL);
                _deputies.Add(seat.Owner);
                _lostAt.Remove(seat.Owner);
            }
    }

    private void Loop()
    {
        var events = new List<SimEvent>();
        var clock = Stopwatch.StartNew();
        var next = clock.Elapsed;
        var lastSeen = clock.Elapsed;
        var step = TimeSpan.FromSeconds(DT);
        while (!_stop)
        {
            var begin = clock.Elapsed;
            while (_inbox.TryDequeue(out var action))
                action();
            if (_stop)
                return;
            _sim.Step(DT);
            events.AddRange(_sim.TakeEvents());
            _ticks++;
            if (_ticks % SPECTATOR_EVERY == 0 || _clients.Any(c => c.Feed.Owner != PlayerFeed.SPECTATOR))
            {
                Publish(events);
                events.Clear();
            }
            _tickMs[_ticks % _tickMs.Length] = (clock.Elapsed - begin).TotalMilliseconds;
            if (_ticks % PLAYERS_EVERY == 0)
            {
                ReplaceLost(clock.Elapsed);
                PublishPlayers();
                TakeHistory(TakePlayers());
            }

            if (_sim.GameOver)
            {
                Broadcast(Json.Write(MessageType.GameOver, new GameOver(_sim.Winner, WinnerNames())));
                return;
            }
            // Wie im Einzelspiel: Hat jeder Mensch mit seinem ganzen Team verloren, spielen die KIs es nicht unter sich aus.
            // Ebenso, wenn alle ausgeschieden und gegangen sind und nur noch ihre KI-Partner leben: Es sieht niemand mehr zu
            if (_hasHumans && _seats.All(s => s.Human == null || _sim.TeamDefeated(s.Owner)
                                              || _sim.players[s.Owner].Defeated && _clients.All(c => c.Session != s.Human)))
            {
                PublishPlayers();
                Broadcast(Json.Write(MessageType.GameOver, new GameOver(null, null)));
                return;
            }
            if (_clients.Count > 0 || _adminWatches)
            {
                lastSeen = clock.Elapsed;
                _adminWatches = false;
            }
            else if (clock.Elapsed - lastSeen > _options.AbandonedAfter)
            {
                _log.LogInformation("{Room}: Niemand ist mehr da, das Spiel endet", _name);
                return;
            }

            next += step;
            var wait = next - clock.Elapsed;
            if (wait > TimeSpan.Zero)
                Thread.Sleep(wait);
            else if (wait < -5 * step)
                next = clock.Elapsed;   // zu weit zurück: lieber kurz langsamer als alles auf einmal nachholen
        }
    }

    private void Publish(List<SimEvent> events)
    {
        if (_clients.Count == 0)
            return;
        _world.Refresh();
        if (_ticks % TILES_EVERY == 0)
        {
            _world.RefreshTiles();
            foreach (var c in _clients)
                c.TilesDue = true;
        }
        foreach (var c in _clients)
        {
            bool plays = c.Feed.Owner != PlayerFeed.SPECTATOR;
            // Ein langsamer Client bekommt keinen Schnappschuss; der nächste enthält den ganzen Unterschied
            if ((plays || _ticks % SPECTATOR_EVERY == 0) && (c.Session.Connection?.PendingBytes ?? 0) < SLOW_CLIENT_BYTES)
            {
                c.Session.Send(c.Feed.Snapshot((uint)_ticks, c.TilesDue));
                c.TilesDue = false;
            }
            if (c.Feed.Events(events) is { } mine)
                c.Session.Send(mine);
            if (plays && c.Feed.Private() is { } changes)
                c.Session.Send(changes);
        }
    }

    private void PublishPlayers()
    {
        var full = _seats.Select(s =>
        {
            var p = _sim.players[s.Owner];
            return new PlayerInfo(s.Owner, s.Name, s.AiLevel, p.Defeated, s.Human?.IsConnected ?? true, s.Human?.PingMs ?? 0,
                (int)p.Ages.Current, p.PopulationCount, Goods.Select(g => p.Resources[g]).ToArray(),
                p.Ages.IsResearching ? (int)(p.Ages.Progress * 100) : null, p.Techs.ToState().Researched.Select(t => (int)t).ToArray(),
                _deputies.Contains(s.Owner));
        }).ToArray();
        var sorted = _tickMs.Take((int)Math.Min(_ticks, _tickMs.Length)).Order().ToArray();
        _info = new GameInfo(_sim.GameSeconds, sorted.Average(), sorted[(int)(sorted.Length * 0.95)], sorted[^1], full);

        byte[]? forSpectators = null;
        foreach (var c in _clients)
            c.Session.Send(c.Feed.Owner == PlayerFeed.SPECTATOR
                ? forSpectators ??= Json.Write(MessageType.Players, new PlayerList(full))
                : Json.Write(MessageType.Players, new PlayerList(full.Select(p => AsSeenBy(c.Feed.Owner, p)).ToArray())));
    }

    /// <summary>Was ein Mitspieler über <paramref name="p"/> erfährt: nur, was man Gebäuden und Soldaten ansieht. Sein eigenes Volk
    /// kennt er vollständig aus <see cref="PrivateState"/>, die gekürzte Liste der Forschungen verdürbe es.</summary>
    private static PlayerInfo AsSeenBy(int owner, PlayerInfo p) => p with
    {
        Age = p.Owner == owner ? null : p.Age,
        Techs = p.Owner == owner ? null : p.Techs?.Where(VisibleTechs.Contains).ToArray(),
        Population = null,
        Resources = null,
        Advance = null,
    };

    private void Broadcast(byte[] message)
    {
        foreach (var c in _clients)
            c.Session.Send(message);
    }
}
