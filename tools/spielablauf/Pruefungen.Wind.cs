using System.Reflection;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;

static partial class Pruefungen
{
    // Fahne und Windrad (C6a): das Fahnentuch steht am Mast fest und schlägt zum freien
    // Ende hin aus, höchstens eine Ausschlagbreite, und es bewegt sich mit der Zeit;
    // das Windrad dreht sich gleichmäßig mit MILL_SAIL_SPEED.
    internal static void FahneUndWindrad(List<string> verstoesse)
    {
        const string wer = "Fahne und Windrad";
        int vorher = verstoesse.Count;
        var w = new Welt();
        float Welle(float frei, float zeit) => (float)w.Call("FlagWave", frei, zeit);
        float Winkel(float zeit) => (float)w.Call("MillSailAngle", zeit);
        float amMast = 0f, amEnde = 0f, mitte = 0f;
        for (float t = 0f; t < 3f; t += 0.02f)
        {
            amMast = Math.Max(amMast, Math.Abs(Welle(0f, t)));
            amEnde = Math.Max(amEnde, Math.Abs(Welle(1f, t)));
            mitte = Math.Max(mitte, Math.Abs(Welle(0.5f, t)));
        }
        if (amMast > 0.001f)
            verstoesse.Add($"{wer}: das Tuch bewegt sich am Mast ({amMast:0.000})");
        if (amEnde < 0.95f || amEnde > 1.001f)
            verstoesse.Add($"{wer}: das freie Ende schlägt bis {amEnde:0.00} aus statt bis 1");
        if (!(mitte > amMast && mitte < amEnde))
            verstoesse.Add($"{wer}: zur Tuchmitte hin wächst der Ausschlag nicht ({amMast:0.00} < {mitte:0.00} < {amEnde:0.00})");
        if (Math.Abs(Welle(1f, 0f) - Welle(1f, 0.1f)) < 0.05f)
            verstoesse.Add($"{wer}: die Fahne steht still ({Welle(1f, 0f):0.00} -> {Welle(1f, 0.1f):0.00} in 0,1 s)");
        float speed = (float)typeof(RTSGameplayScreen).GetField("MILL_SAIL_SPEED", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
        float a0 = Winkel(1f), a1 = Winkel(2f);
        float schritt = (a1 - a0 + MathHelper.TwoPi) % MathHelper.TwoPi;
        if (speed <= 0f || Math.Abs(schritt - speed % MathHelper.TwoPi) > 0.001f)
            verstoesse.Add($"{wer}: das Windrad dreht sich in 1 s um {schritt:0.000} statt {speed:0.000}");
        for (float t = 0f; t < 60f; t += 0.7f)
            if (Winkel(t) < 0f || Winkel(t) >= MathHelper.TwoPi)
            {
                verstoesse.Add($"{wer}: Drehwinkel {Winkel(t):0.00} außerhalb 0 bis 2π");
                break;
            }
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Tuch am Mast fest, am Ende bis {amEnde:0.00} Ausschlag, Windrad {speed:0.0} rad/s");
    }

    // Wind (G9): Böen ziehen von links über das Land, dieselben wie über den Weizen
    // (WheatWind in Weizen.fx), und die Bäume wiegen sich darin - jeder für sich, im
    // Mittel mit dem Wind geneigt. SwayStrips schneidet ein Baumbild in Streifen, die
    // lückenlos aneinanderschließen: der Fuß steht, die Spitze schwingt aus.
    internal static void WindProbe(List<string> verstoesse)
    {
        const string wer = "Wind";
        int vorher = verstoesse.Count;

        // Gust rechnet genau wie gust in WheatWind
        static float Welle(Vector2 p, float t, Vector2 d, float lambda)
            => MathF.Pow(MathF.Max(MathF.Sin((Vector2.Dot(p, Vector2.Normalize(d)) - 1.2f * t) * MathF.Tau / lambda), 0f), 3f);
        float groessteAbweichung = 0f;
        for (float x = -3f; x <= 30f; x += 1.7f)
            for (float y = -2f; y <= 20f; y += 2.3f)
                for (float t = 0f; t <= 40f; t += 3.1f)
                {
                    var p = new Vector2(x, y);
                    float soll = MathF.Max(Welle(p, t, new Vector2(1f, 0.2f), 4f), Welle(p, t, new Vector2(1f, 0.5f), 6f))
                                 * (0.7f + 0.3f * MathF.Sin(0.4f * t));
                    float ist = Wind.Gust(p, t);
                    if (ist < 0f || ist > 1f)
                    {
                        verstoesse.Add($"{wer}: Gust({x:0.0}, {y:0.0}, t={t:0.0}) = {ist:0.000} liegt nicht zwischen 0 und 1");
                        return;
                    }
                    groessteAbweichung = MathF.Max(groessteAbweichung, MathF.Abs(ist - soll));
                }
        if (groessteAbweichung > 0.001f)
            verstoesse.Add($"{wer}: Gust weicht bis {groessteAbweichung:0.0000} von der Rechnung in WheatWind ab - Weizen und Bäume liefen nicht in denselben Böen");

        // TreeSway: in den Grenzen, stetig, im Mittel mit dem Wind, jeder Baum anders
        var baum = new Vector2(12.3f, 7.8f);
        float summe = 0f, kleinste = float.MaxValue, groesste = float.MinValue;
        int bilder = 0;
        for (float t = 0f; t < 120f; t += 1f / 60f, bilder++)
        {
            float s = Wind.TreeSway(baum, t, 4711);
            if (MathF.Abs(s) > 0.05f)
            {
                verstoesse.Add($"{wer}: TreeSway {s:0.000} bei t={t:0.00} - höchstens 0,05 erlaubt");
                break;
            }
            float naechstes = Wind.TreeSway(baum, t + 1f / 60f, 4711);
            if (MathF.Abs(naechstes - s) > 0.004f)
            {
                verstoesse.Add($"{wer}: TreeSway springt bei t={t:0.00} von {s:0.000} auf {naechstes:0.000} in einem Bild");
                break;
            }
            summe += s;
            kleinste = MathF.Min(kleinste, s);
            groesste = MathF.Max(groesste, s);
        }
        if (summe / bilder <= 0.002f)
            verstoesse.Add($"{wer}: im Mittel neigt sich der Baum nicht mit dem Wind nach rechts ({summe / bilder:0.0000})");
        if (groesste - kleinste < 0.015f)
            verstoesse.Add($"{wer}: der Baum schwingt kaum ({kleinste:0.000} bis {groesste:0.000})");
        if (Wind.TreeSway(baum, 33.3f, 4711) != Wind.TreeSway(baum, 33.3f, 4711))
            verstoesse.Add($"{wer}: TreeSway liefert bei gleichen Eingaben verschiedene Werte");
        int verschieden = 0;
        for (float t = 0f; t < 10f; t += 0.5f)
            if (MathF.Abs(Wind.TreeSway(baum, t, 4711) - Wind.TreeSway(baum, t, 90210)) > 0.002f)
                verschieden++;
        if (verschieden < 5)
            verstoesse.Add($"{wer}: zwei Bäume an derselben Stelle schwingen gleich - look ändert nichts");

        // SwayStrips: lückenlos, Fuß fest, Spitze ausgelenkt
        var ziel = new Rectangle(100, 200, 60, 120);
        var streifen = Wind.SwayStrips(ziel, 64, 128, 0.04f).ToList();
        if (streifen.Count != Wind.TREE_STRIPS)
            verstoesse.Add($"{wer}: {streifen.Count} Streifen statt {Wind.TREE_STRIPS}");
        else
        {
            int oben = 0;
            float hoch = ziel.Height / 128f;
            foreach (var (quelle, lage, mass) in streifen)
            {
                if (quelle.X != 0 || quelle.Width != 64 || quelle.Y != oben)
                {
                    verstoesse.Add($"{wer}: Streifen {quelle} schließt nicht an (erwartet X 0, Breite 64, Y {oben})");
                    break;
                }
                if (MathF.Abs(lage.Y - (ziel.Y + oben * hoch)) > 0.01f)
                {
                    verstoesse.Add($"{wer}: Streifen ab Bildzeile {oben} liegt bei y {lage.Y:0.00} statt {ziel.Y + oben * hoch:0.00}");
                    break;
                }
                if (MathF.Abs(mass.X - 60f / 64f) > 0.001f || MathF.Abs(mass.Y - hoch) > 0.001f)
                {
                    verstoesse.Add($"{wer}: Streifen ab Bildzeile {oben} mit Maßstab {mass} statt ({60f / 64f:0.000}, {hoch:0.000})");
                    break;
                }
                float mitte = 1f - (oben + quelle.Height / 2f) / 128f;   // Höhe über dem Fuß
                float soll = ziel.X + 0.04f * ziel.Height * MathF.Pow(mitte, 1.5f);
                if (MathF.Abs(lage.X - soll) > 0.05f)
                {
                    verstoesse.Add($"{wer}: Streifen ab Bildzeile {oben} bei x {lage.X:0.00} statt {soll:0.00} - die Biegung folgt nicht h^1,5");
                    break;
                }
                oben += quelle.Height;
            }
            if (oben != 128)
                verstoesse.Add($"{wer}: die Streifen decken {oben} von 128 Bildzeilen");
        }
        if (Wind.SwayStrips(ziel, 64, 128, 0f).Any(s => MathF.Abs(s.Position.X - ziel.X) > 0.001f))
            verstoesse.Add($"{wer}: ohne Wind sind die Streifen verschoben");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Böen wie über dem Weizen, Bäume neigen sich im Mittel mit dem Wind ({kleinste:0.000} bis {groesste:0.000}), Streifen lückenlos");
    }
}
