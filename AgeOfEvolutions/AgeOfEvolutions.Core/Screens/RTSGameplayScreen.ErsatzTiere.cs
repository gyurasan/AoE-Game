using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private Texture2D BuildBerryTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        // Durchsichtiger Grund: darunter liegt das Gras der Karte

        // Büsch: grüner Haufen mit roten Beeren
        int cx = 16, cy = 18;
        b.FillCircle(cx, cy, 8, new Color(50, 110, 40));
        b.FillCircle(cx - 2, cy - 2, 5, new Color(60, 125, 48));
        b.FillCircle(cx + 3, cy + 2, 4, new Color(45, 100, 36));

        // Beeren (kleine rote Punkte)
        for (int i = 0; i < 10; i++)
        {
            int angle = _texRng.Next(360);
            int dist = _texRng.Next(0, 6);
            int x = cx + (int)(Math.Cos(angle * Math.PI / 180) * dist);
            int y = cy + (int)(Math.Sin(angle * Math.PI / 180) * dist);
            b.Set(x, y, new Color(200, 40, 40));
            b.Set(x + 1, y, new Color(180, 30, 30));
        }
        // Glanzpunkt
        b.Set(cx - 1, cy - 3, new Color(255, 100, 100));
        return b.Build(gd);
    }

    private Texture2D BuildSheepTexture(GraphicsDevice gd)
    {
        var b = new TextureBuilder(32, 32);
        var wolle = new Color(238, 236, 228);
        var wolleUnten = new Color(212, 210, 200);
        var dunkel = new Color(92, 78, 68);
        var bein = new Color(70, 58, 52);
        var schnauze = new Color(76, 62, 54);

        // Weicher Schatten auf dem Gras (zweireihig, in der Mitte breiter)
        for (int x = 9; x <= 23; x++)
            b.Set(x, 25, new Color(56, 106, 38, 110));
        for (int x = 11; x <= 21; x++)
            b.Set(x, 26, new Color(56, 106, 38, 60));

        // Vier schmale Beine
        foreach (var lx in new[] { 11, 13, 19, 21 })
            for (int y = 19; y <= 24; y++)
                b.Set(lx, y, bein);

        // Wollkörper aus überlappenden Kreisen - fluffig statt kastig
        b.FillCircle(13, 15, 4, wolle);
        b.FillCircle(17, 14, 5, wolle);
        b.FillCircle(21, 15, 4, wolle);
        b.FillCircle(15, 17, 3, wolle);
        b.FillCircle(19, 17, 3, wolle);
        b.FillCircle(17, 17, 4, wolle);

        // Unterkante etwas dunkler, damit die Wolle Tiefe bekommt
        for (int x = 10; x <= 24; x++) b.Set(x, 19, wolleUnten);
        for (int x = 13; x <= 21; x++) b.Set(x, 20, wolleUnten);

        // Kopf nach rechts, Schnauze schräg nach unten, Ohr und Auge
        b.FillCircle(25, 16, 3, dunkel);
        b.FillRect(26, 17, 3, 2, schnauze);
        b.Set(24, 13, dunkel);            // Ohr
        b.Set(25, 15, new Color(35, 30, 28)); // Auge
        return b.Build(gd);
    }

    private Texture2D BuildDeerTexture(GraphicsDevice gd)
    {
        // Rothirsch: rostbrauner Körper, helle Färbung auf dem Bauch, ein
        // Paar geweihte Antler, schlankes Profil mit Schwanz.
        var b = new TextureBuilder(32, 32);
        var felle = new Color(150, 99, 62);
        var felleHell = new Color(188, 146, 105);
        var bein = new Color(92, 62, 40);
        var antler = new Color(122, 92, 58);
        var weisse = new Color(230, 220, 205);

        // Weicher Schatten auf dem Gras (zweireihig, in der Mitte breiter)
        for (int x = 8; x <= 24; x++)
            b.Set(x, 25, new Color(56, 106, 38, 110));
        for (int x = 10; x <= 22; x++)
            b.Set(x, 26, new Color(56, 106, 38, 60));

        // Vier lange, schlanke Beine
        foreach (var lx in new[] { 10, 12, 19, 21 })
            for (int y = 19; y <= 24; y++)
                b.Set(lx, y, bein);

        // Körper (dünner als ein Schaf, in der Mitte leicht gesenkt)
        b.FillCircle(12, 14, 4, felle);
        b.FillCircle(16, 13, 5, felle);
        b.FillCircle(20, 14, 4, felle);
        b.FillCircle(14, 16, 3, felle);
        b.FillCircle(18, 16, 3, felle);

        // Helle Färbung auf Bauch und Hinterbein (Rothirsch)
        b.FillCircle(16, 17, 3, felleHell);
        b.FillCircle(20, 16, 2, felleHell);

        // Kopf schräg nach rechts unten; Schnauze etwas abgemager
        b.FillCircle(25, 15, 3, felle);
        b.FillRect(27, 16, 2, 2, new Color(88, 56, 36));   // dunkle Schnauze
        b.Set(26, 14, new Color(30, 22, 18));               // Auge

        // Geweihte Antler: ein Paar mit zwei Asteln (einfach, aber erkennbar)
        // Stange rechts
        for (int y = 8; y <= 14; y++)
            b.Set(24, y, antler);
        // Astel oben rechts
        b.Set(25, 10, antler);
        b.Set(26, 9, antler);
        b.Set(27, 9, antler);
        // Astel oben links
        b.Set(23, 10, antler);
        // Spitze
        b.Set(24, 7, antler);

        // Schwanz: kleiner weißer Fleck (Kennzeichen der Rothirsche)
        b.Set(23, 17, weisse);
        b.Set(24, 17, weisse);
        b.Set(23, 18, weisse);
        return b.Build(gd);
    }

    private Texture2D BuildFishTexture(GraphicsDevice gd)
    {
        // Durchsichtiger Grund: der Schwarm liegt über dem animierten Wasser.
        // Nur deckende Farben – halbdurchsichtige hellen bei vormultipliziertem
        // Alpha auf.
        var b = new TextureBuilder(32, 32);
        var body = new Color(175, 195, 205);
        var back = new Color(85, 105, 125);
        var eye = new Color(20, 20, 30);

        // Drei kleine Fische, schräg versetzt
        foreach (var (fx, fy) in new[] { (6, 9), (17, 15), (8, 21) })
        {
            b.FillRect(fx, fy, 7, 3, body);       // Körper
            b.FillRect(fx + 1, fy, 5, 1, back);   // Rücken
            b.Set(fx + 5, fy + 1, eye);           // Auge
            b.Set(fx - 1, fy, body);              // Schwanzflosse oben
            b.Set(fx - 1, fy + 2, body);          // Schwanzflosse unten
        }

        // Kringel an der Oberfläche über dem Schwarm
        for (int x = 20; x < 27; x++)
            b.Set(x, 6, new Color(200, 225, 240));
        return b.Build(gd);
    }

    // Gedächtnis-Texturen für wiederkehrende Nahrungsobjekte
    private Texture2D _sheepTex;

    private Texture2D _berryTex;

    private Texture2D _fishTex;

    private Texture2D _farmTex;

    private Texture2D _deerTex;

    private Texture2D BuildDeerTextureCached()
    {
        if (_deerTex == null) _deerTex = BuildDeerTexture(graphicsDevice);
        return _deerTex;
    }

    private Texture2D BuildSheepTextureCached()
    {
        if (_sheepTex == null) _sheepTex = BuildSheepTexture(graphicsDevice);
        return _sheepTex;
    }

    private Texture2D BuildBerryTextureCached()
    {
        if (_berryTex == null) _berryTex = BuildBerryTexture(graphicsDevice);
        return _berryTex;
    }

    private Texture2D BuildFishTextureCached()
    {
        if (_fishTex == null) _fishTex = BuildFishTexture(graphicsDevice);
        return _fishTex;
    }

    private Texture2D BuildFarmTextureCached()
    {
        if (_farmTex == null) _farmTex = BuildFarmTexture(graphicsDevice);
        return _farmTex;
    }

    private Texture2D GetTileTexture(Data.Tile tile)
    {
        // Wasser nutzt den animierten Frame
        if (tile.Type == TileType.Water && waterTex.Length > 0)
        {
            // Variante fest nach Lage, damit sich die Glanzlichter nicht Kachel
            // für Kachel an derselben Stelle wiederholen
            int variant = (unchecked(tile.X * 73856093 ^ tile.Y * 19349663) & 0x7FFFFFFF) % WATER_VARIANTS;
            return waterTex[variant, waterAnimationFrameCounter];
        }

        if (tileTex.TryGetValue(tile.Type, out var tex))
            return tex;

        return tileTex.Values.FirstOrDefault();
    }
}
