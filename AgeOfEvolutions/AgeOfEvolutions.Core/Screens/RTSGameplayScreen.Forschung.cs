using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Age = AoE.Core.Economy.Age;
using AgeRules = AoE.Core.Economy.AgeRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using Tech = AoE.Core.Economy.Tech;
using TechEffects = AoE.Core.Economy.TechEffects;
using TechRules = AoE.Core.Economy.TechRules;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>Das Zeitalter des Spielers owner - danach richtet sich, wie seine Gebäude aussehen.</summary>
    private Age AgeOf(int owner) => (owner == 0 ? player1 : player2).Ages.Current;

    /// <summary>
    /// Beginnt im Gebäude <paramref name="b"/> die Forschung <paramref name="tech"/> für
    /// Spieler 0 (P2).
    /// VERTRAG:
    /// - Nur in einem fertigen eigenen Gebäude (OwnerId 0, IsComplete), in dem tech erforscht
    ///   wird (TechRules.BuildingOf(tech) gleich b.Core.BuildingType); sonst false, ohne Meldung.
    /// - Ist tech schon erforscht oder läuft schon (player1.Techs.IsResearched, IsPending) oder
    ///   ist es zu früh (TechRules.RequiredAgeOf(tech) später als player1.Ages.Current) oder fehlt der
    ///   Vorgänger (TechRules.PrerequisiteOf(tech)) - also nicht player1.Techs.CanStart: false,
    ///   ohne Meldung.
    /// - Forscht das Gebäude schon (b.Research.IsBusy) oder ist es ein Stadtzentrum, während
    ///   der Aufstieg läuft (player1.Ages.IsResearching): ShowHudMessage("Das Gebäude ist
    ///   beschäftigt"), false.
    /// - Sonst b.Research.TryStart(tech, player1.Ages.Current, player1.Techs, player1.Resources);
    ///   scheitert das an den Rohstoffen:
    ///   ShowHudMessage($"Nicht genug Rohstoffe ({CostText(TechRules.CostOf(tech))})"), false.
    ///   Gelingt es: true.
    /// </summary>
    internal bool Research(Data.Building b, Tech tech)
    {
        // Nur in einem fertigen eigenen Gebäude, in dem tech erforscht wird,
        // und erst ab dem Zeitalter der Forschung - sonst ohne Meldung
        if (b.OwnerId != 0 || !b.IsComplete || TechRules.BuildingOf(tech) != b.Core.BuildingType)
            return false;
        if (!player1.Techs.CanStart(tech, player1.Ages.Current))
            return false;

        // Forscht das Gebäude schon oder steigt das Stadtzentrum gerade auf:
        // es ist beschäftigt
        if (b.Research.IsBusy || (b.Core.BuildingType == BuildingType.TownCenter && player1.Ages.IsResearching))
        {
            ShowHudMessage(Lang.T("Das Gebäude ist beschäftigt"));
            return false;
        }

        // Kosten und Dauer kommen aus TechRules, bezahlt wird sofort
        if (!b.Research.TryStart(tech, player1.Ages.Current, player1.Techs, player1.Resources))
        {
            ShowHudMessage(Lang.F("Nicht genug Rohstoffe ({0})", CostText(TechRules.CostOf(tech))));
            return false;
        }
        return true;
    }

    /// <summary>
    /// Das Gebäude, in dem Spieler <paramref name="ownerId"/> die Forschung <paramref name="tech"/> jetzt beginnen kann, sonst
    /// null - ohne Blick auf die Rohstoffe (KI-Schnittstelle).
    /// VERTRAG: null, wenn Techs.CanStart(tech, Ages.Current) des Spielers nicht gilt. Sonst unter seinen fertigen
    /// Gebäuden (OwnerId, IsComplete) vom Typ TechRules.BuildingOf(tech), die nicht forschen (Research.IsBusy), das mit der
    /// kürzesten Warteschlange (Training.Count, bei Gleichstand das erste); ein Stadtzentrum zählt nicht, solange
    /// der Aufstieg läuft (Ages.IsResearching).
    /// </summary>
    internal Data.Building ResearchSiteFor(int ownerId, Tech tech)
    {
        var owner = ownerId == 0 ? player1 : player2;
        if (!owner.Techs.CanStart(tech, owner.Ages.Current)) return null;

        return tileMap.Buildings
            .Where(b => b.OwnerId == ownerId && b.IsComplete
                && b.Core.BuildingType == TechRules.BuildingOf(tech)
                && !b.Research.IsBusy
                && !(b.Core.BuildingType == BuildingType.TownCenter && owner.Ages.IsResearching))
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

        var owner = ownerId == 0 ? player1 : player2;
        return site.Research.TryStart(tech, owner.Ages.Current, owner.Techs, owner.Resources);
    }

    /// <summary>
    /// Owner-generic Version des Aufstiegs — die KI-Schnittstelle.
    /// </summary>
    internal bool AdvanceAge(int ownerId)
    {
        var owner = ownerId == 0 ? player1 : player2;
        var ages = owner.Ages;
        if (TownCenterOf(ownerId) == null) return false;
        if (TownCenterOf(ownerId).Research.IsBusy) return false;   // das Stadtzentrum forscht gerade (wie beim Spieler)
        if (ages.Target is { } target) return false;
        if (AgeRules.Next(ages.Current) is not { } next) return false;
        return ages.TryStart(owner.Resources);
    }

    /// <summary>
    /// Startet im Stadtzentrum von Spieler 0 den Aufstieg ins nächste Zeitalter
    /// (Taste A). Kosten und Dauer kommen aus AoE.Core (AgeRules), bezahlt wird
    /// sofort. Läuft schon ein Aufstieg, ist die Imperialzeit erreicht oder
    /// reichen die Rohstoffe nicht, erscheint ein kurzer Hinweis.
    /// </summary>
    private void AdvanceAge()
    {
        var ages = player1.Ages;
        // Aufstieg nur im ausgewählten Stadtzentrum, nicht immer im ersten
        if (SelectedOwnTownCenter() == null)
        {
            ShowHudMessage(Lang.T("Erst das Stadtzentrum auswählen"));
            return;
        }

        // Forscht das ausgewählte Stadtzentrum gerade, ist es beschäftigt (P2)
        if (SelectedOwnTownCenter().Research.IsBusy)
        {
            ShowHudMessage(Lang.T("Das Gebäude ist beschäftigt"));
            return;
        }

        if (ages.Target is { } target)
            ShowHudMessage(Lang.F("Aufstieg in die {0} läuft ({1} %)", Lang.T(AgeRules.NameOf(target)), (int)(ages.Progress * 100)));
        else if (AgeRules.Next(ages.Current) is not { } next)
            ShowHudMessage(Lang.T("Letztes Zeitalter erreicht"));
        else if (!ages.TryStart(player1.Resources))
            ShowHudMessage(Lang.F("{0} braucht {1}", Lang.T(AgeRules.NameOf(next)), CostText(AgeRules.CostOf(next))));
    }

    /// <summary>
    /// Aufstieg beider Spieler fortschreiben. Ist er fertig, gilt das neue
    /// Zeitalter, und die obere Leiste meldet es für Spieler 0. Bei jedem
    /// Aufstieg rücken die vorhandenen Trampelpfade zur neuen Weg-Stufe auf
    /// (C12): besser und besser mit jeder Zeit; danach bekommen alle Gebäude
    /// des Spielers ihren Weg bis ans Stadtzentrum (ConnectAllToRoads, C16, C16c).
    /// </summary>
    private void UpdateAges(float dt)
    {
        float dts = dt * _productionSpeed;
        if (player1.Ages.Update(dts))
        {
            ShowHudMessage(Lang.F("{0} erreicht", Lang.T(AgeRules.NameOf(player1.Ages.Current))));
            tileMap.UpgradeRoads(TileMap.LevelOfAge(player1.Ages.Current));
            ConnectAllToRoads(0);
        }
        if (player2.Ages.Update(dts))
        {
            tileMap.UpgradeRoads(TileMap.LevelOfAge(player2.Ages.Current));
            ConnectAllToRoads(1);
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
    private void UpdateResearch(float dt)
    {
        foreach (var b in tileMap.Buildings)
        {
            var owner = b.OwnerId == 0 ? player1 : player2;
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
                ShowHudMessage(Lang.F("{0} erforscht", Lang.T(TechRules.NameOf(tech))));
        }
    }
}
