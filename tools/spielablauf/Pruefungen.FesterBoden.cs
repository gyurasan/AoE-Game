using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;

static partial class Pruefungen
{
    // Fester Boden (G15). Der Nutzer (2026-10-17): „gras und pfäde dürfen sich nicht mehr ändern
    // wenn sie mal erstelt sind. Über gras kann nur noch der Pfad oder Strassen gelegt werden. Aber
    // Gras in ein anderes Gras nicht“. Das hohe Gras (TallGrassAt) und das Lebendbild des
    // Bodenshaders (UpdateGroundMemory) bleiben, während Tiere wandern, Tritte vergehen, Bäume
    // fallen und Minen leer werden; nur ein Pfad, ein Weg, ein Gebäude oder ein Feld legt sich darüber.
    internal static void FesterBoden(int karte, List<string> verstoesse)
    {
        var wer = $"Karte {karte}, Fester Boden";
        int vorher = verstoesse.Count;
        var w = new Welt();
        int breite = w.Map.Width, hoehe = w.Map.Height;
        float hoch(int x, int y) => (float)w.Call("TallGrassAt", x, y);
        Color[] bild()
        {
            w.Call("UpdateGroundMemory", true);
            return (Color[])((Color[])w.Get("_groundLiveData")).Clone();
        }
        int idx(int x, int y) => y * breite + x;
        bool bedeckt(Tile t) => t.IsPath || t.RoadLevel >= 1 || !string.IsNullOrEmpty(t.Building) || t.Farm;

        // 1) Zwei Minuten Spiel: die Tiere wandern, auch durchs hohe Gras - der Boden bleibt
        var anfang = bild();
        var tiereVorher = new HashSet<(int, int)>();
        for (int x = 0; x < breite; x++)
            for (int y = 0; y < hoehe; y++)
                if (w.Map.GetTile(x, y).Food.IsWild())
                    tiereVorher.Add((x, y));
        w.LaufeBis(() => false, 120f);
        var danach = bild();
        int gewandert = 0, geaendert = 0;
        (int, int)? erstes = null;
        for (int x = 0; x < breite; x++)
            for (int y = 0; y < hoehe; y++)
            {
                var t = w.Map.GetTile(x, y);
                if (t.Food.IsWild() != tiereVorher.Contains((x, y)))
                    gewandert++;
                if (bedeckt(t))
                    continue;
                var a = anfang[idx(x, y)];
                var b = danach[idx(x, y)];
                if (a.R != b.R || a.G != b.G || a.A != b.A)
                {
                    geaendert++;
                    erstes ??= (x, y);
                }
            }
        if (gewandert == 0)
            verstoesse.Add($"{wer}: in zwei Minuten ist kein Tier gewandert - Prüfung ohne Wirkung");
        if (geaendert > 0)
            verstoesse.Add($"{wer}: in zwei Minuten änderte sich der Boden auf {geaendert} Kacheln ohne Pfad, Weg, Gebäude oder Feld, "
                           + $"etwa bei {erstes} (Tiere wanderten auf {gewandert} Kacheln)");

        // Wiesenkacheln mit hohem Gras, frei von allem, was darüberliegt
        var frei = new List<(int X, int Y)>();
        for (int x = 2; x < breite - 2; x++)
            for (int y = 2; y < hoehe - 2; y++)
            {
                var t = w.Map.GetTile(x, y);
                if (t.Type == TileType.Grassland && t.GroundType == TileType.Grassland && !bedeckt(t) && t.Wear <= 0f
                    && t.Food == FoodSource.None && t.ResourceType == null && hoch(x, y) > 0.3f)
                    frei.Add((x, y));
            }
        if (frei.Count < 4)
        {
            Console.WriteLine($"      {wer}: zu wenig hohes Gras auf der Karte - Teil 2 bis 4 übersprungen");
        }
        else
        {
            // 2) Fünf Tritte ändern nichts, der sechste legt einen Pfad darüber, und der bleibt
            var (px, py) = frei[0];
            float grasVorher = hoch(px, py);
            var farbeVorher = bild()[idx(px, py)];
            for (int i = 0; i < 5; i++)
                w.Map.Trample(px, py);
            var fuenf = bild()[idx(px, py)];
            if (Math.Abs(hoch(px, py) - grasVorher) > 0.001f || fuenf != farbeVorher)
                verstoesse.Add($"{wer}: fünf Tritte bei ({px},{py}) änderten das Gras ({grasVorher:0.00} -> {hoch(px, py):0.00}, {farbeVorher} -> {fuenf})");
            w.Map.Trample(px, py);
            var pfad = bild()[idx(px, py)];
            if (hoch(px, py) > 0.001f || pfad.R < 250)
                verstoesse.Add($"{wer}: nach sechs Tritten bei ({px},{py}) kein Pfad (Gras {hoch(px, py):0.00}, rot {pfad.R})");
            w.Map.RegrowGrass(TileMap.WEAR_REGROW_SECONDS * 10f);
            var spaeter = bild()[idx(px, py)];
            if (spaeter != pfad)
                verstoesse.Add($"{wer}: der Pfad bei ({px},{py}) wuchs wieder zu ({pfad} -> {spaeter})");

            // 3) Ein Tier im hohen Gras drückt es nicht weg
            var (tx, ty) = frei[1];
            float grasTier = hoch(tx, ty);
            var farbeTier = bild()[idx(tx, ty)];
            w.Map.GetTile(tx, ty).Food = FoodSource.Sheep;
            if (Math.Abs(hoch(tx, ty) - grasTier) > 0.001f || bild()[idx(tx, ty)] != farbeTier)
                verstoesse.Add($"{wer}: ein Schaf bei ({tx},{ty}) drückte das hohe Gras weg ({grasTier:0.00} -> {hoch(tx, ty):0.00})");
            w.Map.GetTile(tx, ty).Food = FoodSource.None;

            // 4) Ein Weg legt sich über das Gras, auch über einen Pfad - darunter nur niedergetretenes
            //    Gras (rot 0,35), die Kante zeichnet der Weg selbst (C16)
            var (sx, sy) = frei[2];
            w.Map.GetTile(sx, sy).RoadLevel = 1;
            if (hoch(sx, sy) > 0.001f || bild()[idx(sx, sy)].R != 0)
                verstoesse.Add($"{wer}: unter dem Weg bei ({sx},{sy}) wächst noch hohes Gras ({hoch(sx, sy):0.00}) oder steht ein Pfad");
            for (int i = 0; i < 6; i++)
                w.Map.Trample(sx, sy);
            byte unterWeg = bild()[idx(sx, sy)].R;
            if (unterWeg < 80 || unterWeg > 92)
                verstoesse.Add($"{wer}: unter dem Weg mit Pfad bei ({sx},{sy}) rot {unterWeg}, erwartet 0,35 (~89)");

            // 5) Ein Beerenbusch verdeckt das hohe Gras
            var (bx, by) = frei[3];
            w.Map.GetTile(bx, by).Food = FoodSource.Berries;
            if (hoch(bx, by) > 0.001f)
                verstoesse.Add($"{wer}: unter dem Beerenbusch bei ({bx},{by}) wächst hohes Gras ({hoch(bx, by):0.00})");
            w.Map.GetTile(bx, by).Food = FoodSource.None;
        }

        // 6) Ein gefällter Baum und eine leere Mine lassen den Boden, wie er war
        var vorFall = bild();
        Tile wald = null, mine = null;
        for (int x = 0; x < breite && (wald == null || mine == null); x++)
            for (int y = 0; y < hoehe; y++)
            {
                var t = w.Map.GetTile(x, y);
                if (wald == null && t.Type == TileType.Forest)
                    wald = t;
                else if (mine == null && t.Type is TileType.Mountain or TileType.GoldMine)
                    mine = t;
            }
        foreach (var quelle in new[] { wald, mine })
        {
            if (quelle == null)
                continue;
            var art = quelle.Type;
            w.Map.ClearResource(quelle);
            var nach = bild()[idx(quelle.X, quelle.Y)];
            if (quelle.Type != TileType.Grassland)
                verstoesse.Add($"{wer}: {art} bei ({quelle.X},{quelle.Y}) wurde nach dem Abbau nicht Wiese - Prüfung ohne Wirkung");
            else if (nach != vorFall[idx(quelle.X, quelle.Y)] || hoch(quelle.X, quelle.Y) > 0.001f)
                verstoesse.Add($"{wer}: nach dem Abbau von {art} bei ({quelle.X},{quelle.Y}) änderte sich der Boden "
                               + $"({vorFall[idx(quelle.X, quelle.Y)]} -> {nach}, hohes Gras {hoch(quelle.X, quelle.Y):0.00})");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: zwei Minuten mit Tieren ({gewandert} Kacheln gewandert) ohne Änderung, fünf Tritte "
                              + "unsichtbar, der sechste ein Pfad, der bleibt, Schaf und Abbau ändern nichts, Weg und Beerenbusch verdecken das Gras");
    }
}
