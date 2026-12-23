using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using AgeRules = AoE.Core.Economy.AgeRules;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using Construction = AoE.Core.Economy.Construction;
using CoreVillager = AoE.Core.Entities.Villager;
using TechEffects = AoE.Core.Economy.TechEffects;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Owner-generic Baustelle anlegen, bezahlen und die übergebenen
    /// Dorfbewohner schicken — die KI-Schnittstelle. Rückgabe
    /// false, wenn der Platz nicht passt oder die Rohstoffe fehlen.
    /// </summary>
    internal bool PlaceBuildingFor(int ownerId, BuildingType type, Vector2 cell, List<Unit> builders)
    {
        // Dorfzentrum: es gibt genau EINES — das Start-Dorfzentrum. Man kann
        // kein zweites bauen und kein neues, wenn das alte fällt. Damit ist
        // „Dorfzentrum weg" endgültig die Niederlage (DefeatRule): wer ohne
        // Dorfzentrum dasteht, hat verloren und kann die Seite nicht mehr
        // weiterführen (keine Dorfbewohner-Quelle mehr).
        if (type == BuildingType.TownCenter)
            return false;

        // Das Zeitalter gilt für alle: Mensch, Computergegner und Schnittstelle
        var owner = ownerId == 0 ? player1 : player2;
        if (!AgeRules.IsUnlocked(type, owner.Ages.Current))
            return false;
        if (!CanPlace(ownerId, type, cell))
            return false;
        // JZ3: im Winter keine neue Farm - für Spieler und KI gleich
        if (type == BuildingType.Farm && !tileMap.CanSow)
            return false;
        var cost = BuildingRules.CostOf(type);
        if (!owner.Resources.PayCost(cost))
            return false;
        if (ownerId == 0)
        {
            // Nach einem Mauerstück bleibt der Setzmodus an, damit der Spieler
            // mit weiteren Klicks eine Mauerreihe legt; nach jedem anderen
            // Gebäude wird er wie bisher ausgeschaltet.
            if (type != BuildingType.PalisadeWall && type != BuildingType.StoneWall)
                placing = null;   // Setzmodus nur für die menschliche Spielweise
        }

        var villagers = builders.Where(u => u.Core is CoreVillager).ToList();

        // Farm: kein Gebäude, das man baut — ein 3×3-Feld, das man anlegt und
        // das wächst. Die angegebenen Dorfbewohner werden sofort dazu geschickt.
        if (type == BuildingType.Farm)
        {
            // Pferdekummet (P2): die Kachel trägt mehr Vorrat als der Standard
            tileMap.PlantCrop((int)cell.X, (int)cell.Y, BuildingRules.SizeOf(type), TechEffects.FarmFood(owner.Techs, TileMap.FARM_FOOD));
            HarvestFarm((int)cell.X, (int)cell.Y, villagers);
            return true;
        }

        if (!string.IsNullOrEmpty(BuildingNameOrNull(type)))
        {
            // Der Hafen verdrängt Fischschwärme auf seiner Grundfläche (TileMap.CanPlaceDock)
            if (type == BuildingType.Dock)
                tileMap.ClearFish((int)cell.X, (int)cell.Y, BuildingRules.SizeOf(type));
            var site = tileMap.AddBuilding((int)cell.X, (int)cell.Y, BuildingName(type), ownerId, BuildingRules.SizeOf(type));
            site.Construction = new Construction(BuildingRules.BuildSecondsOf(type));
            // Maurerkunst (P2): gilt auch für neue Gebäude
            TechEffects.ApplyAll(owner.Techs, site.Core);
            foreach (var unit in villagers)
                AssignBuilder(unit, site);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Schickt einen Dorfbewohner an eine Baustelle: ein laufender
    /// Sammelauftrag endet, er läuft auf eine Kachel am Rand und baut dort
    /// (UpdateConstruction). Ist kein Rand erreichbar, wird er untätig.
    /// VERTRAG (zusätzlich): unter den Randkacheln zählen zuerst nur die, die er zu Fuß erreicht
    /// (TileMap.WalkReach von seiner Kachel aus) - am Hafen schneiden Wasser und Gebäude sonst eine
    /// Seite ab, und er liefe die bevorzugte, aber unerreichbare Seite an; erst wenn keine davon
    /// begehbar ist, gilt SiteStandCell ohne diese Einschränkung.
    /// </summary>
    internal void AssignBuilder(Unit unit, Building site)
    {
        unit.Job = null;
        unit.BuildSite = site;
        var at = WorldToGrid(unit.Position);
        var reach = tileMap.WalkReach(new Point((int)at.X, (int)at.Y), WALK_REACH_LIMIT);
        var stand = SiteStandCell(site, unit, reach) ?? SiteStandCell(site, unit);
        if (stand != null)
        {
            // Der Arbeitsstandpunkt: eine viertel Kachel von der Wand entfernt —
            // näher als die frühere halbe Kachel, immer auf der eigenen
            // (begehbaren) Ringkachel.
            var standPoint = BuildStandPoint(site, stand.Value);
            unit.TargetPosition = standPoint;
            unit.Path = tileMap.FindPath(unit.Position, standPoint);
            if (unit.Path.Count > 0)
            {
                unit.State = UnitState.Moving;
                return;
            }
            if (WorldToGrid(unit.Position) == stand.Value)
            {
                // Schon auf der richtigen Kachel: die letzten Pixel direkt,
                // sonst an die Wand.
                if (Vector2.Distance(unit.Position, standPoint) >= 2f)
                {
                    unit.Path = new List<Vector2> { standPoint };
                    unit.State = UnitState.Moving;
                }
                else
                    unit.State = UnitState.Building;   // steht schon dort
                return;
            }
        }
        unit.BuildSite = null;
        unit.State = UnitState.Idle;
    }

    /// <summary>So viele Kacheln sucht AssignBuilder höchstens ab, um zu wissen, was ein
    /// Dorfbewohner zu Fuß erreicht - mehr als jede Insel und jedes Stück Festland, das er
    /// sinnvoll ablaufen würde.</summary>
    private const int WALK_REACH_LIMIT = 20000;

    /// <summary>
    /// Begehbare Kachel direkt am Rand einer Baustelle, die dem Dorfbewohner
    /// am nächsten liegt. Kacheln, auf die schon ein anderer Bauarbeiter
    /// derselben Baustelle zuläuft, kommen nur dran, wenn keine andere frei
    /// ist - so verteilen sich mehrere um das Gebäude. null, wenn keine
    /// Randkachel begehbar ist.
    /// VERTRAG (zusätzlich): Kacheln links und rechts der Baustelle (Spalten
    /// site.X - 1 und site.X + site.Width) gehen allen anderen vor - die Figuren
    /// zeigen sich nur von der Seite und hämmern sonst ins Leere; erst wenn dort
    /// keine begehbar ist, kommen die Reihen darüber und darunter dran. Ist
    /// <paramref name="allowed"/> gesetzt, zählen nur Kacheln daraus.
    /// </summary>
    private Vector2? SiteStandCell(Building site, Unit unit, ISet<Point> allowed = null)
    {
        Vector2? best = null, bestFree = null;
        float bestDistance = float.MaxValue, bestFreeDistance = float.MaxValue;
        for (int x = site.X - 1; x <= site.X + site.Width; x++)
        {
            for (int y = site.Y - 1; y <= site.Y + site.Height; y++)
            {
                bool onRing = x == site.X - 1 || x == site.X + site.Width
                           || y == site.Y - 1 || y == site.Y + site.Height;
                if (!onRing || !tileMap.IsWalkable(x, y) || allowed?.Contains(new Point(x, y)) == false)
                    continue;

                var cell = new Vector2(x, y);
                float distance = Vector2.DistanceSquared(GridToWorld(cell), unit.Position);
                // Kacheln, die nicht links oder rechts der Baustelle liegen,
                // zurückstellen: die Figuren zeigen sich nur von der Seite und
                // hämmern sonst seitlich ins Leere - erst wenn dort keine
                // begehbar ist, kommen die Reihen darüber und darunter dran.
                if (x != site.X - 1 && x != site.X + site.Width)
                    distance += 1e9f;
                if (distance < bestDistance)
                {
                    best = cell;
                    bestDistance = distance;
                }
                bool taken = units.Any(u => u != unit && u.BuildSite == site
                                            && WorldToGrid(u.TargetPosition) == cell);
                if (!taken && distance < bestFreeDistance)
                {
                    bestFree = cell;
                    bestFreeDistance = distance;
                }
            }
        }
        return bestFree ?? best;
    }
}
