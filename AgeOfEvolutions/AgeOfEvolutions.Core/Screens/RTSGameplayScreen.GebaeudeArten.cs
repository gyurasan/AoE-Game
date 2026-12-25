using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Haus, 2 × 2 Kacheln: Fachwerk unter einem Satteldach, am First ein
    /// Wimpel in Spielerfarbe. Entworfen im selben 128er-Raster wie das
    /// Stadtzentrum, BuildingPart rechnet es auf die Größe um.
    /// </summary>
    private void DrawHouse(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1)
    {
        Color wood = isPlayer1 ? new Color(100, 80, 55) : new Color(110, 75, 55);
        Color plaster = new Color(200, 185, 150);
        Color flag = isPlayer1 ? new Color(70, 110, 210) : new Color(200, 60, 50);

        // Grund
        spriteDraw(spriteBatch, px, BuildingPart(rect, 10, 100, 108, 20), new Color(140, 125, 90));
        // Wände mit Fachwerk
        spriteDraw(spriteBatch, px, BuildingPart(rect, 18, 58, 92, 56), plaster);
        foreach (int bx in new[] { 18, 62, 106 })
            spriteDraw(spriteBatch, px, BuildingPart(rect, bx, 58, 4, 56), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 18, 84, 92, 3), wood);
        // Satteldach in Streifen, nach unten breiter
        for (int i = 0; i < 48; i += 2)
        {
            int half = 6 + (int)(i * 1.2f);
            spriteDraw(spriteBatch, px, BuildingPart(rect, 64 - half, 14 + i, 2 * half, 2),
                       i % 16 < 8 ? new Color(150, 70, 50) : new Color(130, 60, 45));
        }
        // Tür und Fenster
        spriteDraw(spriteBatch, px, BuildingPart(rect, 56, 86, 16, 28), new Color(60, 45, 30));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 28, 72, 14, 12), new Color(200, 200, 220));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 86, 72, 14, 12), new Color(200, 200, 220));
        // Wimpel in Spielerfarbe am First
        spriteDraw(spriteBatch, px, BuildingPart(rect, 63, 2, 3, 14), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 66, 2, 12, 7), flag);
    }

    /// <summary>
    /// Baustelle: ein abgesteckter Bauplatz, auf dem die Mauern mit dem
    /// Fortschritt wachsen, davor ein Gerüst, darüber ein Fortschrittsbalken.
    /// Gilt für jede Größe, BuildingPart rechnet um.
    /// </summary>
    private void DrawConstructionSite(SpriteBatch spriteBatch, Rectangle rect, float progress)
    {
        // Bauplatz mit Rand
        var plot = new Color(165, 145, 105);
        var edge = new Color(135, 115, 80);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 4, 36, 120, 88), plot);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 4, 36, 120, 3), edge);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 4, 121, 120, 3), edge);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 4, 36, 3, 88), edge);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 121, 36, 3, 88), edge);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 6, 96, 116, 26), new Color(150, 130, 95));
        // Mauern wachsen mit dem Fortschritt
        int wall = (int)(56 * progress);
        if (wall > 0)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 18, 114 - wall, 92, wall), new Color(185, 160, 115));
        // Gerüst
        var pole = new Color(115, 90, 55);
        foreach (int bx in new[] { 12, 62, 112 })
            spriteDraw(spriteBatch, px, BuildingPart(rect, bx, 44, 4, 72), pole);
        foreach (int by in new[] { 64, 88 })
            spriteDraw(spriteBatch, px, BuildingPart(rect, 10, by, 108, 3), pole);
        // Fortschrittsbalken
        spriteDraw(spriteBatch, px, BuildingPart(rect, 14, 4, 100, 8), new Color(30, 30, 30));
        int done = (int)(100 * progress);
        if (done > 0)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 14, 4, done, 8), new Color(230, 200, 70));
    }

    /// <summary>
    /// Mühle, 2 × 2 Kacheln: Mauer unter einem Strohdach, davor das
    /// Flügelkreuz, daneben ein Wimpel in Spielerfarbe.
    /// </summary>
    private void DrawMill(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1)
    {
        Color wood = isPlayer1 ? new Color(100, 80, 55) : new Color(110, 75, 55);
        Color flag = isPlayer1 ? new Color(70, 110, 210) : new Color(200, 60, 50);

        // Grund und Mauer
        spriteDraw(spriteBatch, px, BuildingPart(rect, 10, 100, 108, 20), new Color(140, 125, 90));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 30, 58, 68, 56), new Color(195, 180, 145));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 30, 58, 4, 56), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 94, 58, 4, 56), wood);
        // Strohdach in Streifen, nach unten breiter
        for (int i = 0; i < 26; i += 2)
        {
            int half = 10 + i;
            spriteDraw(spriteBatch, px, BuildingPart(rect, 64 - half, 34 + i, 2 * half, 2),
                       i % 8 < 4 ? new Color(170, 130, 65) : new Color(150, 112, 55));
        }
        // Tür und Fenster
        spriteDraw(spriteBatch, px, BuildingPart(rect, 56, 88, 16, 26), new Color(60, 45, 30));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 40, 72, 10, 10), new Color(200, 200, 220));
        // Flügelkreuz um die Nabe, mit Lattenwerk
        var canvas = new Color(230, 220, 190);
        var lattice = new Color(150, 120, 80);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 60, 2, 8, 56), canvas);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 34, 26, 60, 8), canvas);
        for (int k = 0; k < 56; k += 8)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 60, 4 + k, 8, 2), lattice);
        for (int k = 0; k < 60; k += 8)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 36 + k, 26, 2, 8), lattice);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 59, 25, 10, 10), new Color(90, 65, 40));
        // Wimpel in Spielerfarbe
        spriteDraw(spriteBatch, px, BuildingPart(rect, 104, 40, 3, 18), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 107, 40, 12, 7), flag);
    }

    /// <summary>
    /// Wachturm, 2 × 2 Kacheln: ein Steinschaft mit Fugen, Schießscharte und
    /// Tür, oben eine vorkragende Plattform mit vier Zinnen und ein Wimpel in
    /// Spielerfarbe. Licht von links wie bei den übrigen Gebäuden.
    /// </summary>
    private void DrawTower(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1)
    {
        Color wood = isPlayer1 ? new Color(100, 80, 55) : new Color(110, 75, 55);
        Color flag = isPlayer1 ? new Color(70, 110, 210) : new Color(200, 60, 50);
        var stone = new Color(150, 148, 140);
        var stoneDark = new Color(118, 116, 110);
        var stoneLight = new Color(175, 172, 162);

        // Grund
        spriteDraw(spriteBatch, px, BuildingPart(rect, 24, 106, 80, 16), new Color(140, 125, 90));
        // Schaft mit Steinfugen, links Licht, rechts Schatten
        spriteDraw(spriteBatch, px, BuildingPart(rect, 40, 36, 48, 80), stone);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 40, 36, 6, 80), stoneLight);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 80, 36, 8, 80), stoneDark);
        for (int fy = 48; fy < 116; fy += 12)
            spriteDraw(spriteBatch, px, BuildingPart(rect, 40, fy, 48, 2), stoneDark);
        // Schießscharte und Tür
        spriteDraw(spriteBatch, px, BuildingPart(rect, 61, 54, 6, 18), new Color(40, 35, 30));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 56, 94, 16, 22), new Color(60, 45, 30));
        // Plattform, vorkragend, mit vier Zinnen
        spriteDraw(spriteBatch, px, BuildingPart(rect, 32, 24, 64, 14), stone);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 32, 36, 64, 3), stoneDark);
        foreach (int zx in new[] { 32, 50, 68, 86 })
            spriteDraw(spriteBatch, px, BuildingPart(rect, zx, 14, 10, 10), stone);
        // Wimpel in Spielerfarbe
        spriteDraw(spriteBatch, px, BuildingPart(rect, 63, 0, 3, 14), wood);
        spriteDraw(spriteBatch, px, BuildingPart(rect, 66, 0, 12, 7), flag);
    }

    /// <summary>Holzfällerlager: Unterstand mit Holzstapel, daneben Hackklotz und Axt.</summary>
    private void DrawLumberCamp(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1)
    {
        DrawShed(spriteBatch, rect, isPlayer1,
                 new Color(110, 85, 55), new Color(95, 70, 45), new Color(130, 100, 65));
        // Holzstapel von vorn: Stirnseiten als Pyramide, 4-3-2-1
        int[] perRow = { 4, 3, 2, 1 };
        for (int row = 0; row < perRow.Length; row++)
        {
            for (int k = 0; k < perRow[row]; k++)
            {
                int lx = 24 + row * 7 + k * 14, ly = 90 - row * 11;
                spriteDraw(spriteBatch, px, BuildingPart(rect, lx, ly, 13, 12), new Color(125, 82, 45));
                spriteDraw(spriteBatch, px, BuildingPart(rect, lx + 2, ly + 2, 9, 8), new Color(215, 180, 125));
                spriteDraw(spriteBatch, px, BuildingPart(rect, lx + 5, ly + 5, 3, 3), new Color(160, 120, 75));
            }
        }
        // Hackklotz mit Axt
        spriteDraw(spriteBatch, px, BuildingPart(rect, 92, 92, 14, 12), new Color(125, 90, 55));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 92, 90, 14, 3), new Color(190, 150, 100));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 98, 76, 2, 15), new Color(150, 110, 60));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 99, 76, 7, 5), new Color(175, 175, 185));
    }

    /// <summary>
    /// Bergbaulager: Unterstand mit einer Halde Gold und einer Halde Stein,
    /// dazwischen eine Spitzhacke.
    /// </summary>
    private void DrawMiningCamp(SpriteBatch spriteBatch, Rectangle rect, bool isPlayer1)
    {
        DrawShed(spriteBatch, rect, isPlayer1,
                 new Color(105, 92, 75), new Color(90, 85, 85), new Color(130, 125, 125));
        // Zwei Halden, je drei Stufen mit Glanzpunkten: links Gold, rechts Stein
        foreach (var (x0, color, shine) in new[]
                 {
                     (24, new Color(215, 180, 60), new Color(240, 215, 110)),
                     (66, new Color(160, 160, 165), new Color(200, 200, 205)),
                 })
        {
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0, 96, 36, 8), color);
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0 + 4, 90, 28, 6), color);
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0 + 9, 85, 18, 5), color);
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0 + 12, 86, 4, 3), shine);
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0 + 6, 97, 4, 3), shine);
            spriteDraw(spriteBatch, px, BuildingPart(rect, x0 + 22, 92, 4, 3), shine);
        }
        // Spitzhacke
        spriteDraw(spriteBatch, px, BuildingPart(rect, 61, 66, 2, 30), new Color(150, 110, 60));
        spriteDraw(spriteBatch, px, BuildingPart(rect, 54, 64, 16, 3), new Color(175, 175, 185));
    }
}
