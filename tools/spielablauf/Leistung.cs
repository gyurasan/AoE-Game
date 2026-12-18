using System.Diagnostics;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using Age = AoE.Core.Economy.Age;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

/// <summary>
/// Gruppe „leistung" (2026-12-18, Nutzer: „auch mit maximaler Anzahl Dorfbewohner und Einheiten testen"): beide Seiten
/// bis zur Bevölkerungsgrenze gefüllt, je halb Dorfbewohner, halb Soldaten. Misst die Rechenzeit eines Schritts
/// (RTSGameplayScreen.Simulate, 1/60 s) ohne Grafik: im Alltag und in der großen Schlacht.
/// VOLL_POP: Bevölkerung je Seite (Standard 200); VOLL_DATEI: schreibt den gefüllten Stand als Spielstand dorthin
/// (laden mit --laden Pfad) und misst nicht; VOLL_TEILE=1: zeigt, welcher Teil des Schritts wie viel kostet.
/// </summary>
static class Leistung
{
    /// <summary>Höchste Rechenzeit je Schritt im Mittel: darüber schafft das Spiel bei 60 Bildern kein flüssiges Bild.</summary>
    const double GRENZE_MS = 8;

    static readonly (UnitType Typ, int Anteil)[] HEER =
        { (UnitType.Militia, 30), (UnitType.SpearMan, 15), (UnitType.Archer, 20), (UnitType.Skirmisher, 10), (UnitType.Cavalry, 20), (UnitType.Catapult, 3), (UnitType.Ram, 2) };

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        int pop = int.TryParse(Environment.GetEnvironmentVariable("VOLL_POP"), out int p) ? p : 200;
        string datei = Environment.GetEnvironmentVariable("VOLL_DATEI");
        string wer = $"Karte {karte}, Leistung";
        if (datei != null && karte > 1) return;

        var w = new Welt(MapSize.Standard, 16f / 9f);
        w.Set("_populationCap", pop);
        var tc = new[] { 0, 1 }.Select(o => w.Map.Buildings.First(b => b.OwnerId == o && b.Core.BuildingType == BuildingType.TownCenter)).ToArray();
        TileMap.TestNoFog = true;
        try { foreach (int o in new[] { 0, 1 }) Fuelle(w, o, tc[o], pop); }
        finally { TileMap.TestNoFog = false; }
        w.Call("UpdatePopulationLimits");
        for (int o = 0; o < 2; o++) w.Map.UpdateFogOfWarForPlayer(o, w.Map.Units);
        string zahl = string.Join(" / ", new[] { 0, 1 }.Select(o => $"{w.Map.Units.Count(u => u.OwnerId == o && u.Type == UnitType.Villager)} Dorfbewohner + {w.Map.Units.Count(u => u.OwnerId == o && u.Type != UnitType.Villager)} Soldaten"));

        if (datei != null)
        {
            new SaveGameStore(datei).Save((SaveGame)w.Call("CaptureSave"));
            Console.WriteLine($"  ok  Spielstand {datei}: {zahl}, {w.Map.Buildings.Count} Gebäude");
            return;
        }

