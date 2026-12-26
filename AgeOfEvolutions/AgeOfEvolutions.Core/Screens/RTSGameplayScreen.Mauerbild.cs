using System.Collections.Generic;
using Microsoft.Xna.Framework.Graphics;
using AgeOfEvolutions.Core.Simulation;
using Age = AoE.Core.Economy.Age;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Screens;

/// <summary>
/// Verbundene Mauern: jedes Stück zeigt das Bild zu seinen Nachbarn - gerade, Ecke, Abzweig, Kreuzung, Ende
/// oder Einzelstück. Die Bilder (tools/bilder/mauern_blender.py) stoßen an den Kachelrändern ohne Naht aneinander.
/// </summary>
public partial class RTSGameplayScreen
{
    // Bits der Nachbarmaske, zugleich die Nummer im Bildnamen (…/mauer/steinmauer_10 = Ost und West)
    private const int WALL_NORTH = 1, WALL_EAST = 2, WALL_SOUTH = 4, WALL_WEST = 8;

    /// <summary>Je Mauerart und Zeitalter 16 Bilder, Index = Nachbarmaske.</summary>
    private readonly Dictionary<(BuildingType Type, Age Age), Texture2D[]> _wallSprites = new();

    // Besitzer je Mauerkachel; neu gebaut, sobald sich Spielzeit, Gebäudezahl oder das zuletzt gebaute Gebäude ändern
    private readonly Dictionary<(int X, int Y), int> _wallOwners = new();
    private (double Seconds, int Buildings, Data.Building Last) _wallOwnersAt = (-1, -1, null);

    /// <summary>Lädt die Mauerbilder. Hat ein Zeitalter keinen vollen Satz, gilt der des Zeitalters davor.</summary>
    private void LoadWallSprites()
    {
        foreach (var (type, name) in new[] { (BuildingType.PalisadeWall, "palisade"), (BuildingType.StoneWall, "steinmauer") })
        {
            Texture2D[] current = null;
            for (int age = 0; age < GameSimulation.AgeFolders.Length; age++)
            {
                var set = new Texture2D[16];
                int loaded = 0;
                while (loaded < 16 && LoadQuiet($"Gebaeude/{GameSimulation.AgeFolders[age]}/mauer/{name}_{loaded:00}") is { } sprite)
                    set[loaded++] = sprite;
                if (loaded == 16)
                    current = set;
                if (current != null)
                    _wallSprites[(type, (Age)age)] = current;
            }
        }
    }

    /// <summary>
    /// Auf welchen Seiten an das Mauerstück <paramref name="b"/> eine Mauer desselben Besitzers stößt (WALL_…).
    /// Palisade und Steinmauer verbinden sich auch untereinander, Baustellen zählen mit.
    /// </summary>
    private int WallMask(Data.Building b)
    {
        int count = tileMap.Buildings.Count;
        var now = ((double)_gameSeconds, count, count > 0 ? tileMap.Buildings[count - 1] : null);
        if (_wallOwnersAt != now)
        {
            _wallOwnersAt = now;
            _wallOwners.Clear();
            foreach (var wall in tileMap.Buildings)
                if (IsWallType(wall.Core.BuildingType))
                    _wallOwners[(wall.X, wall.Y)] = wall.OwnerId;
        }
        int Side(int x, int y, int bit) => _wallOwners.TryGetValue((x, y), out int owner) && owner == b.OwnerId ? bit : 0;
        return Side(b.X, b.Y - 1, WALL_NORTH) | Side(b.X + 1, b.Y, WALL_EAST)
             | Side(b.X, b.Y + 1, WALL_SOUTH) | Side(b.X - 1, b.Y, WALL_WEST);
    }

    /// <summary>Das Bild eines Mauerstücks zu seinen Nachbarn; null, wenn b keine Mauer ist oder Bilder fehlen.</summary>
    private Texture2D WallSpriteOf(Data.Building b)
        => IsWallType(b.Core.BuildingType) && _wallSprites.TryGetValue((b.Core.BuildingType, sim.AgeOf(b.OwnerId)), out var set)
            ? set[WallMask(b)] : null;

    /// <summary>Das Bild eines fertigen Gebäudes: bei Mauern das zu den Nachbarn passende, sonst das des Zeitalters.</summary>
    private bool TryGetBuildingSprite(Data.Building b, out Texture2D sprite)
    {
        sprite = WallSpriteOf(b);
        return sprite != null || _buildingSprites.TryGetValue((b.Type, sim.AgeOf(b.OwnerId), b.OwnerId), out sprite);
    }
}
