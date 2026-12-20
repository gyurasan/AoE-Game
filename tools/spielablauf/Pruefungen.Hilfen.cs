using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;

static partial class Pruefungen
{
    // Der RTSGameplayScreen hinter einer Welt — für Guard-Prüfungen im Niederlage-Ablauf.
    internal static object Screen_of(Welt w)
        => w.GetType().GetField("_screen", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(w);

    // Animationen (A1-A3). Der Nutzer (2026-10-17): „ich würde noch gerne mehr Animationen im Game
    // haben. Zum Beispiel wenn ein Gebäude zerstört wird soll das animiert werden. Wenn ein Geäude
    // erstellt wird sollten ebenfalls 3-4 Darstellung sich im Bau befindliches Gebäude Dargestellt
    // werden. Zudem soll man die Pfeile der Bogenschützen sehen.“ Ohne Grafik prüfbar ist die Logik:
    // die Bauphasen, die Einsturz-Liste und wann ein Pfeil fliegt; wie es aussieht, zeigen Fotos.
    internal static object Feldwert(object obj, string name)
        => obj.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);

    // Prüft, dass eine Reihe frei ist: Gras oder Sand, keine Ressource, kein
    // Gebäude, kein Feld, kein Weg — begehbar.
    internal static bool ReiheFrei(TileMap map, int x, int y, int laenge)
    {
        if (y < 0 || y >= map.Height || x < 0 || x + laenge > map.Width)
            return false;
        for (int i = 0; i < laenge; i++)
        {
            var t = map.GetTile(x + i, y);
            if (t == null || t.RoadLevel >= 1
                || !string.IsNullOrEmpty(t.Building) || t.Farm
                || t.ResourceType != null || t.Food != FoodSource.None
                || t.Type is not (TileType.Grassland or TileType.Sand))
                return false;
        }
        return true;
    }

    // Ein Platz (Weltpixel) mindestens 9 Kacheln vom Kartenrand, der von allen Stadtzentren so
    // weit wie möglich weg liegt - oder null, wenn er keinem mindestens abstand Kacheln fern ist.
    // Auf der 64er-Karte liegt die Mitte nicht immer weit genug von den Startdörfern.
    internal static Vector2? Freiraum(Welt w, float abstand)
    {
        int T = w.Map.TileSize;
        var zentren = w.Map.Buildings.Where(b => b.Core.BuildingType == BuildingType.TownCenter)
            .Select(b => new Vector2((b.X + b.Width / 2f) * T, (b.Y + b.Height / 2f) * T)).ToList();
        var best = Enumerable.Range(9, Math.Max(1, w.Map.Width - 18))
            .SelectMany(x => Enumerable.Range(9, Math.Max(1, w.Map.Height - 18)).Select(y => w.Map.GridToWorld(new Vector2(x, y))))
            .MaxBy(p => zentren.Min(z => Vector2.Distance(p, z)));
        return zentren.Min(z => Vector2.Distance(best, z)) >= abstand * T ? best : null;
    }

    // Eine statische Methode des Bildschirms (Welt.Call findet nur Instanzmethoden)
    internal static object Statisch(string name, params object[] args)
    {
        var m = typeof(RTSGameplayScreen).GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
            .FirstOrDefault(x => x.Name == name && x.GetParameters().Length == args.Length)
            ?? throw new InvalidOperationException(
                $"statische Methode RTSGameplayScreen.{name}({args.Length} Argumente) nicht gefunden - umbenannt?");
        return m.Invoke(null, args);
    }

    internal static Unit NeueEinheit(Welt w, UnitType typ, int besitzer, Vector2 kachel)
    {
        var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
        (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
        return u;
    }
}
