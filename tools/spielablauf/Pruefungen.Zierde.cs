using System.Reflection;
using System.Runtime.CompilerServices;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;

static partial class Pruefungen
{
    private static MethodInfo ZierdeMethode(string name)
        => typeof(RTSGameplayScreen).GetMethod(name, BindingFlags.NonPublic | BindingFlags.Static)
           ?? throw new InvalidOperationException($"RTSGameplayScreen.{name} nicht gefunden - umbenannt?");

    // Zierde der oberen Leiste (Nutzer 2026-12-23): zu jeder Landart Borte und Wappen, und bei keiner Fensterbreite
    // liegt das Wappen auf Rohstoffen oder Jahreszeit oder der Hinweis auf dem Wappen oder der Jahreszeit
    internal static void Leistenzierde(List<string> verstoesse)
    {
        const string wer = "Leistenzierde";
        int vorher = verstoesse.Count;
        var wappen = ZierdeMethode("CrestRect");
        var text = ZierdeMethode("TopTextSpot");
        int mit = 0, ohne = 0, daneben = 0, darunter = 0;
        foreach (var land in new[] { "europa", "aegypten", "wiking" })
        {
            const string ordner = "AgeOfEvolutions/AgeOfEvolutions.Core/Content/";
            var mgcb = File.ReadAllText(ordner + "AgeOfEvolutions.mgcb");
            foreach (var bild in new[] { $"Leiste/borte_{land}.png", $"Leiste/wappen_{land}.png" })
                if (!File.Exists(ordner + bild) || !mgcb.Contains("/build:" + bild))
                    verstoesse.Add($"{wer}: {bild} fehlt im Ordner oder in der mgcb-Datei");
            if (!File.Exists(ordner + $"Leiste/wappen_{land}.png"))
                continue;
            // Breite und Höhe stehen im Kopf der PNG-Datei
            var kopf = File.ReadAllBytes(ordner + $"Leiste/wappen_{land}.png");
            int b = kopf[18] << 8 | kopf[19], h = kopf[22] << 8 | kopf[23];
            for (int schirm = 800; schirm <= 3840; schirm += 16)
                foreach (float jahreszeit in new[] { 300f, 500f })       // so breit ist rechts Jahreszeit und Bevölkerung
                    foreach (float textBreite in new[] { 120f, 330f, 620f })
                    {
                        const float rohstoffe = 530f;
                        float rechts = schirm - jahreszeit;
                        var rect = (Rectangle)wappen.Invoke(null, new object[] { b, h, schirm, rohstoffe, rechts - 12 })!;
                        if (rect.IsEmpty)
                            ohne++;
                        else
                        {
                            mit++;
                            if (rect.Left < rohstoffe || rect.Right > rechts - 12 || Math.Abs(rect.Center.X - schirm / 2) > 1)
                                verstoesse.Add($"{wer}: Wappen {land} bei {schirm} Punkten auf {rect}, frei ist {rohstoffe} bis {rechts - 12}");
                        }
                        var ort = (ITuple)text.Invoke(null, new object[] { new Vector2(textBreite, 24), rect, schirm, rechts, 16f })!;
                        var pos = (Vector2)ort[0]!;
                        bool unten = (bool)ort[1]!;
                        if (rect.IsEmpty)
                            continue;
                        if (unten) darunter++; else daneben++;
                        var flaeche = new Rectangle((int)pos.X, (int)pos.Y, (int)textBreite, 24);
                        if (flaeche.Intersects(rect) || !unten && flaeche.Right > rechts)
                            verstoesse.Add($"{wer}: Hinweis ({textBreite} breit) bei {schirm} Punkten auf {flaeche}, Wappen {rect}, Jahreszeit ab {rechts}");
                    }
        }
        if (mit == 0 || ohne == 0 || daneben == 0 || darunter == 0)
            verstoesse.Add($"{wer}: nicht alle Fälle kamen vor (mit Wappen {mit}, ohne {ohne}, Text daneben {daneben}, darunter {darunter})");
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Bilder für drei Landarten, Wappen und Hinweis überdecken bei 800 bis 3840 Punkten nichts");
    }

    // Stein- und Goldhaufen (Nutzer 2026-12-23): Blitze glimmen stetig auf und ab, jeder kommt regelmäßig, Stein
    // seltener als Gold; Splitter bleiben nah am Haufen, fliegen nie in den Boden und verschwinden unsichtbar
    internal static void HaufenGlanz(List<string> verstoesse)
    {
        const string wer = "Haufenglanz";
        int vorher = verstoesse.Count;
        var blitz = ZierdeMethode("PileGlint");
        var splitter = ZierdeMethode("PileChip");
        (float Glut, int Zyklus) B(float t, int h, int k, bool selten)
        {
            var r = (ITuple)blitz.Invoke(null, new object[] { t, h, k, selten })!;
            return ((float)r[0]!, (int)r[1]!);
        }
        const float dt = 1f / 60f;
        int gold = 0, stein = 0;
        foreach (int hash in new[] { 0, 1, 4711, 123456789, int.MaxValue })
        {
            for (int k = 0; k < 3; k++)
                foreach (bool selten in new[] { false, true })
                {
                    float hoechste = 0f, sprung = 0f;
                    var alt = B(0f, hash, k, selten);
                    int start = alt.Zyklus;
                    for (float t = dt; t < 40f; t += dt)
                    {
                        var neu = B(t, hash, k, selten);
                        sprung = Math.Max(sprung, Math.Abs(neu.Glut - alt.Glut));
                        if (neu.Zyklus != alt.Zyklus && Math.Max(neu.Glut, alt.Glut) > 0.15f)
                            verstoesse.Add($"{wer}: Blitz {k} (Hash {hash}) springt bei {t:0.00} s leuchtend an eine andere Stelle");
                        hoechste = Math.Max(hoechste, neu.Glut);
                        alt = neu;
                    }
                    if (sprung > 0.15f || hoechste < 0.95f || hoechste > 1.001f)
                        verstoesse.Add($"{wer}: Blitz {k} (Hash {hash}, selten {selten}) springt um {sprung:0.00}, hellster Wert {hoechste:0.00}");
                    if (selten) stein += alt.Zyklus - start; else gold += alt.Zyklus - start;
                }
            for (int k = 0; k < 6; k++)
                for (float t = 0f; t < 10f; t += dt)
                {
                    var r = (ITuple)splitter.Invoke(null, new object[] { t, hash, k })!;
                    var o = (Vector2)r[0]!;
                    float a = (float)r[1]!;
                    if (o.Y > 0.001f || o.Y < -0.61f || Math.Abs(o.X) > 0.56f || a < 0f || a > 1f)
                        verstoesse.Add($"{wer}: Splitter {k} (Hash {hash}) bei {t:0.00} s auf {o}, Deckkraft {a:0.00}");
                }
        }
        if (stein == 0 || gold < stein * 3 / 2)
            verstoesse.Add($"{wer}: Gold blitzt {gold}-mal, Stein {stein}-mal - Gold soll deutlich öfter blitzen");
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Blitze stetig (Gold {gold}, Stein {stein}), Splitter bleiben am Haufen");
    }
}
