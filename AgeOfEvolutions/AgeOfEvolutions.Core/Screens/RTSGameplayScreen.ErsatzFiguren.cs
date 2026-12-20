using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private Texture2D BuildVillagerTexture(GraphicsDevice gd, Color playerColor)
    {
        var b = new TextureBuilder(24, 24);
        // Figur (10x16 Pixel): horizontal zentriert (x=7..17)
        int x = 7, y = 4;

        // Hautfarbe
        Color skinColor = new Color(225, 190, 150);
        Color outlineColor = new Color(40, 30, 25);

        // Kopf (eine kleine Halbkugel)
        b.FillCircle(x + 4, y + 1, 3, skinColor);
        b.OutlineRect(x + 1, y, 8, 3, outlineColor);

        // Körper (Kappe und Tunika)
        // Kappe (braun)
        b.FillRect(x, y + 4, 10, 2, new Color(139, 69, 19));
        b.OutlineRect(x, y + 4, 10, 2, outlineColor);

        // Tunika in Spielerfarbe
        b.FillRect(x + 1, y + 6, 8, 10, playerColor);
        b.OutlineRect(x + 1, y + 6, 8, 10, outlineColor);

        // Arme (klein, ausgerichtet mit Körper)
        b.FillRect(x - 1, y + 8, 2, 4, playerColor);
        b.FillRect(x + 9, y + 8, 2, 4, playerColor);
        b.OutlineRect(x - 1, y + 8, 2, 4, outlineColor);
        b.OutlineRect(x + 9, y + 8, 2, 4, outlineColor);

        // eine kleine Axt in der rechten Hand
        b.FillRect(x + 10, y + 10, 1, 3, new Color(150, 150, 150)); // Stock
        b.FillRect(x + 11, y + 10, 1, 2, new Color(100, 100, 100)); // Axtkopf

        // Beine (in der Mitte)
        b.FillRect(x + 3, y + 16, 2, 2, skinColor);
        b.FillRect(x + 6, y + 16, 2, 2, skinColor);

        // Schatten unter dem Fuß
        b.FillCircle(x + 4, y + 18, 3, new Color(0, 0, 0, 70));
        b.FillCircle(x + 7, y + 18, 3, new Color(0, 0, 0, 70));

        return b.Build(gd);
    }

    private Texture2D BuildSpearManTexture(GraphicsDevice gd, Color playerColor)
    {
        var b = new TextureBuilder(24, 24);
        // Figur (10x16 Pixel): horizontal zentriert (x=7..17)
        int x = 7, y = 4;

        // Hautfarbe
        Color skinColor = new Color(225, 190, 150);
        Color outlineColor = new Color(40, 30, 25);

        // Helm (Grau)
        b.FillRect(x + 2, y, 6, 2, new Color(150, 150, 160));
        b.OutlineRect(x + 2, y, 6, 2, outlineColor);
        b.FillCircle(x + 4, y + 1, 3, new Color(150, 150, 160));

        // Körper
        b.FillRect(x + 1, y + 4, 8, 10, playerColor); // Tunika in Spielerfarbe
        b.OutlineRect(x + 1, y + 4, 8, 10, outlineColor);

        // Arme (ausgerichtet mit Körper)
        b.FillRect(x - 1, y + 6, 2, 4, playerColor);
        b.FillRect(x + 9, y + 6, 2, 4, playerColor);
        b.OutlineRect(x - 1, y + 6, 2, 4, outlineColor);
        b.OutlineRect(x + 9, y + 6, 2, 4, outlineColor);

        // Speer auf der rechten Seite (1px breit, von 2 bis 21)
        b.FillRect(x + 10, y + 2, 1, 19, new Color(150, 150, 150)); // Speer-Schaft
        b.FillRect(x + 10, y + 1, 1, 1, new Color(200, 200, 200)); // Spitze

        // Beine (in der Mitte)
        b.FillRect(x + 3, y + 14, 2, 2, skinColor);
        b.FillRect(x + 6, y + 14, 2, 2, skinColor);

        // Schatten unter dem Fuß
        b.FillCircle(x + 4, y + 16, 3, new Color(0, 0, 0, 70));
        b.FillCircle(x + 7, y + 16, 3, new Color(0, 0, 0, 70));

        return b.Build(gd);
    }

    private Texture2D BuildArcherTexture(GraphicsDevice gd, Color playerColor)
    {
        var b = new TextureBuilder(24, 24);

        // Körper
        int bodyX = 7, bodyY = 6, bodyW = 10, bodyH = 14;
        b.FillRect(bodyX, bodyY, bodyW, bodyH, new Color(225, 190, 150)); // Haut
        b.OutlineRect(bodyX, bodyY, bodyW, bodyH, new Color(40, 30, 25)); // Umriss

        // Tunika über dem Unterkörper (Haut bleibt nur als Kopf/Arme sichtbar)
        b.FillRect(bodyX + 1, bodyY + 4, bodyW - 2, bodyH - 5, playerColor);

        // Kapuze
        b.FillRect(bodyX - 1, bodyY - 2, bodyW + 2, 3, playerColor);

        // Bogen (vertikaler Halbbogen links)
        int bowX = 2, bowY = 6;
        b.FillCircle(bowX, bowY + 5, 4, new Color(120, 80, 40)); // Bogen
        b.FillRect(bowX - 1, bowY + 3, 1, 5, new Color(220, 210, 190)); // Sehne

        // Schatten
        b.FillRect(6, 21, 12, 2, new Color(0, 0, 0, 70));

        return b.Build(gd);
    }

    private Texture2D BuildCavalryTexture(GraphicsDevice gd, Color playerColor)
    {
        var b = new TextureBuilder(24, 24);

        // Pferd
        int horseX = 3, horseY = 8, horseW = 16, horseH = 8;
        b.FillRect(horseX, horseY, horseW, horseH, new Color(110, 75, 50)); // Pferdekörper
        b.OutlineRect(horseX, horseY, horseW, horseH, new Color(40, 30, 25)); // Umriss

        // Beine
        b.FillRect(horseX + 1, horseY + 7, 2, 2, new Color(110, 75, 50));
        b.FillRect(horseX + 5, horseY + 7, 2, 2, new Color(110, 75, 50));
        b.FillRect(horseX + 9, horseY + 7, 2, 2, new Color(110, 75, 50));
        b.FillRect(horseX + 13, horseY + 7, 2, 2, new Color(110, 75, 50));

        // Kopf
        b.FillRect(horseX + 16, horseY + 4, 3, 3, new Color(110, 75, 50));

        // Schweif
        b.FillRect(horseX - 1, horseY + 6, 2, 1, new Color(110, 75, 50));

        // Reiter
        int riderX = 9, riderY = 4;
        b.FillRect(riderX, riderY, 6, 4, playerColor); // Oberkörper
        b.FillRect(riderX + 2, riderY - 1, 2, 2, new Color(150, 150, 160)); // Helm

        // Schatten
        b.FillRect(4, 21, 16, 2, new Color(0, 0, 0, 70));

        return b.Build(gd);
    }
}
