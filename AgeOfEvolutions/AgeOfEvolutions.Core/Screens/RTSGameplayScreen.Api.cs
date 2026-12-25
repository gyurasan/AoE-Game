using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

/// <summary>
/// Was die HTTP-Schnittstelle (AiApiServer) vom Spielbildschirm braucht:
/// Tempo, Messwerte, Sieger und Befehle mit Rückmeldung.
/// </summary>
public partial class RTSGameplayScreen
{
    /// <summary>Weltpunkt, auf den die Kamera schwenkt; null, wenn sie ruht.</summary>
    private Vector2? _cameraGoal;

    /// <summary>Anteil des Wegs, den die Kamera je Bild zurücklegt.</summary>
    private const float CAMERA_GLIDE = 0.08f;

    /// <summary>Mitte des Spielfelds zwischen den Leisten, in Weltmaßen ohne Kameraversatz.</summary>
    private Vector2 FieldCenter => new Vector2(screenBounds.Width / (2f * cameraZoom),
                                               HUD_TOP_HEIGHT / cameraZoom + FreeHeight / (2f * cameraZoom));

    /// <summary>
    /// Schwenkt die Kamera auf die Kachel (x, y), auf die Karte begrenzt (Befehl „camera“ der
    /// Schnittstelle: zum Zuschauen). Die Bewegung selbst macht GlideCamera.
    /// </summary>
    internal void LookAt(int x, int y)
        => _cameraGoal = new Vector2(Math.Clamp(x, 0, tileMap.Width - 1) + 0.5f,
                                     Math.Clamp(y, 0, tileMap.Height - 1) + 0.5f) * tileMap.TileSize;

    /// <summary>Die Kachel in der Mitte des Spielfelds.</summary>
    internal (int X, int Y) CameraTile
    {
        get
        {
            var world = (FieldCenter - cameraPosition) / tileMap.TileSize;
            return ((int)MathF.Floor(world.X), (int)MathF.Floor(world.Y));
        }
    }

    /// <summary>
    /// Ein Bild des Schwenks: ein Stück auf das Ziel zu. Am Ziel oder am Kartenrand (die Kamera
    /// kommt nicht mehr voran) ruht sie wieder und gehört ganz der Maus.
    /// </summary>
    private void GlideCamera()
    {
        if (_cameraGoal is not { } goal)
            return;
        var before = cameraPosition;
        var target = FieldCenter - goal;
        cameraPosition = Vector2.Distance(before, target) < 1f ? target : Vector2.Lerp(before, target, CAMERA_GLIDE);
        ClampCamera();
        if (Vector2.Distance(before, cameraPosition) < 0.05f)
            _cameraGoal = null;
    }

    /// <summary>Kürzester Abstand zwischen zwei Wegplanungen einer Einheit zu einem laufenden Ziel.</summary>
    private const float REPLAN_SECONDS = 0.2f;

    /// <summary>
    /// Soll <paramref name="unit"/> ihren Weg jetzt neu planen? Ja, wenn ihre Pause um ist und
    /// <paramref name="goal"/> höchstens so weit weg ist wie der nächste Wegpunkt (dann ginge sie am Ziel
    /// vorbei). Bei ja beginnt die Pause neu: 0,2 bis 0,34 s, je Einheit verschieden, damit nicht alle im
    /// selben Bild planen.
    /// </summary>
    private bool ReplanDue(Unit unit, Vector2 goal)
    {
        if (unit.ReplanTimer > 0f || unit.Path.Count == 0
            || Vector2.Distance(unit.Position, goal) > Vector2.Distance(unit.Position, unit.Path[0]) + 2f)
            return false;
        unit.ReplanTimer = REPLAN_SECONDS + (unit.Id.GetHashCode() & 7) * 0.02f;
        return true;
    }

    private int _tempo = 1;

    /// <summary>Das höchste Tempo (Nutzer 2026-12-25: „Tempo über 8 für Testing ist ok“).</summary>
    public const int MAX_TEMPO = 10;

    /// <summary>
    /// Schritte je Bild (1 bis <see cref="MAX_TEMPO"/>). Höheres Tempo beschleunigt das Spiel für Tests und die Schnittstelle.
    /// </summary>
    public int Tempo
    {
        get => _tempo;
        set => _tempo = Math.Clamp(value, 1, MAX_TEMPO);
    }

    /// <summary>
    /// Id des Siegers, null solange das Spiel noch läuft. CheckDefeat setzt diesen Wert.
    /// </summary>
    internal int? Winner { get; private set; }

    /// <summary>Ist das Spiel zu Ende? Auch ohne Sieger, wenn der Spieler gegen mehrere Gegner verloren hat.</summary>
    internal bool GameOver => _gameOverShown;

