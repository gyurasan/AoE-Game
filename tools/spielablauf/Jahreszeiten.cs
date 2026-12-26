using System.Reflection;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Data;
using AoE.Core.World;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

/// <summary>
/// Gruppe jahreszeit (JZ3, Nutzer 2026-12-13): „im winter können keine Felder Bestellt werden“;
/// Entscheidungen: Frost vernichtet die Ernte, Beeren tragen im Winter nicht, Ägypten nur
/// Farben. Die Abläufe: Bauern ernten im Herbst, bei Winterbeginn erfriert das Getreide (Meldung),
/// im Winter wächst nichts und keine Farm lässt sich anlegen (Taste, Setzen, KI-Weg), Beeren sind
/// keine Quelle; im Frühling wächst das Feld wieder; ein Spielstand aus dem Winter lädt ohne
/// zweiten Frost, ein Stand ohne Jahreslänge ohne Jahreszeiten; in Ägypten gilt nichts davon.
/// Die Spielzeit stellt die Gruppe selbst (Feld _gameSeconds, Methode UpdateSeasons) - die
/// übrigen Gruppen laufen ohne Jahreszeiten.
/// </summary>
static class Jahreszeiten
{
    const float JAHR = SeasonClock.STANDARD_YEAR_SECONDS;   // 20 min: Winter ab 960 s (4 min), Frühling ab 1200 s
    static readonly SeasonClock UHR = new(JAHR);
    static readonly double WINTER = UHR.StartOf(Season.Winter);                       // 960 s
    static readonly double WINTER_MITTE = WINTER + UHR.LengthOf(Season.Winter) / 2;   // 1080 s