        var screen = w.Screen;
        foreach (int o in new[] { 0, 1 }) screen.ActivateAi(new AoE.Core.Ai.EconomyAi(), o);
        if (Environment.GetEnvironmentVariable("VOLL_TEILE") == "1") { Teile(w, wer); return; }
        var alltag = Miss(w, 60 * 40, 0);
        screen.ActivateAi(null, 0); screen.ActivateAi(null, 1);
        // große Schlacht: beide Heere auf die Kartenmitte zu
        var mitte = (new Vector2(tc[0].X, tc[0].Y) + new Vector2(tc[1].X, tc[1].Y)) / 2;
        foreach (int o in new[] { 0, 1 })
        {
            var heer = w.Map.Units.Where(u => u.OwnerId == o && u.Type != UnitType.Villager).ToList();
            var ziel = w.Map.Units.Where(u => u.OwnerId != o && u.Type != UnitType.Villager).OrderBy(u => Vector2.Distance(u.Position, mitte * w.Map.TileSize)).First();
            w.Call("AttackUnit", heer, ziel);
        }
        int vorher = w.Map.Units.Count;
        var schlacht = Miss(w, 60 * 60, 0);
        Console.WriteLine($"  {(alltag.Mittel <= GRENZE_MS && schlacht.Mittel <= GRENZE_MS ? "ok" : "--")}  {wer}: {zahl}; Alltag {alltag.Mittel:0.0} ms je Schritt (1 % über {alltag.P99:0.0}, höchstens {alltag.Max:0}), "
            + $"Schlacht {schlacht.Mittel:0.0} ms (1 % über {schlacht.P99:0.0}, höchstens {schlacht.Max:0}), {vorher - w.Map.Units.Count} Gefallene");
        if (alltag.Mittel > GRENZE_MS) verstoesse.Add($"{wer}: Alltag mit {pop} je Seite kostet {alltag.Mittel:0.0} ms je Schritt, höchstens {GRENZE_MS}");
        if (schlacht.Mittel > GRENZE_MS) verstoesse.Add($"{wer}: Schlacht mit {pop} je Seite kostet {schlacht.Mittel:0.0} ms je Schritt, höchstens {GRENZE_MS}");
        if (w.Map.Units.Any(u => u.Health <= 0)) verstoesse.Add($"{wer}: {w.Map.Units.Count(u => u.Health <= 0)} Einheiten mit 0 Lebenspunkten");
    }

    static (double Mittel, double P99, double Max) Miss(Welt w, int schritte, int vorlauf)
    {
        var zeiten = new List<double>(schritte); var uhr = new Stopwatch(); var dt = TimeSpan.FromSeconds(1 / 60.0);
        for (int i = 0; i < schritte; i++)
        {
            uhr.Restart(); w.Call("Simulate", new GameTime(dt * i, dt)); zeiten.Add(uhr.Elapsed.TotalMilliseconds);
        }
        zeiten.Sort();
        return (zeiten.Average(), zeiten[(int)(zeiten.Count * .99)], zeiten[^1]);
    }

    /// <summary>Dieselben Aufrufe wie Simulate, einzeln gestoppt: Summe, Mittel und längster Aufruf je Teil.</summary>
    static void Teile(Welt w, string wer)
    {
        const float DT = 1 / 60f; var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(DT)); var m = w.Map; var uhr = new Stopwatch();
        var summe = new Dictionary<string, (double Summe, double Max, int Bild)>(); int bild = 0;
        void T(string name, Action a)
        {
            uhr.Restart(); a(); double ms = uhr.Elapsed.TotalMilliseconds;
            var v = summe.GetValueOrDefault(name); summe[name] = (v.Summe + ms, Math.Max(v.Max, ms), ms > v.Max ? bild : v.Bild);
        }
        var agenten = ((System.Collections.IDictionary)w.Get("_agents")).Values.Cast<object>().ToList();
        const int BILDER = 60 * 40;
        for (; bild < BILDER; bild++)
        {
            T("UpdateUnits", () => w.Call("UpdateUnits", gt)); T("UpdateUnitMotion", () => w.Call("UpdateUnitMotion", DT));
            T("Ausbildung, Bau, Grenzen", () => { w.Call("UpdatePopulationLimits"); w.Call("UpdateTraining", DT); w.Call("UpdateResearch", DT); w.Call("UpdateAges", DT); w.Call("UpdateConstruction", DT); w.Call("UpdateRepair", DT); });
            T("RegrowCrop/Grass", () => { m.RegrowCrop(DT); m.RegrowGrass(DT); });
            T("Tiere", () => { w.Call("UpdateSheepClaims"); m.UpdateSheep(DT); m.UpdateDeer(DT, m.Units); m.UpdateRabbits(DT); m.UpdateSpoilage(DT); });
            if (bild % 15 == 0) T("Nebel (alle 15 Bilder)", () => { m.UpdateFogOfWarForPlayer(0, m.Units); m.UpdateFogOfWarForPlayer(1, m.Units); });
            T("DrainOrders", () => w.Call("DrainOrders"));
            T("KI-Takt", () => { foreach (var a in agenten) a.GetType().GetMethod("Tick").Invoke(a, new object[] { DT }); });
            T("UpdateResources", () => w.Call("UpdateResources", gt));
        }
        foreach (var (name, v) in summe.OrderByDescending(e => e.Value.Summe))
            Console.WriteLine($"      {wer}: {name,-26} {v.Summe / BILDER,7:0.00} ms je Schritt, längster {v.Max,6:0} ms (Bild {v.Bild})");
    }

    static void Fuelle(Welt w, int owner, Building tc, int pop)
    {
        var m = w.Map; var spieler = owner == 0 ? w.P1 : w.P2; var mitte = new Vector2(tc.X + 2, tc.Y + 2);
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone }) spieler.Resources.Add(r, 60000);
        while (spieler.Ages.Current < Age.Imperial) { spieler.Ages.TryStart(spieler.Resources); spieler.Ages.Update(1000f); }

        // nach Abstand vom Stadtzentrum; jedes Gebäude lässt ringsum eine Kachel frei
        var felder = Enumerable.Range(0, m.Width).SelectMany(x => Enumerable.Range(0, m.Height).Select(y => (x, y)))
            .OrderBy(c => Vector2.Distance(new Vector2(c.x, c.y), mitte)).ToList();
        bool Frei(int x, int y, int g)
        {
            for (int dx = -1; dx <= g; dx++) for (int dy = -1; dy <= g; dy++)
                if (!m.IsWalkable(x + dx, y + dy) || m.GetTile(x + dx, y + dy)?.ResourceType != null || m.GetTile(x + dx, y + dy)?.Building != null) return false;
            return true;
        }
        void Baue(BuildingType typ, string name, int zahl, float ab)
        {
            int g = BuildingRules.SizeOf(typ);
            foreach (var (x, y) in felder)
            {
                if (zahl <= 0) return;
                if (Vector2.Distance(new Vector2(x, y), mitte) < ab || !Frei(x, y, g) || !m.SameLand(x, y, tc.X + 2, tc.Y + 4)) continue;
                m.AddBuilding(x, y, name, owner, g); zahl--;
            }
        }
        Baue(BuildingType.Barracks, "Kaserne", 2, 8); Baue(BuildingType.ArcheryRange, "Schießstand", 1, 8); Baue(BuildingType.Stable, "Stall", 1, 8);
        Baue(BuildingType.Market, "Markt", 1, 10); Baue(BuildingType.Blacksmith, "Schmiede", 1, 8); Baue(BuildingType.SiegeWorkshop, "Belagerungswerkstatt", 1, 10);
        Baue(BuildingType.Mill, "Mühle", 2, 7); Baue(BuildingType.LumberCamp, "Holzfällerlager", 2, 9); Baue(BuildingType.MiningCamp, "Bergbaulager", 1, 9);
        Baue(BuildingType.House, "Haus", pop / 5, 10);

        int da = m.Units.Count(u => u.OwnerId == owner), offen = pop - da, k = 0;
        var typen = Enumerable.Repeat(UnitType.Villager, Math.Max(0, pop / 2 - da)).ToList();
        for (int i = 0; typen.Count < offen; i++) typen.AddRange(HEER.Where(h => i % Math.Max(1, 60 / h.Anteil) == 0).Select(h => h.Typ).Take(offen - typen.Count));
        foreach (var (x, y) in felder.Where(c => Vector2.Distance(new Vector2(c.x, c.y), mitte) > 4))
        {
            if (k >= typen.Count) break;
            if ((x + y) % 2 != 0 || !m.IsWalkable(x, y) || m.GetTile(x, y)?.ResourceType != null || !m.SameLand(x, y, tc.X + 2, tc.Y + 4)) continue;
            var u = m.AddUnit(typen[k++], x, y, owner); spieler.AddUnit(u);
        }
    }
}
