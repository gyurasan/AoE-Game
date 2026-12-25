using System.Net;
using System.Text;
using System.Text.Json;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Age = AoE.Core.Economy.Age;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using Tech = AoE.Core.Economy.Tech;
using UnitState = AoE.Core.Entities.UnitState;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Gruppe api (Nutzer 2026-12-18: „ob das game via API wie gewünscht steuerbar ist“): ein HTTP-Client spielt
/// Spieler 1 (owner 0) gegen die laufende Spielschleife. Die dokumentierten Beispiele gehen (kleingeschriebene
/// Felder), jeder Befehl meldet, ob er wirkte (200 oder 409 mit Grund), Soldaten, Angriff, Forschung, Markt,
/// Karte, Bauplatz und sichtbare Gegner sind da, mehrere Befehle gehen in einem Aufruf, und steht das Spiel,
/// antwortet ein Befehl 503 und wirkt auch später nicht.
/// </summary>
static class Api
{
    static int _port = 18200;

    sealed class Klient
    {
        readonly Welt _w; readonly string _url; readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(10) };
        public Klient(Welt w, string url) { _w = w; _url = url; }

        /// <summary>Schickt die Abfrage und lässt die Spielschleife laufen, bis die Antwort da ist.</summary>
        public (int Code, JsonElement Json) Frage(string pfad, string body = null, bool laeuft = true)
        {
            var t = Task.Run(async () =>
            {
                var r = body == null ? await _http.GetAsync(_url + pfad)
                                     : await _http.PostAsync(_url + pfad, new StringContent(body, Encoding.UTF8));
                return ((int)r.StatusCode, await r.Content.ReadAsStringAsync());
            });
            while (!t.Wait(1))
                if (laeuft) { _w.Call("DrainOrders"); _w.LaufeBis(() => false, 1f / 60f); }
            return (t.Result.Item1, JsonDocument.Parse(t.Result.Item2).RootElement);
        }

