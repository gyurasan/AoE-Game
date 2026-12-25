using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;

static partial class Pruefungen
{
    // Boden im Nebel (G14). Der Nutzer (2026-10-16): „Sichtbares gelende verändert den gras typ
    // obwohl man niemanden dort sieht. Das sollte nicht sein. Auch wenn tiere durchlaufen die man
    // nicht sieht sollte sich das Gras nicht ändern.“ Das Lebendbild des Bodenshaders (und die
    // Büschel des hohen Grases) zeigt im Nebel den zuletzt gesehenen Stand: ein Trampelpfad, ein
    // Weg oder ein Tier dort ändert nichts, bis wieder jemand hinsieht - dann sofort.
    internal static void NebelBoden(int karte, List<string> verstoesse)
    {
        var wer = $"Karte {karte}, Boden im Nebel";
        int vorher = verstoesse.Count;
        var w = new Welt();
        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        w.Call("UpdateGroundMemory", true);
        var daten = (Color[])w.Get("_groundLiveData");
        if (daten == null || daten.Length != w.Map.Width * w.Map.Height)
        {
            verstoesse.Add($"{wer}: UpdateGroundMemory legt kein Lebendbild in Kartengröße an");
            return;
        }
        float hoch(int x, int y) => (float)w.Call("TallGrassAt", x, y);
        float gesehen(int x, int y) => (float)w.Call("SeenTallGrassAt", x, y);

        // Zwei Wiesenkacheln mit hohem Gras im Nebel (A, B) und eine in Sicht (C)
        (int X, int Y)? suche(bool sichtbar, (int X, int Y)? ausser = null)
        {
            for (int x = 2; x < w.Map.Width - 2; x++)
                for (int y = 2; y < w.Map.Height - 2; y++)
                {
                    var t = w.Map.GetTile(x, y);
                    if (t.Type == TileType.Grassland && string.IsNullOrEmpty(t.Building) && t.Food == FoodSource.None
                        && t.ResourceType == null && t.Wear <= 0f && t.RoadLevel == 0 && hoch(x, y) > 0.3f
                        && w.Map.IsTileVisible(x, y, 0) == sichtbar && (x, y) != ausser
                        && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y)))
                        return (x, y);
                }
            return null;
        }
        if (suche(false) is not { } a || suche(false, a) is not { } b || suche(true) is not { } c)
        {
            Console.WriteLine($"      {wer}: keine passenden Kacheln mit hohem Gras - übersprungen");
            return;
        }
        int idx((int X, int Y) k) => k.Y * w.Map.Width + k.X;
        var aVorher = daten[idx(a)];
        float aHochVorher = gesehen(a.X, a.Y);
        if (Math.Abs(aHochVorher - aVorher.A / 255f) > 0.001f || aHochVorher <= 0.3f)
            verstoesse.Add($"{wer}: SeenTallGrassAt {aHochVorher:0.00} passt nicht zum Lebendbild ({aVorher.A / 255f:0.00})");

        // Im Nebel geschieht etwas: ein unsichtbarer Gegner tritt einen Pfad aus, ein Tier zieht
        // durch, ein Weg entsteht - und in Sicht wird ebenfalls getreten
        for (int i = 0; i < 25; i++)
        {
            w.Map.Trample(a.X, a.Y);
            w.Map.Trample(b.X, b.Y);
            w.Map.Trample(c.X, c.Y);
        }
        w.Map.GetTile(a.X, a.Y).Food = FoodSource.Sheep;
        w.Map.GetTile(b.X, b.Y).RoadLevel = 1;
        w.Call("UpdateGroundMemory", false);
        daten = (Color[])w.Get("_groundLiveData");
        if (daten[idx(a)] != aVorher)
            verstoesse.Add($"{wer}: im Nebel änderte sich der Boden bei {a} (Pfad und Tier): {aVorher} -> {daten[idx(a)]}");
        if (Math.Abs(gesehen(a.X, a.Y) - aHochVorher) > 0.001f)
            verstoesse.Add($"{wer}: im Nebel wichen die Grasbüschel bei {a} dem unsichtbaren Tier ({aHochVorher:0.00} -> {gesehen(a.X, a.Y):0.00})");
        if (daten[idx(b)].R > 10)
            verstoesse.Add($"{wer}: im Nebel erschien bei {b} ein Trampelpfad (rot {daten[idx(b)].R})");
        // Die Wegkarte (C16) merkt sich ebenfalls nur das Gesehene
        var wegkarte = (Color[])w.Get("_roadMapData");
        if (wegkarte == null || wegkarte[idx(b)].R > 10)
            verstoesse.Add($"{wer}: im Nebel erschien bei {b} ein Weg in der Wegkarte");
        if (daten[idx(c)].R < 200)
            verstoesse.Add($"{wer}: in Sicht wurde der Trampelpfad bei {c} nicht nachgezogen (rot {daten[idx(c)].R})");

        // Jemand sieht hin: dann gilt sofort der Ist-Zustand
        var spaeher = w.Dorfbewohner().First();
        spaeher.Position = w.Map.GridToWorld(new Vector2(a.X + 1, a.Y));
        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        if (!w.Map.IsTileVisible(a.X, a.Y, 0))
        {
            verstoesse.Add($"{wer}: der Dorfbewohner neben {a} sieht die Kachel nicht - Prüfung unmöglich");
            return;
        }
        w.Call("UpdateGroundMemory", false);
        daten = (Color[])w.Get("_groundLiveData");
        if (daten[idx(a)].R < 200 || daten[idx(a)].A > 5 || gesehen(a.X, a.Y) > 0.02f)
            verstoesse.Add($"{wer}: in Sicht zeigt {a} den Pfad und das Tier nicht (rot {daten[idx(a)].R}, Gras {daten[idx(a)].A})");

        // Ein Komplettabgleich (Spielbeginn, Spielstand laden) nimmt auch den Nebel mit
        if (!w.Map.IsTileVisible(b.X, b.Y, 0))
        {
            w.Call("UpdateGroundMemory", true);
            daten = (Color[])w.Get("_groundLiveData");
            wegkarte = (Color[])w.Get("_roadMapData");
            if (wegkarte[idx(b)].R < 250)
                verstoesse.Add($"{wer}: UpdateGroundMemory(true) übernimmt den Weg im Nebel bei {b} nicht in die Wegkarte");
            // Unter einem Weg nur niedergetretenes Gras (rot höchstens 0,35), keine nackte Erde (C16)
            if (daten[idx(b)].R > 92 || daten[idx(b)].R < 80)
                verstoesse.Add($"{wer}: unter dem Weg bei {b} steht rot {daten[idx(b)].R} im Lebendbild, erwartet 0,35 (~89)");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Pfad, Tier und Weg im Nebel unsichtbar ({a}, {b}), in Sicht sofort ({c}), "
                              + "beim Hinsehen nachgezogen, Komplettabgleich nimmt den Nebel mit");
    }

    // Feld (C7f): ein Acker bildet den Grund, der Weizen steht darüber - und das
    // Wachstum ist sichtbar. Die Zahlen rechnet WheatLook aus Vorrat und
    // FarmRegrow: voll = gold und dichte Deckung, gerade geerntet = nackter
    // Acker, dazwischen wächst der Weizen von grün nach gold heran.
    internal static void Feld(List<string> verstoesse)
    {
        const string wer = "Feld";
        int vorher = verstoesse.Count;
        var w = new Welt();
        w.Map.PlantCrop(1, 1, 3);
        var kachel = w.Map.GetTile(2, 2)
            ?? throw new InvalidOperationException("Pflanzen hat keine Kachel hinterlassen");
        if (!kachel.Farm || kachel.ResourceAmount != 175)
            verstoesse.Add($"{wer}: Vorausetzung fehlt - die Kachel ist kein volles Feld (Farm={kachel.Farm}, Vorrat={kachel.ResourceAmount})");

        (float Deckung, Color Ton) Aussehen(Tile k)
        {
            object r = w.Call("WheatLook", k);
            var typ = r.GetType();
            return ((float)typ.GetField("Item1").GetValue(r), (Color)typ.GetField("Item2").GetValue(r));
        }

        // Just gepflanzt: dicht, im Ton des Feldbilds
        var (voll, tint) = Aussehen(kachel);
        if (voll < 0.99f)
            verstoesse.Add($"{wer}: voller Acker trägt keinen vollen Weizen (Deckung {voll:0.00})");
        if (tint != Color.White)
            verstoesse.Add($"{wer}: reifer Weizen zeigt das Feldbild nicht unverfälscht (R{tint.R} G{tint.G} B{tint.B})");

        // Jede Feldkachel zeigt ihren eigenen Teil des Feldbilds, zusammen das ganze Feld ohne
        // den Grasrand außerhalb des Zauns (links und oben 8, rechts und unten 3 von 384 Bildpunkten)
        var feldteile = new HashSet<Rectangle>();
        for (int fx = 1; fx <= 3; fx++)
            for (int fy = 1; fy <= 3; fy++)
            {
                var feldteil = (Rectangle)w.Call("FieldPart", w.Map.GetTile(fx, fy)!, 384, 384);
                if (feldteil != new Rectangle(8 + (fx - 1) * 124, 8 + (fy - 1) * 124, 124, 124))
                    verstoesse.Add($"{wer}: Feldkachel ({fx}, {fy}) zeigt den Bildteil {feldteil} statt Spalte {fx - 1}, Zeile {fy - 1}");
                feldteile.Add(feldteil);
            }
        if (feldteile.Count != 9)
            verstoesse.Add($"{wer}: die neun Feldkacheln zeigen nur {feldteile.Count} verschiedene Bildteile");

        // Geerntet und noch nichts neu gewachsen: nackter Acker
        kachel.ResourceType = null;
        kachel.ResourceAmount = 0;
        kachel.FarmRegrow = TileMap.FARM_REGROW_SECONDS;
        var (leer, _) = Aussehen(kachel);
        if (leer > 0.01f)
            verstoesse.Add($"{wer}: eine gerade geerntete Kachel zeigt keinen nackten Acker (Deckung {leer:0.00})");

        // Halb nachgewachsen: halbe Deckung, Ton zwischen grün und gold
        kachel.FarmRegrow = TileMap.FARM_REGROW_SECONDS / 2f;
        var (halb, mittig) = Aussehen(kachel);
        if (halb < 0.25f || halb > 0.75f)
            verstoesse.Add($"{wer}: halbes Nachwachsen trägt keinen halben Weizen (Deckung {halb:0.00})");
        if (mittig.G < mittig.R)
            verstoesse.Add($"{wer}: halber Weizen ist rötlich statt grün-gold (R{mittig.R} G{mittig.G} B{mittig.B})");

        // Ganz jung: klar grün (Grün über Rot)
        kachel.FarmRegrow = TileMap.FARM_REGROW_SECONDS * 0.8f;
        var (_, jungton) = Aussehen(kachel);
        if (jungton.G <= jungton.R)
            verstoesse.Add($"{wer}: ganz junger Weizen ist nicht grün (R{jungton.R} G{jungton.G} B{jungton.B})");

        // Countdown abgelaufen: wieder voll, und RegrowCrop füllt auf
        kachel.FarmRegrow = 0f;
        (float wieder, _) = Aussehen(kachel);
        if (wieder < 0.99f)
            verstoesse.Add($"{wer}: abgelaufener Countdown ist nicht voller Weizen (Deckung {wieder:0.00})");
        w.Map.RegrowCrop(TileMap.FARM_REGROW_SECONDS);
        if (kachel.ResourceAmount != 175)
            verstoesse.Add($"{wer}: RegrowCrop füllt die Kachel nicht wieder auf (Vorrat={kachel.ResourceAmount})");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: nackter Acker, Weizen wächst sichtbar nach, bis der Vorrat wieder voll steht");
    }
}
