using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using CoreVillager = AoE.Core.Entities.Villager;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private int idleCycleIndex;

    /// <summary>Rand in Weltpixeln, um den die Trefferfläche einer feindlichen Figur beim
    /// Anklicken größer ist als UnitWorldRect - laufende Ziele trifft man sonst schwer (K5).</summary>
    private const int ENEMY_CLICK_SLACK = 4;

    /// <summary>
    /// Die feindliche Einheit, deren Figur unter <paramref name="worldPos"/> liegt, oder null (K5,
    /// Nutzer 2026-10-11: "kann ich den Gegner nur schwer auswählen - es scheint so, dass ich ihn
    /// am Fuß auswählen muss"). EnemyUnitAt sucht nur auf der Kachel unter den Füßen; die Figur
    /// ragt aber 24 Pixel nach oben und 12 zur Seite in die Nachbarkacheln.
    /// VERTRAG:
    /// - In Frage kommen die Einheiten aus units mit OwnerId ungleich 0, die nicht Dead sind und
    ///   deren Fußkachel (tileMap.WorldToGrid(u.Position)) Spieler 0 gerade sieht
    ///   (tileMap.IsTileVisible(x, y, 0)).
    /// - Getroffen ist eine, wenn UnitWorldRect(u), nach allen Seiten um ENEMY_CLICK_SLACK
    ///   vergrößert (Rectangle.Inflate), den Punkt ((int)worldPos.X, (int)worldPos.Y) enthält.
    /// - Treffen sich mehrere, gewinnt die mit der größten Position.Y (sie ist vorn gezeichnet),
    ///   bei gleicher Position.Y die spätere in units.
    /// </summary>
    internal Unit EnemyUnitUnder(Vector2 worldPos)
    {
        var point = new Point((int)worldPos.X, (int)worldPos.Y);
        Unit best = null;
        foreach (var u in units)
        {
            // Nur feindliche, lebende Einheiten, deren Fußkachel Spieler 0 sieht
            if (u.OwnerId == 0 || u.State == UnitState.Dead)
                continue;
            var cell = tileMap.WorldToGrid(u.Position);
            if (!tileMap.IsTileVisible((int)cell.X, (int)cell.Y, 0))
                continue;
            // Trefferfläche: die Figur, nach allen Seiten um ENEMY_CLICK_SLACK vergrößert
            var rect = UnitWorldRect(u);
            rect.Inflate(ENEMY_CLICK_SLACK, ENEMY_CLICK_SLACK);
            if (!rect.Contains(point))
                continue;
            // Treffen sich mehrere, gewinnt die mit der größten Position.Y
            // (vorn gezeichnet); bei gleicher Position.Y die spätere in units
            if (best == null
                || u.Position.Y > best.Position.Y
                || (u.Position.Y == best.Position.Y))
                best = u;
        }
        return best;
    }

    /// <summary>
    /// Die feindliche Einheit auf <paramref name="gridPos"/>, die der
    /// <paramref name="ownerId"/> gerade sieht — die vorderste (größtes y),
    /// damit ein Klick wie bei eigenen Einheiten die oberste Figur trifft.
    /// Null, wenn dort keine sichtbare feindliche Einheit steht.
    /// </summary>
    internal Unit? EnemyUnitAt(Vector2 gridPos, int ownerId)
    {
        int gx = (int)gridPos.X, gy = (int)gridPos.Y;
        if (!tileMap.IsTileVisible(gx, gy, ownerId))
            return null;

        int ts = tileMap.TileSize;
        float min = gridPos.X * ts, max = min + ts;
        float miny = gridPos.Y * ts, maxy = miny + ts;
        Unit best = null;
        foreach (var u in units)
        {
            if (u.OwnerId == ownerId || u.State == UnitState.Dead)
                continue;
            if (u.Position.X < min || u.Position.X > max
                || u.Position.Y < miny || u.Position.Y > maxy)
                continue;
            if (best == null || u.Position.Y >= best.Position.Y)
                best = u;
        }
        return best;
    }

    /// <summary>
    /// Alle untätigen Dorfbewohner von Spieler 0: kein Sammelauftrag und
    /// Zustand Idle, in der Reihenfolge der Liste units.
    /// </summary>
    private List<Unit> IdleVillagers()
    {
        return units.Where(u => u.OwnerId == 0
                               && u.Core is CoreVillager
                               && u.State == UnitState.Idle
                               && u.Job == null).ToList();
    }

    /// <summary>
    /// Nächstes untätigen Dorfbewohner wählen und die Kamera darauf ausrichten —
    /// Taste „." und die Leiste „Untätig" tun dasselbe.
    /// </summary>
    private void SelectNextIdleVillager()
    {
        var idle = IdleVillagers();
        if (idle.Count == 0)
            return;
        idleCycleIndex %= idle.Count;
        var villager = idle[idleCycleIndex];
        idleCycleIndex++;
        foreach (var selected in selectedUnits)
            selected.IsSelected = false;
        selectedUnits.Clear();
        selectedBuilding = null;
        villager.IsSelected = true;
        selectedUnits.Add(villager);
        // WorldToScreen = (welt + cameraPosition) * cameraZoom: so landet er in der Bildmitte
        cameraPosition = new Vector2(screenBounds.Width / (2f * cameraZoom),
                                     screenBounds.Height / (2f * cameraZoom)) - villager.Position;
        ClampCamera();
    }

    /// <summary>Das Gebäude, das die Kachel bedeckt, oder null.</summary>
    private Building BuildingAt(Vector2 cell)
        => tileMap.Buildings.FirstOrDefault(b => cell.X >= b.X && cell.X < b.X + b.Width
                                               && cell.Y >= b.Y && cell.Y < b.Y + b.Height);
}
