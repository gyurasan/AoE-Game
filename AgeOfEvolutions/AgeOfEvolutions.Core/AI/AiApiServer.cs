using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Threading;
using AoE.Core.Ai;
using AoE.Core.Entities;
using AgeOfEvolutions.Core.Screens;
using Age = AoE.Core.Economy.Age;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;
using Tech = AoE.Core.Economy.Tech;

namespace AgeOfEvolutions.Core.AI;

/// <summary>
/// Ein lokaler HTTP-Server für die KI-Steuerung des Spiels.
///
/// Nur auf 127.0.0.1 — läuft nicht ins Netz, sondern für lokale Steuerungen
/// (ein LLM, ein Skript, die eingebaute KI als externe Instanz).
///
/// Endpunkte:
///   GET  /                           Diese Übersicht
///   GET  /state?owner=0              Weltzustand (Snapshot) als JSON
///   GET  /map?owner=0                Karte als Textzeilen
///   GET  /place?owner=0&type=House&x=10&y=20&radius=15
///                                    Nächster freier Bauplatz
///   POST /order?owner=0              Befehl(e) — JSON-Body, z. B.
///        {"action":"gather","unit":0,"x":10,"y":22}
///        {"action":"move","units":[0,1,2],"x":30,"y":40}
///          auf die Kachel eines eigenen Transportschiffs: einsteigen; ein Schiff mit Besatzung auf Land: dort absetzen
///          ein Mönch auf die Kachel einer Reliquie: holen und ins eigene Kloster bringen (F16)
///        {"action":"attack","unit":5,"x":50,"y":60}        ein Mönch bekehrt die Einheit dort (F16)
///        {"action":"build","type":"Farm","x":30,"y":33,"builders":[2,3]}
///        {"action":"assign","unit":0,"building":1}
///        {"action":"train","villagers":2}
///        {"action":"trainsoldier","type":"Militia","count":3}
///        {"action":"research","tech":"ManAtArms"}
///        {"action":"trade","resource":"food","buy":true,"lots":2}
///        {"action":"age"}
///        {"action":"tempo","factor":4}
///        {"action":"camera","x":40,"y":25}        Kamera schwenkt auf die Kachel (zum Zuschauen)
///        {"action":"ai-enable","aiType":"economy"}
///        {"action":"ai-disable"}
///
///   POST /order kann auch eine Liste von Befehlen annehmen (JSON-Array, max. 200):
///        [{"action":"train","villagers":1},{"action":"age"}]
///
/// Antworten JSON:
///   200 = angenommen und ausgeführt (count/building im Body)
///   400 = Fehleingabe (ungültige Parameter, unbekannter Befehl)
///   409 = vom Spiel abgelehnt (Bedingungen nicht erfüllt)
///   503 = Spiel steht (Pause, Menü, Partie vorbei)
///   500 = Serverfehler
/// </summary>
public sealed class AiApiServer : IDisposable
{
    public const int DefaultPort = 8080;
    private const int WAIT_MS = 1000;

    private readonly RTSGameplayScreen _screen;
    private readonly string _prefix;
    private readonly HttpListener _listener;
    private readonly Thread _thread;
    private volatile bool _stop;

    public AiApiServer(RTSGameplayScreen screen, int port = DefaultPort)
    {
        _screen = screen ?? throw new ArgumentNullException(nameof(screen));
        if (port < 1 || port > 65535)
            throw new ArgumentOutOfRangeException(nameof(port), port, "Port muss 1..65535 sein.");

        _prefix = $"http://127.0.0.1:{port}/";
        _listener = new HttpListener();
        _listener.Prefixes.Add(_prefix);
        _thread = new Thread(Loop) { IsBackground = true, Name = "AiApi" };
    }

    public string Prefix => _prefix;
    public bool IsRunning => !_stop && _thread.IsAlive;

    public void Start()
    {
        try { _listener.Start(); }
        catch (Exception ex)
        {
            throw new InvalidOperationException($"API kann nicht auf {_prefix} lauschen: {ex.Message}", ex);
        }
        _thread.Start();
        System.Diagnostics.Debug.WriteLine($"[AI-API] Lauscht auf {_prefix}");
    }

    public void Stop()
    {
        _stop = true;
        try { _listener.Stop(); } catch { }
        try { _listener.Close(); } catch { }
    }

    public void Dispose() => Stop();

    // ------------------- Loop -------------------

