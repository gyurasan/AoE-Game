using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Age = AoE.Core.Economy.Age;
using AgeRules = AoE.Core.Economy.AgeRules;
using Tech = AoE.Core.Economy.Tech;
using TechEffects = AoE.Core.Economy.TechEffects;
using TechRules = AoE.Core.Economy.TechRules;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>Das Zeitalter des Spielers owner - danach richtet sich, wie seine Gebäude aussehen.</summary>
    internal Age AgeOf(int owner) => PlayerById(owner).Ages.Current;

    /// <summary>
    /// Das Gebäude, in dem Spieler <paramref name="ownerId"/> die Forschung <paramref name="tech"/> jetzt beginnen kann, sonst
    /// null - ohne Blick auf die Rohstoffe (KI-Schnittstelle).
    /// VERTRAG: null, wenn Techs.CanStart(tech, Ages.Current) des Spielers nicht gilt. Sonst unter seinen fertigen
    /// Gebäuden (OwnerId, IsComplete) vom Typ TechRules.BuildingOf(tech), die nicht forschen (Research.IsBusy), das mit der
    /// kürzesten Warteschlange (Training.Count, bei Gleichstand das erste); das Hauptzentrum zählt nicht, solange
    /// der Aufstieg läuft (IsAdvancing).
    /// </summary>
    internal Data.Building ResearchSiteFor(int ownerId, Tech tech)
    {
        var owner = PlayerById(ownerId);
        if (!owner.Techs.CanStart(tech, owner.Ages.Current)) return null;

        return tileMap.Buildings
            .Where(b => b.OwnerId == ownerId && b.IsComplete
                && b.Core.BuildingType == TechRules.BuildingOf(tech)
                && !b.Research.IsBusy
                && !IsAdvancing(b))
            .OrderBy(b => b.Training.Count)
            .FirstOrDefault();
    }

    /// <summary>
    /// Owner-generic Version der Forschung — die KI-Schnittstelle: beginnt <paramref name="tech"/> im Gebäude aus
    /// <see cref="ResearchSiteFor"/> und bezahlt sofort. false ohne HUD-Meldung, wenn keins frei ist oder die Rohstoffe fehlen.
    /// </summary>
    internal bool ResearchForOwner(int ownerId, Tech tech)
    {
        var site = ResearchSiteFor(ownerId, tech);
        if (site == null) return false;

        var owner = PlayerById(ownerId);
        return site.Research.TryStart(tech, owner.Ages.Current, owner.Techs, owner.Resources);
    }

    /// <summary>
    /// Owner-generic Version des Aufstiegs — die KI-Schnittstelle.
    /// </summary>
    internal bool AdvanceAge(int ownerId)
    {
        var owner = PlayerById(ownerId);
        var ages = owner.Ages;
        if (TownCenterOf(ownerId) is not { IsComplete: true }) return false;
        if (TownCenterOf(ownerId).Research.IsBusy) return false;   // das Stadtzentrum forscht gerade (wie beim Spieler)
        if (ages.Target is { } target) return false;
        if (AgeRules.Next(ages.Current) is not { } next) return false;
        return ages.TryStart(owner.Resources);
    }

    /// <summary>
    /// Aufstieg aller Spieler fortschreiben. Ist er fertig, gilt das neue
    /// Zeitalter, und die obere Leiste meldet es für Spieler 0. Bei jedem
    /// Aufstieg rücken die vorhandenen Trampelpfade zur neuen Weg-Stufe auf
    /// (C12): besser und besser mit jeder Zeit; danach bekommen alle Gebäude
    /// des Spielers ihren Weg bis ans Stadtzentrum (ConnectAllToRoads, C16, C16c).
    /// </summary>
    internal void UpdateAges(float dt)
    {
        float dts = dt * _productionSpeed;
        for (int owner = 0; owner < players.Length; owner++)
        {
            var ages = players[owner].Ages;
            if (!ages.Update(dts))
                continue;
            if (owner == 0)
                Notify(Lang.F("{0} erreicht", Lang.T(AgeRules.NameOf(ages.Current))));
            tileMap.UpgradeRoads(TileMap.LevelOfAge(ages.Current));
            ConnectAllToRoads(owner);
        }
    }

    /// <summary>
    /// Forscht in allen Gebäuden (P2).
    /// VERTRAG: für jedes Gebäude b in tileMap.Buildings, für das
    /// b.Research.Update(dt, Techs seines Besitzers, out var tech) true liefert (Besitzer 0 ist
    /// player1, sonst player2): TechEffects.Apply(tech, ...) einmal auf den Core jeder Einheit
    /// in units und jedes Gebäudes in tileMap.Buildings desselben Besitzers (OwnerId gleich
    /// b.OwnerId) - ab jetzt gilt die Wirkung für alles, was er schon hat. Bei Besitzer 0
    /// meldet die Leiste "{TechRules.NameOf(tech)} erforscht" (ShowHudMessage).
    /// </summary>
    internal void UpdateResearch(float dt)
    {
        foreach (var b in tileMap.Buildings)
        {
            var owner = PlayerById(b.OwnerId);
            // Forscht das Gebäude und ist die Forschung fertig?
            if (!b.Research.Update(dt * _productionSpeed, owner.Techs, out var tech))
                continue;

            // Die fertige Forschung wirkt auf alles, was der Spieler hat und
            // noch bekommt: jede Einheit und jedes Gebäude desselben Besitzers
            foreach (var unit in units.Where(u => u.OwnerId == b.OwnerId))
                TechEffects.Apply(tech, unit.Core);
            foreach (var building in tileMap.Buildings.Where(x => x.OwnerId == b.OwnerId))
                TechEffects.Apply(tech, building.Core);

            // Für Spieler 0 meldet die Leiste die fertige Forschung
            if (b.OwnerId == 0)
                Notify(Lang.F("{0} erforscht", Lang.T(TechRules.NameOf(tech))));
        }
    }
}