        public (int Code, JsonElement Json) Befehl(string body) => Frage("order?owner=0", body);
        public JsonElement Stand(int owner = 0) => Frage($"state?owner={owner}").Json;
    }

    /// <summary>/place in einer eigenen Welt: die Häuser der Prüfung decken sonst fremdes Gebiet auf.</summary>
    public static void Bauplatz(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, API Bauplatz";
        void Soll(bool ok, string text) { if (!ok) verstoesse.Add($"{wer}: {text}"); }
        var w = new Welt();
        var dorf = w.Dorfbewohner().First();
        int port = Interlocked.Increment(ref _port);
        using var server = w.Api(port);
        server.Start();
        var k = new Klient(w, $"http://127.0.0.1:{port}/");

        // --- Bauplatz: eine Lücke, die ringsum zugebaut ist, erreicht kein Arbeiter (Wiking-Partie 2026-12-18) ---
        TileMap.TestNoFog = true;
        Point Luecke()
        {
            for (int x = 4; x < w.Map.Width - 6; x++)
                for (int y = 4; y < w.Map.Height - 6; y++)
                    if (Enumerable.Range(0, 9).All(i => (bool)w.Call("CanPlace", BuildingType.House, new Vector2(x - 2 + 2 * (i % 3), y - 2 + 2 * (i / 3))))
                        && w.Map.SameLand(x, y, (int)w.Map.WorldToGrid(dorf.Position).X, (int)w.Map.WorldToGrid(dorf.Position).Y))
                        return new Point(x, y);
            return new Point(-1, -1);
        }
        var luecke = Luecke();
        if (luecke.X < 0) { verstoesse.Add($"{wer}: kein freies Feld von 6 × 6 Kacheln für die Bauplatz-Prüfung"); return; }
        string frage = $"place?owner=0&type=House&x={luecke.X}&y={luecke.Y}&radius=12";
        var frei = k.Frage(frage);
        Soll(frei.Code == 200 && frei.Json.GetProperty("x").GetInt32() == luecke.X && frei.Json.GetProperty("y").GetInt32() == luecke.Y, $"/place auf freiem Feld {luecke}: {frei.Code} {frei.Json}");
        var zaun = Enumerable.Range(0, 9).Where(i => i != 4).Select(i => w.Map.AddBuilding(luecke.X - 2 + 2 * (i % 3), luecke.Y - 2 + 2 * (i / 3), "Haus", 0, 2)).ToList();
        frei = k.Frage(frage);
        Soll(frei.Code == 200 && (frei.Json.GetProperty("x").GetInt32() != luecke.X || frei.Json.GetProperty("y").GetInt32() != luecke.Y),
             $"/place schlägt die zugebaute Lücke {luecke} vor: {frei.Code} {frei.Json}");
        TileMap.TestNoFog = false;
    }

    /// <summary>
    /// Wiking-Karte über die Schnittstelle (Nutzer 2026-12-18: „bitte auch die Wikinger Karte Testen“): /state nennt die
    /// eigenen Schiffe mit Besatzung und die gegnerischen nur in Sichtweite; „move“ auf das eigene Schiff lässt
    /// einsteigen, „move“ des Schiffs auf Land setzt dort ab.
    /// </summary>
    public static void Schiffe(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, API Schiffe";
        void Soll(bool ok, string text) { if (!ok) verstoesse.Add($"{wer}: {text}"); }
        var w = new Welt(MapSize.Standard, land: MapStyle.Wiking);
        var map = w.Map;
        Building Tc(int o) => map.Buildings.First(b => b.OwnerId == o && b.Core.BuildingType == BuildingType.TownCenter);
        Unit Neu(UnitType typ, int o, Point p)
        {
            var u = map.AddUnit(typ, p.X, p.Y, o);
            (o == 0 ? w.P1 : w.P2).AddUnit(u);
            return u;
        }
        var alle = Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y))).ToList();
        var tc = Tc(0); var gegner = Tc(1);
        float Weit(Point p, Building b) => Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(b.X + 2, b.Y + 2));
        var wasser = alle.Where(p => map.IsNavigable(p.X, p.Y) && map.OpenWater(p.X, p.Y)).ToList();
        var bucht = wasser.OrderBy(p => Weit(p, tc)).First();
        var start = w.Dorfbewohner().First(); var sg = map.WorldToGrid(start.Position);
        var fuss = map.WalkReach(new Point((int)sg.X, (int)sg.Y));
        var schiff = Neu(UnitType.TransportShip, 0, bucht);
        var milizen = fuss.Where(p => map.IsWalkable(p.X, p.Y)).OrderBy(p => Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(bucht.X, bucht.Y))).Take(3)
                          .Select(p => Neu(UnitType.Militia, 0, p)).ToList();
        w.LaufeBis(() => false, 0.3f);
        var sichtbar = wasser.Where(p => map.IsTileVisible(p.X, p.Y, 0) && Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(bucht.X, bucht.Y)) > 2f)
                             .OrderBy(p => Vector2.Distance(new Vector2(p.X, p.Y), new Vector2(bucht.X, bucht.Y))).First();
        var nah = Neu(UnitType.TransportShip, 1, sichtbar);
        var fern = Neu(UnitType.TransportShip, 1, wasser.OrderBy(p => Weit(p, gegner)).First());

        int port = Interlocked.Increment(ref _port);
        using var server = w.Api(port);
        server.Start();
        var k = new Klient(w, $"http://127.0.0.1:{port}/");
        var s = k.Stand();
        if (!s.TryGetProperty("ships", out var schiffe) || !s.TryGetProperty("enemyShips", out var fremde))
        {
            verstoesse.Add($"{wer}: /state ohne 'ships' oder 'enemyShips'");
            return;
        }
        int id = schiff.Id.GetHashCode();
        var d = schiffe.EnumerateArray().FirstOrDefault(e => e.GetProperty("id").GetInt32() == id);
        Soll(schiffe.GetArrayLength() == 1 && d.ValueKind == JsonValueKind.Object, $"ships: {schiffe}");
        if (d.ValueKind != JsonValueKind.Object) return;
        var at = map.WorldToGrid(schiff.Position);
        Soll(d.GetProperty("type").GetString() == "TransportShip" && Math.Abs(d.GetProperty("x").GetInt32() - at.X) <= 1 && Math.Abs(d.GetProperty("y").GetInt32() - at.Y) <= 1
             && d.GetProperty("hp").GetInt32() == schiff.Health && d.GetProperty("maxHp").GetInt32() == schiff.MaxHealth
             && d.GetProperty("passengers").GetArrayLength() == 0 && d.GetProperty("state").GetString() == "idle", $"ships[0] falsch: {d}");
        Soll(fremde.GetArrayLength() == 1 && fremde[0].GetProperty("id").GetInt32() == nah.Id.GetHashCode(),
             $"enemyShips: {fremde.GetArrayLength()} statt nur des sichtbaren ({fremde})");
        foreach (var f in new[] { nah, fern }) { map.Units.Remove(f); w.P2.RemoveUnit(f); }

        // Einsteigen: die Milizen auf das Schiff schicken
        string ids = string.Join(",", milizen.Select(m => m.Id.GetHashCode()));
        var a = k.Befehl($$"""{"action":"move","units":[{{ids}}],"x":{{(int)at.X}},"y":{{(int)at.Y}}}""");
        Soll(a.Code == 200, $"move aufs Schiff: {a.Code} {a.Json}");
        s = k.Stand();
        Soll(s.GetProperty("units").EnumerateArray().Count(u => u.TryGetProperty("boarding", out var b) && b.ValueKind == JsonValueKind.Number && b.GetInt32() == id)
             + schiff.Passengers.Count == 3, "units[].boarding nennt das Schiff nicht");
        float ein = w.LaufeBis(() => schiff.Passengers.Count == 3, 90f);
        s = k.Stand();
        d = s.GetProperty("ships").EnumerateArray().First();
        Soll(d.GetProperty("passengers").EnumerateArray().Select(e => e.GetInt32()).OrderBy(i => i).SequenceEqual(milizen.Select(m => m.Id.GetHashCode()).OrderBy(i => i)),
             $"nach {ein:0} s an Bord: {d.GetProperty("passengers")}, erwartet drei Milizen");
        var bord = s.GetProperty("units").EnumerateArray().Where(u => u.TryGetProperty("aboard", out var b) && b.ValueKind == JsonValueKind.Number && b.GetInt32() == id).ToList();
        Soll(bord.Count == 3 && bord.All(u => u.GetProperty("type").GetString() == "Militia"), $"units[].aboard: {bord.Count} statt 3 Milizen mit type");

        // Übersetzen: das Schiff auf die Insel des Gegners schicken
        int insel = map.LandRegion(gegner.X + 1, gegner.Y + 1);
        var ziel = alle.Where(p => map.IsWalkable(p.X, p.Y) && map.LandRegion(p.X, p.Y) == insel).OrderBy(p => Weit(p, tc)).First();
        a = k.Befehl($$"""{"action":"move","unit":{{id}},"x":{{ziel.X}},"y":{{ziel.Y}}}""");
        Soll(a.Code == 200, $"move des Schiffs: {a.Code} {a.Json}");
        d = k.Stand().GetProperty("ships").EnumerateArray().First();
        Soll(d.GetProperty("unloading").GetBoolean(), "ships[].unloading ist nicht true, obwohl das Schiff absetzen soll");
        float ueber = w.LaufeBis(() => schiff.Passengers.Count == 0, 240f);
        s = k.Stand();
        int drueben = milizen.Count(m => map.SameLand((int)map.WorldToGrid(m.Position).X, (int)map.WorldToGrid(m.Position).Y, ziel.X, ziel.Y));
        Soll(schiff.Passengers.Count == 0 && drueben == 3, $"nach {ueber:0} s {drueben} von 3 Milizen auf der Insel des Gegners");
        Soll(s.GetProperty("units").EnumerateArray().All(u => !u.TryGetProperty("aboard", out var b) || b.ValueKind == JsonValueKind.Null), "nach dem Absetzen steht noch 'aboard'");
    }

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, API";
        int vorher = verstoesse.Count;
        var notiz = new List<string>();
        void Soll(bool ok, string text) { if (!ok) verstoesse.Add($"{wer}: {text}"); }

        var w = new Welt();
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            w.P1.Resources.Add(r, 20000);
        var dorf = w.Dorfbewohner().First();
        while (w.P1.Ages.Current < Age.Castle)
        {
            w.P1.Ages.TryStart(w.P1.Resources);
            w.P1.Ages.Update(1000f);
        }
        Building Setze(BuildingType typ, string name, float abstand)
        {
            var p = w.Bauplatz(typ, dorf, abstand);
            return w.Map.AddBuilding((int)p.X, (int)p.Y, name, 0, BuildingRules.SizeOf(typ));
        }
        TileMap.TestNoFog = true;    // beim Aufbau: gebaut wird sonst nur auf erkundetem Land
        var kaserne = Setze(BuildingType.Barracks, "Kaserne", 6);
        var kaserne2 = Setze(BuildingType.Barracks, "Kaserne", 10);
        Setze(BuildingType.Market, "Markt", 8);
        for (int i = 0; i < 4; i++) Setze(BuildingType.House, "Haus", 9 + 2 * i);
        TileMap.TestNoFog = false;
        w.Call("UpdatePopulationLimits");
        w.LaufeBis(() => false, 0.5f);

        int port = Interlocked.Increment(ref _port);
        using var server = w.Api(port);
        server.Start();
        var k = new Klient(w, $"http://127.0.0.1:{port}/");

        // --- Stand ---
        var s = k.Stand();
        foreach (var feld in new[] { "gameSeconds", "season", "running", "winner", "techs", "researchable", "enemies", "market", "resources", "units", "buildings", "tempo", "fps", "updateMs" })
            Soll(s.TryGetProperty(feld, out _), $"/state ohne Feld '{feld}'");
        if (verstoesse.Count > vorher) return;
        Soll(s.GetProperty("running").GetBoolean() && s.GetProperty("winner").ValueKind == JsonValueKind.Null, "/state: running/winner am Anfang falsch");
        Soll(s.GetProperty("market").GetProperty("food").GetProperty("buy").GetInt32() == w.Map.Market.BuyCost(Resource.Food)
             && s.GetProperty("market").GetProperty("wood").GetProperty("sell").GetInt32() == w.Map.Market.SellGain(Resource.Wood), "/state: Kurse falsch");
        Soll(s.TryGetProperty("drawMs", out _), "/state: drawMs fehlt");
        Soll(s.GetProperty("researchable").EnumerateArray().Any(e => e.GetString() == "ManAtArms")
             && s.GetProperty("researchable").EnumerateArray().All(e => e.GetString() != "Swordsman"), "/state: researchable falsch");
        Soll(s.GetProperty("units").EnumerateArray().All(u => u.GetProperty("type").GetString() == "Villager"), "/state: units[].type falsch");

        // --- die Beispiele aus der Beschreibung: kleingeschriebene Felder ---
        // Tempo bis RTSGameplayScreen.MAX_TEMPO, auch im laufenden Spiel (Partie 2026-12-25: 10 wurde abgelehnt)
        Soll(k.Befehl("""{"action":"tempo","factor":10}""").Code == 200 && k.Stand().GetProperty("tempo").GetInt32() == 10, "Tempo 10 wird im laufenden Spiel nicht angenommen");
        Soll(k.Befehl("""{"action":"tempo","factor":11}""").Code == 400, "Tempo 11 wird nicht abgelehnt");
        k.Befehl("""{"action":"tempo","factor":1}""");

        var a = k.Befehl("""{"action":"train","villagers":2}""");
        Soll(a.Code == 200 && w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter).Training.Count == 2, $"train: {a.Code} {a.Json}");

        // --- Soldaten: in der Kaserne mit der kürzeren Warteschlange ---
        a = k.Befehl("""{"action":"trainsoldier","type":"militia","count":3}""");
        Soll(a.Code == 200 && a.Json.GetProperty("count").GetInt32() == 3 && kaserne.Training.Count + kaserne2.Training.Count == 3
             && Math.Abs(kaserne.Training.Count - kaserne2.Training.Count) == 1, $"trainsoldier militia: {a.Code} {a.Json}, Reihen {kaserne.Training.Count}/{kaserne2.Training.Count}");
        a = k.Befehl("""{"action":"trainsoldier","type":"Trebuchet"}""");
        Soll(a.Code == 409 && a.Json.TryGetProperty("error", out _), $"trainsoldier Trebuchet ohne Werkstatt: {a.Code}, erwartet 409");
        a = k.Befehl("""{"action":"trainsoldier","type":"Drache"}""");
        Soll(a.Code == 400, $"trainsoldier Drache: {a.Code}, erwartet 400");
        s = k.Stand();
        var reihen = s.GetProperty("buildings").EnumerateArray().Where(b => b.GetProperty("type").GetString() == "barracks").Sum(b => b.GetProperty("training").GetArrayLength());
        Soll(reihen == 3, $"/state: buildings[].training zählt {reihen}, erwartet 3");

        // --- Forschung ---
        a = k.Befehl("""{"action":"research","tech":"ManAtArms"}""");
        Soll(a.Code == 200 && w.P1.Techs.IsPending(Tech.ManAtArms), $"research ManAtArms: {a.Code} {a.Json}");
        a = k.Befehl("""{"action":"research","tech":"Swordsman"}""");
        Soll(a.Code == 409, $"research Swordsman ohne Vorgänger: {a.Code}, erwartet 409");
        Soll(k.Stand().GetProperty("buildings").EnumerateArray().Any(b => b.GetProperty("researching").ValueKind == JsonValueKind.String && b.GetProperty("researching").GetString() == "ManAtArms"), "/state: buildings[].researching fehlt");

        // --- Markt ---
        int gold = w.P1.Resources[Resource.Gold], holz = w.P1.Resources[Resource.Wood];
        a = k.Befehl("""{"action":"trade","resource":"wood","buy":false,"lots":2}""");
        Soll(a.Code == 200 && a.Json.GetProperty("count").GetInt32() == 2 && w.P1.Resources[Resource.Wood] == holz - 200 && w.P1.Resources[Resource.Gold] > gold, $"trade: {a.Code} {a.Json}");
        Soll(k.Befehl("""{"action":"trade","resource":"gold","buy":true}""").Code == 409, "trade gold: erwartet 409");

        // --- Bauplatz suchen und bauen ---
        var ort = k.Frage($"place?owner=0&type=House&x={(int)dorf.Position.X / 32}&y={(int)dorf.Position.Y / 32}");
        Soll(ort.Code == 200, $"/place: {ort.Code} {ort.Json}");
        if (ort.Code == 200)
        {
            int px = ort.Json.GetProperty("x").GetInt32(), py = ort.Json.GetProperty("y").GetInt32();
            int id = dorf.Id.GetHashCode(), zahl = w.Map.Buildings.Count;
            a = k.Befehl($$"""{"action":"build","type":"House","x":{{px}},"y":{{py}},"builders":[{{id}}]}""");
            Soll(a.Code == 200 && w.Map.Buildings.Count == zahl + 1 && dorf.BuildSite != null && a.Json.GetProperty("building").GetInt32() == dorf.BuildSite.Id.GetHashCode(), $"build: {a.Code} {a.Json}");
            a = k.Befehl($$"""{"action":"build","type":"House","x":{{px}},"y":{{py}},"builders":[{{id}}]}""");
            Soll(a.Code == 409 && w.Map.Buildings.Count == zahl + 1, $"build auf besetztem Platz: {a.Code}, erwartet 409");
        }

        // --- Karte ---
        var m = k.Frage("map?owner=0").Json;
        var zeilen = m.GetProperty("rows").EnumerateArray().Select(e => e.GetString()).ToArray();
        Soll(zeilen.Length == w.Map.Height && zeilen.All(z => z.Length == w.Map.Width), "/map: falsche Größe");
        int falsch = 0; string wo = "";
        for (int y = 0; y < w.Map.Height; y++)
            for (int x = 0; x < w.Map.Width; x++)
            {
                var t = w.Map.GetTile(x, y); char c = zeilen[y][x];
                // Tiere laufen zwischen Antwort und Vergleich weiter
                if (c is 'r' or 'e' or 'f' && t.Food != FoodSource.Berries && Enumerable.Range(-2, 5).Any(dx => Enumerable.Range(-2, 5).Any(dy => w.Map.GetTile(x + dx, y + dy)?.Animal != null))) continue;
                int bisher = falsch;
                if (!w.Map.IsTileExplored(x, y, 0)) { if (c != '?') falsch++; }
                else if (t.ResourceType == Resource.Wood && t.ResourceAmount > 0 && c != 'w') falsch++;
                else if (t.ResourceType == Resource.Gold && t.ResourceAmount > 0 && c != 'g') falsch++;
                else if (t.ResourceType == Resource.Stone && t.ResourceAmount > 0 && c != 's') falsch++;
                else if (t.Food == FoodSource.Berries && t.ResourceAmount > 0 && c != 'f') falsch++;
                else if (t.Type == TileType.Water && t.ResourceType == null && c != '~') falsch++;
                else if (t.ResourceType == null && t.Animal == null && w.Map.IsWalkable(x, y) && c != '.') falsch++;
                if (falsch > bisher) wo = $"{x},{y} '{c}': {t.Type}, {t.ResourceType} {t.ResourceAmount}, Nahrung {t.Food}, Tier {t.Animal != null}, Feld {t.Farm}, Gebäude '{t.Building}', sichtbar {w.Map.IsTileVisible(x, y, 0)}";
            }
        Soll(falsch == 0, $"/map: {falsch} Kacheln falsch, zuletzt {wo}");
        Soll(zeilen[kaserne.Y][kaserne.X] == 'O', $"/map: eigenes Gebäude als '{zeilen[kaserne.Y][kaserne.X]}', erwartet 'O'");
        Soll(zeilen.Sum(z => z.Count(c => c == 'X')) == 0, "/map verrät das fremde Dorf im Nebel");

        // --- Gruppe schicken, Gegner sehen und angreifen ---
        var milizen = new List<Unit>();
        for (int i = 0; i < 3; i++)
        {
            var c = w.FreieKachel(dorf, 4);
            var u = w.Map.AddUnit(UnitType.Militia, (int)c.X, (int)c.Y, 0); w.P1.AddUnit(u); milizen.Add(u);
        }
        string ids = string.Join(",", milizen.Select(u => u.Id.GetHashCode()));
        Soll(k.Stand().GetProperty("enemies").GetArrayLength() == 0, "/state: Gegner, wo keiner zu sehen ist");
        // in Sicht, aber nicht gleich neben den Milizen
        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        var fc = Enumerable.Range(5, 12).Select(d => w.FreieKachel(dorf, d)).First(c => w.Map.IsTileVisible((int)c.X, (int)c.Y, 0));
        var feind = w.Map.AddUnit(UnitType.Archer, (int)fc.X, (int)fc.Y, 1); w.P2.AddUnit(feind);
        feind.State = UnitState.Idle;
        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        var g = k.Stand().GetProperty("enemies").EnumerateArray().ToList();
        Soll(g.Count == 1 && g[0].GetProperty("kind").GetString() == "archer" && !g[0].GetProperty("building").GetBoolean(), $"/state: Gegner [{string.Join(" ", g)}], erwartet ein Schütze");
        if (g.Count == 1)
        {
            a = k.Befehl($$"""{"action":"attack","units":[{{ids}}],"x":{{g[0].GetProperty("x").GetInt32()}},"y":{{g[0].GetProperty("y").GetInt32()}}}""");
            Soll(a.Code == 200 && a.Json.GetProperty("count").GetInt32() == 3 && milizen.All(u => u.UnitTarget == feind), $"attack: {a.Code} {a.Json}, Ziele {milizen.Count(u => u.UnitTarget == feind)}/3");
            w.LaufeBis(() => milizen.Any(u => u.State == UnitState.Attacking), 30f);
            Soll(k.Stand().GetProperty("units").EnumerateArray().Any(u => u.GetProperty("state").GetString() == "attacking") || feind.Health <= 0, "/state: units[].state meldet „attacking“ nicht");
            float tot = w.LaufeBis(() => feind.Health <= 0, 60f);
            Soll(feind.Health <= 0, "attack: der Schütze lebt nach 60 s noch");
            notiz.Add($"drei Milizen fällen den Schützen in {tot:0} s");
        }
        a = k.Befehl("""{"action":"move","units":[12345],"x":3,"y":3}""");
        Soll(a.Code == 409, $"move mit unbekannter Einheit: {a.Code}, erwartet 409");

        // --- mehrere Befehle in einem Aufruf ---
        a = k.Befehl("""[{"action":"train","villagers":1},{"action":"trainsoldier","type":"Trebuchet"},{"action":"quatsch"},{"x":3},null,{"action":"age"}]""");
        var rs = a.Code == 200 ? a.Json.GetProperty("results").EnumerateArray().Select(e => e.GetProperty("ok").GetBoolean()).ToArray() : Array.Empty<bool>();
        Soll(rs.SequenceEqual(new[] { true, false, false, false, false, true }) && w.P1.Ages.Target == Age.Imperial, $"Befehlsliste: {a.Code} [{string.Join(" ", rs)}], erwartet wahr, viermal falsch, wahr");

        // --- Kamera: schwenkt weich auf die Kachel ---
        int kx = w.Map.Width / 2 + 3, ky = w.Map.Height / 2 - 4;
        a = k.Befehl($$"""{"action":"camera","x":{{kx}},"y":{{ky}}}""");
        Soll(a.Code == 200, $"camera: {a.Code} {a.Json}");
        (int X, int Y) Blick() { var z = k.Stand(); return (z.GetProperty("cameraX").GetInt32(), z.GetProperty("cameraY").GetInt32()); }
        var start = Blick();
        w.Call("GlideCamera");
        var nach1 = Blick();
        for (int i = 0; i < 300; i++) w.Call("GlideCamera");
        var da = Blick();
        Soll(Math.Abs(da.X - kx) <= 1 && Math.Abs(da.Y - ky) <= 1, $"camera: schaut auf {da}, erwartet ({kx}, {ky})");
        Soll(start == da || nach1 != da, "camera: springt, statt zu schwenken");
        Soll(k.Befehl("""{"action":"camera","x":5}""").Code == 400, "camera ohne y: erwartet 400");

        // --- das Spiel steht: 503, und der Befehl wirkt auch später nicht ---
        int reihe = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter).Training.Count;
        a = k.Frage("order?owner=0", """{"action":"train","villagers":1}""", laeuft: false);
        Soll(a.Code == 503, $"Befehl bei stehendem Spiel: {a.Code}, erwartet 503");
        var still = k.Frage("state?owner=0", laeuft: false);
        Soll(still.Code == 200 && !still.Json.GetProperty("running").GetBoolean(), $"/state bei stehendem Spiel: {still.Code}");
        w.Call("DrainOrders");
        Soll(w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter).Training.Count == reihe, "der mit 503 abgelehnte Befehl wirkt doch noch");

        // --- Spielende ---
        w.Map.Buildings.RemoveAll(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.TownCenter);
        w.Call("CheckDefeat");
        var ende = k.Stand().GetProperty("winner");
        Soll(ende.ValueKind == JsonValueKind.Number && ende.GetInt32() == 0, $"/state: winner {ende}, erwartet 0");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Stand, Karte, Bauplatz, Ausbildung, Forschung, Markt, Angriff, Befehlsliste, Kamera, Stillstand, Sieger; {string.Join(", ", notiz)}");
    }
}
