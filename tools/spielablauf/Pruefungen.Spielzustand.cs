using System.Reflection;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;

static partial class Pruefungen
{
    // Niederlage: ein Spieler ohne LEBCNDEN Dorfbewohner UND ohne Stadtzentrum
    // (fertig oder im Bau) hat das Spiel verloren. Der Ablauf tötet alle
    // Dorfbewohner von P1 (TC steht noch → kein Spielende), dann das TC (→
    // Spielende), prüft, dass es nur einmal ausgelöst wird, und dass P2 damit
    // gewinnt (P2 hat ja noch Leute und Gebäude).
    internal static void Niederlage(int karte, List<string> verstoesse)
    {
        var w = new Welt();
        string wer = $"Karte {karte}, Niederlage";
        int vorher = verstoesse.Count;

        int Regel() => NiederlageNachschub.Verlierer(w, (IEnumerable<Unit>)w.Get("units"), w.P1.Ages.Current);

        // VOLL: Dorfbewohner + TC stehen → niemand verloren.
        if (Regel() != -1)
            verstoesse.Add($"{wer}: voller Start (Dorfbewohner + TC) gilt schon als Niederlage");

        // Alle Dorfbewohner getötet, TC steht noch → es geht weiter.
        foreach (var v in w.Dorfbewohner().ToList())
            w.Call("DestroyUnit", v);
        if (w.Dorfbewohner().Any())
            verstoesse.Add($"{wer}: es verbleibt ein Dorfbewohner nach DestroyUnit");
        if (Regel() != -1)
            verstoesse.Add($"{wer}: ohne Dorfbewohner, aber mit stehendem TC gilt das Spiel als verloren");

        // Neue Regel (Dead-End): 0 Dorf + 0 Soldat + Nahrung unter den Dorfkosten
        // (25) und kein Markt => verloren, selbst wenn das TC noch steht — denn
        // dann ist nichts mehr herzustellen. Mit Nahrung >= 25 geht es weiter.
        int foodVorher = w.P1.Resources[Resource.Food];
        w.P1.Resources.Remove(Resource.Food, foodVorher);   // Nahrung -> 0
        if (Regel() != 0)
            verstoesse.Add($"{wer}: 0 Dorf, 0 Soldat, Nahrung 0, TC stehend, kein Markt -> gilt nicht als Dead-End-Verlust");
        w.P1.Resources.Add(Resource.Food, foodVorher);      // wiederherstellen
        if (Regel() != -1)
            verstoesse.Add($"{wer}: 0 Dorf, 0 Soldat, aber Nahrung genug für ein neues Dorf -> gilt fälschlich als verloren");

        // Jetzt kommt das TC weg.
        var tc = w.Map.Buildings.FirstOrDefault(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter)
            ?? throw new InvalidOperationException("kein Stadtzentrum von P1 gefunden");
        w.Call("DestroyBuilding", tc);
        if (Regel() != 0)
            verstoesse.Add($"{wer}: ohne Dorfbewohner UND ohne TC gilt das Spiel immer noch nicht als verloren");

        // CheckDefeat() soll die End-Anzeige exakt ein einziges Mal auslösen:
        // der erste Aufruf setzt _gameOverShown=true und schreibt die HUD-Meldung,
        // jeder weitere Aufruf muss mit 'if (_gameOverShown) return;' abbrechen.
        w.Call("CheckDefeat");
        string meldung = (string)w.Get("hudMessage") ?? "";
        if (meldung == "")
            verstoesse.Add($"{wer}: CheckDefeat hat keine End-Meldung gesetzt");
        bool guard = (bool)Screen_of(w).GetType().GetField("_gameOverShown",
            BindingFlags.NonPublic | BindingFlags.Instance)
            .GetValue(Screen_of(w));
        if (!guard)
            verstoesse.Add($"{wer}: _gameOverShown wurde nicht gesetzt — GameOverScreen würde doppelt gebaut");
        w.Call("CheckDefeat");
        // Zweite Aufrufe müssen überspringen: der Guard ist der einzige Nachweis,
        // denn ShowHudMessage überschreibt die Meldung sonst noch einmal (und
        // ScreenManager.AddScreen würde denselben Screen doppelt schieben).

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Leute+TC => weiter; nur TC weg => noch weiter; beides weg => verloren (Meldung: \"{meldung}\")");
    }

