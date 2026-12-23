using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Mauern ziehen (Nutzer 2026-12-23): links drücken legt den Anfang fest, loslassen das Ende, dazwischen entsteht
    // eine Mauer ohne Lücke - auch schräg und wo beim Ziehen eigene Leute standen. Ein Klick setzt weiter ein Stück.
    internal static void Mauerzug(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Mauer ziehen";
        int vorher = verstoesse.Count;
        TileMap.TestNoFog = true;
        try
        {
            MauerzugPruefen(wer, verstoesse);
            MauerbildPruefen(wer, verstoesse);
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: gerade und schräg ohne Lücke, über eigene Leute, so weit die Rohstoffe reichen, Abbruch rechts, Bilder nach den Nachbarn");
    }

    // Verbundene Mauern (Nutzer 2026-12-24): das Bild richtet sich nach den eigenen Nachbarmauern - beide Mauerarten
    // zusammen, Baustellen auch, fremde Mauern nicht. N=1, O=2, S=4, W=8 wie in tools/bilder/mauern_blender.py
    private static void MauerbildPruefen(string wer, List<string> verstoesse)
    {
        var w = new Welt();
        int mx = w.Map.Width / 2, my = w.Map.Height / 2;
        foreach (var alt in w.Map.Buildings.Where(b => Math.Abs(b.X - mx) < 8 && Math.Abs(b.Y - my) < 8).ToList())
            w.Map.RemoveBuilding(alt);
        Building Neu(int dx, int dy, string art, int besitzer) => w.Map.AddBuilding(mx + dx, my + dy, art, besitzer, 1);
        int Maske(Building b) => (int)w.Call("WallMask", b);
        void Soll(string was, Building b, int maske)
        {
            if (Maske(b) != maske)
                verstoesse.Add($"{wer}: {was} - Nachbarmaske {Maske(b)}, erwartet {maske}");
        }
        var mitte = Neu(0, 0, "Steinmauer", 0);
        Soll("Einzelstück", mitte, 0);
        var ost = Neu(1, 0, "Steinmauer", 0);
        Soll("Mauer im Osten", mitte, 2);
        Soll("ihr Gegenstück", ost, 8);
        Neu(0, 1, "Palisadenmauer", 0);
        Soll("dazu eine Palisade im Süden", mitte, 6);
        Neu(-1, 0, "Steinmauer", 1);
        Soll("fremde Mauer im Westen", mitte, 6);
        var nord = Neu(0, -1, "Haus", 0);
        Soll("Haus im Norden", mitte, 6);
        w.Map.RemoveBuilding(nord);
        Neu(0, -1, "Steinmauer", 0);
        w.LaufeBis(() => false, 0.1f);   // Haus weg, Mauer da: gleiche Zahl - das nächste Bild stimmt
        Soll("Mauer im Norden", mitte, 7);
        // ein Stück fällt, ein anderes kommt im selben Bild dazu, danach läuft das Spiel weiter
        w.Map.RemoveBuilding(ost);
        w.LaufeBis(() => false, 0.1f);
        Soll("Osten wieder frei", mitte, 5);

        // Alle Bilder liegen im Content und in der mgcb
        string ordner = Endbild.Ordner, mgcb = File.ReadAllText(ordner + "AgeOfEvolutions.mgcb");
        foreach (var (art, zeiten) in new[] { ("palisade", new[] { "dunkel", "feudal", "ritter", "imperial" }), ("steinmauer", new[] { "feudal", "ritter", "imperial" }) })
            foreach (string zeit in zeiten)
                for (int m = 0; m < 16; m++)
                {
                    string bild = $"Gebaeude/{zeit}/mauer/{art}_{m:00}.png";
                    if (!File.Exists(ordner + bild) || !mgcb.Contains($"/build:{bild}"))
                        verstoesse.Add($"{wer}: {bild} fehlt im Content oder in der mgcb");
                }
    }

    private static void MauerzugPruefen(string wer, List<string> verstoesse)
    {
        // Die Linie selbst: beide Enden, jede Kachel teilt eine Seite mit der nächsten, nie weiter als nötig
        foreach (var (dx, dy) in new[] { (0, 0), (9, 0), (0, -7), (6, 6), (-11, 4), (3, -10), (-5, -8) })
        {
            var a = new Vector2(20, 20);
            var linie = (List<Vector2>)typeof(RTSGameplayScreen)
                .GetMethod("WallLine", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)
                .Invoke(null, new object[] { a, a + new Vector2(dx, dy) });
            if (linie[0] != a || linie[^1] != a + new Vector2(dx, dy) || linie.Count != Math.Abs(dx) + Math.Abs(dy) + 1
                || linie.Zip(linie.Skip(1)).Any(p => Math.Abs(p.First.X - p.Second.X) + Math.Abs(p.First.Y - p.Second.Y) != 1))
                verstoesse.Add($"{wer}: Linie um ({dx},{dy}) hat eine Lücke oder falsche Enden ({linie.Count} Kacheln)");
        }

        const int bw = 2406, bh = 1353;
        var w = new Welt();
        w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
        w.Set("cameraZoom", 1.5f);
        foreach (var r in new[] { Resource.Wood, Resource.Stone })
            w.P1.Resources.Add(r, 20000);
        // Steinmauern gibt es erst ab der Feudalzeit
        while (w.P1.Ages.Current < AoE.Core.Economy.Age.Feudal)
        {
            w.P1.Resources.Add(Resource.Food, 2000);
            w.P1.Resources.Add(Resource.Gold, 2000);
            w.P1.Ages.TryStart(w.P1.Resources);
            w.P1.Ages.Update(1000f);
        }
        var leute = w.Dorfbewohner().Take(3).ToList();
        var (ecke, breite, hoehe) = FreieFlaeche(w, leute[0]);
        if (breite == 0)
        {
            verstoesse.Add($"{wer}: keine freie Fläche für die Prüfung gefunden");
            return;
        }
        for (int i = 0; i < leute.Count; i++)
            leute[i].Position = Mitte(w, ecke + new Vector2(1 + i, hoehe - 1));

        var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
        void Maus(Vector2 zelle, bool links, bool rechts = false)
        {
            var p = (Vector2)w.Call("WorldToScreen", Mitte(w, zelle));
            w.Call("HandleRtsInput", gt, new KeyboardState(), new MouseState((int)p.X, (int)p.Y, 0,
                links ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released,
                rechts ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released, ButtonState.Released));
        }
        void Kamera()
        {
            w.Set("cameraPosition", new Vector2(bw / 2f, bh / 2f - 70) / 1.5f - Mitte(w, ecke + new Vector2(breite / 2, hoehe / 2)));
            w.Call("ClampCamera");
        }
        void Ziehe(Vector2 von, Vector2 bis)
        {
            Kamera();
            var kamera = (Vector2)w.Get("cameraPosition");
            Maus(von, false);
            Maus(von, true);
            Maus((von + bis) / 2, true);
            Maus(bis, true);
            if ((Vector2)w.Get("cameraPosition") != kamera)
                verstoesse.Add($"{wer}: beim Ziehen der Mauer wandert die Karte mit");
            Maus(bis, false);
        }
        bool Steht(Vector2 z) => w.Map.Buildings.Any(b => b.X == (int)z.X && b.Y == (int)z.Y && b.Core.BuildingType is BuildingType.PalisadeWall or BuildingType.StoneWall);
        int Mauern() => w.Map.Buildings.Count(b => b.Core.BuildingType is BuildingType.PalisadeWall or BuildingType.StoneWall);

        // Gerade: zehn Stücke, bezahlt, alle drei Leute an verschiedenen Stücken, Setzmodus bleibt an
        w.Waehle(leute);
        w.Set("placing", (BuildingType?)BuildingType.PalisadeWall);
        int holz = w.P1.Resources[Resource.Wood];
        Ziehe(ecke, ecke + new Vector2(9, 0));
        if (Mauern() != 10 || holz - w.P1.Resources[Resource.Wood] != 20)
            verstoesse.Add($"{wer}: gerade Mauer über 10 Kacheln - {Mauern()} Stücke, {holz - w.P1.Resources[Resource.Wood]} Holz, erwartet 10 und 20");
        if (leute.Select(u => u.BuildSite).Distinct().Count() != 3 || leute.Any(u => u.BuildSite == null))
            verstoesse.Add($"{wer}: die drei Dorfbewohner verteilen sich nicht über die Mauer");
        if (w.Get("placing") is not BuildingType.PalisadeWall || w.Get("_wallStart") != null)
            verstoesse.Add($"{wer}: nach dem Ziehen ist der Setzmodus aus oder der Anfang noch gemerkt");
        float zeit = w.LaufeBis(() => w.Map.Buildings.All(b => b.IsComplete), 120);
        if (w.Map.Buildings.Any(b => !b.IsComplete))
            verstoesse.Add($"{wer}: nach 120 s sind noch {w.Map.Buildings.Count(b => !b.IsComplete)} von 10 Stücken unfertig");

        // Ein Klick ohne Ziehen: ein Stück
        Ziehe(ecke + new Vector2(0, 2), ecke + new Vector2(0, 2));
        if (Mauern() != 11)
            verstoesse.Add($"{wer}: ein Klick setzt {Mauern() - 10} Stücke statt einem");

        // Rechtsklick bricht ab, auch mitten im Ziehen
        Kamera();
        Maus(ecke + new Vector2(2, 2), true);
        Maus(ecke + new Vector2(6, 2), true);
        Maus(ecke + new Vector2(6, 2), true, true);
        Maus(ecke + new Vector2(6, 2), false);
        if (Mauern() != 11 || w.Get("placing") != null)
            verstoesse.Add($"{wer}: Rechtsklick beim Ziehen bricht nicht ab ({Mauern() - 11} Stücke gebaut)");

        // Schräg, mitten durch einen untätigen Soldaten und einen Dorfbewohner: am Ende trotzdem ohne Lücke
        var von = ecke + new Vector2(1, 3);
        var bis = ecke + new Vector2(8, 7);
        var weg = (List<Vector2>)typeof(RTSGameplayScreen)
            .GetMethod("WallLine", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static).Invoke(null, new object[] { von, bis });
        var miliz = NeueEinheit(w, UnitType.Militia, 0, weg[4]);
        miliz.Position = Mitte(w, weg[4]);
        foreach (var u in leute)
        {
            w.Call("Deselect", u);
            u.BuildSite = null;
            u.Path.Clear();
            u.State = UnitState.Idle;
        }
        leute[0].Position = Mitte(w, weg[6]);
        w.Waehle(leute);
        w.Set("placing", (BuildingType?)BuildingType.StoneWall);
        Ziehe(von, bis);
        w.LaufeBis(() => weg.All(Steht) && w.Map.Buildings.All(b => b.IsComplete), 200);
        if (!weg.All(Steht))
            verstoesse.Add($"{wer}: schräge Mauer hat {weg.Count(z => !Steht(z))} Lücken, wo eigene Leute standen");
        else if (w.Map.Buildings.Any(b => !b.IsComplete))
            verstoesse.Add($"{wer}: schräge Mauer nach 200 s nicht fertig ({w.Map.Buildings.Count(b => !b.IsComplete)} Baustellen)");
        if (weg.Contains((Vector2)w.Call("WorldToGrid", miliz.Position)))
            verstoesse.Add($"{wer}: der Soldat steht in der Mauer");

        // Ein Schaf auf der Linie: das Stück fehlt erst, steht aber, sobald das Schaf weg ist
        var schaf = ecke + new Vector2(10, 4);
        var weide = w.Map.GetTile((int)schaf.X, (int)schaf.Y);
        (weide.Food, weide.ResourceType, weide.ResourceAmount) = (FoodSource.Sheep, Resource.Food, 100);
        weide.Animal = new WildAnimal { WanderTimer = 1000f };
        w.Set("placing", (BuildingType?)BuildingType.PalisadeWall);
        Ziehe(schaf - new Vector2(0, 1), schaf + new Vector2(0, 1));
        if (Steht(schaf) || !Steht(schaf - new Vector2(0, 1)) || !Steht(schaf + new Vector2(0, 1)))
            verstoesse.Add($"{wer}: Mauer über ein Schaf - es fehlt nicht genau das Stück unter dem Schaf");
        (weide.Animal, weide.Food, weide.ResourceType, weide.ResourceAmount) = (null, FoodSource.None, null, 0);
        w.LaufeBis(() => Steht(schaf), 5);
        if (!Steht(schaf))
            verstoesse.Add($"{wer}: das Schaf ist weg, das Mauerstück fehlt trotzdem");
        w.LaufeBis(() => w.Map.Buildings.All(b => b.IsComplete), 60);

        // Rohstoffe für nur drei Stücke: die ersten drei ab dem Anfang
        int vorAnzahl = Mauern();
        w.P1.Resources.Add(Resource.Wood, 7 - w.P1.Resources[Resource.Wood]);
        w.Set("placing", (BuildingType?)BuildingType.PalisadeWall);
        var knapp = ecke + new Vector2(0, 10);
        foreach (var u in leute.Append(miliz))
            u.Position = Mitte(w, ecke + new Vector2(10, 9));
        Ziehe(knapp, knapp + new Vector2(6, 0));
        if (Mauern() - vorAnzahl != 3 || !Enumerable.Range(0, 3).All(i => Steht(knapp + new Vector2(i, 0))))
            verstoesse.Add($"{wer}: Holz für 3 von 7 Stücken - {Mauern() - vorAnzahl} gebaut, erwartet die ersten 3");
    }

    private static Vector2 Mitte(Welt w, Vector2 zelle) => (Vector2)w.Call("GridToWorld", zelle);

    /// <summary>Räumt neben den Dorfbewohnern eine Wiese von 11 × 12 Kacheln frei, fern von jedem Gebäude, und gibt ihre
    /// linke obere Ecke zurück (Breite 0, wenn die Karte dort keinen Platz hat).</summary>
    private static (Vector2 Ecke, int Breite, int Hoehe) FreieFlaeche(Welt w, Unit von)
    {
        const int b = 11, h = 12;
        var start = (Vector2)w.Call("WorldToGrid", von.Position);
        var ecke = (from x in Enumerable.Range(12, w.Map.Width - b - 24)
                    from y in Enumerable.Range(10, w.Map.Height - h - 20)
                    where w.Map.Buildings.All(g => g.X + g.Width < x - 1 || g.X > x + b || g.Y + g.Height < y - 1 || g.Y > y + h)
                    orderby Vector2.Distance(new Vector2(x + b / 2, y + h / 2), start)
                    select (Vector2?)new Vector2(x, y)).FirstOrDefault();
        if (ecke is not { } e)
            return (default, 0, 0);
        // Keine Tiere auf der ganzen Karte: sonst läuft eins in die Mauer
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
                if (w.Map.GetTile(x, y) is { Animal: not null } wild)
                {
                    wild.Animal = null;
                    wild.Food = FoodSource.None;
                    wild.ResourceType = null;
                    wild.ResourceAmount = 0;
                }
        for (int x = (int)e.X; x < e.X + b; x++)
            for (int y = (int)e.Y; y < e.Y + h; y++)
            {
                var t = w.Map.GetTile(x, y);
                t.Type = TileType.Grassland;
                t.Walkable = t.Buildable = true;
                t.ResourceType = null;
                t.ResourceAmount = 0;
                t.Food = FoodSource.None;
                t.Animal = null;
            }
        w.Map.RebuildWildAnimals();
        w.Map.InvalidateRegions();
        w.Map.InvalidateNavigation();
        foreach (var u in w.Map.Units.Where(u => u.Position.X / w.Map.TileSize >= e.X - 1 && u.Position.X / w.Map.TileSize <= e.X + b
                                                 && u.Position.Y / w.Map.TileSize >= e.Y - 1 && u.Position.Y / w.Map.TileSize <= e.Y + h))
            u.Position = (Vector2)w.Call("GridToWorld", e + new Vector2(b - 1, h - 1));
        return (e, b, h);
    }
}