    public static void Pruefen(int karte, List<string> verstoesse)
    {
        TileMap.TestNoFog = true;   // im erkundeten Startgebiet ist kaum Platz für 3×3-Felder
        try
        {
            WinterImGemaessigtenKlima(karte, MapStyle.Europa, verstoesse);
            FelderDasGanzeJahr(karte, verstoesse);
            if (karte == 1)
                WinterImGemaessigtenKlima(karte, MapStyle.Wiking, verstoesse);
            WuesteOhneWinter(karte, verstoesse);
            Spielstand(karte, verstoesse);
            SchneeBremst(karte, verstoesse);
            SeenUndWetter(karte, verstoesse);
            KiImWinter(karte, verstoesse);
            EisTraegt(karte, MapStyle.Europa, verstoesse);
            if (karte == 1)
                EisTraegt(karte, MapStyle.Egypten, verstoesse);
            if (karte == 1)
                Einstellung(verstoesse);
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }

    /// <summary>
    /// JZ2: Die Einstellung „Jahreszeiten“ (aus, 12, 20, 40 min) kommt im Spielbildschirm an
    /// (ApplyGameSettings → _seasonYearMinutes, daraus startet ein neues Spiel seine Jahresuhr);
    /// ohne gespeicherte Einstellung gilt der Standard von 20 min.
    /// </summary>
    static void Einstellung(List<string> verstoesse)
    {
        const string wer = "Jahreszeit Einstellung";
        var w = new Welt();
        int standard = (int)w.Get("_seasonYearMinutes");
        if (SeasonClock.FromMinutes(standard).YearSeconds != JAHR)
            verstoesse.Add($"{wer}: ohne Einstellung {standard} min je Jahr statt {JAHR / 60f}");
        foreach (int minuten in AgeOfEvolutions.Core.Settings.GameplayOptions.SeasonYearMinutes)
        {
            w.Call("ApplyGameSettings", new AgeOfEvolutions.Core.Settings.AgeOfEvolutionsSettings { SeasonYearMinutes = minuten });
            int gilt = (int)w.Get("_seasonYearMinutes");
            var uhr = SeasonClock.FromMinutes(gilt);
            if (gilt != minuten || uhr.Enabled != minuten > 0 || uhr.YearSeconds != minuten * 60f)
                verstoesse.Add($"{wer}: eingestellt {minuten} min, im Spiel {gilt} min (Jahr {uhr.YearSeconds} s, an {uhr.Enabled})");
        }
    }

    /// <summary>
    /// Nutzer 2026-12-13: „stelle … sicher das nur im Winter das Feld nicht bestellt werden kann.
    /// In allen anderen Jahreszeiten schon“. Über zwei Jahre, je Jahreszeit 0,5 s nach Beginn, in
    /// der Mitte und 0,5 s vor Ende: die Farm-Taste schaltet den Setzmodus ein und
    /// PlaceBuildingFor (auch der Weg der KI) legt eine Farm mit vollem Getreide an - nur im
    /// Winter beides nicht.
    /// </summary>
    static void FelderDasGanzeJahr(int karte, List<string> verstoesse)
    {
        var w = NeueWelt(MapStyle.Europa);
        var bauer = Untaetige(w, 1);
        w.P1.Resources.Add(Resource.Wood, 5000);
        for (int jahr = 0; jahr < 2; jahr++)
            for (int q = 0; q < 4; q++)
                foreach (double rein in new[] { 0.5, UHR.LengthOf((Season)q) / 2.0, UHR.LengthOf((Season)q) - 0.5 })
                {
                    double t = jahr * JAHR + UHR.StartOf((Season)q) + rein;
                    Zeit(w, t);
                    var zeit = w.Map.Season;
                    bool winter = zeit == Season.Winter;
                    string wer = $"Karte {karte}, Felder {SeasonRules.Name(zeit)} bei {t:0.#} s";
                    if (zeit != (Season)q)
                        verstoesse.Add($"{wer}: erwartet {SeasonRules.Name((Season)q)}");

                    w.Waehle(bauer);
                    w.Set("placing", null);
                    w.Set("hudMessage", null);
                    w.Call("TogglePlacing", BuildingType.Farm);
                    bool setzt = w.Get("placing") is BuildingType.Farm;
                    if (setzt == winter)
                        verstoesse.Add($"{wer}: die Farm-Taste {(setzt ? "schaltet" : "schaltet nicht")} den Setzmodus ein ('{Meldung(w)}')");
                    w.Set("placing", null);

                    var platz = w.Bauplatz(BuildingType.Farm, bauer[0], 6);
                    int holz = w.P1.Resources[Resource.Wood];
                    bool angelegt = (bool)w.Call("PlaceBuildingFor", 0, BuildingType.Farm, platz, new List<Unit>());
                    if (angelegt == winter)
                        verstoesse.Add($"{wer}: PlaceBuildingFor {(angelegt ? "legt eine Farm an" : "legt keine Farm an")}");
                    if (!angelegt && w.P1.Resources[Resource.Wood] != holz)
                        verstoesse.Add($"{wer}: die abgelehnte Farm kostete {holz - w.P1.Resources[Resource.Wood]} Holz");
                    if (angelegt && Getreide(w, platz) != 9 * TileMap.FARM_FOOD)
                        verstoesse.Add($"{wer}: die neue Farm trägt {Getreide(w, platz)} statt {9 * TileMap.FARM_FOOD}");
                }
    }

    /// <summary>Stellt die Spielzeit und rückt die Jahreszeit vor, wie Update() es tut.</summary>
    static void Zeit(Welt w, double sekunden)
    {
        w.Set("_gameSeconds", sekunden);
        w.Call("UpdateSeasons");
    }

    static Welt NeueWelt(MapStyle land)
    {
        var w = land == MapStyle.Europa ? new Welt() : new Welt(MapSize.Standard, 1f, land);
        w.Map.StartSeasons(new SeasonClock(JAHR), 0);
        return w;
    }

    static List<Unit> Untaetige(Welt w, int anzahl)
    {
        var dorf = w.Dorfbewohner().ToList();
        foreach (var d in dorf)
        {
            d.Job = null;
            d.BuildSite = null;
            d.Path.Clear();
            d.State = UnitState.Idle;
        }
        while (dorf.Count < anzahl)
        {
            var c = w.FreieKachel(dorf[0], 3);
            var u = w.Map.AddUnit(UnitType.Villager, (int)c.X, (int)c.Y, 0);
            w.P1.AddUnit(u);
            dorf.Add(u);
        }
        return dorf.Take(anzahl).ToList();
    }

    /// <summary>
    /// JZ6: das erfrorene Getreide steht nach dem Frost noch kurz da - erst wie es war, nach
    /// FROST_BROWN_SECONDS grau-braun, ab FROST_FADE_FROM schwindend, nach FROST_WITHER_SECONDS
    /// weg (FrostWither, nur Aussehen). Stellt nur _gameSeconds, ohne UpdateSeasons, und setzt die
    /// Zeit danach zurück - der weitere Ablauf bleibt unberührt.
    /// </summary>
    static void ErfrorenesGetreide(Welt w, string wer, Vector2 feld, double frost, List<string> verstoesse)
    {
        float Konst(string name) => Convert.ToSingle(SpielTyp.Beide
            .GetField(name, BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static)?.GetValue(null)
            ?? throw new InvalidOperationException($"RTSGameplayScreen.{name} nicht gefunden - umbenannt?"));
        float dauer = Konst("FROST_WITHER_SECONDS"), braun = Konst("FROST_BROWN_SECONDS"), ab = Konst("FROST_FADE_FROM");
        double vorher = (double)w.Get("_gameSeconds");
        (float Growth, Color Tint)? Welk(int x, int y, double t)
        {
            w.Set("_gameSeconds", t);
            return w.Call("FrostWither", x, y) as (float, Color)?;
        }
        try
        {
            // eine Kachel des Felds, die vor dem Frost Getreide trug
            var kachel = Enumerable.Range(0, 9).Select(i => ((int)feld.X + i % 3, (int)feld.Y + i / 3))
                .FirstOrDefault(k => Welk(k.Item1, k.Item2, frost) is { Growth: > 0f });
            var (x, y) = kachel;
            if (Welk(x, y, frost) is not { } frisch)
            {
                verstoesse.Add($"{wer}: nach dem Frost steht auf keiner Kachel des Felds erfrorenes Getreide");
                return;
            }
            if (frisch.Tint != Color.White)
                verstoesse.Add($"{wer}: das erfrorene Getreide ist im Augenblick des Frosts schon verfärbt ({frisch.Tint})");
            var grau = Welk(x, y, frost + braun + 0.01);
            if (grau is not { } g || g.Tint == Color.White || Math.Abs(g.Growth - frisch.Growth) > 1e-4f)
                verstoesse.Add($"{wer}: nach {braun} s ist das erfrorene Getreide nicht grau-braun bei gleicher Dichte ({grau})");
            var mitte = Welk(x, y, frost + (ab + dauer) / 2);
            if (mitte is not { } m || m.Growth <= 0f || m.Growth >= frisch.Growth)
                verstoesse.Add($"{wer}: zwischen {ab} und {dauer} s schwindet das erfrorene Getreide nicht ({mitte})");
            if (Welk(x, y, frost + dauer + 0.01) is { } spaet)
                verstoesse.Add($"{wer}: nach {dauer} s steht noch erfrorenes Getreide ({spaet})");
            if (Welk(0, 0, frost + 0.5) is { } fremd && w.Map.GetTile(0, 0) is { Farm: false })
                verstoesse.Add($"{wer}: auf einer Kachel ohne Feld steht erfrorenes Getreide ({fremd})");
        }
        finally
        {
            w.Set("_gameSeconds", vorher);
        }
    }

    static IEnumerable<Tile> Feld(Welt w, Vector2 feld)
    {
        for (int x = (int)feld.X; x < (int)feld.X + 3; x++)
            for (int y = (int)feld.Y; y < (int)feld.Y + 3; y++)
                yield return w.Map.GetTile(x, y);
    }

    static int Getreide(Welt w, Vector2 feld) => Feld(w, feld).Sum(t => t.ResourceType == Resource.Food ? t.ResourceAmount : 0);

    static Tile Beerenbusch(Welt w)
    {
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
                if (w.Map.GetTile(x, y) is { Food: FoodSource.Berries, ResourceAmount: > 0 } t)
                    return t;
        return null;
    }

    static string Meldung(Welt w) => w.Get("hudMessage") as string ?? "";

    static void WinterImGemaessigtenKlima(int karte, MapStyle land, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Jahreszeit {MapStyles.Name(land)}";
        var w = NeueWelt(land);
        var gw = (TileMapGatherWorld)w.Get("gatherWorld");
        if (w.Map.Season != Season.Spring)
            verstoesse.Add($"{wer}: ein neues Spiel beginnt im {SeasonRules.Name(w.Map.Season)} statt im Frühling");

        // 1. Herbst: Farm anlegen, drei Bauern ernten
        Zeit(w, 850);
        if (w.Map.Season != Season.Autumn)
            verstoesse.Add($"{wer}: bei 850 s ist {SeasonRules.Name(w.Map.Season)} statt Herbst");
        var bauern = Untaetige(w, 3);
        var feld = w.Bauplatz(BuildingType.Farm, bauern[0], 5);
        if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Farm, feld, bauern))
        {
            verstoesse.Add($"{wer}: im Herbst lässt sich keine Farm anlegen");
            return;
        }
        int voll = Getreide(w, feld);
        if (voll != 9 * TileMap.FARM_FOOD)
            verstoesse.Add($"{wer}: die Farm im Herbst trägt {voll} Nahrung statt {9 * TileMap.FARM_FOOD}");
        w.LaufeBis(() => false, 20);
        if (Getreide(w, feld) >= voll)
            verstoesse.Add($"{wer}: die Bauern haben im Herbst in 20 s nichts geerntet");

