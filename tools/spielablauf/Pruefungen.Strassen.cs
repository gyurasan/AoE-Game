using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Age = AoE.Core.Economy.Age;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Wege (C12): Trampelpfade, die in der Dunklen Zeit betreten wurden,
    // rücken mit jedem Aufstieg eine Stufe hinauf — Feudal 1, Ritter 2, Imperial 3.
    // Auf der neuen Stufe (1 und höher) läuft der Läufer rund 20 % schneller als
    // auf der Wiese, und neue Tritte werden ab der Feudalzeit sofort auf der
    // erreichten Stufe geboren.
    internal static void Strassen(int karte, List<string> verstoesse)
    {
        var wer = $"Karte {karte}, Wege";
        var w = new Welt();
        int vorher = verstoesse.Count;
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);

        var arbeiter = w.Dorfbewohner().ToList();
        if (arbeiter.Count < 1)
        {
            verstoesse.Add($"{wer}: kein Dorfbewohner auf der Karte");
            return;
        }
        var laeufer = arbeiter[0];

        // Drei parallele 11er-Reihen mit freier Startkachel davor und freiem
        // Zielkachel am Ende: die Pfad-Reihe (wird betreten), eine Kontrollreihe
        // (bleibt in der Prüfung unbeteiligt) und eine Neue Reihe (wird erst ab
        // der Feudalzeit betreten).
        int sx = -1, sy = -1;
        string dbg = null;
        for (int y = 0; sy < 0 && y + 5 < w.Map.Height; y++)
            for (int x = 2; x + 10 < w.Map.Width; x++)
            {
                bool d = ReiheFrei(w.Map, x, y, 11) && ReiheFrei(w.Map, x, y + 2, 11) && ReiheFrei(w.Map, x, y + 4, 11);
                if (d)
                {
                    for (int ry = 0; d && ry < 3; ry++)
                    {
                        int yy = ry * 2;
                        var t = w.Map.GetTile(x - 2, y + yy);
                        d = t != null
                            && w.Map.IsWalkable(x - 2, y + yy)
                            && string.IsNullOrEmpty(t.Building)
                            && t.ResourceType == null
                            && t.Food == FoodSource.None
                            && t.Wear <= 0f;
                        if (!d && dbg == null)
                            dbg = $"({x},{y}) Start({x - 2},{y + yy}): t={(t == null ? "null" : t.Type + " Walk=" + t.Walkable + " B='" + t.Building + "' Res=" + t.ResourceType + " Food=" + t.Food + " Wear=" + t.Wear + " IsW=" + w.Map.IsWalkable(x - 2, y + yy))}";
                    }
                }
                if (d)
                {
                    sx = x; sy = y;
                    break;
                }
            }
        if (sx < 0)
        {
            verstoesse.Add($"{wer}: keine drei parallelen freien 11er-Reihen mit freier Startkachel auf der Karte | {dbg}");
            return;
        }
        int pfadY = sy, refY = sy + 2, neuY = sy + 4;

        // Nebel: die Teststrecken werden für den Spieler bekannt.
        var maske = new char[w.Map.Width * w.Map.Height];
        for (int fx = Math.Max(0, sx - 2); fx < sx + 11 && fx < w.Map.Width; fx++)
            foreach (int ry in new[] { pfadY, refY, neuY })
                maske[ry * w.Map.Width + fx] = '1';
        w.Map.RestoreExplored(0, new string(maske));

        void startRang(int y)
        {
            w.Waehle(new List<Unit> { laeufer });
            if (laeufer.Path == null)
                laeufer.Path = new List<Vector2>();
            else
                laeufer.Path.Clear();
            laeufer.Position = w.Map.GridToWorld(new Vector2(sx - 2, y));
            laeufer.State = UnitState.Idle;
            w.LaufeBis(() => false, 0.2f);   // Zustand setzen lassen
        }

        // Der Läufer läuft von der Startkachel aus die ganze Reihe entlang
        // (Start zwei Kacheln davor, Ziel eine Kachel jenseits des Reihe-Endes,
        // damit jede Kachel der Reihe betreten wird) und liefert die dafür
        // benötigte Zeit in Sekunden.
        float lauf(int y)
        {
            startRang(y);
            var ziel = w.Map.GridToWorld(new Vector2(sx + 10, y));
            w.Linksklick(ziel);
            return w.LaufeBis(() => Vector2.Distance(laeufer.Position, ziel) <= 0.75f * w.Map.TileSize, 60f);
        }

        bool ankam(int y)
            => Vector2.Distance(laeufer.Position, w.Map.GridToWorld(new Vector2(sx + 10, y))) <= 0.75f * w.Map.TileSize;

        // 1) Dunkle Zeit: betretene Reihe und Wiese sind gleich schnell —
        //    ohne Weg-Stufe gibt es keinen Bonus.
        float tWiese = lauf(refY);
        if (!ankam(refY))
        {
            verstoesse.Add($"{wer}: der Läufer kam auf der Kontrollreihe gar nicht an");
            return;
        }
        float tPfadDunkel = lauf(pfadY);
        if (!ankam(pfadY))
        {
            verstoesse.Add($"{wer}: der Läufer kam auf der Pfadreihe gar nicht an");
            return;
        }
        if (Math.Abs(tPfadDunkel - tWiese) > 0.10f * tWiese)
            verstoesse.Add($"{wer}: Dunkle Zeit — betretene Reihe {tPfadDunkel:0.00} s gegen {tWiese:0.00} s Wiese, erwartet gleich schnell");
        // Ein echter Trampelpfad entsteht erst durch viele Gänge (C16: ROAD_WEAR_MIN, sechs Tritte;
        // dazwischen wächst das Gras nach, also ein paar mehr) - die Pfadreihe so oft gehen, bis sie
        // die Schwelle erreicht, höchstens zwölfmal; die Kontrollreihe bleibt bei einem Gang
        var pfadkachel = w.Map.GetTile(sx + 5, pfadY);
        float schwelle = AgeOfEvolutions.Core.Data.TileMap.ROAD_WEAR_MIN - 0.001f;
        int gaenge = 1;
        while (gaenge < 12 && Enumerable.Range(sx, 10).Any(x => w.Map.GetTile(x, pfadY).Wear < schwelle))
        {
            lauf(pfadY);
            gaenge++;
        }
        if (pfadkachel.Wear < schwelle)
            verstoesse.Add($"{wer}: nach {gaenge} Gängen ist die Reihe kein Trampelpfad (Wear {pfadkachel.Wear:0.00})");
        if (pfadkachel.RoadLevel != 0)
            verstoesse.Add($"{wer}: Dunkle Zeit — der Pfad hat Stufe {pfadkachel.RoadLevel}, erwartet 0");

        // 2) Aufstieg auf die Feudalzeit: die Trampelpfade werden zu Feldwegen.
        //    Der Aufstieg läuft über den Bildschirm (UpdateAges meldet das neue
        //    Zeitalter und hebt die Pfade auf die neue Stufe).
        foreach (var r in new[] { Resource.Wood, Resource.Stone, Resource.Gold, Resource.Food })
            w.P1.Resources.Add(r, 20000);
        var ages = w.P1.Ages;
        ages.TryStart(w.P1.Resources);
        w.Call("UpdateAges", 2000f);
        if (ages.Current != Age.Feudal)
        {
            verstoesse.Add($"{wer}: Aufstieg auf die Feudalzeit im Test gescheitert (jetzt {ages.Current})");
            return;
        }
        for (int x = sx; x < sx + 10; x++)
            if (w.Map.GetTile(x, pfadY).RoadLevel != 1)
            {
                verstoesse.Add($"{wer}: nach dem Aufstieg ist Kachel ({x},{pfadY}) Stufe {w.Map.GetTile(x, pfadY).RoadLevel}, erwartet 1");
                return;
            }
        // Ein einzelner Gang macht keinen Weg (C16): die Kontrollreihe bleibt Wiese
        if (w.Map.GetTile(sx + 5, refY).RoadLevel != 0)
            verstoesse.Add($"{wer}: die nur einmal begangene Kontrollreihe wurde beim Aufstieg Weg (Stufe {w.Map.GetTile(sx + 5, refY).RoadLevel})");
        // Die unbetretene Reihe bleibt Wiese - nur ein Weg vom Stadtzentrum zum Wegenetz (C16)
        // darf sie beim Aufstieg kreuzen, also höchstens ein, zwei Kacheln
        int neuWege = Enumerable.Range(sx, 11).Count(x => w.Map.GetTile(x, neuY).RoadLevel != 0);
        if (neuWege > 2)
            verstoesse.Add($"{wer}: unbetretene Reihe hat nach dem Aufstieg {neuWege} Wegkacheln, erwartet höchstens 2");

        // 3) Auf dem Feldweg läuft der Läufer rund 20 % schneller als auf der Wiese.
        float tFeldweg = lauf(pfadY);
        if (tFeldweg >= 0.92f * tWiese)
            verstoesse.Add($"{wer}: Feudalzeit — Feldweg {tFeldweg:0.00} s gegen {tWiese:0.00} s Wiese, erwartet rund 20 % schneller");
        if (tFeldweg <= 0.70f * tWiese)
            verstoesse.Add($"{wer}: Feudalzeit — Feldweg {tFeldweg:0.00} s ist unverhältnismäßig schnell (Wiese {tWiese:0.00} s)");

        // 4) Neue Tritte in der Feudalzeit: ein Gang macht noch keinen Weg und keinen Bonus; nach
        //    sechs Gängen ist die Reihe Weg (Stufe 1), und der siebte Gang ist rund 20 % schneller.
        float tNeuErst = lauf(neuY);
        var neuekachel = w.Map.GetTile(sx + 5, neuY);
        if (neuekachel.RoadLevel != 0)
            verstoesse.Add($"{wer}: nach einem Gang in der Feudalzeit ist die neue Reihe schon Weg (Stufe {neuekachel.RoadLevel})");
        if (Math.Abs(tNeuErst - tWiese) > 0.10f * tWiese)
            verstoesse.Add($"{wer}: erster Gang über die neue Reihe {tNeuErst:0.00} s gegen {tWiese:0.00} s Wiese, erwartet gleich schnell");
        int neuGaenge = 1;
        while (neuGaenge < 12 && Enumerable.Range(sx, 10).Any(x => w.Map.GetTile(x, neuY).RoadLevel < 1))
        {
            lauf(neuY);
            neuGaenge++;
        }
        if (neuekachel.RoadLevel != 1)
            verstoesse.Add($"{wer}: nach {neuGaenge} Gängen in der Feudalzeit ist die neue Reihe Stufe {neuekachel.RoadLevel}, erwartet 1");
        float tNeu = lauf(neuY);
        if (tNeu >= 0.92f * tWiese)
            verstoesse.Add($"{wer}: neuer Weg {tNeu:0.00} s — nicht rund 20 % schneller als die Wiese ({tWiese:0.00} s)");
        if (tNeu <= 0.70f * tWiese)
            verstoesse.Add($"{wer}: neuer Weg {tNeu:0.00} s — unverhältnismäßig schnell (Wiese {tWiese:0.00} s)");

        // 5) Jede weitere Zeit hebt die Stufen an: Ritterzeit 2, Imperialzeit 3.
        foreach (var stufe in new (Age Zeitalter, int Stufe)[]
        {
            (Age.Castle, 2), (Age.Imperial, 3),
        })
        {
            foreach (var r in new[] { Resource.Wood, Resource.Stone, Resource.Gold, Resource.Food })
                w.P1.Resources.Add(r, 20000);
            ages.TryStart(w.P1.Resources);
            w.Call("UpdateAges", 2000f);
            if (ages.Current != stufe.Zeitalter)
            {
                verstoesse.Add($"{wer}: Aufstieg auf {stufe.Zeitalter} im Test gescheitert (jetzt {ages.Current})");
                return;
            }
            for (int x = sx; x < sx + 10; x++)
                if (w.Map.GetTile(x, pfadY).RoadLevel != stufe.Stufe)
                {
                    verstoesse.Add($"{wer}: {stufe.Zeitalter} — Kachel ({x},{pfadY}) ist Stufe {w.Map.GetTile(x, pfadY).RoadLevel}, erwartet {stufe.Stufe}");
                    return;
                }
            if (w.Map.GetTile(sx + 5, neuY).RoadLevel != stufe.Stufe)
                verstoesse.Add($"{wer}: {stufe.Zeitalter} — neue Reihe ist Stufe {w.Map.GetTile(sx + 5, neuY).RoadLevel}, erwartet {stufe.Stufe}");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Dunkle Zeit {tWiese:0.0} / {tPfadDunkel:0.0} s gleich schnell, "
                              + $"Pfad nach {gaenge} Gängen, Feldweg {tFeldweg:0.0} s (~20 % schneller), ein Gang kein Weg "
                              + $"({tNeuErst:0.0} s), nach {neuGaenge} Gängen Weg ({tNeu:0.0} s), Stufen 1 → 2 → 3 gestiegen");
    }
}
