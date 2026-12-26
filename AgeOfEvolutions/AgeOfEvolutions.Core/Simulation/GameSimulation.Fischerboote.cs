using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using CoreFishingBoat = AoE.Core.Entities.FishingBoat;
using CorePosition = AoE.Core.Entities.Position;
using GatherJob = AoE.Core.Economy.GatherJob;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using IGatherWorld = AoE.Core.Economy.IGatherWorld;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

// Fischerboote (Nutzer 2026-12-16: „wurden die fischer boote schon realisiert“ → „bitte dann gleich
// Einbauen und Testen“). Der Hafen bildet sie aus (Taste E, 75 Holz). Ein Linksklick des Boots auf
// einen Fischschwarm gibt ihm denselben Sammelauftrag wie einem Dorfbewohner (GatherJob) - nur auf
// dem Wasser: es fährt neben den Schwarm, fängt bis FishingBoat.CARRY_CAPACITY, bringt den Fang an
// den eigenen Hafen (BoatGatherWorld) und fährt zurück; ist der Schwarm leer, nimmt es den nächsten.
public sealed partial class GameSimulation
{
    /// <summary>Die Karte aus Sicht der Fischerboote (Fisch im selben Gewässer, Abgabe am Hafen).</summary>
    internal BoatGatherWorld _boatGatherWorld;

    /// <summary>
    /// So weit (Kacheln) sucht ein untätiges Boot der KI nach einem Schwarm (SendBoatFishing) - von
    /// seinem Hafen aus ist das gut eine Bildschirmbreite.
    /// </summary>
    internal const int BOAT_FISH_SEARCH = 40;

    /// <summary>Die Karte aus Sicht der Fischerboote - neu angelegt, sobald eine andere Karte gilt
    /// (neues Spiel, Spielstand geladen).</summary>
    internal BoatGatherWorld BoatWorld
    {
        get
        {
            if (_boatGatherWorld == null || !_boatGatherWorld.Covers(tileMap))
                _boatGatherWorld = new BoatGatherWorld(tileMap);
            return _boatGatherWorld;
        }
    }

    /// <summary>Die Sammelwelt einer Einheit: Schiffe fangen auf dem Wasser, alle anderen an Land.</summary>
    internal IGatherWorld GatherWorldFor(Unit unit) => unit.IsShip ? BoatWorld : gatherWorld;

    /// <summary>Sammeltempo im Verhältnis zum Dorfbewohner: das Fischerboot FishingBoat.GATHER_FACTOR, sonst 1.</summary>
    internal static float GatherFactorOf(Unit unit)
        => unit.Type == UnitType.FishingBoat ? CoreFishingBoat.GATHER_FACTOR : 1f;

    /// <summary>
    /// Der Fischschwarm unter dem Klick: eine Kachel mit Fisch und Restmenge, die
    /// <paramref name="ownerId"/> schon erkundet hat (ein Klick in den Nebel bleibt ein Fahrbefehl,
    /// wie an Land). Sonst null.
    /// </summary>
    internal CorePosition? FishSourceAt(Vector2 gridPos, int ownerId)
    {
        int x = (int)gridPos.X, y = (int)gridPos.Y;
        if (tileMap.GetTile(x, y) is not { Food: FoodSource.Fish, ResourceAmount: > 0 } tile
            || !string.IsNullOrEmpty(tile.Building)
            || !tileMap.IsTileExplored(x, y, ownerId))
            return null;
        return new CorePosition(x, y);
    }

    /// <summary>
    /// Schickt das Fischerboot an den Schwarm <paramref name="fish"/>.
    /// VERTRAG: Job = neuer GatherJob(Besitzer, Nahrung, fish, carrying, FishingBoat.CARRY_CAPACITY) -
    /// der Fang an Bord bleibt; UnloadAt null; dann FollowJob (Fahrt zum Schwarm oder sofort fangen).
    /// Andere Schiffe als das Fischerboot bleiben unverändert.
    /// </summary>
    internal void StartFishing(Unit boat, CorePosition fish, int carrying = 0)
    {
        if (boat.Type != UnitType.FishingBoat)
            return;
        boat.UnloadAt = null;
        boat.Job = new GatherJob(boat.OwnerId, Resource.Food, fish, carrying, CoreUnits.CarryCapacity(boat.Type));
        FollowJob(boat);
    }

    /// <summary>
    /// KI und Spieltests: schickt ein Fischerboot an den nächsten Schwarm in seinem Gewässer, höchstens
    /// <see cref="BOAT_FISH_SEARCH"/> Kacheln entfernt (BoatGatherWorld.FindNearestSource). false,
    /// wenn es keinen gibt oder die Einheit kein Fischerboot ist.
    /// </summary>
    internal bool SendBoatFishing(Unit boat)
    {
        if (boat.Type != UnitType.FishingBoat || boat.State == UnitState.Dead)
            return false;
        var at = WorldToGrid(boat.Position);
        var from = new CorePosition((int)at.X, (int)at.Y);
        if (BoatWorld.FindNearestSource(from, Resource.Food, BOAT_FISH_SEARCH) is not { } fish)
            return false;
        StartFishing(boat, fish, boat.Job?.Carrying ?? 0);
        return boat.Job != null;
    }