    // Spielstand (SV3): mitten im Spiel speichern, über JSON laden und weiterspielen. Die
    // geladene Welt muss genau so weitermachen wie die, aus der sie kam: dasselbe Haus wird zur
    // selben Zeit fertig, dieselben Dorfbewohner sammeln dasselbe Holz und stehen am Ende an
    // derselben Stelle. Dazu prüft die Gruppe, was der Spielbildschirm selbst einträgt
    // (Spielzeit, KI, Kamera) - und dass die Kamera auch in einem doppelt so großen Fenster auf
    // denselben Weltpunkt zeigt. Mit AOE_SPIELSTAND_DATEI schreibt sie den Spielstand von Karte 1
    // dorthin; checks/sv_laden.py startet damit das echte Spiel (--laden).
    internal static void Speichern(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Spielstand";
        int vorher = verstoesse.Count;
        var a = new Welt();
        // Ohne Raubtiere: sie würfeln ihre Schritte in jeder Welt anders, und ein Biss in nur einer der
        // beiden Welten sah wie ein Ladefehler aus (2026-12-25)
        for (int x = 0; x < a.Map.Width; x++)
            for (int y = 0; y < a.Map.Height; y++)
                if (a.Map.GetTile(x, y) is { Food: FoodSource.Boar or FoodSource.Bear or FoodSource.Wolf } t)
                {
                    t.Food = FoodSource.None;
                    t.Animal = null;
                    t.ResourceType = null;
                    t.ResourceAmount = 0;
                }
        a.Map.RebuildWildAnimals();
        var arbeiter = a.Dorfbewohner().ToList();
        a.Waehle(arbeiter.Take(2).ToList());
        a.Call("PlaceBuilding", BuildingType.LumberCamp, a.Bauplatz(BuildingType.LumberCamp, arbeiter[0], 3, waldImUmkreis: 5));
        var lager = a.Map.Buildings.Last();
        a.Waehle(arbeiter.Skip(2).ToList());
        a.Call("PlaceBuilding", BuildingType.House, a.Bauplatz(BuildingType.House, arbeiter[2], 5));
        var haus = a.Map.Buildings.Last();
        a.LaufeBis(() => false, 12f);
        if (lager.IsComplete || haus.IsComplete)
        {
            verstoesse.Add($"{wer}: nach 12 s schon fertig - der Ablauf speichert zu spät");
            return;
        }

        // Was der Spielbildschirm selbst einträgt; die Kamera blickt auf die Kartenmitte
        var fenster = new Rectangle(0, 0, 1920, 1080);
        a.Set("screenBounds", fenster);
        a.Set("_gameSeconds", 1234.5);
        a.Set("animationTime", 77.25f);
        a.Set("_aiProfile", AoE.Core.Ai.AiProfile.Sparta);
        float zoom = 1.7f * (float)a.Prop("ZoomScale");
        var mitte = new Vector2(a.Map.Width * a.Map.TileSize / 2f, a.Map.Height * a.Map.TileSize / 2f);
        Vector2 Blick(Rectangle f, float z, int frei)
            => new Vector2(f.Width / (2f * z), (int)Welt.Konstante("HUD_TOP_HEIGHT") / z + frei / (2f * z));
        a.Set("cameraZoom", zoom);
        a.Set("cameraPosition", Blick(fenster, zoom, (int)a.Prop("FreeHeight")) - mitte);

        var stand = (SaveGame)a.Call("CaptureSave");
        if (stand.GameSeconds != 1234.5 || stand.AnimationTime != 77.25f)
            verstoesse.Add($"{wer}: Spielzeit {stand.GameSeconds} / Takt {stand.AnimationTime} statt 1234.5 / 77.25");
        if (stand.AiDifficulty != 2 || !stand.AiEnabled || stand.BothSidesAi)
            verstoesse.Add($"{wer}: KI {stand.AiDifficulty}, an {stand.AiEnabled}, beide {stand.BothSidesAi} statt 2 (This is Sparta), an, nur Gegner");
        if (Math.Abs((DateTime.Now - stand.SavedAt).TotalMinutes) > 1)
            verstoesse.Add($"{wer}: Speicherzeit {stand.SavedAt} ist nicht jetzt");
        if (Math.Abs(stand.RelativeZoom - 1.7f) > 0.001f)
            verstoesse.Add($"{wer}: relativer Zoom {stand.RelativeZoom} statt 1.7");
        if (Vector2.Distance(new Vector2(stand.CameraCenterX, stand.CameraCenterY), mitte) > 0.5f)
            verstoesse.Add($"{wer}: Kameramitte ({stand.CameraCenterX}, {stand.CameraCenterY}) statt der Kartenmitte {mitte}");
        if (stand.Units.Count != a.Map.Units.Count || stand.Buildings.Count != a.Map.Buildings.Count)
            verstoesse.Add($"{wer}: {stand.Units.Count} Einheiten / {stand.Buildings.Count} Gebäude statt {a.Map.Units.Count} / {a.Map.Buildings.Count}");

        string json = SaveGameStore.Serialize(stand);
        var datei = Environment.GetEnvironmentVariable("AOE_SPIELSTAND_DATEI");
        if (!string.IsNullOrEmpty(datei) && karte == 1)
            new SaveGameStore(datei).Save(stand);

        var b = new Welt(SaveGameStore.Deserialize(json));
        if ((double)b.Get("_gameSeconds") != 1234.5 || (float)b.Get("animationTime") != 77.25f)
            verstoesse.Add($"{wer}: geladen läuft die Spielzeit bei {b.Get("_gameSeconds")} / {b.Get("animationTime")}");
        if (!ReferenceEquals(b.Get("_aiProfile"), AoE.Core.Ai.AiProfile.Sparta))
            verstoesse.Add($"{wer}: geladen ist die KI nicht mehr „This is Sparta“");

        // Kamera: im selben Fenster dieselbe, im doppelt so großen derselbe Weltpunkt in der Mitte
        b.Set("screenBounds", fenster);
        b.Call("RestoreCamera", stand);
        if (Math.Abs((float)b.Get("cameraZoom") - zoom) > 0.001f
            || Vector2.Distance((Vector2)b.Get("cameraPosition"), (Vector2)a.Get("cameraPosition")) > 0.5f)
            verstoesse.Add($"{wer}: geladene Kamera {b.Get("cameraPosition")} / Zoom {b.Get("cameraZoom")} statt {a.Get("cameraPosition")} / {zoom}");
        var gross = new Rectangle(0, 0, 3840, 2160);
        b.Set("screenBounds", gross);
        b.Call("RestoreCamera", stand);
        float zoomGross = (float)b.Get("cameraZoom");
        var blickGross = Blick(gross, zoomGross, (int)b.Prop("FreeHeight")) - (Vector2)b.Get("cameraPosition");
        if (Math.Abs(zoomGross - 1.7f * (float)b.Prop("ZoomScale")) > 0.001f || Vector2.Distance(blickGross, mitte) > 0.5f)
            verstoesse.Add($"{wer}: im großen Fenster Zoom {zoomGross}, Mitte {blickGross} statt {1.7f * (float)b.Prop("ZoomScale")}, {mitte}");

        // Weiterspielen: beide Welten bis das Haus steht, dann noch 90 s - lang genug, dass das
        // Lager fertig wird und Holz ankommt; erst damit vergleicht der Ablauf auch das Sammeln
        int holzBeimSpeichern = a.P1.Resources[Resource.Wood];
        var hausB = b.Map.Buildings[a.Map.Buildings.IndexOf(haus)];
        float tA = a.LaufeBis(() => haus.IsComplete, 60f);
        float tB = b.LaufeBis(() => hausB.IsComplete, 60f);
        if (!haus.IsComplete || !hausB.IsComplete || Math.Abs(tA - tB) > 0.05f)
            verstoesse.Add($"{wer}: das Haus wird ohne Laden nach {tA:0.00} s fertig ({haus.IsComplete}), geladen nach {tB:0.00} s ({hausB.IsComplete})");
        a.LaufeBis(() => false, 90f);
        b.LaufeBis(() => false, 90f);
        if (a.P1.Resources[Resource.Wood] <= holzBeimSpeichern)
            verstoesse.Add($"{wer}: in 90 s kam kein Holz an ({a.P1.Resources[Resource.Wood]}) - der Ablauf vergleicht das Sammeln nicht");
        var lagerB = b.Map.Buildings[a.Map.Buildings.IndexOf(lager)];
        if (lager.IsComplete != lagerB.IsComplete)
            verstoesse.Add($"{wer}: das Holzfällerlager ist ohne Laden {(lager.IsComplete ? "fertig" : "nicht fertig")}, geladen nicht");
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            if (a.P1.Resources[r] != b.P1.Resources[r])
                verstoesse.Add($"{wer}: nach dem Weiterspielen {r} {a.P1.Resources[r]} ohne Laden, {b.P1.Resources[r]} geladen");
        for (int i = 0; i < a.Map.Units.Count; i++)
        {
            var (ua, ub) = (a.Map.Units[i], b.Map.Units[i]);
            if (ua.OwnerId == 0 && Vector2.Distance(ua.Position, ub.Position) > 1f)
                verstoesse.Add($"{wer}: Einheit {i} steht ohne Laden bei {ua.Position}, geladen bei {ub.Position}");
        }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: geladen wie gespeichert - Haus nach {tB:0.0} s, Holz {b.P1.Resources[Resource.Wood]}, Kamera auch im großen Fenster");
    }
}
