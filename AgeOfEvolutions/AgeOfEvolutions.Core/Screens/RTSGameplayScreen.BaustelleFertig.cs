using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using CorePosition = AoE.Core.Entities.Position;
using GatherJob = AoE.Core.Economy.GatherJob;
using Resource = AoE.Core.Entities.Resource;
using TechEffects = AoE.Core.Economy.TechEffects;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Baut an allen Baustellen. Es zählen nur Dorfbewohner, die dort schon
    /// arbeiten (Zustand Building) - wer noch hinläuft, baut noch nicht. Ist
    /// ein Gebäude fertig, verliert es seine Baustelle, FinishConstruction
    /// schickt die Erbauer weiter, und ab der Feudalzeit legt ConnectToRoads
    /// seinen Weg bis ans Stadtzentrum (C16, C16c).
    /// </summary>
    private void UpdateConstruction(float dt)
    {
        UpdateWaitingWalls(dt);
        foreach (var site in tileMap.Buildings.Where(b => !b.IsComplete).ToList())
        {
            int builders = units.Count(u => u.BuildSite == site && u.State == UnitState.Building);
            // Tretkran (F17). Reparaturen bleiben, wie sie sind.
            if (site.Construction.Update(dt * _productionSpeed * TechEffects.BuildFactor(
                site.OwnerId == 0 ? player1.Techs : player2.Techs), builders))
            {
                site.Construction = null;
                FinishConstruction(site);
                // Ab der Feudalzeit bekommt das fertige Gebäude seinen Weg (C16)
                ConnectToRoads(site);
            }
        }
    }

    /// <summary>
    /// Ein Gebäude ist fertig: seine Erbauer hören auf, auch die, die noch
    /// hinlaufen. Wer ein Lager gebaut hat, sammelt gleich die passende
    /// Ressource in der Nähe - Holzfällerlager Holz, Bergbaulager das nähere
    /// von Gold und Stein, Mühle Nahrung. Wer nichts zu sammeln hat, baut an der
    /// nächsten unfertigen eigenen Baustelle weiter (NearestUnfinishedSite) - so
    /// werden liegengebliebene Baustellen nebenbei fertig. Sonst werden die
    /// Erbauer untätig.
    /// </summary>
    private void FinishConstruction(Building site)
    {
        var center = new CorePosition(site.X + site.Width / 2, site.Y + site.Height / 2);
        CorePosition? source = null;
        var resource = Resource.Food;
        foreach (var candidate in ResourcesFor(site.Core.BuildingType))
        {
            var found = gatherWorld.FindNearestSource(center, candidate, GatherJob.SEARCH_RADIUS);
            if (found != null && (source == null
                                  || found.Value.DistanceSquared(center) < source.Value.DistanceSquared(center)))
            {
                source = found;
                resource = candidate;
            }
        }

        var nextSite = source == null ? NearestUnfinishedSite(site) : null;
        bool onField = source is { } s && tileMap.GetTile(s.X, s.Y) is { Farm: true };
        foreach (var unit in units.Where(u => u.BuildSite == site).ToList())
        {
            unit.BuildSite = null;
            unit.Path.Clear();
            // Auf einem Feld bekommt jeder Erbauer seine eigene Kachel (je Feldkachel ein Bauer)
            var mine = !onField ? source
                : tileMap.FreeFarmTile(source.Value.X, source.Value.Y, unit, GatherJob.SEARCH_RADIUS) is { } free
                    ? new CorePosition(free.X, free.Y) : null;
            if (mine != null)
            {
                unit.Job = new GatherJob(unit.OwnerId, resource, mine.Value);
                FollowJob(unit);
            }
            else if (nextSite != null)
            {
                AssignBuilder(unit, nextSite);
            }
            else
            {
                unit.State = UnitState.Idle;
            }
        }
    }

    /// <summary>
    /// So weit (in Kacheln, Mitte zu Mitte) suchen Erbauer nach der nächsten
    /// unfertigen Baustelle - derselbe Umkreis wie beim Sammeln.
    /// </summary>
    private const int SITE_SEARCH_RADIUS = GatherJob.SEARCH_RADIUS;

    /// <summary>
    /// Die unfertige Baustelle desselben Spielers, deren Mitte der Mitte von
    /// <paramref name="from"/> am nächsten liegt, höchstens SITE_SEARCH_RADIUS
    /// Kacheln entfernt, oder null.
    /// </summary>
    private Building NearestUnfinishedSite(Building from)
    {
        var center = new Vector2(from.X + from.Width / 2f, from.Y + from.Height / 2f);
        Building best = null;
        float bestDistance = SITE_SEARCH_RADIUS;
        foreach (var b in tileMap.Buildings)
        {
            if (b == from || b.OwnerId != from.OwnerId || b.IsComplete)
                continue;
            float distance = Vector2.Distance(center, new Vector2(b.X + b.Width / 2f, b.Y + b.Height / 2f));
            if (distance <= bestDistance)
            {
                best = b;
                bestDistance = distance;
            }
        }
        return best;
    }
}