    /// <summary>
    /// Gezeichnete Bilder pro Sekunde (gemessener FPS-Wert).
    /// </summary>
    internal double Fps { get; private set; }

    /// <summary>
    /// Rechenzeit der Welt-Simulation pro Bild in Millisekunden (gleitendes Mittel).
    /// </summary>
    internal double UpdateMs { get; private set; }

    /// <summary>Zeichenzeit eines Bilds auf der CPU in Millisekunden (gleitendes Mittel).</summary>
    internal double DrawMs { get; private set; }

    /// <summary>Nimmt die Zeichenzeit eines Bilds in das gleitende Mittel DrawMs auf.</summary>
    private void MeasureDrawTime(double ms) => DrawMs = DrawMs == 0 ? ms : DrawMs * 0.95 + ms * 0.05;

    private readonly Stopwatch _fpsWatch = Stopwatch.StartNew();
    private int _fpsFrames;

    /// <summary>
    /// Misst die Rechenzeit eines Simulationsschritts und aktualisiert das gleitende Mittel UpdateMs.
    /// </summary>
    private void MeasureUpdate(double ms)
    {
        UpdateMs = UpdateMs == 0 ? ms : UpdateMs * 0.95 + ms * 0.05;
    }

    /// <summary>
    /// Misst die Anzahl gezeichneter Bilder und aktualisiert Fps mindestens einmal pro Sekunde.
    /// </summary>
    private void MeasureDraw()
    {
        _fpsFrames++;
        double elapsed = _fpsWatch.Elapsed.TotalSeconds;
        if (elapsed >= 1.0)
        {
            Fps = _fpsFrames / elapsed;
            _fpsFrames = 0;
            _fpsWatch.Restart();
        }
    }

    /// <summary>
    /// Reiht bis zu count Einheiten ein. Jede Einheit wird in ein eigenes fertiges Gebäude eingereiht,
    /// das die angegebene Unit ausbildet (Products-Eintrag mit diesem Gebäude und dieser Unit,
    /// From höchstens Ages.Current des Spielers), nicht forscht und die kürzeste Warteschlange hat
    /// (bei Gleichstand das erste). Die Wahl wird je Einheit neu getroffen.
    /// Abbruch, sobald es kein Gebäude mehr gibt oder TrainSoldierForOwner false liefert.
    /// </summary>
    /// <param name="ownerId">Der Spieler (0 oder 1).</param>
    /// <param name="unit">Die auszubildende Einheit.</param>
    /// <param name="count">Maximal so viele Einheiten einreihen.</param>
    /// <returns>Die Anzahl tatsächlich eingereiher Einheiten.</returns>
    internal int TrainSoldiers(int ownerId, UnitType unit, int count)
    {
        var owner = PlayerById(ownerId);
        int trained = 0;

        for (int i = 0; i < count; i++)
        {
            // Finde das Gebäude mit der kürzesten Warteschlange, das diese Unit ausbilden kann
            Data.Building? bestBuilding = null;
            int bestQueueLength = int.MaxValue;

            foreach (var building in tileMap.Buildings)
            {
                if (building.OwnerId != ownerId || !building.IsComplete)
                    continue;

                // Prüfe, ob dieses Gebäude die Unit ausbilden kann
                bool trains = Products.Any(p =>
                    p.Building == building.Core.BuildingType &&
                    p.Unit == unit &&
                    p.From <= owner.Ages.Current);
                if (!trains)
                    continue;

                // Nicht forschen
                if (building.Research.IsBusy)
                    continue;

                int queueLength = building.Training.Count;
                if (queueLength < bestQueueLength)
                {
                    bestQueueLength = queueLength;
                    bestBuilding = building;
                }
            }

            if (bestBuilding == null)
                break;

            if (!TrainSoldierForOwner(ownerId, bestBuilding, unit))
                break;

            trained++;
        }

        return trained;
    }

