using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Resource = AoE.Core.Entities.Resource;

static partial class Pruefungen
{
    // Wegkarte (C16): welche Kacheln der Wege-Shader als Weg zeichnet (RoadDrawnAt) und wie
    // RoadDrawData schräge Lücken auffüllt - der Shader verbindet nur gerade Nachbarn.
    internal static void Wegkarte(int karte, List<string> verstoesse)
    {
        var wer = $"Karte {karte}, Wegkarte";
        int vorher = verstoesse.Count;
        var w = new Welt();
        // Ein freier 5x5-Fleck Wiese
        (int X, int Y)? fleck = null;
        for (int y = 2; fleck == null && y < w.Map.Height - 7; y++)
            for (int x = 2; fleck == null && x < w.Map.Width - 7; x++)
            {
                bool frei = true;
                for (int dx = 0; frei && dx < 5; dx++)
                    for (int dy = 0; frei && dy < 5; dy++)
                    {
                        var t = w.Map.GetTile(x + dx, y + dy);
                        frei = t.Type == TileType.Grassland && string.IsNullOrEmpty(t.Building) && !t.Farm
                               && t.ResourceType == null && t.Food == FoodSource.None && t.RoadLevel == 0;
                    }
                if (frei)
                    fleck = (x, y);
            }
        if (fleck is not { } f)
        {
            Console.WriteLine($"      {wer}: kein freier Fleck - übersprungen");
            return;
        }
        bool gezeichnet(int dx, int dy) => (bool)w.Call("RoadDrawnAt", f.X + dx, f.Y + dy);
        AgeOfEvolutions.Core.Data.Tile kachel(int dx, int dy) => w.Map.GetTile(f.X + dx, f.Y + dy);

        // RoadDrawnAt: Weg auf Wiese ja; ein Schaf darauf stört nicht; Gold, Feld und Gebäude nicht
        kachel(0, 0).RoadLevel = 1;
        if (!gezeichnet(0, 0))
            verstoesse.Add($"{wer}: ein Weg auf der Wiese wird nicht gezeichnet");
        if (gezeichnet(1, 0))
            verstoesse.Add($"{wer}: Wiese ohne Weg-Stufe wird als Weg gezeichnet");
        kachel(0, 0).Food = FoodSource.Sheep;
        kachel(0, 0).ResourceType = Resource.Food;
        if (!gezeichnet(0, 0))
            verstoesse.Add($"{wer}: ein Schaf auf dem Weg unterbricht ihn");
        kachel(0, 0).Food = FoodSource.None;
        kachel(0, 0).ResourceType = null;
        kachel(4, 4).RoadLevel = 1;
        kachel(4, 4).ResourceType = Resource.Gold;
        if (gezeichnet(4, 4))
            verstoesse.Add($"{wer}: auf einer Goldkachel wird ein Weg gezeichnet");
        kachel(4, 4).ResourceType = null;
        kachel(4, 4).Farm = true;
        if (gezeichnet(4, 4))
            verstoesse.Add($"{wer}: auf einem Feld wird ein Weg gezeichnet");
        kachel(4, 4).Farm = false;
        kachel(4, 4).RoadLevel = 0;

        // RoadDrawData: (0, 0) und (1, 1) nur schräg benachbart - (1, 0) wird aufgefüllt;
        // (2, 3) und (3, 2) schräg nach rechts oben, (3, 3) ist ein Gebäude - dann (2, 2)
        kachel(1, 1).RoadLevel = 1;
        kachel(2, 3).RoadLevel = 1;
        kachel(3, 2).RoadLevel = 1;
        w.Map.AddBuilding(f.X + 3, f.Y + 3, "Palisadenmauer", 0, 1);
        w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
        w.Call("UpdateGroundMemory", true);
        var gesehen = (Color[])w.Get("_roadMapData");
        var zeichnen = (Color[])w.Call("RoadDrawData");
        int i(int dx, int dy) => (f.Y + dy) * w.Map.Width + f.X + dx;
        if (gesehen[i(1, 0)].R > 10 || gesehen[i(3, 3)].G < 250)
            verstoesse.Add($"{wer}: _roadMapData stimmt nicht (Lücke {gesehen[i(1, 0)].R}, Gebäude {gesehen[i(3, 3)].G})");
        if (zeichnen[i(1, 0)].R < 250 || zeichnen[i(0, 1)].R > 10)
            verstoesse.Add($"{wer}: die schräge Lücke (0,0)-(1,1) ist nicht über (1,0) gefüllt");
        if (zeichnen[i(2, 2)].R < 250 || zeichnen[i(3, 3)].R > 10)
            verstoesse.Add($"{wer}: die Lücke (2,3)-(3,2) ist nicht über (2,2) gefüllt (dort, wo kein Gebäude steht)");
        if (gesehen[i(2, 2)].R > 10)
            verstoesse.Add($"{wer}: RoadDrawData hat das Gesehene (_roadMapData) verändert");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Wiese ja, Schaf stört nicht, Gold und Feld nicht, schräge Lücken über die freie Kachel gefüllt");
    }
}