    /// <summary>
    /// FollowJob für Schiffe: wie an Land, nur mit Schiffswegen (FindShipPath).
    /// VERTRAG:
    /// - Gathering: Zustand Gathering.
    /// - ToDropOff: Ziel ist die Mitte der Abgabekachel am Hafen (job.DropOff). Liegt das Boot
    ///   schon auf ihr, liefert es ab (ArriveWithJob); sonst fährt es hin (Returning), wenn der
    ///   Schiffsweg genau auf dieser Kachel endet - sonst ist das Ziel unerreichbar (Unreachable).
    /// - ToSource: Ziel ist FishingStandCell am Schwarm; liegt das Boot schon darauf, beginnt es dort
    ///   (die letzten Pixel direkt, sonst ArriveWithJob); sonst fährt es hin (Moving), wenn der
    ///   Schiffsweg genau dort endet - sonst Unreachable.
    /// - Done (und jedes Schiff ohne Fang): Job null, untätig.
    /// </summary>
    internal void FollowBoatJob(Unit unit)
    {
        var job = unit.Job;
        if (job == null)
        {
            unit.State = UnitState.Idle;
            return;
        }
        switch (job.Phase)
        {
            case GatherPhase.Gathering:
                unit.Path.Clear();
                unit.State = UnitState.Gathering;
                break;

            case GatherPhase.ToDropOff:
            {
                var cell = new Vector2(job.DropOff.Value.X, job.DropOff.Value.Y);
                if (!SailTo(unit, cell, UnitState.Returning))
                {
                    job.Unreachable();
                    FollowBoatJob(unit);
                }
                break;
            }

            case GatherPhase.ToSource:
            {
                if (FishingStandCell(job.Source, unit) is not { } stand || !SailTo(unit, stand, UnitState.Moving))
                {
                    job.Unreachable();
                    FollowBoatJob(unit);
                }
                break;
            }

            default:
                unit.Job = null;
                unit.Path.Clear();
                unit.State = UnitState.Idle;
                break;
        }
    }

    /// <summary>
    /// Fährt das Schiff in die Mitte von <paramref name="cell"/> (Zustand <paramref name="moving"/>)
    /// oder meldet die Ankunft (ArriveWithJob), wenn es schon dort ist. false, wenn der Schiffsweg
    /// nicht auf dieser Kachel endet.
    /// </summary>
    internal bool SailTo(Unit unit, Vector2 cell, UnitState moving)
    {
        var target = GridToWorld(cell);
        unit.TargetPosition = target;
        if (WorldToGrid(unit.Position) == cell)
        {
            if (Vector2.Distance(unit.Position, target) >= 2f)
            {
                unit.Path = new List<Vector2> { target };
                unit.State = moving;
            }
            else
            {
                unit.Path.Clear();
                ArriveWithJob(unit);
            }
            return true;
        }
        var path = tileMap.FindShipPath(unit.Position, target);
        if (path.Count == 0 || WorldToGrid(path[^1]) != cell)
            return false;
        unit.Path = path;
        unit.State = moving;
        return true;
    }

    /// <summary>
    /// Wo das Boot am Schwarm <paramref name="fish"/> fängt: der Schwarm selbst oder eine seiner acht
    /// Nachbarkacheln - befahrbar und im selben Gewässer wie das Boot (TileMap.WaterRegion). Zuerst
    /// eine, auf der kein anderes Schiff liegt oder hinfährt, dann lieber neben dem Schwarm als auf
    /// ihm (er bleibt sichtbar), dann die dem Boot nächste. null, wenn keine passt.
    /// </summary>
    internal Vector2? FishingStandCell(CorePosition fish, Unit boat)
    {
        var at = WorldToGrid(boat.Position);
        int region = tileMap.WaterRegion((int)at.X, (int)at.Y);
        if (region == 0 || !tileMap.IsNavigable((int)at.X, (int)at.Y))
            region = tileMap.WaterRegion(fish.X, fish.Y);
        Vector2? best = null;
        (bool Taken, bool OnFish, float Distance) bestKey = default;
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                int x = fish.X + dx, y = fish.Y + dy;
                if (!tileMap.IsNavigable(x, y) || tileMap.WaterRegion(x, y) != region)
                    continue;
                var cell = new Vector2(x, y);
                bool taken = units.Any(u => u != boat && u.IsShip && u.State != UnitState.Dead
                                            && (WorldToGrid(u.Position) == cell
                                                || (u.Path.Count > 0 && WorldToGrid(u.TargetPosition) == cell)));
                var key = (taken, dx == 0 && dy == 0, Vector2.DistanceSquared(GridToWorld(cell), boat.Position));
                if (best == null || Better(key, bestKey))
                {
                    best = cell;
                    bestKey = key;
                }
            }
        }
        return best;

        static bool Better((bool Taken, bool OnFish, float Distance) a, (bool Taken, bool OnFish, float Distance) b)
        {
            if (a.Taken != b.Taken) return !a.Taken;
            if (a.OnFish != b.OnFish) return !a.OnFish;
            return a.Distance < b.Distance;
        }
    }
}