    private void Loop()
    {
        while (!_stop && _listener.IsListening)
        {
            HttpListenerContext ctx;
            try { ctx = _listener.GetContext(); }
            catch { return; }

            try { Handle(ctx); }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[AI-API] Fehler: {ex.Message}");
                try { Send(ctx, 500, new { error = "Interner Fehler", detail = ex.Message }); }
                catch { }
            }
        }
    }

    private void Handle(HttpListenerContext ctx)
    {
        // RawUrl trägt die Query-String mit (z. B. "/state?owner=1") — für den
        // Pfad-Vergleich nur die reine Wegkomponente nehmen.
        string raw = ctx.Request.RawUrl ?? "/";
        int q = raw.IndexOf('?');
        string path = q >= 0 ? raw[..q] : raw;
        string method = ctx.Request.HttpMethod ?? "GET";

        if (method == "GET")
        {
            if (path == "/" || path == "/index") HandleIndex(ctx);
            else if (path == "/state" || path == "/state/") HandleState(ctx, GetOwner(ctx.Request));
            else if (path == "/map" || path == "/map/") HandleMap(ctx, GetOwner(ctx.Request));
            else if (path == "/place" || path == "/place/") HandlePlace(ctx);
            else Send(ctx, 404, new { error = "Nicht gefunden",
                hilfe = "GET /state?owner=1  oder  POST /order?owner=1" });
            return;
        }

        if (method == "POST" && (path == "/order" || path == "/order/"))
        {
            HandleOrder(ctx, GetOwner(ctx.Request));
            return;
        }

        Send(ctx, method == "GET" || method == "POST" ? 404 : 405,
             new { error = "Pfad oder Methode nicht erlaubt" });
    }

    // ------------------- Handlers -------------------

    private static int GetOwner(HttpListenerRequest req)
    {
        var s = req.QueryString["owner"];
        if (!string.IsNullOrEmpty(s) && int.TryParse(s, out int o)) return o;
        return 1; // standardmäßig der KI-Gegner
    }

    private void HandleIndex(HttpListenerContext ctx)
    {
        Send(ctx, 200, new
        {
            name = "AoE KI-API",
            endpoints = new[]
            {
                "GET  /                           Diese Übersicht",
                "GET  /state?owner=0              Weltzustand als JSON",
                "GET  /map?owner=0                Karte als Textzeilen",
                "GET  /place?owner=0&type=House&x=10&y=20&radius=15  Nächster freier Bauplatz",
                "POST /order?owner=0              Befehl senden (einzeln oder als Liste)",
            },
            befehle = new[]
            {
                "{\"action\":\"gather\",\"units\":[1,2],\"x\":10,\"y\":22}  ebenso move und attack; eine Einheit: \"unit\":1",
                "{\"action\":\"build\",\"type\":\"Farm\",\"x\":30,\"y\":33,\"builders\":[1,2]}",
                "{\"action\":\"assign\",\"unit\":1,\"building\":7}",
                "{\"action\":\"train\",\"villagers\":2}  1 bis 10",
                "{\"action\":\"trainsoldier\",\"type\":\"Militia\",\"count\":3}  1 bis 15",
                "{\"action\":\"research\",\"tech\":\"ManAtArms\"}  mögliche: researchable in /state",
                "{\"action\":\"trade\",\"resource\":\"food\",\"buy\":true,\"lots\":2}  1 bis 10 Lose zu 100",
                "{\"action\":\"age\"}",
                "{\"action\":\"tempo\",\"factor\":4}  1 bis 10",
                "{\"action\":\"camera\",\"x\":40,\"y\":25}",
                "{\"action\":\"ai-enable\",\"aiType\":\"economy\"}  und {\"action\":\"ai-disable\"}",
            },
            beispiel = new
            {
                cmd = "POST /order?owner=1",
                body = new { action = "gather", unit = 0, x = 10, y = 22 },
            },
        });
    }

    /// <summary>Gibt es einen Spieler mit dieser OwnerId?</summary>
    private bool KnowsOwner(int owner) => owner >= 0 && owner < _screen.players.Length;

    private string OwnerError => $"owner muss 0 bis {_screen.players.Length - 1} sein.";

    private void HandleState(HttpListenerContext ctx, int owner)
    {
        if (!KnowsOwner(owner))
        {
            Send(ctx, 400, new { error = OwnerError });
            return;
        }

        if (OnGame(() => BuildState(owner, true), out StateDto state))
        {
            Send(ctx, 200, state);
        }
        else
        {
            // Spiel steht - direkt bauen, dann ändert niemand die Listen
            Send(ctx, 200, BuildState(owner, false));
        }
    }

    private void HandleMap(HttpListenerContext ctx, int owner)
    {
        if (!KnowsOwner(owner))
        {
            Send(ctx, 400, new { error = OwnerError });
            return;
        }

        string[] rows;
        if (!OnGame(() => _screen.MapRows(owner), out rows))
        {
            // Spiel steht - direkt aufrufen
            rows = _screen.MapRows(owner);
        }

        int width = rows.Length > 0 ? rows[0].Length : 0;
        int height = rows.Length;

        var legend = new Dictionary<string, string>
        {
            ["?"] = "unkerundet",
            ["."] = "begehbar",
            ["#"] = "versperrt",
            ["~"] = "Wasser",
            ["w"] = "Holz",
            ["g"] = "Gold",
            ["s"] = "Stein",
            ["f"] = "Nahrung",
            ["a"] = "Feld",
            ["i"] = "Fisch",
            ["e"] = "Wildschwein",
            ["r"] = "Raubtier",
            ["O"] = "eigenes Gebäude",
            ["X"] = "fremdes Gebäude",
        };

        Send(ctx, 200, new { width, height, rows, legend });
    }

    private void HandlePlace(HttpListenerContext ctx)
    {
        int owner = GetOwner(ctx.Request);
        if (!KnowsOwner(owner))
        {
            Send(ctx, 400, new { error = OwnerError });
            return;
        }

        var qs = ctx.Request.QueryString;
        string? typeStr = qs["type"];
        if (string.IsNullOrEmpty(typeStr) || !Enum.TryParse<BuildingType>(typeStr, true, out var type) || !Enum.IsDefined(type))
        {
            Send(ctx, 400, new { error = "type fehlt oder unbekanntes Gebäude." });
            return;
        }

        if (!int.TryParse(qs["x"], out int x) || !int.TryParse(qs["y"], out int y))
        {
            Send(ctx, 400, new { error = "x und y fehlen." });
            return;
        }

        int radius = 15;
        if (qs["radius"] != null && (!int.TryParse(qs["radius"], out radius) || radius < 0 || radius > 60))
        {
            Send(ctx, 400, new { error = "radius muss 0..60 sein." });
            return;
        }

        if (!OnGame(() => _screen.FindPlaceFor(owner, type, x, y, radius), out var place))
        {
            Send(ctx, 503, new { error = "Das Spiel steht (Pause, Menü oder Partie vorbei)." });
            return;
        }

        if (place == null)
        {
            Send(ctx, 409, new { error = "Kein freier Platz gefunden." });
            return;
        }

        Send(ctx, 200, new { x = place.Value.X, y = place.Value.Y });
    }

    private void HandleOrder(HttpListenerContext ctx, int owner)
    {
        if (!KnowsOwner(owner))
        {
            Send(ctx, 400, new { error = OwnerError });
            return;
        }

        using var reader = new System.IO.StreamReader(ctx.Request.InputStream, Encoding.UTF8);
        string body = reader.ReadToEnd();

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };

        // Versuchen, als Liste zu lesen
        List<OrderBody>? orders = null;
        OrderBody? single = null;

        try
        {
            // Erst als Array versuchen
            orders = JsonSerializer.Deserialize<List<OrderBody?>>(body, options);
            if (orders != null && orders.Count > 200)
            {
                Send(ctx, 400, new { error = "Maximal 200 Befehle pro Anfrage." });
                return;
            }
        }
        catch
        {
            // Dann als Einzelobjekt
            try
            {
                single = JsonSerializer.Deserialize<OrderBody>(body, options);
            }
            catch (Exception ex)
            {
                Send(ctx, 400, new { error = "JSON fehlerhaft", detail = ex.Message });
                return;
            }
        }

        // Liste verarbeiten
        if (orders != null)
        {
            var results = new List<OrderResult>();
            
            if (!OnGame(() =>
            {
                foreach (var order in orders)
                {
                    if (order == null)
                    {
                        results.Add(new OrderResult { ok = false, error = "Null-Eintrag in der Liste." });
                        continue;
                    }

                    try
                    {
                        string? checkError = Check(order);
                        if (checkError != null)
                        {
                            results.Add(new OrderResult { ok = false, error = checkError });
                            continue;
                        }

                        results.Add(Execute(owner, order));
                    }
                    catch (Exception ex)
                    {
                        results.Add(new OrderResult { ok = false, error = ex.Message });
                    }
                }
                return true;
            }, out _))
            {
                Send(ctx, 503, new { error = "Das Spiel steht (Pause, Menü oder Partie vorbei)." });
                return;
            }

            Send(ctx, 200, new { results });
            return;
        }

        // Einzelnen Befehl verarbeiten
        if (single == null || string.IsNullOrEmpty(single.Action))
        {
            Send(ctx, 400, new { ok = false, error = "Feld 'action' fehlt." });
            return;
        }

        string? checkErr = Check(single);
        if (checkErr != null)
        {
            Send(ctx, 400, new { ok = false, error = checkErr });
            return;
        }

        if (!OnGame(() => Execute(owner, single), out OrderResult result))
        {
            Send(ctx, 503, new { ok = false, error = "Das Spiel steht (Pause, Menü oder Partie vorbei)." });
            return;
        }

        if (!result.ok)
        {
            Send(ctx, 409, new { ok = false, error = result.error });
            return;
        }

        Send(ctx, 200, new { ok = true, count = result.count, building = result.building });
    }

    // ------------------- OnGame -------------------

    /// <summary>
    /// Führt work im Spiel-Faden aus und wartet auf das Ergebnis.
    /// false: das Spiel steht (Pause, Menü, Partie vorbei) - dann läuft work auch später nicht mehr.
    /// </summary>
    private bool OnGame<T>(Func<T> work, out T result)
    {
        int state = 0;   // 0 wartet, 1 läuft, 2 aufgegeben
        T value = default!;
        Exception? error = null;
        var done = new ManualResetEventSlim();
        _screen.EnqueueOrder(() =>
        {
            if (Interlocked.CompareExchange(ref state, 1, 0) != 0) return;
            try { value = work(); }
            catch (Exception ex) { error = ex; }
            finally { done.Set(); }
        });
        if (!done.Wait(WAIT_MS) && Interlocked.CompareExchange(ref state, 2, 0) == 0)
        {
            result = default!;
            return false;
        }
        done.Wait();
        if (error != null) throw new InvalidOperationException(error.Message, error);
        result = value;
        return true;
    }

    // ------------------- Check und Execute -------------------

    private static string? Check(OrderBody order)
    {
        if (string.IsNullOrEmpty(order.Action))
            return "Feld 'action' fehlt.";

        var action = order.Action.ToLowerInvariant();

        switch (action)
        {
            case "gather" or "move" or "attack":
                if (order.Unit is null && order.Units is null)
                    return "'unit' oder 'units' fehlt.";
                if (order.X is null || order.Y is null)
                    return "'x' und 'y' fehlen.";
                break;

            case "build":
                if (order.Type is null || !Enum.TryParse<BuildingType>(order.Type, true, out var btype) || !Enum.IsDefined(btype))
                    return "'type' fehlt oder unbekanntes Gebäude.";
                if (order.X is null || order.Y is null)
                    return "'x' und 'y' fehlen.";
                break;

            case "assign":
                if (order.Unit is null)
                    return "'unit' fehlt.";
                if (order.Building is null)
                    return "'building' fehlt.";
                break;

            case "train":
                int n = order.Villagers ?? 1;
                if (n < 1 || n > 10)
                    return "'villagers' muss 1..10 sein.";
                break;

            case "trainsoldier":
                if (order.Type is null || !Enum.TryParse<UnitType>(order.Type, true, out var utype) || !Enum.IsDefined(utype))
                    return "'type' fehlt oder unbekannter Einheitentyp.";
                if (utype == UnitType.Villager)
                    return "Villager kann nicht als Soldat trainiert werden.";
                int count = order.Count ?? 1;
                if (count < 1 || count > 15)
                    return "'count' muss 1..15 sein.";
                break;

            case "research":
                if (order.Tech is null || !Enum.TryParse<Tech>(order.Tech, true, out var tech) || !Enum.IsDefined(tech))
                    return "'tech' fehlt oder unbekannter Tech.";
                break;

            case "trade":
                if (order.Resource is null || !Enum.TryParse<Resource>(order.Resource, true, out var res) || !Enum.IsDefined(res))
                    return "'resource' fehlt oder unbekannte Ressource.";
                if (order.Buy is null)
                    return "'buy' fehlt.";
                int lots = order.Lots ?? 1;
                if (lots < 1 || lots > 10)
                    return "'lots' muss 1..10 sein.";
                break;

            case "age" or "ai-enable" or "ai-disable":
                break;

            case "camera":
                if (order.X is null || order.Y is null)
                    return "'x' und 'y' fehlen.";
                break;

            case "tempo":
                int factor = order.Factor ?? 0;
                if (factor < 1 || factor > RTSGameplayScreen.MAX_TEMPO)
                    return $"'factor' muss 1..{RTSGameplayScreen.MAX_TEMPO} sein.";
                break;

            default:
                return $"Unbekannte Aktion '{order.Action}'. Erlaubt: gather, move, attack, build, assign, train, trainsoldier, research, trade, age, tempo, camera, ai-enable, ai-disable.";
        }

        return null;
    }

    private OrderResult Execute(int owner, OrderBody order)
    {
        var action = order.Action.ToLowerInvariant();
        var a = new AiBridge(_screen) { Owner = owner };

        switch (action)
        {
            case "gather" or "move" or "attack":
                var ids = order.Units ?? (order.Unit.HasValue ? new[] { order.Unit.Value } : Array.Empty<int>());
                int commanded = _screen.CommandUnits(owner, ids, order.X!.Value, order.Y!.Value);
                if (commanded == 0)
                    return new OrderResult { ok = false, error = "Keine dieser Einheiten gehört dir (oder das Ziel liegt neben der Karte)." };
                return new OrderResult { ok = true, count = commanded };

            case "build":
                var btype = Enum.Parse<BuildingType>(order.Type!, true);
                var builders = order.Builders ?? Array.Empty<int>();
                var buildingId = a.Build(btype, order.X!.Value, order.Y!.Value, builders);
                if (buildingId == null)
                    return new OrderResult { ok = false, error = "Platz belegt oder unbekannt, Zeitalter zu früh oder zu wenig Rohstoffe." };
                return new OrderResult { ok = true, building = buildingId.Value };

            case "assign":
                // Prüfen, dass es die eigene lebende Einheit und das eigene Gebäude gibt
                var unit = _screen.units.FirstOrDefault(u => u.Id.GetHashCode() == order.Unit!.Value);
                if (unit == null || unit.OwnerId != owner || unit.State == UnitState.Dead)
                    return new OrderResult { ok = false, error = "Einheit nicht gefunden oder gehört nicht dir." };
                
                var building = _screen.tileMap.Buildings.FirstOrDefault(b => b.Id.GetHashCode() == order.Building!.Value);
                if (building == null || building.OwnerId != owner)
                    return new OrderResult { ok = false, error = "Gebäude nicht gefunden oder gehört nicht dir." };
                
                a.AssignBuilder(order.Unit!.Value, order.Building!.Value);
                return new OrderResult { ok = true };

            case "train":
                int cnt = order.Villagers ?? 1;
                int trained = 0;
                for (int i = 0; i < cnt; i++)
                {
                    if (!_screen.TrainVillager(owner))
                        break;
                    trained++;
                }
                if (trained == 0)
                    return new OrderResult { ok = false, error = "Kein Dorfmann trainiert." };
                return new OrderResult { ok = true, count = trained };

            case "trainsoldier":
                var utype = Enum.Parse<UnitType>(order.Type!, true);
                int count = order.Count ?? 1;
                int soldiers = _screen.TrainSoldiers(owner, utype, count);
                if (soldiers == 0)
                    return new OrderResult { ok = false, error = "Kein freies Gebäude dafür, Zeitalter zu früh, Warteschlange voll oder zu wenig Rohstoffe." };
                return new OrderResult { ok = true, count = soldiers };

            case "research":
                var tech = Enum.Parse<Tech>(order.Tech!, true);
                if (!_screen.ResearchForOwner(owner, tech))
                    return new OrderResult { ok = false, error = "Forschung abgelehnt." };
                return new OrderResult { ok = true };

            case "trade":
                var res = Enum.Parse<Resource>(order.Resource!, true);
                bool buy = order.Buy!.Value;
                int lots = order.Lots ?? 1;
                int traded = 0;
                for (int i = 0; i < lots; i++)
                {
                    if (!_screen.TradeForOwner(owner, res, buy))
                        break;
                    traded++;
                }
                if (traded == 0)
                    return new OrderResult { ok = false, error = "Handel abgelehnt." };
                return new OrderResult { ok = true, count = traded };

            case "age":
                if (!_screen.AdvanceAge(owner))
                    return new OrderResult { ok = false, error = "Zeitalter-Aufstieg abgelehnt." };
                return new OrderResult { ok = true };

            case "tempo":
                _screen.Tempo = order.Factor!.Value;
                return new OrderResult { ok = true };

            case "camera":
                _screen.LookAt(order.X!.Value, order.Y!.Value);
                return new OrderResult { ok = true };

            case "ai-enable":
                var name = (order.AiType ?? "economy").ToLowerInvariant();
                if (name != "economy")
                    return new OrderResult { ok = false, error = $"Nur 'economy' bekannt, nicht '{name}'." };
                _screen.ActivateAi(new EconomyAi(), owner: owner);
                return new OrderResult { ok = true };

            case "ai-disable":
                _screen.ActivateAi(null, owner: owner);
                return new OrderResult { ok = true };

            default:
                return new OrderResult { ok = false, error = $"Unbekannte Aktion '{order.Action}'." };
        }
    }

    // ------------------- BuildState -------------------

    private StateDto BuildState(int owner, bool running)
    {
        var s = new AiBridge(_screen) { Owner = owner };
        
        // Dictionary für Unit-Typen bauen
        var unitTypes = new Dictionary<int, UnitType>();
        var unitStates = new Dictionary<int, string>();   // der echte Zustand, die KI-Brücke kennt „attacking“ nicht
        var aboard = new Dictionary<int, int>();          // Einheit an Bord -> Schiff
        var boarding = new Dictionary<int, int>();        // Einheit auf dem Weg zum Schiff -> Schiff
        var relicCarriers = _screen.tileMap.Relics.Where(r => r.Carrier != null).Select(r => r.Carrier.Id.GetHashCode()).ToHashSet();
        var ships = new List<ShipDto>();
        var enemyShips = new List<ShipDto>();
        foreach (var u in _screen.units)
        {
            unitTypes[u.Id.GetHashCode()] = u.Type;
            unitStates[u.Id.GetHashCode()] = u.State.ToString().ToLowerInvariant();
            if (u.BoardShip != null)
                boarding[u.Id.GetHashCode()] = u.BoardShip.Id.GetHashCode();
            if (!u.IsShip || u.State == UnitState.Dead)
                continue;
            var cell = _screen.tileMap.WorldToGrid(u.Position);
            bool own = u.OwnerId == owner;
            // Fremde Schiffe nur, wo der Spieler gerade hinsieht; ihre Besatzung bleibt unbekannt
            if (!own && !_screen.tileMap.IsTileVisible((int)cell.X, (int)cell.Y, owner))
                continue;
            var crew = new List<int>();
            if (own)
            {
                foreach (var p in u.Passengers)
                {
                    int pid = p.Id.GetHashCode();
                    crew.Add(pid);
                    unitTypes[pid] = p.Type;
                    aboard[pid] = u.Id.GetHashCode();
                }
            }
            (own ? ships : enemyShips).Add(new ShipDto
            {
                id = u.Id.GetHashCode(),
                type = u.Type.ToString(),
                state = u.State.ToString().ToLowerInvariant(),
                x = (int)cell.X,
                y = (int)cell.Y,
                hp = u.Health,
                maxHp = u.MaxHealth,
                passengers = crew,
                unloading = own && u.UnloadAt != null,
            });
        }

        // Dictionary für Gebäude-Details bauen
        var buildingDetails = new Dictionary<int, (List<string> training, double trainingProgress, string? researching, double researchProgress)>();
        foreach (var b in _screen.tileMap.Buildings)
        {
            var training = b.Training.Units.Select(t => t.ToString()).ToList();
            var researching = b.Research.Current?.ToString();
            buildingDetails[b.Id.GetHashCode()] = (training, b.Training.Progress, researching, b.Research.Progress);
        }

        // Erforschte Techs
        var player = _screen.PlayerById(owner);
        var techs = new List<string>();
        var researchable = new List<string>();
        foreach (Tech t in Enum.GetValues(typeof(Tech)))
        {
            if (player.Techs.IsResearched(t))
                techs.Add(t.ToString());
            if (s.CanResearch(t))
                researchable.Add(t.ToString());
        }

        // Gegner
        var enemies = s.VisibleEnemies().Select(e => new EnemyDto
        {
            x = e.X,
            y = e.Y,
            building = e.IsBuilding,
            hp = e.Health,
            kind = e.Kind.ToString().ToLowerInvariant(),
            attacking = e.IsAttackingUs,
            townCenter = e.IsTownCenter,
            armed = e.IsArmed,
            owner = e.Owner,
        }).ToList();

        // Markt
        var market = new Dictionary<string, object>();
        foreach (Resource r in new[] { Resource.Food, Resource.Wood, Resource.Stone })
        {
            market[r.ToString().ToLowerInvariant()] = new
            {
                buy = _screen.tileMap.Market.BuyCost(r),
                sell = _screen.tileMap.Market.SellGain(r),
            };
        }

        // SecondsUntilWinter
        double? secondsUntilWinter = s.SecondsUntilWinter;
        if (double.IsInfinity(secondsUntilWinter.Value))
            secondsUntilWinter = null;

        return new StateDto
        {
            owner        = s.Owner,
            width        = s.Width,
            height       = s.Height,
            resources    = Res(s.Resources),
            age          = s.Age.ToString().ToLowerInvariant(),
            ageTarget    = s.AgeTarget?.ToString().ToLowerInvariant(),
            ageProgress  = s.AgeProgress,
            popCount     = s.PopulationCount,
            popCap       = s.PopulationCapacity,
            villageTrain = s.VillagerTrainingCount,
            townCenter   = s.TownCenter == null ? null : Bld(s.TownCenter, buildingDetails),
            units        = s.UnitsWithMonks.Select(u => Unt(u, unitTypes, unitStates, aboard, boarding, relicCarriers)).ToList(),
            ships        = ships,
            enemyShips   = enemyShips,
            relics       = s.KnownRelics.Select(r => new[] { r.X, r.Y }).ToList(),
            relicsHeld   = _screen.tileMap.Relics.Count(r => r.Home?.OwnerId == owner),
            buildings    = s.Buildings.Select(b => Bld(b, buildingDetails)).ToList(),
            running      = running,
            winner       = _screen.Winner,
            gameOver     = _screen.GameOver,
            defeated     = _screen.PlayerById(owner).Defeated,
            players      = _screen.players.Length,
            gameSeconds  = _screen.GameSeconds,
            tempo        = _screen.Tempo,
            fps          = _screen.Fps,
            updateMs     = _screen.UpdateMs,
            drawMs       = _screen.DrawMs,
            cameraX      = _screen.CameraTile.X,
            cameraY      = _screen.CameraTile.Y,
            season       = s.Season.ToString().ToLowerInvariant(),
            secondsUntilWinter = secondsUntilWinter,
            techs        = techs,
            researchable = researchable,
            enemies      = enemies,
            market       = market,
        };
    }

    // ------------------- DTOs -------------------

    private static Dictionary<string, int> Res(ResourceVector v) => new()
    {
        ["food"]  = v.Food,
        ["wood"]  = v.Wood,
        ["gold"]  = v.Gold,
        ["stone"] = v.Stone,
    };

    private static UnitDto Unt(AoE.Core.Ai.UnitSnapshot u, Dictionary<int, UnitType> unitTypes, Dictionary<int, string> unitStates,
                               Dictionary<int, int> aboard, Dictionary<int, int> boarding, HashSet<int> relicCarriers)
    {
        string? at = null;
        int? atX = null;
        int? atY = null;
        if (u.Gathering is { } g)
        {
            at = g.Item3.ToString().ToLowerInvariant();
            atX = g.Item1;
            atY = g.Item2;
        }

        string? type = null;
        if (unitTypes.TryGetValue(u.Id, out var ut))
            type = ut.ToString();

        return new UnitDto
        {
            id         = u.Id,
            kind       = u.Kind.ToString().ToLowerInvariant(),
            state      = unitStates.TryGetValue(u.Id, out var st) ? st : u.State.ToString().ToLowerInvariant(),
            x          = u.X,
            y          = u.Y,
            hp         = u.Health,
            maxHp      = u.MaxHealth,
            gathering  = at,
            gatheringX = atX,
            gatheringY = atY,
            buildingId = u.BuildingId,
            type       = type,
            aboard     = aboard.TryGetValue(u.Id, out int shipId) ? shipId : null,
            boarding   = boarding.TryGetValue(u.Id, out int goalId) ? goalId : null,
            relic      = relicCarriers.Contains(u.Id),
        };
    }

    private static BuildingDto Bld(AoE.Core.Ai.BuildingSnapshot b, Dictionary<int, (List<string> training, double trainingProgress, string? researching, double researchProgress)> buildingDetails)
    {
        buildingDetails.TryGetValue(b.Id, out var details);

        return new BuildingDto
        {
            id       = b.Id,
            type     = b.Type.ToString().ToLowerInvariant(),
            x        = b.X,
            y        = b.Y,
            size     = b.Width,
            complete = b.IsComplete,
            progress = b.ConstructionProgress,
            builders = b.ActiveBuilders,
            hp       = b.Health,
            maxHp    = b.MaxHealth,
            training = details.training,
            trainingProgress = details.trainingProgress,
            researching = details.researching,
            researchProgress = details.researchProgress,
        };
    }

    private sealed class StateDto
    {
        public int owner { get; init; }
        public int width { get; init; }
        public int height { get; init; }
        public Dictionary<string, int> resources { get; init; } = new();
        public string age { get; init; } = "";
        public string? ageTarget { get; init; }
        public double ageProgress { get; init; }
        public int popCount { get; init; }
        public int popCap { get; init; }
        public int villageTrain { get; init; }
        public BuildingDto? townCenter { get; init; }
        public List<UnitDto> units { get; init; } = new();
        public List<BuildingDto> buildings { get; init; } = new();
        public bool running { get; init; }
        public int? winner { get; init; }
        public bool defeated { get; init; }   // dieser Spieler ist ausgeschieden
        public bool gameOver { get; init; }   // das Spiel ist zu Ende (winner bleibt null, wenn mehrere Gegner übrig sind)
        public int players { get; init; }     // so viele Spieler hat das Spiel (Owner 0 bis players - 1)
        public double gameSeconds { get; init; }
        public int tempo { get; init; }
        public double fps { get; init; }
        public double updateMs { get; init; }
        public double drawMs { get; init; }
        public int cameraX { get; init; }   // Kachel in der Bildmitte
        public int cameraY { get; init; }
        public string season { get; init; } = "";
        public double? secondsUntilWinter { get; init; }
        public List<string> techs { get; init; } = new();
        public List<string> researchable { get; init; } = new();
        public List<EnemyDto> enemies { get; init; } = new();
        public List<ShipDto> ships { get; init; } = new();        // eigene Schiffe
        public List<ShipDto> enemyShips { get; init; } = new();   // sichtbare gegnerische Schiffe
        public List<int[]> relics { get; init; } = new();         // Reliquien am Boden, wo man sie zuletzt sah: [x, y] (F16)
        public int relicsHeld { get; init; }                      // Reliquien in eigenen Klöstern, je 30 Gold pro Minute
        public Dictionary<string, object> market { get; init; } = new();
    }

    private sealed class UnitDto
    {
        public int id { get; init; }
        public string? kind { get; init; }
        public string? state { get; init; }
        public int x { get; init; }
        public int y { get; init; }
        public int hp { get; init; }
        public int maxHp { get; init; }
        public string? gathering { get; init; }   // Ressource beim Sammeln, sonst null
        public int? gatheringX { get; init; }
        public int? gatheringY { get; init; }
        public int? buildingId { get; init; }     // Baustelle oder null
        public string? type { get; init; }        // UnitType der Einheit, z. B. "Villager"
        public int? aboard { get; init; }         // Schiff, auf dem sie mitfährt, oder null
        public int? boarding { get; init; }       // Schiff, zu dem sie unterwegs ist, oder null
        public bool relic { get; init; }          // der Mönch trägt eine Reliquie (F16)
    }

    private sealed class ShipDto
    {
        public int id { get; init; }
        public string type { get; init; } = "";       // TransportShip, WarShip oder FishingBoat
        public string state { get; init; } = "";
        public int x { get; init; }
        public int y { get; init; }
        public int hp { get; init; }
        public int maxHp { get; init; }
        public List<int> passengers { get; init; } = new();   // Ids der Einheiten an Bord
        public bool unloading { get; init; }                  // fährt zu einem Ufer und setzt dort ab
    }

    private sealed class BuildingDto
    {
        public int id { get; init; }
        public string? type { get; init; }
        public int x { get; init; }
        public int y { get; init; }
        public int size { get; init; }
        public bool complete { get; init; }
        public double progress { get; init; }
        public int builders { get; init; }
        public int hp { get; init; }
        public int maxHp { get; init; }
        public List<string> training { get; init; } = new();
        public double trainingProgress { get; init; }
        public string? researching { get; init; }
        public double researchProgress { get; init; }
    }

    private sealed class EnemyDto
    {
        public int x { get; init; }
        public int y { get; init; }
        public bool building { get; init; }
        public int hp { get; init; }
        public string kind { get; init; } = "";
        public bool attacking { get; init; }
        public bool townCenter { get; init; }
        public bool armed { get; init; }
        public int owner { get; init; }       // wem es gehört
    }

    private sealed class OrderResult
    {
        public bool ok { get; init; }
        public string? error { get; init; }
        public int? count { get; init; }
        public int? building { get; init; }
    }

    // ------------------- Request-Body -------------------

    /// <summary>Body für <c>POST /order</c>. Nur <see cref="Action"/> ist Pflicht.</summary>
    public sealed class OrderBody
    {
        public string? Action { get; set; }
        public int?    Unit   { get; set; }
        public int[]?  Units  { get; set; }
        public int?    X      { get; set; }
        public int?    Y      { get; set; }
        public int?    Building { get; set; }
        public string? Type     { get; set; }
        public int?    Villagers { get; set; }
        public int[]?  Builders  { get; set; }
        public string? AiType    { get; set; }
        public int?    MaxDistance { get; set; }
        public string? Tech { get; set; }
        public string? Resource { get; set; }
        public bool? Buy { get; set; }
        public int? Lots { get; set; }
        public int? Count { get; set; }
        public int? Factor { get; set; }
    }

    // ------------------- Antwort -------------------

    private void Send(HttpListenerContext ctx, int code, object body)
    {
        var options = new JsonSerializerOptions
        {
            Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping
        };
        var payload = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(body, options));
        ctx.Response.StatusCode = code;
        ctx.Response.ContentType = "application/json; charset=utf-8";
        ctx.Response.ContentLength64 = payload.Length;
        try { ctx.Response.OutputStream.Write(payload, 0, payload.Length); }
        finally { ctx.Response.OutputStream.Close(); }
    }
}