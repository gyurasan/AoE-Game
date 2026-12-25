using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Age = AoE.Core.Economy.Age;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using Tech = AoE.Core.Economy.Tech;
using TechEffects = AoE.Core.Economy.TechEffects;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

/// <summary>
/// Das leere Feld der Klostergruppen (bekehren, reliquien, kloster_spielstand; F16): eine Welt, in der
/// nur Gras liegt - ohne Dörfer, Wald, Wasser und Wild, damit kein Zufall der Karte den Ablauf stört.
/// Beide Spieler stehen in der Ritterzeit mit vollen Lagern; gespielt wird um die Kartenmitte. Wer das
/// Feld anlegt, schaltet vorher TileMap.TestNoFog ein. Die Gruppe kloster nimmt nur Ebnen: sie braucht
/// ihr Dorf.
/// </summary>
sealed class KlosterFeld
{
    public const int BW = 2406, BH = 1353;
    public readonly Welt W = new();
    public TileMap Map => W.Map;
    public int T => Map.TileSize;
    public readonly int MX, MY;

    public KlosterFeld()
    {
        W.Set("screenBounds", new Rectangle(0, 0, BW, BH));
        W.Set("cameraZoom", 1f);
        W.Set("cameraPosition", Vector2.Zero);
        MX = Map.Width / 2;
        MY = Map.Height / 2;
        Weg(Map.Units.ToArray());
        foreach (var b in Map.Buildings.ToList())
            Map.RemoveBuilding(b);
        Ebnen(Map);
        foreach (var p in new[] { W.P1, W.P2 })
        {
            foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
                p.Resources.Add(r, 20000);
            while (p.Ages.Current < Age.Castle)
            {
                p.Ages.TryStart(p.Resources);
                p.Ages.Update(1000f);
            }
        }
    }

    /// <summary>Macht aus der ganzen Karte außerhalb der Gebäude Gras.</summary>
    public static void Ebnen(TileMap map)
    {
        for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                var t = map.GetTile(x, y);
                if (!string.IsNullOrEmpty(t.Building))
                    continue;
                t.Type = TileType.Grassland;
                t.Walkable = true;
                t.Buildable = true;
                t.ResourceType = null;
                t.ResourceAmount = 0;
                t.Food = FoodSource.None;
                t.Animal = null;
            }
        map.RebuildWildAnimals();
        map.InvalidateRegions();
        map.InvalidateNavigation();
    }

    public Player Spieler(int besitzer) => besitzer == 0 ? W.P1 : W.P2;

    /// <summary>Eine neue Einheit, dx/dy Kacheln neben der Kartenmitte, mit den Forschungen ihres Besitzers.</summary>
    public Unit Neu(UnitType typ, int besitzer, int dx, int dy)
    {
        var u = Map.AddUnit(typ, MX + dx, MY + dy, besitzer);
        Spieler(besitzer).AddUnit(u);
        TechEffects.ApplyAll(Spieler(besitzer).Techs, u.Core);
        u.Health = u.MaxHealth;
        return u;
    }

    /// <summary>Ein fertiges Kloster, linke obere Ecke dx/dy Kacheln neben der Kartenmitte.</summary>
    public Building Kloster(int besitzer, int dx, int dy)
        => Map.AddBuilding(MX + dx, MY + dy, "Kloster", besitzer, BuildingRules.SizeOf(BuildingType.Monastery));

    public Relic Reliquie(int dx, int dy)
    {
        var r = new Relic { X = MX + dx, Y = MY + dy };
        Map.Relics.Add(r);
        return r;
    }

    /// <summary>Nimmt Einheiten ohne Kampf und ohne Meldung vom Feld.</summary>
    public void Weg(params Unit[] einheiten)
    {
        foreach (var u in einheiten)
        {
            if (!Map.Units.Remove(u))
                continue;
            Spieler(u.OwnerId).RemoveUnit(u);
            W.Auswahl().Remove(u);
        }
    }

    public void Erforscht(int besitzer, params Tech[] techs)
    {
        foreach (var t in techs)
        {
            Spieler(besitzer).Techs.Begin(t);
            Spieler(besitzer).Techs.Complete(t);
        }
    }

    public float Kacheln(Unit a, Unit b) => Vector2.Distance(a.Position, b.Position) / T;

    public Vector2 Mitte(int x, int y) => Map.GridToWorld(new Vector2(x, y));

    /// <summary>Linksklick auf eine Figur, knapp über den Füßen.</summary>
    public void Klick(Unit u) => W.Linksklick(u.Position - new Vector2(0, 12));

    public void Klick(int x, int y) => W.Linksklick(Mitte(x, y));

    /// <summary>Lässt die Welt so viele Sekunden laufen.</summary>
    public void Warte(float sekunden) => W.LaufeBis(() => false, sekunden);

    public string Meldung => (string)W.Get("hudMessage");

    public void Taste(Keys k)
    {
        var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
        var maus = new MouseState(BW / 2, BH / 2, 0, ButtonState.Released, ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released, ButtonState.Released);
        W.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
        W.Call("HandleRtsInput", gt, new KeyboardState(), maus);
    }

    public List<(string Label, string Name)> Tasten()
    {
        W.Call("LayoutButtons");
        return W.TastenDetails().Select(t => (t.Label, t.Name)).ToList();
    }
}