        // 2. Winterbeginn: Frost
        var beere = Beerenbusch(w);
        int beerenVorrat = beere?.ResourceAmount ?? 0;
        w.Set("hudMessage", null);
        Zeit(w, WINTER + 0.5);
        if (w.Map.Season != Season.Winter || !w.Map.IsHardWinter)
            verstoesse.Add($"{wer}: bei {WINTER + 0.5} s ist {SeasonRules.Name(w.Map.Season)}, harter Winter {w.Map.IsHardWinter}");
        if (Getreide(w, feld) != 0)
            verstoesse.Add($"{wer}: nach dem Frost trägt das Feld noch {Getreide(w, feld)} Nahrung");
        if (Feld(w, feld).Any(t => !t.Farm || t.FarmRegrow < TileMap.FARM_REGROW_SECONDS - 0.01f))
            verstoesse.Add($"{wer}: nach dem Frost ist nicht jede Kachel ein Feld mit vollem Countdown");
        if (!Meldung(w).Contains("Frost"))
            verstoesse.Add($"{wer}: keine Frost-Meldung in der Leiste ('{Meldung(w)}')");
        // ein zweiter Takt im Winter bringt keinen zweiten Frost
        w.Set("hudMessage", null);
        Zeit(w, WINTER + 1);
        if (w.Map.Season != Season.Winter)
            verstoesse.Add($"{wer}: bei {WINTER + 1} s ist {SeasonRules.Name(w.Map.Season)} statt Winter");
        if (Meldung(w).Contains("Frost"))
            verstoesse.Add($"{wer}: der Frost kommt im selben Winter ein zweites Mal");
        ErfrorenesGetreide(w, wer, feld, WINTER + 0.5, verstoesse);

        // 3. Im Winter wächst nichts nach, und die Bauern bleiben nicht am leeren Feld stehen
        w.LaufeBis(() => false, TileMap.FARM_REGROW_SECONDS + 20);
        if (Getreide(w, feld) != 0)
            verstoesse.Add($"{wer}: im Winter ist auf dem Feld wieder Getreide gewachsen ({Getreide(w, feld)})");
        var amFeld = bauern.Where(u => u.Job is { } j && j.Phase is GatherPhase.Gathering or GatherPhase.ToSource
                                       && w.Map.GetTile(j.Source.X, j.Source.Y) is { Farm: true }).ToList();
        if (amFeld.Count > 0)
            verstoesse.Add($"{wer}: {amFeld.Count} Bauern arbeiten im Winter noch am leeren Feld");

        // 4. Keine neue Farm im Winter: Taste, Setzen, KI-Weg
        w.Waehle(bauern);
        w.Set("hudMessage", null);
        w.Call("TogglePlacing", BuildingType.Farm);
        if (w.Get("placing") != null)
            verstoesse.Add($"{wer}: im Winter schaltet die Farm-Taste den Setzmodus ein");
        if (!Meldung(w).Contains("Im Winter wird nicht gesät") || !Meldung(w).Contains("Frühling in"))
            verstoesse.Add($"{wer}: die Farm-Taste im Winter meldet '{Meldung(w)}'");
        var feld2 = w.Bauplatz(BuildingType.Farm, bauern[0], 8);
        int holz = w.P1.Resources[Resource.Wood];
        if ((bool)w.Call("PlaceBuildingFor", 0, BuildingType.Farm, feld2, bauern))
            verstoesse.Add($"{wer}: PlaceBuildingFor legt im Winter eine Farm an");
        if (w.P1.Resources[Resource.Wood] != holz)
            verstoesse.Add($"{wer}: die abgelehnte Winterfarm hat {holz - w.P1.Resources[Resource.Wood]} Holz gekostet");
        w.Set("placing", (BuildingType?)BuildingType.Farm);   // Setzmodus noch aus dem Herbst
        w.Set("hudMessage", null);
        w.Call("PlaceBuilding", BuildingType.Farm, feld2);
        if (w.Map.GetTile((int)feld2.X, (int)feld2.Y) is { Farm: true })
            verstoesse.Add($"{wer}: ein Setzmodus aus dem Herbst legt im Winter eine Farm an");
        if (!Meldung(w).Contains("Im Winter wird nicht gesät"))
            verstoesse.Add($"{wer}: Setzen im Winter meldet '{Meldung(w)}'");

