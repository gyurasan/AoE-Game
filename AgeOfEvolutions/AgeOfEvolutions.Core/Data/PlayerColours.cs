using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Die Farben der bis zu acht Spieler, Index = Owner. Blau und Rot haben eigene Bilder (_blau, _rot); die anderen
/// nehmen die blauen, und der Shader Effects/Spielerfarbe.fx tauscht beim Zeichnen nur die Teamfarbe
/// (Fahne, Banner, Kittel, Segel) gegen ihre.
/// </summary>
public static class PlayerColours
{
    /// <summary>Ab diesem Owner wird umgefärbt; davor gibt es eigene Bilder.</summary>
    public const int FIRST_RECOLOURED = 2;

    private static readonly (string Name, Color Colour, Vector3 Recolour)[] All =
    {
        (Lang.N("Blau"), new Color(70, 130, 235), Vector3.Zero),
        (Lang.N("Rot"), new Color(235, 70, 60), Vector3.Zero),
        (Lang.N("Grün"), new Color(70, 200, 60), new Vector3(115f, 0.95f, 0.85f)),
        (Lang.N("Gelb"), new Color(250, 215, 50), new Vector3(50f, 0.95f, 1.35f)),
        (Lang.N("Türkis"), new Color(50, 215, 195), new Vector3(174f, 0.9f, 1.05f)),
        (Lang.N("Lila"), new Color(170, 80, 225), new Vector3(285f, 0.8f, 1f)),
        (Lang.N("Grau"), new Color(165, 165, 165), new Vector3(0f, 0f, 0.7f)),
        (Lang.N("Orange"), new Color(250, 145, 35), new Vector3(32f, 1f, 1.35f)),
    };

    /// <summary>Name der Farbe in der Sprache der Oberfläche.</summary>
    public static string Name(int owner) => Lang.T(All[owner].Name);

    /// <summary>Die Farbe für Minikarte und einfache Zeichnungen.</summary>
    public static Color Of(int owner) => All[owner].Colour;

    /// <summary>Für den Shader: Farbton in Grad, Faktor der Sättigung, Faktor der Helligkeit.</summary>
    public static Vector3 Recolour(int owner) => All[owner].Recolour;
}