    /// <summary>
    /// Findet die Kachel im Quadrat x±radius, y±radius (nur auf der Karte), die (x, y) am nächsten liegt
    /// (Quadrat des Abstands, bei Gleichstand die zuerst gefundene, x außen, y innen).
    /// Für alles außer BuildingType.Dock muss die Kachel außerdem auf der Landmasse des eigenen
    /// Stadtzentrums liegen (tileMap.SameLand(Kachel, Mitte des Stadtzentrums)), wenn es eins gibt.
    /// CanPlace prüft Nebel und Platz schon selbst, aber keine Rohstoffe.
    /// Mindestens eine Kachel am Rand der Grundfläche muss ein eigener Dorfbewohner zu Fuß erreichen -
    /// eine ringsum zugebaute Lücke bliebe für immer Baustelle. Ohne Dorfbewohner entfällt das.
    /// </summary>
    /// <param name="ownerId">Der Spieler (0 oder 1).</param>
    /// <param name="type">Der zu platzierende Gebäudetyp.</param>
    /// <param name="x">X-Koordinate des Suchzentrums.</param>
    /// <param name="y">Y-Koordinate des Suchzentrums.</param>
    /// <param name="radius">Suchradius in Kacheln.</param>
    /// <returns>Die gefundene Kachel oder null, wenn keine passt.</returns>
    internal (int X, int Y)? FindPlaceFor(int ownerId, BuildingType type, int x, int y, int radius)
    {
        (int X, int Y)? best = null;
        int bestDistSq = int.MaxValue;

        var townCenter = TownCenterOf(ownerId);
        bool checkLand = type != BuildingType.Dock && townCenter != null;
        int tcX = townCenter?.X ?? 0;
        int tcY = townCenter?.Y ?? 0;

        var onFoot = ReachOfVillagers(ownerId);
        int size = AoE.Core.Economy.BuildingRules.SizeOf(type);

        for (int dx = -radius; dx <= radius; dx++)
        {
            for (int dy = -radius; dy <= radius; dy++)
            {
                int cx = x + dx;
                int cy = y + dy;

                // Nur auf der Karte
                if (cx < 0 || cx >= tileMap.Width || cy < 0 || cy >= tileMap.Height)
                    continue;

                // Für Dock oder ohne Stadtzentrum: nur CanPlace prüfen
                if (checkLand && !tileMap.SameLand(cx, cy, tcX, tcY))
                    continue;

                // CanPlace prüft Nebel und Platz
                if (!CanPlace(ownerId, type, new Vector2(cx, cy)))
                    continue;

                int distSq = dx * dx + dy * dy;
                if (distSq < bestDistSq && (onFoot.Count == 0 || TouchesReach(onFoot, cx, cy, size)))
                {
                    bestDistSq = distSq;
                    best = (cx, cy);
                }
            }
        }

        return best;
    }

    /// <summary>Alle Kacheln, die irgendein lebender Dorfbewohner des Spielers zu Fuß erreicht.</summary>
    private HashSet<Point> ReachOfVillagers(int ownerId)
    {
        var reach = new HashSet<Point>();
        foreach (var u in units)
        {
            if (u.OwnerId != ownerId || u.Type != UnitType.Villager || u.State == UnitState.Dead)
                continue;
            var cell = tileMap.WorldToGrid(u.Position);
            var start = new Point((int)cell.X, (int)cell.Y);
            if (!reach.Contains(start))
                reach.UnionWith(tileMap.WalkReach(start, int.MaxValue));
        }
        return reach;
    }

    /// <summary>Ob eine Kachel direkt neben der Grundfläche (ohne die Ecken) in reach liegt.</summary>
    private static bool TouchesReach(HashSet<Point> reach, int x, int y, int size)
    {
        for (int i = 0; i < size; i++)
        {
            if (reach.Contains(new Point(x + i, y - 1)) || reach.Contains(new Point(x + i, y + size))
                || reach.Contains(new Point(x - 1, y + i)) || reach.Contains(new Point(x + size, y + i)))
                return true;
        }
        return false;
    }

    /// <summary>
    /// Gibt den eigenen Einheiten mit den angegebenen Ids einen Befehl.
    /// Es werden nur eigene Einheiten mit u.Id.GetHashCode() in ids und State ungleich UnitState.Dead berücksichtigt.
    /// Gibt es welche und liegt (x, y) auf der Karte, bekommen sie zusammen IssueCommand(ownerId, liste, new Vector2(x, y)).
    /// Auf einen Gegner ist das ein Angriff, auf eine Quelle ein Sammelauftrag, sonst ein Laufbefehl in Aufstellung.
    /// </summary>
    /// <param name="ownerId">Der Spieler (0 oder 1).</param>
    /// <param name="ids">Die Hash-Codes der Einheiten-Ids.</param>
    /// <param name="x">Ziel-X-Koordinate.</param>
    /// <param name="y">Ziel-Y-Koordinate.</param>
    /// <returns>Die Anzahl der befohlenen Einheiten, sonst 0.</returns>
    internal int CommandUnits(int ownerId, IReadOnlyCollection<int> ids, int x, int y)
    {
        if (x < 0 || x >= tileMap.Width || y < 0 || y >= tileMap.Height)
            return 0;

        var selectedUnits = units
            .Where(u => u.OwnerId == ownerId && ids.Contains(u.Id.GetHashCode()) && u.State != UnitState.Dead)
            .ToList();

        if (selectedUnits.Count == 0)
            return 0;

        IssueCommand(ownerId, selectedUnits, new Vector2(x, y));
        return selectedUnits.Count;
    }

