using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using Population = AoE.Core.Economy.Population;
using TechEffects = AoE.Core.Economy.TechEffects;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Bevölkerungsgrenze beider Spieler aus ihren fertigen Gebäuden:
    /// Stadtzentrum und Haus geben je 5 Plätze, höchstens 200 (AoE.Core,
    /// Population.Capacity). Eine Baustelle zählt noch nicht.
    /// </summary>
    private void UpdatePopulationLimits()
    {
        foreach (var player in new[] { player1, player2 })
        {
            player.PopulationLimit = Population.Capacity(
                tileMap.Buildings.Where(b => b.OwnerId == player.Id && b.IsComplete)
                                 .Select(b => b.Core.BuildingType),
                _populationCap);
        }
    }

    // Fertige Einheiten, die am Gebäude noch keinen Platz fanden (ein Schiff braucht offenes
    // Wasser ohne anderes Schiff darauf) - sie erscheinen, sobald einer frei wird
    private readonly Dictionary<Building, UnitType> _waitingSpawn = new();

    /// <summary>
    /// Bildet in allen Gebäuden aus. Ist die Bevölkerungsgrenze erreicht,
    /// steht die Ausbildung still (TrainingQueue.IsBlocked). Ein fertiger
    /// Dorfbewohner erscheint auf der nächsten freien Kachel am Gebäude.
    /// VERTRAG (zusätzlich): findet die fertige Einheit keinen Platz (SpawnCell bzw. ShipSpawnCell
    /// null), geht sie nicht verloren - sie wartet am Gebäude (_waitingSpawn), das so lange nicht
    /// weiter ausbildet, und erscheint im ersten Update, in dem ein Platz frei ist.
    /// </summary>
    private void UpdateTraining(float dt)
    {
        float dts = dt * _productionSpeed;
        if (_waitingSpawn.Count > 0)
            foreach (var gone in _waitingSpawn.Keys.Where(b => !tileMap.Buildings.Contains(b)).ToList())
                _waitingSpawn.Remove(gone);
        foreach (var building in tileMap.Buildings)
        {
            var player = building.OwnerId == 0 ? player1 : player2;
            if (_waitingSpawn.TryGetValue(building, out var waiting))
            {
                if (Spawn(building, waiting, player))
                    _waitingSpawn.Remove(building);
                continue;
            }
            // Während des Aufstiegs forscht das Stadtzentrum und bildet nicht aus
            if (player.Ages.IsResearching && building.Core.BuildingType == BuildingType.TownCenter)
                continue;
            // Forscht das Gebäude gerade, bildet es nicht aus (P2)
            if (building.Research.IsBusy)
                continue;
            // Die fertige Einheit aufheben: sie erscheint am Gebäude (P1).
            // F15: Belagerungsgeräte belegen mehrere Plätze — die Warteschlange
            // bildet nur aus, wenn der Bedarf der vordersten Einheit noch passt.
            // Wehrpflicht (F17), Soldaten sind schneller ausgebildet.
            if (!building.Training.Update(dts * TechEffects.TrainingFactor(
                player.Techs, building.Core.BuildingType), player.PopulationCount, player.PopulationLimit,
                    t => CoreUnits.PopulationSlots(t), out var finished))
                continue;

            if (!Spawn(building, finished, player))
                _waitingSpawn[building] = finished;   // rundum zugestellt - sie wartet
        }
    }

    /// <summary>Setzt eine fertige Einheit an ihr Gebäude (Schiffe aufs Wasser davor); false, wenn
    /// dort kein Platz frei ist.</summary>
    private bool Spawn(Building building, UnitType type, Player player)
    {
        var cell = Unit.IsShipType(type)
            ? ShipSpawnCell(building)
            : SpawnCell(building);
        if (cell == null)
            return false;
        // Statt eines Dorfbewohners erscheint die ausgebildete Einheit (P1)
        var unit = tileMap.AddUnit(type, (int)cell.Value.X, (int)cell.Value.Y, building.OwnerId);
        player.AddUnit(unit);
        // Was der Spieler schon erforscht hat, gilt auch für die neue Einheit (P2)
        TechEffects.ApplyAll(player.Techs, unit.Core);
        // Ein Fischerboot fährt gleich zum nächsten Schwarm, statt untätig am Hafen zu warten
        if (type == UnitType.FishingBoat)
            SendBoatFishing(unit);
        return true;
    }

    /// <summary>
    /// Nächste freie Kachel rund um ein Gebäude: Ring um Ring nach außen,
    /// höchstens 8 Kacheln weit, jeweils zeilenweise von oben links. Frei
    /// heißt begehbar und ohne Einheit darauf. null, wenn keine frei ist.
    /// </summary>
    private Vector2? SpawnCell(Building building)
    {
        for (int r = 1; r <= 8; r++)
        {
            int left = building.X - r, right = building.X + building.Width - 1 + r;
            int top = building.Y - r, bottom = building.Y + building.Height - 1 + r;
            for (int y = top; y <= bottom; y++)
            {
                for (int x = left; x <= right; x++)
                {
                    // Nur der Rand des Rings, das Innere ist schon geprüft
                    if (x != left && x != right && y != top && y != bottom)
                        continue;
                    var cell = new Vector2(x, y);
                    if (tileMap.IsWalkable(x, y) && !units.Any(u => WorldToGrid(u.Position) == cell))
                        return cell;
                }
            }
        }
        return null;
    }
}
