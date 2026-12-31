using System.Linq;
using AgeOfEvolutions.Core.Localization;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>Der Bildschirm am Spielende: Siegbild, wenn Spieler 0 gewonnen hat, sonst das der Niederlage.</summary>
    internal GameOverScreen EndScreen(int? winner)
    {
        if (winner is not { } winnerId)
            return new GameOverScreen(Lang.T("Du hast verloren"), DefeatReason(0), false);

        string title = Lang.F("{0} gewonnen!", TeamNames(winnerId));
        if (Enumerable.Range(0, players.Length).Any(i => i != winnerId && sim.Allied(i, winnerId)))
            return new GameOverScreen(title, "", sim.Allied(winnerId, 0));
        if (players.Length > 2)
            return new GameOverScreen(title, Lang.F("{0} ist als Einziger übrig.", sim.PlayerLabel(winnerId)), winnerId == 0);

        return new GameOverScreen(title, DefeatReason(1 - winnerId), winnerId == 0);
    }

    /// <summary>Warum <paramref name="owner"/> verloren hat - ohne Dorfzentrum oder in der Sackgasse (DefeatRule 1 und 2).</summary>
    private string DefeatReason(int owner)
        => tileMap.Buildings.Any(b => b.OwnerId == owner && b.Core.BuildingType == BuildingType.TownCenter)
            ? Lang.F("{0} hat keine Dorfbewohner mehr und kann keine neuen ausbilden.", players[owner].Name)
            : Lang.F("{0} hat kein Dorfzentrum mehr.", players[owner].Name);
}
