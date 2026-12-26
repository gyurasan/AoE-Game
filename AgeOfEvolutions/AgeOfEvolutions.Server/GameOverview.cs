using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Simulation;
using AoE.Core.Economy;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Server;

/// <summary>Ein Spieler in der Übersicht des Admins. <paramref name="Monks"/> zählen weder als Dorfbewohner noch als Soldaten.</summary>
public sealed record PlayerOverview(int Owner, string Name, string Colour, int? AiLevel, bool Connected, int PingMs, bool Defeated, string Age, int AgeIndex,
                                    int Population, int PopulationLimit, int Villagers, int Soldiers, int Monks, int Ships, int Buildings,
                                    int Food, int Wood, int Gold, int Stone);

/// <summary>Eine Art von Gebäude oder Einheit. <paramref name="Sprite"/>: Name des Bilds ohne Ordner und Farbe, z. B. „burg“.
/// <paramref name="Role"/>: bei Einheiten villager, soldier, monk oder ship, bei Gebäuden building oder wall.</summary>
public sealed record Kind(string Name, string Sprite, string Role);

/// <summary>
/// Alles, was auf der Karte steht. <paramref name="Buildings"/>: Nummer, Spieler, Art, x, y, Kantenlänge, Fortschritt in %, Lebenspunkte in %.
/// <paramref name="Units"/>: Nummer, Spieler, Art, x, y in Sechzehntel-Kacheln. Art ist der Platz in <paramref name="Kinds"/>.
/// </summary>
public sealed record WorldOverview(Kind[] Kinds, int[][] Buildings, int[][] Units);

/// <summary>Der Boden, je Kachel ein Zeichen, zeilenweise von oben links: '0' Gras, '1' Wasser, '2' Wald, '3' Stein, '4' Gold, '5' Sand,
/// '6' Schnee, '7' Fels, '8' Mauer, '9' Basis (<see cref="TileType"/>), 'f' Feld, 'w' Weg.</summary>
public sealed record TerrainOverview(int Width, int Height, bool Egypt, string Tiles);

/// <summary>Ein laufendes Spiel auf einen Blick, ohne Nebel. Nur für den Admin.</summary>
public sealed record GameOverview(int Room, string Name, string Map, string Size, double GameSeconds, bool Ended, string? Winner,
                                  string? Season, int Year, PlayerOverview[] Players, WorldOverview World)
{
    /// <summary>Nur im Faden des Spiels aufrufen.</summary>
    public static TerrainOverview TerrainOf(GameSimulation sim)
    {
        var map = sim.tileMap;
        return new TerrainOverview(map.Width, map.Height, sim._mapStyle == MapStyle.Egypten,
            string.Create(map.Width * map.Height, map, static (text, m) =>
            {
                for (int i = 0; i < text.Length; i++)
                {
                    var t = m.GetTile(i % m.Width, i / m.Width);
                    text[i] = t.Farm ? 'f' : t.Type == TileType.Grassland && (t.IsPath || t.RoadLevel > 0) ? 'w' : (char)('0' + (int)t.Type);
                }
            }));
    }

    /// <summary>Nur im Faden des Spiels aufrufen.</summary>
    public static WorldOverview WorldOf(GameSimulation sim)
    {
        var kinds = new List<Kind>();
        var index = new Dictionary<(object Type, int Stage), int>();
        int IndexOf(object type, int stage, Func<Kind> make)
        {
            if (!index.TryGetValue((type, stage), out int i))
            {
                index[(type, stage)] = i = kinds.Count;
                kinds.Add(make());
            }
            return i;
        }
        var map = sim.tileMap;
        var buildings = map.Buildings.Select(b => new[]
        {
            b.NetId, b.OwnerId, IndexOf(b.Core.BuildingType, 0, () => KindOf(b.Core.BuildingType)), b.X, b.Y, b.Width,
            b.IsComplete ? 100 : Math.Min(99, (int)(b.Construction.Progress * 100)), b.Health * 100 / Math.Max(1, b.MaxHealth),
        }).ToArray();
        var units = sim.units.Where(u => u.State != UnitState.Dead).Select(u => new[]
        {
            u.NetId, u.OwnerId, IndexOf(u.Type, sim.StageOf(u.Type, u.OwnerId), () => new Kind(sim.UnitName(u.Type, u.OwnerId), "", RoleOf(u))),
            WorldFeed.Quantise(u.Position.X, map.TileSize), WorldFeed.Quantise(u.Position.Y, map.TileSize),
        }).ToArray();
        return new WorldOverview(kinds.ToArray(), buildings, units);
    }

    private static Kind KindOf(BuildingType type)
    {
        string name = GameSimulation.BuildingNameOrNull(type) ?? type.ToString();
        string asset = GameSimulation.BuildingSprites.FirstOrDefault(s => s.Type == name).Asset ?? "";
        return new Kind(name, asset[(asset.IndexOf('/') + 1)..], type is BuildingType.PalisadeWall or BuildingType.StoneWall ? "wall" : "building");
    }

    private static string RoleOf(Unit u) => u.IsShip ? "ship" : u.Type switch
    {
        UnitType.Villager or UnitType.Builder => "villager",
        UnitType.Monk => "monk",
        _ => "soldier",
    };

    /// <summary>Die Farbe eines Spielers als #rrggbb.</summary>
    public static string ColourOf(int owner)
    {
        var c = PlayerColours.Of(owner);
        return $"#{c.R:x2}{c.G:x2}{c.B:x2}";
    }

    /// <summary>Welche Bauwerke in die Chronik gehören.</summary>
    public static bool IsLandmark(BuildingType type) => type is BuildingType.TownCenter or BuildingType.Castle or BuildingType.Wonder;

    /// <summary>Erstellt die Übersicht für einen Spieler.</summary>
    public static PlayerOverview PlayerOf(GameSimulation sim, Seat seat)
    {
        Player p = sim.players[seat.Owner];
        int villagers = 0;
        int soldiers = 0;
        int monks = 0;
        int ships = 0;

        foreach (Unit u in p.Units)
        {
            if (u.State == UnitState.Dead)
            {
                continue;
            }

            if (u.IsShip)
            {
                ships++;
            }
            else if (u.Type == UnitType.Villager || u.Type == UnitType.Builder)
            {
                villagers++;
            }
            else if (u.Type == UnitType.Monk)
            {
                monks++;
            }
            else
            {
                soldiers++;
            }
        }

        int buildings = sim.tileMap.Buildings.Count(b => b.OwnerId == seat.Owner && b.IsComplete);
        return new PlayerOverview(
            seat.Owner,
            seat.Name,
            ColourOf(seat.Owner),
            seat.AiLevel,
            seat.Human?.IsConnected ?? true,
            seat.Human?.PingMs ?? 0,
            p.Defeated,
            AgeRules.NameOf(p.Ages.Current),
            (int)p.Ages.Current,
            p.PopulationCount,
            p.PopulationLimit,
            villagers,
            soldiers,
            monks,
            ships,
            buildings,
            p.Resources[Resource.Food],
            p.Resources[Resource.Wood],
            p.Resources[Resource.Gold],
            p.Resources[Resource.Stone]);
    }
}