        // 5. Beeren tragen im Winter nicht, der Vorrat bleibt
        if (beere != null)
        {
            var p = new AoE.Core.Entities.Position(beere.X, beere.Y);
            if (gw.AmountAt(p, Resource.Food) != 0)
                verstoesse.Add($"{wer}: der Beerenbusch ({beere.X},{beere.Y}) trägt im Winter {gw.AmountAt(p, Resource.Food)}");
            if (gw.Harvest(p, Resource.Food, 5) != 0)
                verstoesse.Add($"{wer}: am Beerenbusch lässt sich im Winter ernten");
            if (gw.FindNearestSource(p, Resource.Food, 2) is { } q && w.Map.GetTile(q.X, q.Y) is { Food: FoodSource.Berries })
                verstoesse.Add($"{wer}: die Quellensuche findet im Winter den Beerenbusch ({q.X},{q.Y})");
            if (beere.ResourceAmount != beerenVorrat)
                verstoesse.Add($"{wer}: der Beerenvorrat änderte sich im Winter ({beerenVorrat} → {beere.ResourceAmount})");
        }
        else
            verstoesse.Add($"{wer}: kein Beerenbusch auf der Karte");

        // 6. Frühling: Beeren tragen, das Feld wächst in 30 s nach (Nutzer 2026-12-25), Farmen gehen
        const float FELD_VOLL = 31f;
        Zeit(w, 1200.5);
        if (w.Map.Season != Season.Spring || w.Map.IsHardWinter)
            verstoesse.Add($"{wer}: bei 1200,5 s ist {SeasonRules.Name(w.Map.Season)}");
        if (beere != null && gw.AmountAt(new AoE.Core.Entities.Position(beere.X, beere.Y), Resource.Food) != beerenVorrat)
            verstoesse.Add($"{wer}: im Frühling trägt der Beerenbusch nicht wieder");
        foreach (var b in bauern) { b.Job = null; b.Path.Clear(); b.State = UnitState.Idle; }
        w.LaufeBis(() => false, FELD_VOLL);
        if (Getreide(w, feld) != 9 * TileMap.FARM_FOOD)
            verstoesse.Add($"{wer}: {FELD_VOLL} s nach Frühlingsbeginn trägt das Feld {Getreide(w, feld)} statt {9 * TileMap.FARM_FOOD}");
        // frischer Platz: auf dem aus dem Winter können inzwischen Dorfbewohner stehen
        var feld3 = w.Bauplatz(BuildingType.Farm, bauern[0], 8);
        if (!(bool)w.Call("CanPlace", 0, BuildingType.Farm, feld3))
            verstoesse.Add($"{wer}: kein freier Platz für die Frühlingsfarm gefunden");
        else if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Farm, feld3, new List<Unit>()))
            verstoesse.Add($"{wer}: im Frühling lässt sich keine Farm anlegen");
    }

    static void WuesteOhneWinter(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Jahreszeit Ägypten";
        var w = NeueWelt(MapStyle.Egypten);
        var bauern = Untaetige(w, 1);
        var feld = w.Bauplatz(BuildingType.Farm, bauern[0], 5);
        Zeit(w, 850);
        w.Call("PlaceBuildingFor", 0, BuildingType.Farm, feld, new List<Unit>());
        w.Set("hudMessage", null);
        Zeit(w, WINTER + 40);
        if (w.Map.Season != Season.Winter)
            verstoesse.Add($"{wer}: die Jahresuhr läuft in Ägypten nicht ({SeasonRules.Name(w.Map.Season)} bei {WINTER + 40} s)");
        if (w.Map.IsHardWinter || !w.Map.CanSow || !w.Map.BerriesBear || w.Map.SnowCover != 0f)
            verstoesse.Add($"{wer}: Winterregeln in der Wüste (hart {w.Map.IsHardWinter}, säen {w.Map.CanSow}, Beeren {w.Map.BerriesBear}, Schnee {w.Map.SnowCover})");
        if (Getreide(w, feld) != 9 * TileMap.FARM_FOOD || Meldung(w).Contains("Frost"))
            verstoesse.Add($"{wer}: in der Wüste erfriert die Ernte ({Getreide(w, feld)} übrig, Leiste '{Meldung(w)}')");
        var feld2 = w.Bauplatz(BuildingType.Farm, bauern[0], 9);
        if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Farm, feld2, new List<Unit>()))
            verstoesse.Add($"{wer}: im ägyptischen Winter lässt sich keine Farm anlegen");
    }

    /// <summary>
    /// JZ4: Ein Dorfbewohner läuft dieselbe Wiesenreihe im Sommer, im tiefen Schnee und im Schnee
    /// auf einem Trampelpfad. Im Schnee braucht er rund 1/0,85 so lange (Anfahren und Abbremsen
    /// dauern gleich lang, darum etwas weniger), auf dem Pfad so lange wie im Sommer.
    /// </summary>
    static void SchneeBremst(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Jahreszeit Schnee";
        var w = NeueWelt(MapStyle.Europa);
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        const int LAENGE = 12;
        bool frei(int x, int y) => w.Map.GetTile(x, y) is { Type: TileType.Grassland, Wear: <= 0f, ResourceType: null, Food: FoodSource.None } t
                                   && string.IsNullOrEmpty(t.Building) && w.Map.IsWalkable(x, y);
        int sx = -1, sy = -1;
        for (int y = 2; sy < 0 && y < w.Map.Height - 2; y++)
            for (int x = 2; x + LAENGE < w.Map.Width - 2; x++)
                if (Enumerable.Range(x, LAENGE).All(xx => frei(xx, y)))
                {
                    sx = x; sy = y;
                    break;
                }
        if (sx < 0)
        {
            verstoesse.Add($"{wer}: keine freie Wiesenreihe aus {LAENGE} Kacheln");
            return;
        }
        var maske = new char[w.Map.Width * w.Map.Height];
        for (int x = sx; x < sx + LAENGE; x++)
            maske[sy * w.Map.Width + x] = '1';
        w.Map.RestoreExplored(0, new string(maske));
        // Kein Wild auf der Karte: läuft ein Wildschwein ans Ziel, wird aus dem Klick eine Jagd
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
                if (w.Map.GetTile(x, y) is { Animal: not null } wild)
                {
                    wild.Animal = null;
                    wild.Food = FoodSource.None;
                    wild.ResourceType = null;
                    wild.ResourceAmount = 0;
                }
        w.Map.RebuildWildAnimals();
        var laeufer = Untaetige(w, 1)[0];
        var ziel = w.Map.GridToWorld(new Vector2(sx + LAENGE - 1, sy));
        float Lauf()
        {
            laeufer.Path.Clear();
            laeufer.State = UnitState.Idle;
            laeufer.Position = w.Map.GridToWorld(new Vector2(sx, sy));
            w.Waehle(new List<Unit> { laeufer });
            w.LaufeBis(() => false, 0.2f);
            w.Linksklick(ziel);
            return w.LaufeBis(() => Vector2.Distance(laeufer.Position, ziel) <= 0.75f * w.Map.TileSize, 60f);
        }

        Zeit(w, 400);   // Sommer
        float sommer = Lauf();
        Zeit(w, WINTER_MITTE);  // Winter, der Schnee liegt
        if (w.Map.SnowCover < 0.999f)
            verstoesse.Add($"{wer}: bei {WINTER_MITTE} s liegt Schnee {w.Map.SnowCover:0.00} statt 1");
        float winter = Lauf();
        for (int x = sx; x < sx + LAENGE; x++)
            w.Map.GetTile(x, sy).Wear = 1f;   // ausgetretener Pfad
        float pfad = Lauf();
        float verhaeltnis = winter / sommer;
        // Der Läufer nimmt nicht jedes Mal exakt dieselbe Bahn: die Zeiten schwanken um bis zu 3 %.
        // Ohne Bremse wäre das Verhältnis um 1, mit Bremse auch auf dem Pfad dort um 1,18.
        if (verhaeltnis < 1.10f || verhaeltnis > 1.24f)
            verstoesse.Add($"{wer}: im Schnee {winter:0.00} s, im Sommer {sommer:0.00} s - Verhältnis {verhaeltnis:0.000}, erwartet um 1/0,85");
        if (MathF.Abs(pfad / sommer - 1f) > 0.05f)
            verstoesse.Add($"{wer}: auf dem Trampelpfad im Schnee {pfad:0.00} s statt wie im Sommer {sommer:0.00} s");
    }

    static void Spielstand(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Jahreszeit Spielstand";
        var w = NeueWelt(MapStyle.Europa);
        var bauern = Untaetige(w, 1);
        var feld = w.Bauplatz(BuildingType.Farm, bauern[0], 5);
        Zeit(w, 850);
        w.Call("PlaceBuildingFor", 0, BuildingType.Farm, feld, new List<Unit>());
        Zeit(w, 1000);   // Winter, Frost ist gefallen

        // Spielstand mitten im Winter: Jahreslänge, Spielzeit, leeres Feld; laden ohne zweiten Frost
        var stand = (SaveGame)w.Call("CaptureSave");
        if (stand.YearSeconds != JAHR)
            verstoesse.Add($"{wer}: der Spielstand trägt die Jahreslänge {stand.YearSeconds} statt {JAHR}");
        var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(stand)));
        if (geladen.Map.Seasons.YearSeconds != JAHR || geladen.Map.Season != Season.Winter)
            verstoesse.Add($"{wer}: geladen ist Jahreslänge {geladen.Map.Seasons.YearSeconds}, {SeasonRules.Name(geladen.Map.Season)} statt Winter");
        geladen.Set("hudMessage", null);
        Zeit(geladen, 1001);
        if (Meldung(geladen).Contains("Frost"))
            verstoesse.Add($"{wer}: nach dem Laden im Winter kommt der Frost ein zweites Mal");
        if (Getreide(geladen, feld) != 0 || Feld(geladen, feld).Any(t => !t.Farm))
            verstoesse.Add($"{wer}: das erfrorene Feld kommt geladen anders zurück ({Getreide(geladen, feld)} Nahrung)");
        geladen.LaufeBis(() => false, TileMap.FARM_REGROW_SECONDS + 5);
        if (Getreide(geladen, feld) != 0)
            verstoesse.Add($"{wer}: geladen wächst das Feld im Winter nach");

        // Ein Stand ohne Jahreslänge (ältere Fassung) läuft ohne Jahreszeiten
        stand.YearSeconds = 0;
        var alt = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(stand)));
        Zeit(alt, 1000);
        if (alt.Map.Seasons.Enabled || alt.Map.Season != Season.Summer || alt.Map.IsHardWinter)
            verstoesse.Add($"{wer}: ein Stand ohne Jahreslänge hat Jahreszeiten ({SeasonRules.Name(alt.Map.Season)})");
    }

    /// <summary>
    /// Bugliste 2026-12-25-2: (1) Taut das Eis, holt die KI ihre Leute ans Festland - auch wer schon auf einem
    /// Inselchen im See steht, und nie dorthin. (2) Sie baut kein Haus in die einzige Lücke vor freien Kacheln.
    /// </summary>
    static void KiImWinter(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, KI im Winter";
        var w = NeueWelt(MapStyle.Europa);
        var m = w.Map;
        var tc = m.Buildings.First(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.TownCenter);
        int sx = m.Width / 2, sy = m.Height / 2;
        void Boden(int x, int y, bool wasser)
        {
            var t = m.GetTile(x, y);
            t.Type = wasser ? TileType.Water : TileType.Grassland;
            t.Walkable = !wasser;
            t.ResourceType = null;
            t.ResourceAmount = 0;
            t.Food = FoodSource.None;
            t.Building = null;
            t.Farm = false;
            t.Buildable = !wasser;
        }
        // Schneise vom Stadtzentrum bis zum See, der See 7 × 7 mit einer Kachel Land in der Mitte
        int tx = tc.X + tc.Width / 2, ty = tc.Y + tc.Height;
        for (int x = Math.Min(tx, sx) - 1; x <= Math.Max(tx, sx) + 1; x++)
            for (int d = 0; d < 2; d++) Boden(x, ty + d, false);
        for (int y = Math.Min(ty, sy); y <= Math.Max(ty, sy) + 1; y++)
            for (int d = 0; d < 2; d++) Boden(sx + 6 + d, y, false);
        for (int x = Math.Min(tx, sx + 6); x <= Math.Max(tx, sx + 7); x++)
            for (int d = 0; d < 2; d++) Boden(x, ty + d, false);
        for (int x = sx - 7; x <= sx + 7; x++)
            for (int y = sy - 7; y <= sy + 7; y++)
                Boden(x, y, Math.Max(Math.Abs(x - sx), Math.Abs(y - sy)) is >= 1 and <= 3);
        m.InvalidateNavigation();
        foreach (var u in m.Units.Where(u => Math.Abs(u.Position.X / m.TileSize - sx) <= 8 && Math.Abs(u.Position.Y / m.TileSize - sy) <= 8).ToList())
            u.Position = m.GridToWorld(new Vector2(tx, ty));
        Zeit(w, WINTER_MITTE);
        Unit Setze(int x, int y)
        {
            var u = m.AddUnit(UnitType.Villager, x, y, 1);
            w.P2.AddUnit(u);
            return u;
        }
        var insel = Setze(sx, sy);
        var eis = Setze(sx + 1, sy);
        Zeit(w, UHR.StartOf(Season.Spring) + UHR.YearSeconds + 0.5);
        var bruecke = new AgeOfEvolutions.Core.AI.AiBridge(SpielTyp.SimVon(w.Screen)) { Owner = 1 };
        var ziele = bruecke.OnThawingIce;
        foreach (var (u, wo) in new[] { (insel, "auf dem Inselchen"), (eis, "auf dem Eis daneben") })
        {
            var ziel = ziele.Where(z => z.UnitId == u.NetId).ToList();
            if (ziel.Count != 1 || Math.Max(Math.Abs(ziel[0].X - sx), Math.Abs(ziel[0].Y - sy)) != 4)
                verstoesse.Add($"{wer}: der Dorfbewohner {wo} soll ans Ufer, 4 Kacheln neben der Seemitte ({sx},{sy}), Ziel {string.Join(" ", ziel)}");
        }

        // Ein Hof von 4 × 4 Kacheln mit einer zwei Kacheln breiten Lücke unten
        for (int x = sx - 7; x <= sx + 7; x++)
            for (int y = sy - 7; y <= sy + 7; y++)
            {
                Boden(x, y, false);
                bool rand = x >= sx - 3 && x <= sx + 2 && y >= sy - 5 && y <= sy
                            && (x == sx - 3 || x == sx + 2 || y == sy - 5 || y == sy);
                if (rand && !(y == sy && (x == sx - 1 || x == sx)))
                    m.GetTile(x, y).Walkable = false;
            }
        m.InvalidateNavigation();
        foreach (var u in new[] { insel, eis }) u.Position = m.GridToWorld(new Vector2(tx, ty));
        m.Relics.Clear();   // auf einer Reliquie darf kein Haus stehen
        bool luecke = bruecke.CanPlace(BuildingType.House, sx - 1, sy, 2), davor = bruecke.CanPlace(BuildingType.House, sx - 1, sy + 3, 2);
        if (luecke)
            verstoesse.Add($"{wer}: die KI darf ein Haus in die einzige Lücke des Hofs bauen");
        if (!davor)
            verstoesse.Add($"{wer}: die KI darf vor dem Hof kein Haus bauen, obwohl der Weg frei bleibt");
    }

    /// <summary>
    /// Eis, das trägt (Nutzer 2026-12-13: „wenn der See gefroren ist können die Dorfbewohner darüber
    /// laufen … Bleibt er dort wenns taut stirbt er einfach“): ein See 5 × 5 mitten auf der Karte.
    /// Im Sommer und zu Winterbeginn ist er Wasser - der Weg geht außen herum, Schiffe fahren; trägt
    /// das Eis, geht der Weg gerade hinüber und Schiffe stecken fest. Bei Frühlingsbeginn warnt die
    /// Leiste, wer auf dem Eis steht; bricht es, ertrinken alle Landeinheiten darauf (beide Seiten),
    /// die am Ufer nicht, und der See ist wieder Wasser. Ein Spielstand aus dem Winter lädt mit
    /// tragendem Eis, ohne dass jemand einbricht. In Ägypten friert nichts.
    /// </summary>
    static void EisTraegt(int karte, MapStyle land, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, {land}, Eis";
        var w = NeueWelt(land);
        var m = w.Map;
        int sx = m.Width / 2, sy = m.Height / 2;
        for (int x = sx - 5; x <= sx + 5; x++)
            for (int y = sy - 5; y <= sy + 5; y++)
            {
                var t = m.GetTile(x, y);
                bool wasser = Math.Abs(x - sx) <= 2 && Math.Abs(y - sy) <= 2;
                t.Type = wasser ? TileType.Water : TileType.Grassland;
                t.Walkable = !wasser;
                t.ResourceType = null;
                t.ResourceAmount = 0;
                t.Food = FoodSource.None;
                t.Building = null;
            }
        m.InvalidateNavigation();
        foreach (var u in w.Map.Units.Where(u => Math.Abs(u.Position.X / m.TileSize - sx) <= 6 && Math.Abs(u.Position.Y / m.TileSize - sy) <= 6).ToList())
            u.Position = m.GridToWorld(new Vector2(sx - 8, sy - 8));
        var west = m.GridToWorld(new Vector2(sx - 4, sy));
        var ost = m.GridToWorld(new Vector2(sx + 4, sy));
        bool Gerade(List<Vector2> weg) => weg.Count == 8 && weg.All(p => (int)(p.Y / m.TileSize) == sy);
        double fruehling = UHR.StartOf(Season.Spring) + UHR.YearSeconds;   // der Frühling nach dem ersten Winter
        double bricht = fruehling;
        while (UHR.IceCover(bricht) >= TileMap.ICE_HOLDS && bricht < fruehling + 300) bricht += 0.25;
        double traegt = WINTER;
        while (UHR.IceCover(traegt) < TileMap.ICE_HOLDS && traegt < WINTER + 300) traegt += 0.25;

        Zeit(w, 400);   // Sommer
        if (m.IsWalkable(sx, sy) || !m.IsNavigable(sx, sy) || Gerade(m.FindPath(west, ost)))
            verstoesse.Add($"{wer}: im Sommer ist der See begehbar ({m.IsWalkable(sx, sy)}) oder nicht befahrbar ({!m.IsNavigable(sx, sy)})");
        Zeit(w, WINTER + 1);
        if (m.IsWalkable(sx, sy))
            verstoesse.Add($"{wer}: gleich nach Winterbeginn trägt das Eis schon");
        Zeit(w, WINTER_MITTE);
        if (land == MapStyle.Egypten)
        {
            if (m.IsWalkable(sx, sy) || m.LakeIceHolds)
                verstoesse.Add($"{wer}: in der Wüste friert der See zu");
            return;
        }
        if (traegt > WINTER + 60 || bricht > fruehling + 60)
            verstoesse.Add($"{wer}: das Eis trägt erst {traegt - WINTER:0} s nach Winterbeginn oder bricht {bricht - fruehling:0} s nach Frühlingsbeginn");
        var weg = m.FindPath(west, ost);
        if (!m.IsWalkable(sx, sy) || !Gerade(weg))
            verstoesse.Add($"{wer}: mitten im Winter trägt das Eis nicht - begehbar {m.IsWalkable(sx, sy)}, Weg {weg.Count} Schritte");
        if (m.IsNavigable(sx, sy))
            verstoesse.Add($"{wer}: ein Schiff fährt über das Eis");

        // auf dem Eis: ein eigener Dorfbewohner und ein fremder; am Ufer einer
        Unit Setze(int x, int y, int besitzer)
        {
            var u = m.AddUnit(UnitType.Villager, x, y, besitzer);
            (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
            return u;
        }
        var eigen = Setze(sx, sy, 0);
        var fremd = Setze(sx + 1, sy - 1, 1);
        var ufer = Setze(sx - 3, sy, 0);

        // Spielstand mitten im Winter: das Eis trägt geladen, niemand bricht ein
        var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize((SaveGame)w.Call("CaptureSave"))));
        Zeit(geladen, WINTER_MITTE + 1);
        if (!geladen.Map.IsWalkable(sx, sy) || !geladen.Map.LakeIceHolds
            || geladen.Map.Units.Count(u => (int)(u.Position.X / m.TileSize) == sx && (int)(u.Position.Y / m.TileSize) == sy) != 1)
            verstoesse.Add($"{wer}: geladen im Winter trägt das Eis nicht oder der Dorfbewohner darauf fehlt");

        w.Set("hudMessage", null);
        Zeit(w, fruehling - 1);
        Zeit(w, fruehling + 0.5);
        string tauWarnung = (string)SpielTyp.Beide.GetField("ICE_THAW_MESSAGE", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        if (Meldung(w) != tauWarnung)
            verstoesse.Add($"{wer}: bei Frühlingsbeginn warnt die Leiste nicht vor dem tauenden Eis („{Meldung(w)}“)");
        if (eigen.State == UnitState.Dead || !m.IsWalkable(sx, sy))
            verstoesse.Add($"{wer}: das Eis bricht schon bei Frühlingsbeginn statt {bricht - fruehling:0} s danach");
        // Bugliste 2026-12-23: die KI kennt das tauende Eis - ihre Brücke nennt den Fremden und eine Kachel am Ufer
        var bruecke = new AgeOfEvolutions.Core.AI.AiBridge(SpielTyp.SimVon(w.Screen)) { Owner = 1 };
        var gefahr = bruecke.OnThawingIce;
        if (!bruecke.IceThaws || gefahr.Count != 1 || m.IsFreezingLake(gefahr[0].X, gefahr[0].Y) || !m.IsWalkable(gefahr[0].X, gefahr[0].Y)
            || Math.Abs(gefahr[0].X - sx) > 4 || Math.Abs(gefahr[0].Y - sy) > 4)
            verstoesse.Add($"{wer}: die Brücke der KI meldet das tauende Eis falsch ({bruecke.IceThaws}, {string.Join(" ", gefahr)})");
        Zeit(w, bricht - 0.5);
        if (eigen.State == UnitState.Dead)
            verstoesse.Add($"{wer}: der Dorfbewohner ertrinkt vor dem Bruch des Eises");
        Zeit(w, bricht + 0.5);
        if (eigen.State != UnitState.Dead || w.Map.Units.Contains(eigen) || w.P1.Units.Contains(eigen))
            verstoesse.Add($"{wer}: der eigene Dorfbewohner auf dem See ertrinkt nicht, als das Eis bricht");
        if (fremd.State != UnitState.Dead || w.Map.Units.Contains(fremd))
            verstoesse.Add($"{wer}: der fremde Dorfbewohner auf dem See ertrinkt nicht");
        if (ufer.State == UnitState.Dead || !w.Map.Units.Contains(ufer))
            verstoesse.Add($"{wer}: der Dorfbewohner am Ufer ertrinkt mit");
        if (!Meldung(w).Contains("ertrunken"))
            verstoesse.Add($"{wer}: die Leiste meldet das Ertrinken nicht („{Meldung(w)}“)");
        if (m.IsWalkable(sx, sy) || !m.IsNavigable(sx, sy) || Gerade(m.FindPath(west, ost)))
            verstoesse.Add($"{wer}: nach dem Tauen ist der See noch begehbar oder nicht befahrbar");
    }

    /// <summary>
    /// JZ6/JZ9: welche Gewässer ganz zufrieren (FreezingLakeTiles) und wie stark Schnee und Laub
    /// fallen (WeatherStrength). Ein kleiner See mitten im Land friert, ein Wasserstreifen am
    /// Kartenrand (Meer, Fluss) nicht; auf der Wiking-Karte ist das Meer kein See.
    /// </summary>
    static void SeenUndWetter(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Seen und Wetter";
        var w = NeueWelt(MapStyle.Europa);
        var m = w.Map;
        // ein See 3 × 3 in der Kartenmitte, ein Streifen Wasser am linken Rand
        int sx = m.Width / 2, sy = m.Height / 2;
        for (int x = sx - 3; x <= sx + 3; x++)
            for (int y = sy - 3; y <= sy + 3; y++)
                m.GetTile(x, y).Type = x >= sx - 1 && x <= sx + 1 && y >= sy - 1 && y <= sy + 1 ? TileType.Water : TileType.Grassland;
        for (int y = 5; y < 12; y++)
        {
            m.GetTile(0, y).Type = TileType.Water;
            m.GetTile(1, y).Type = TileType.Water;
            m.GetTile(2, y).Type = TileType.Grassland;
        }
        var see = m.FreezingLakeTiles();
        bool Frei(int x, int y) => see[y * m.Width + x];
        if (!Frei(sx, sy) || !Frei(sx - 1, sy - 1))
            verstoesse.Add($"{wer}: der kleine See in der Mitte friert nicht zu");
        if (Frei(sx - 2, sy) || Frei(sx + 2, sy + 2))
            verstoesse.Add($"{wer}: Land um den See gilt als See");
        if (Frei(0, 8) || Frei(1, 8))
            verstoesse.Add($"{wer}: Wasser am Kartenrand friert ganz zu");
        for (int y = 0; y < m.Height; y++)
            for (int x = 0; x < m.Width; x++)
                if (Frei(x, y) && m.GetTile(x, y).Type != TileType.Water)
                    verstoesse.Add($"{wer}: Kachel ({x},{y}) ist kein Wasser, gilt aber als See");

        if (karte == 1)
        {
            var wiking = new Welt(MapSize.Standard, 1f, MapStyle.Wiking).Map;
            var wsee = wiking.FreezingLakeTiles();
            int meer = 0, gefroren = 0;
            for (int i = 0; i < wsee.Length; i++)
                if (wiking.GetTile(i % wiking.Width, i / wiking.Width).Type == TileType.Water)
                {
                    meer++;
                    if (wsee[i]) gefroren++;
                }
            if (gefroren * 10 > meer)
                verstoesse.Add($"{wer}: auf der Wiking-Karte frieren {gefroren} von {meer} Wasserkacheln ganz zu - das Meer darf nicht zufrieren");
        }

        // Wetter: Schneefall im Winter, Laub im späten Herbst, nichts im Sommer und in der Wüste
        (float Snow, float Leaves) Wetter(Welt welt, double t)
        {
            Zeit(welt, t);
            return ((float, float))welt.Call("WeatherStrength");
        }
        var sommer = Wetter(w, 450);
        var winterAnfang = Wetter(w, WINTER + 5);
        var winterMitte = Wetter(w, WINTER_MITTE);
        var herbstSpaet = Wetter(w, WINTER - 40);
        var herbstFrueh = Wetter(w, UHR.StartOf(Season.Autumn) + 20);
        if (sommer != (0f, 0f))
            verstoesse.Add($"{wer}: im Sommer fällt etwas: {sommer}");
        if (winterAnfang.Snow < 0.99f)
            verstoesse.Add($"{wer}: zu Winterbeginn schneit es nur mit {winterAnfang.Snow:0.00}");
        if (Math.Abs(winterMitte.Snow - 0.35f) > 0.01f)
            verstoesse.Add($"{wer}: mitten im Winter schneit es mit {winterMitte.Snow:0.00}, erwartet 0,35");
        if (herbstSpaet.Leaves < 0.5f || herbstFrueh.Leaves > 0f)
            verstoesse.Add($"{wer}: Laub fällt im frühen Herbst {herbstFrueh.Leaves:0.00}, im späten {herbstSpaet.Leaves:0.00} - erwartet 0 und mindestens 0,5");
        var wueste = NeueWelt(MapStyle.Egypten);
        foreach (double t in new[] { 450.0, WINTER - 40, WINTER + 5, WINTER_MITTE })
            if (Wetter(wueste, t) is var x && x != (0f, 0f))
                verstoesse.Add($"{wer}: in der Wüste fällt bei t={t} etwas: {x}");
    }
}
