using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    internal float _gatherSpeed = 1f;

    internal int _populationCap = AoE.Core.Economy.Population.DEFAULT_LIMIT;

    internal Data.Player PlayerOf(Unit unit) => PlayerById(unit.OwnerId);

    /// <summary>Das Hauptzentrum eines Spielers: sein erstes fertiges Stadtzentrum, ohne fertiges die erste
    /// Baustelle, sonst null.</summary>
    internal Building TownCenterOf(int ownerId)
        => tileMap.Buildings.FirstOrDefault(b => b.OwnerId == ownerId && b.IsComplete
                                               && b.Core.BuildingType == BuildingType.TownCenter)
           ?? tileMap.Buildings.FirstOrDefault(b => b.OwnerId == ownerId
                                               && b.Core.BuildingType == BuildingType.TownCenter);

    /// <summary>Steigt der Besitzer gerade in diesem Gebäude auf? Nur das Hauptzentrum ist damit
    /// beschäftigt, weitere Stadtzentren arbeiten weiter.</summary>
    internal bool IsAdvancing(Building b)
        => PlayerById(b.OwnerId).Ages.IsResearching
           && b.Core.BuildingType == BuildingType.TownCenter && b == TownCenterOf(b.OwnerId);

    /// <summary>Darf der Besitzer das Gebäude abreißen? Ein Stadtzentrum nur, solange ein anderes fertig ist.</summary>
    internal bool CanDemolish(Building b)
        => b.Core.BuildingType != BuildingType.TownCenter
           || tileMap.Buildings.Any(o => o != b && o.OwnerId == b.OwnerId && o.IsComplete
                                         && o.Core.BuildingType == BuildingType.TownCenter);

    /// <summary>
    /// Rückt die Jahreszeit zur Spielzeit vor (JZ3). Beginnt ein Winter, erfriert die Ernte auf
    /// allen Feldern; trug eines Getreide, sagt es die Leiste.
    /// </summary>
    internal void UpdateSeasons()
    {
        var before = tileMap.Season;
        if (AdvanceSeason() > 0)
            NotifyAll(Lang.T("Frost – die Ernte ist erfroren. Gesät wird erst wieder im Frühling"));
        // Eis, das trägt: im Winter über den See, bricht es im Frühling, ertrinkt, wer noch darauf steht
        if (tileMap.UpdateLakeIce(_gameSeconds))
            DrownOnBrokenIce();
        else if (before == AoE.Core.World.Season.Winter && tileMap.Season == AoE.Core.World.Season.Spring
                 && tileMap.LakeIceHolds)
            foreach (int owner in units.Where(OnLake).Select(u => u.OwnerId).Distinct().ToList())
                Notify(owner, Lang.T(ICE_THAW_MESSAGE));
    }

    /// <summary>Die Jahreszeit der Karte zur Spielzeit; Rückgabe wie <see cref="TileMap.UpdateSeason"/>.</summary>
    private int AdvanceSeason()
    {
        // JZ6: festhalten, wie das Getreide vor dem Frost stand - es welkt danach noch sichtbar
        if (AoE.Core.World.SeasonRules.FrostAtWinterStart(tileMap.Season, tileMap.Seasons.At(_gameSeconds), tileMap.Climate))
            RememberWheatBeforeFrost();
        else if (_frostWheat != null && _gameSeconds - _frostAt >= FROST_WITHER_SECONDS)
            _frostWheat = null;
        return tileMap.UpdateSeason(_gameSeconds);
    }

    /// <summary>Nur das Aussehen der Jahreszeit, für eine Welt, die der Server rechnet: keine Meldungen, niemand ertrinkt.</summary>
    internal void FollowSeasons()
    {
        AdvanceSeason();
        tileMap.UpdateLakeIce(_gameSeconds);
    }

    /// <summary>Warnung bei Frühlingsbeginn, wenn eigene Einheiten auf dem Eis stehen.</summary>
    internal const string ICE_THAW_MESSAGE = "Das Eis taut – runter vom See, bevor es bricht";

    /// <summary>Hinweis, warum im Winter keine Farm geht, mit der Zeit bis zum Frühling (JZ3).</summary>
    internal string WinterFarmMessage()
    {
        double rest = tileMap.Seasons.SecondsUntil(AoE.Core.World.Season.Spring, _gameSeconds);
        var span = TimeSpan.FromSeconds(Math.Ceiling(double.IsFinite(rest) ? rest : 0));
        return Lang.F("Im Winter wird nicht gesät – Frühling in {0}:{1:00}", (int)span.TotalMinutes, span.Seconds);
    }
}
