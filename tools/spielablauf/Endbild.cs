using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

/// <summary>
/// Gruppe „endbild" (2026-12-18): Das Spielende zeigt ein gemaltes Bild - eins für den Sieg, eins für die
/// Niederlage. Geprüft: beide Bilder liegen im Content und in der mgcb, das Bild füllt jedes Fenster ohne
/// Ränder und ohne Verzerrung, das Spiel wählt je nach Sieger das richtige, und „Enter oder Klick" stimmt:
/// erst ein Klick, der nach dem Einblenden beginnt, führt ins Menü (wer beim Spielende noch kämpft und
/// klickt, soll das Bild nicht wegklicken).
/// </summary>
static class Endbild
{
    internal const string Ordner = "AgeOfEvolutions/AgeOfEvolutions.Core/Content/";
    const BindingFlags Alle = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    static MethodInfo Methode(Type t, string name, List<string> verstoesse)
    {
        var m = t.GetMethod(name, Alle);
        if (m == null) verstoesse.Add($"Endbild: {t.Name}.{name} fehlt");
        return m;
    }

    public static void Pruefen(List<string> verstoesse)
    {
        var typ = typeof(GameOverScreen);
        var bild = Methode(typ, "PictureAsset", verstoesse);
        var flaeche = Methode(typ, "CoverRect", verstoesse);
        var klick = Methode(typ, "ClickCloses", verstoesse);
        var ende = Methode(typeof(RTSGameplayScreen), "EndScreen", verstoesse);
        var sieg = typ.GetProperty("Victory", Alle);
        if (sieg == null) verstoesse.Add("Endbild: GameOverScreen.Victory fehlt");
        if (bild == null || flaeche == null || klick == null || ende == null || sieg == null) return;

        // 1. Zwei verschiedene Bilder, beide im Content und in der mgcb
        string siegBild = (string)bild.Invoke(null, new object[] { true }), niederlage = (string)bild.Invoke(null, new object[] { false });
        if (siegBild != "Backgrounds/sieg" || niederlage != "Backgrounds/niederlage")
            verstoesse.Add($"Endbild: falsche Bildnamen „{siegBild}“ und „{niederlage}“");
        string mgcb = File.ReadAllText(Ordner + "AgeOfEvolutions.mgcb");
        foreach (var a in new[] { siegBild, niederlage })
            if (!File.Exists(Ordner + a + ".png") || !mgcb.Contains($"/build:{a}.png"))
                verstoesse.Add($"Endbild: {a}.png fehlt im Content oder in der mgcb");

        // 2. Fensterfüllend, mittig, unverzerrt
        foreach (var (b, h) in new[] { (1920, 1080), (1280, 800), (3440, 1440), (2560, 1440), (800, 1200), (1664, 928), (1, 1) })
        {
            var r = (Rectangle)flaeche.Invoke(null, new object[] { 1664, 928, b, h });
            if (r.Left > 0 || r.Top > 0 || r.Right < b || r.Bottom < h)
                verstoesse.Add($"Endbild: bei {b}x{h} bleibt ein Rand frei ({r})");
            if (Math.Abs(r.Left + r.Right - b) > 2 || Math.Abs(r.Top + r.Bottom - h) > 2)
                verstoesse.Add($"Endbild: bei {b}x{h} nicht mittig ({r})");
            if (b > 1 && Math.Abs(r.Width / (float)r.Height - 1664f / 928f) > 0.01f)
                verstoesse.Add($"Endbild: bei {b}x{h} verzerrt ({r})");
            if (b > 1 && r.Width > b + 3 && r.Height > h + 3)
                verstoesse.Add($"Endbild: bei {b}x{h} unnötig groß ({r})");
        }

        // 3. Klicks
        static MouseState Maus(bool links) => new(400, 300, 0, links ? ButtonState.Pressed : ButtonState.Released,
            ButtonState.Released, ButtonState.Released, ButtonState.Released, ButtonState.Released);
        bool Folge(params (bool Links, bool Sichtbar)[] bilder)
        {
            var schirm = Activator.CreateInstance(typ, "t", "d", true);
            bool zu = false, vorher = bilder[0].Links;
            foreach (var (links, sichtbar) in bilder)
            {
                zu |= (bool)klick.Invoke(schirm, new object[] { Maus(links), Maus(vorher), sichtbar });
                vorher = links;
            }
            return zu;
        }
        if (!Folge((false, true), (true, true), (true, true), (false, true)))
            verstoesse.Add("Endbild: ein Klick nach dem Einblenden schließt das Bild nicht");
        if (Folge((false, true), (true, true), (true, true)))
            verstoesse.Add("Endbild: schon das Drücken schließt das Bild - das Loslassen träfe dann einen Menüeintrag");
        if (Folge((false, false), (true, false), (false, false), (false, true)))
            verstoesse.Add("Endbild: ein Klick während des Einblendens schließt das Bild");
        if (Folge((false, false), (true, false), (true, true), (false, true)))
            verstoesse.Add("Endbild: ein vor dem Einblenden begonnener Klick schließt das Bild");
        if (Folge((true, true), (false, true), (false, true)))
            verstoesse.Add("Endbild: das Loslassen einer schon vorher gedrückten Taste schließt das Bild");

        // 4. Das Spiel zeigt dem Spieler seinen Sieg und seine Niederlage
        var w = new Welt();
        foreach (int sieger in new[] { 0, 1 })
        {
            var schirm = (GameOverScreen)ende.Invoke(w.Screen, new object[] { sieger });
            if ((bool)sieg.GetValue(schirm) != (sieger == 0))
                verstoesse.Add($"Endbild: Sieger {sieger} bekommt das falsche Bild");
            string titel = (string)typ.GetField("title", Alle).GetValue(schirm), text = (string)typ.GetField("detail", Alle).GetValue(schirm);
            if (!titel.Contains((sieger == 0 ? w.P1 : w.P2).Name) || !text.Contains((sieger == 0 ? w.P2 : w.P1).Name))
                verstoesse.Add($"Endbild: Sieger {sieger}: Titel „{titel}“, Text „{text}“ nennen die Falschen");
        }
        // 5. Der Text nennt den Grund: Sackgasse, solange das Dorfzentrum steht, sonst das zerstörte Dorfzentrum
        string Grund() => (string)typ.GetField("detail", Alle).GetValue(ende.Invoke(w.Screen, new object[] { 1 }));
        string mit = Grund();
        foreach (var b in w.Map.Buildings.Where(b => b.OwnerId == 0).ToList())
            w.Map.RemoveBuilding(b);
        string ohne = Grund();
        if (!mit.Contains("keine Dorfbewohner") || !ohne.Contains("kein Dorfzentrum"))
            verstoesse.Add($"Endbild: falscher Grund - mit Dorfzentrum „{mit}“, ohne „{ohne}“");
        Console.WriteLine($"Endbild: {siegBild}, {niederlage}");
    }
}