    /// <summary>
    /// Erzeugt für jede Kartenzeile y einen Text mit einem Zeichen je x - das, was der Spieler weiß.
    /// Regeln in dieser Reihenfolge, die erste zutreffende gilt:
    /// '?' nicht erkundet (IsTileExplored);
    /// ein Tier (tile.Animal nicht null oder Food ist ein Tier, FoodSources.IsWild als Erweiterungsmethode tile.Food.IsWild()),
    /// das der Spieler gerade nicht sieht (IsTileVisible): '.';
    /// 'r' lebendes Raubtier: tile.Food.IsPredator() und (ResourceType null);
    /// 'e' Wildschwein: Food == FoodSource.Boar und ResourceAmount > 0;
    /// 'i' Fisch: Food == FoodSource.Fish und ResourceAmount > 0;
    /// 'a' Feld: tile.Farm;
    /// 'f' andere Nahrung: ResourceType == Resource.Food und ResourceAmount > 0;
    /// 'w' Holz, 'g' Gold, 's' Stein, jeweils ResourceType und ResourceAmount > 0;
    /// 'O' eigenes, 'X' fremdes Gebäude auf der Kachel (aus tileMap.Buildings, Fläche X..X+Width-1, Y..Y+Height-1;
    /// vorher einmal in ein int[,]-Feld eintragen: OwnerId + 1, also 0 = kein Gebäude - ein neues Feld ist voller Nullen);
    /// '~' Wasser (Type == TileType.Water) und nicht begehbar;
    /// '.' begehbar (IsWalkable); sonst '#'.
    /// </summary>
    /// <param name="ownerId">Der Spieler (0 oder 1).</param>
    /// <returns>Ein Array mit einer Zeile pro Kartenzeile y.</returns>
    internal string[] MapRows(int ownerId)
    {
        // Initially fill building map with zeros (no building)
        int[,] buildingMap = new int[tileMap.Width, tileMap.Height];
        
        // Fill in building ownership (OwnerId + 1, so 0 = no building)
        foreach (var building in tileMap.Buildings)
        {
            for (int bx = building.X; bx < building.X + building.Width; bx++)
            {
                for (int by = building.Y; by < building.Y + building.Height; by++)
                {
                    if (bx >= 0 && bx < tileMap.Width && by >= 0 && by < tileMap.Height)
                    {
                        buildingMap[bx, by] = building.OwnerId + 1;
                    }
                }
            }
        }

        var rows = new string[tileMap.Height];

        for (int y = 0; y < tileMap.Height; y++)
        {
            var rowChars = new char[tileMap.Width];

            for (int x = 0; x < tileMap.Width; x++)
            {
                var tile = tileMap.GetTile(x, y);
                char symbol;

                // '?' nicht erkundet
                if (!tileMap.IsTileExplored(x, y, ownerId))
                {
                    symbol = '?';
                }
                // Tier, das nicht sichtbar ist
                else if ((tile.Animal != null || (tile.Food != null && tile.Food.IsWild())) && !tileMap.IsTileVisible(x, y, ownerId))
                {
                    symbol = '.';
                }
                // 'r' lebendes Raubtier
                else if (tile.Food != null && tile.Food.IsPredator() && tile.ResourceType == null)
                {
                    symbol = 'r';
                }
                // 'e' Wildschwein
                else if (tile.Food == FoodSource.Boar && tile.ResourceAmount > 0)
                {
                    symbol = 'e';
                }
                // 'i' Fisch
                else if (tile.Food == FoodSource.Fish && tile.ResourceAmount > 0)
                {
                    symbol = 'i';
                }
                // 'a' Feld
                else if (tile.Farm)
                {
                    symbol = 'a';
                }
                // 'f' andere Nahrung
                else if (tile.ResourceType == Resource.Food && tile.ResourceAmount > 0)
                {
                    symbol = 'f';
                }
                // 'w' Holz
                else if (tile.ResourceType == Resource.Wood && tile.ResourceAmount > 0)
                {
                    symbol = 'w';
                }
                // 'g' Gold
                else if (tile.ResourceType == Resource.Gold && tile.ResourceAmount > 0)
                {
                    symbol = 'g';
                }
                // 's' Stein
                else if (tile.ResourceType == Resource.Stone && tile.ResourceAmount > 0)
                {
                    symbol = 's';
                }
                // 'O' eigenes oder 'X' fremdes Gebäude
                else if (buildingMap[x, y] > 0)
                {
                    symbol = buildingMap[x, y] - 1 == ownerId ? 'O' : 'X';
                }
                // '~' Wasser und nicht begehbar
                else if (tile.Type == TileType.Water && !tileMap.IsWalkable(x, y))
                {
                    symbol = '~';
                }
                // '.' begehbar
                else if (tileMap.IsWalkable(x, y))
                {
                    symbol = '.';
                }
                // sonst '#'
                else
                {
                    symbol = '#';
                }

                rowChars[x] = symbol;
            }

            rows[y] = new string(rowChars);
        }

        return rows;
    }
}