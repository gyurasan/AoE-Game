using System.Linq;
using Microsoft.Xna.Framework;
using CoreVillager = AoE.Core.Entities.Villager;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

// Baum von oben anklicken (Nutzer 2026-12-24): „Das Auswählen der Bäume um Holz zu hacken ist etwas
// mühsam. Man muss die Kachel treffen, auf der der Baum steht. Da sie aber über diese nach oben hinaus
// reicht, müsste man auch die darüber liegende Kachel auswählen können." Ein Baum ist 58 bis 92
// Welteinheiten hoch, eine Kachel 32: die Krone steht fast ganz auf der Kachel darüber. Ein Klick
// dorthin gilt darum dem Baum - aber nur, wenn die Kachel selbst nichts anderes trägt, das der Klick
// treffen würde. Wie beim Raubtier (PredatorAt), das ebenfalls über seine Kachel hinausragt.
public partial class RTSGameplayScreen
{
    /// <summary>
    /// Ist (x, y) ein Rohstoff, den der Sammelauftrag von <paramref name="ownerId"/> annimmt?
    /// VERTRAG: dieselbe Bedingung wie in IssueCommand - Kachel vorhanden, ResourceType gesetzt,
    /// ResourceAmount größer 0, kein Gebäude und von <paramref name="ownerId"/> erforscht.
    /// </summary>
    bool IsGatherSource(int x, int y, int ownerId)
    {
        var tile = tileMap.GetTile(x, y);
        return tile != null && tile.ResourceType.HasValue && tile.ResourceAmount > 0
               && string.IsNullOrEmpty(tile.Building)
               && tileMap.IsTileExplored(x, y, ownerId);
    }

    /// <summary>
    /// Die Kachel, die ein Klick von Spieler 0 auf <paramref name="gridPos"/> meint: die Kachel
    /// darunter, wenn dort ein Baum steht, dessen Krone in die angeklickte Kachel ragt - sonst
    /// <paramref name="gridPos"/> selbst.
    /// VERTRAG: gx = (int)gridPos.X, gy = (int)gridPos.Y. Ergebnis new Vector2(gx, gy + 1) genau dann,
    /// wenn alles gilt:
    /// - in selectedUnits ist ein Dorfbewohner von Spieler 0 (nur er sammelt Holz),
    /// - (gx, gy) ist selbst kein Sammelziel (IsGatherSource), trägt kein Gebäude (BuildingAt),
    ///   keine Spieler 0 bekannte Reliquie, kein sichtbares Tier (PredatorAt), keine sichtbare
    ///   feindliche Einheit (EnemyUnitAt), kein beschädigtes eigenes Belagerungsgerät
    ///   (DamagedDeviceAt) und kein eigenes Transportschiff (OwnTransportAt),
    /// - (gx, gy + 1) ist ein Sammelziel (IsGatherSource) mit ResourceType Holz.
    /// Sonst <paramref name="gridPos"/> unverändert.
    /// </summary>
    internal Vector2 TreeClickCell(Vector2 gridPos)
    {
        int gx = (int)gridPos.X, gy = (int)gridPos.Y;
        if (!selectedUnits.Any(u => u.OwnerId == 0 && u.Core is CoreVillager))
            return gridPos;
        if (!IsGatherSource(gx, gy + 1, 0) || tileMap.GetTile(gx, gy + 1)?.ResourceType != Resource.Wood)
            return gridPos;
        // Die angeklickte Kachel muss leer sein - sonst gilt der Klick, was dort ist
        if (IsGatherSource(gx, gy, 0)
            || sim.BuildingAt(gridPos) != null
            || tileMap.KnownRelics(0).Contains(new Point(gx, gy))
            || sim.PredatorAt(gridPos, 0) != null
            || sim.EnemyUnitAt(gridPos, 0) != null
            || sim.DamagedDeviceAt(gridPos, 0) != null
            || sim.OwnTransportAt(gridPos, 0) != null)
            return gridPos;
        return new Vector2(gx, gy + 1);
    }
}
