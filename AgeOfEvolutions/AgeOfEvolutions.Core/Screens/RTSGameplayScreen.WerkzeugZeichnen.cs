using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Faust im Dorfbewohner-Sprite als Anteil an Breite und Höhe - am Bild gemessen. Seit C4m
    // teilen sich Stand- und Gehbilder aller Zeitalter einen Zuschnitt (Figur dorfbewohner in
    // tools/bilder/bilder.json), der die weit ausschreitenden Gehphasen umfasst
    private static readonly Vector2 VillagerFist = new(0.766f, 0.316f);

    /// <summary>
    /// Das Werkzeug zur Arbeit: Hammer am Bau, Axt im Wald, Spitzhacke an Stein
    /// und Gold, Hacke auf dem Feld, Angel am Fischgrund, Sichel an Beeren und
    /// Schafen. Ohne Auftrag trägt der Dorfbewohner die Hacke.
    /// </summary>
    private Tool ToolFor(Unit unit)
    {
        if (unit.State == UnitState.Building)
            return Tool.Hammer;
        // Wer angreift, schlägt mit der Axt zu
        if (unit.State == UnitState.Attacking)
            return Tool.Axe;
        if (unit.Job is not { } job)
            return Tool.Hoe;
        return job.Resource switch
        {
            Resource.Wood => Tool.Axe,
            Resource.Stone or Resource.Gold => Tool.Pickaxe,
            _ => tileMap.GetTile(job.Source.X, job.Source.Y)?.Food switch
            {
                FoodSource.Farm => Tool.Hoe,
                FoodSource.Fish => Tool.Rod,
                _ => Tool.Sickle,
            },
        };
    }

    /// <summary>
    /// Winkel des Werkzeugs beim Arbeiten: langsam ausholen (70 % des Takts),
    /// schnell und beschleunigt zuschlagen (30 %) - so liest sich der Hieb.
    /// </summary>
    private static float SwingAngle(ToolStyle style, float t)
    {
        float phase = t * style.Rate % 1f;
        return phase < 0.7f
            ? MathHelper.SmoothStep(style.Strike, style.Raised, phase / 0.7f)
            : MathHelper.Lerp(style.Raised, style.Strike, MathF.Pow((phase - 0.7f) / 0.3f, 2f));
    }

    /// <summary>
    /// Zeichnet das Werkzeug, um die Faust gedreht. angle gilt für eine nach rechts
    /// blickende Figur; die Faust folgt der Figur mit Wippen, Neigen und Spiegeln.
    /// Gespiegelt liegt der Griff im Bild rechts - der Ursprung spiegelt mit.
    /// </summary>
    private void DrawTool(SpriteBatch spriteBatch, Tool tool, float angle, Texture2D figure, Vector2 feet,
                          int size, float stretch, float tilt, bool facingLeft)
    {
        var tex = _toolSprites[tool];
        var grip = _toolGrips[tool];
        float scale = (float)size / figure.Height;
        var fist = new Vector2((VillagerFist.X - 0.5f) * figure.Width * scale,
                               (VillagerFist.Y - 1f) * figure.Height * scale * stretch);
        if (facingLeft)
            fist.X = -fist.X;
        fist = Vector2.Transform(fist, Matrix.CreateRotationZ(facingLeft ? -tilt : tilt));

        float toolScale = size * ToolStyles[tool].Length / tex.Width;
        spriteBatch.Draw(tex, feet + fist, null, Color.White,
                         facingLeft ? -(angle + tilt) : angle + tilt,
                         facingLeft ? new Vector2(tex.Width - grip.X, grip.Y) : grip,
                         toolScale, facingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
    }

    /// <summary>
    /// Griffpunkt eines Werkzeugbilds: ein Zwölftel der Breite vom linken
    /// Stielende, in der Mitte der dort deckenden Pixel - die Werkzeuge liegen
    /// waagerecht, aber nicht jeder Stiel genau auf halber Höhe.
    /// </summary>
    private static Vector2 ToolGrip(Texture2D tex)
    {
        var pixels = new Color[tex.Width * tex.Height];
        tex.GetData(pixels);
        int column = tex.Width / 12, sum = 0, count = 0;
        for (int y = 0; y < tex.Height; y++)
        {
            if (pixels[y * tex.Width + column].A > 128)
            {
                sum += y;
                count++;
            }
        }
        return new Vector2(column, count > 0 ? (float)sum / count : tex.Height / 2f);
    }
}
