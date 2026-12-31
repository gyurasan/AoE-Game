using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using AgeOfEvolutions.Core.Simulation;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Die Fläche, die eine Einheit in der Welt einnimmt - so, wie DrawUnits sie zeichnet.
    /// Auswahl per Klick und per Rahmen und das Anklicken von Gegnern (EnemyUnitUnder)
    /// prüfen dagegen.
    /// VERTRAG (K5): ein Quadrat mit der Seitenlänge size = (int)(24 * Maßstab), waagrecht
    /// mittig über der Position und mit der Unterkante auf ihr - die Figur steht mit den Füßen
    /// auf der Position: new Rectangle((int)(Position.X - size / 2f), (int)(Position.Y - size),
    /// size, size). Der Maßstab ist der Scale aus SoldierSprites für unit.Type (der Späher zu
    /// Pferd 1,35), für alle anderen Einheiten 1. Bis K5 war die Fläche für alle 24 groß, und
    /// den Späher traf ein Klick auf den Kopf nicht.
    /// </summary>
    private static Rectangle UnitWorldRect(Unit unit)
    {
        // Schiffe sind etwa zwei Kacheln lang (RTSGameplayScreen.Schiffe)
        if (unit.IsShip)
            return GameSimulation.ShipWorldRect(unit);
        // Belagerungswaffen so groß wie ihr Standbild (RTSGameplayScreen.Belagerung)
        if (GameSimulation.IsSiegeType(unit.Type))
            return SiegeWorldRect(unit);
        // Maßstab der Figur aus SoldierSprites (der Späher zu Pferd 1,35);
        // ohne Eintrag gilt 1
        float scale = 1f;
        foreach (var (unitType, _, s) in SoldierSprites)
        {
            if (unitType == unit.Type)
            {
                scale = s;
                break;
            }
        }
        // Quadrat mit der Unterkante auf den Füßen, waagrecht mittig über ihnen
        int size = (int)(24 * scale);
        return new Rectangle((int)(unit.Position.X - size / 2f), (int)(unit.Position.Y - size), size, size);
    }

    /// <summary>Wählt die eigenen Einheiten im Rahmen. Mit <paramref name="add"/> (Umschalt, Nutzer 2026-12-23)
    /// kommen sie zur bisherigen Auswahl dazu, sonst ersetzen sie sie.</summary>
    private void SelectUnitsInRectangle(Rectangle selectionRect, bool add)
    {
        RestoreSelection();
        foreach (var u in units.Where(u => u.OwnerId == 0))
        {
            var unitRect = UnitWorldRect(u);

            if (selectionRect.Intersects(unitRect))
            {
                if (!selectedUnits.Contains(u))
                {
                    selectedUnits.Add(u);
                    u.IsSelected = true;
                }
            }
            else if (!add)
            {
                u.IsSelected = false;
            }
        }

        // Remove units no longer in list
        selectedUnits.RemoveAll(u => !u.IsSelected);

        // Sind Einheiten ausgewählt, ist kein Gebäude ausgewählt
        if (selectedUnits.Count > 0)
            selectedBuilding = null;
    }

    /// <summary>Wählt die eigene Einheit unter dem Punkt, sonst das Gebäude dort. Mit <paramref name="add"/>
    /// (Umschalt) kommt die Einheit zur Auswahl dazu; liegt dort keine, bleibt alles, wie es ist.</summary>
    private void SelectSingleUnit(Vector2 worldPos, bool add = false)
    {
        var u = OwnUnitAt(worldPos);
        if (add)
        {
            RestoreSelection();
            if (u == null || selectedUnits.Contains(u))
                return;
        }
        else
            ClearSelection();

        if (u != null)
        {
            selectedBuilding = null;
            selectedUnits.Add(u);
            u.IsSelected = true;
        }
        else
        {
            // Liegt dort keine eigene Einheit, wählt das Gebäude darunter
            // (oder mit null keins)
            SelectBuilding(BuildingUnder(worldPos));
        }
    }

    /// <summary>
    /// Das eigene fertige, beschädigte Gebäude unter <paramref name="worldPos"/> (auch sein Dach), wenn ein
    /// Dorfbewohner ausgewählt ist, der es reparieren kann; sonst null. Klick und Hervorhebung fragen beide hier.
    /// </summary>
    internal Data.Building RepairTargetUnder(Vector2 worldPos)
        => selectedUnits.Any(u => u.OwnerId == 0 && u.Core is AoE.Core.Entities.Villager)
           && BuildingUnder(worldPos) is { IsComplete: true } b && sim.Allied(b.OwnerId, 0) && b.Health < b.MaxHealth ? b : null;

    /// <summary>
    /// Das Gebäude, das unter <paramref name="worldPos"/> gezeichnet ist, oder null.
    /// VERTRAG:
    /// - Getroffen ist ein Gebäude, wenn der Punkt waagrecht in seiner Grundfläche liegt
    ///   (b.X * TileSize bis (b.X + b.Width) * TileSize) und senkrecht zwischen der Unterkante
    ///   (b.Y + b.Height) * TileSize und BuildingSpriteHeight(b) darüber - das Bild ragt über
    ///   die Grundfläche hinaus, gezählt wird alles, was man vom Gebäude sieht.
    /// - Fremde Gebäude (OwnerId ungleich 0) nur, wenn Spieler 0 mindestens eine Kachel ihrer
    ///   Grundfläche erkundet hat (tileMap.IsTileExplored(x, y, 0)); eigene immer.
    /// - Treffen sich mehrere, gewinnt das mit der größten Unterkante (b.Y + b.Height): es
    ///   steht weiter vorn und überdeckt die anderen.
    /// </summary>
    internal Data.Building BuildingUnder(Vector2 worldPos)
    {
        int ts = tileMap.TileSize;
        Data.Building best = null;
        int bestBottom = int.MinValue;
        foreach (var b in tileMap.Buildings)
        {
            // Waagrecht in der Grundfläche, senkrecht zwischen Unterkante und
            // Bildoberkante: das Bild ragt über die Grundfläche hinaus, gezählt
            // wird alles, was man vom Gebäude sieht
            if (worldPos.X < b.X * ts || worldPos.X >= (b.X + b.Width) * ts)
                continue;
            float bottom = (b.Y + b.Height) * ts;
            if (worldPos.Y < bottom - BuildingSpriteHeight(b) || worldPos.Y >= bottom)
                continue;
            // Fremde Gebäude nur, wenn Spieler 0 mindestens eine Kachel ihrer
            // Grundfläche erkundet hat; eigene immer
            if (b.OwnerId != 0)
            {
                bool explored = false;
                for (int x = b.X; x < b.X + b.Width && !explored; x++)
                    for (int y = b.Y; y < b.Y + b.Height && !explored; y++)
                        explored = tileMap.IsTileExplored(x, y, 0);
                if (!explored)
                    continue;
            }
            // Treffen sich mehrere, gewinnt das mit der größten Unterkante: es
            // steht weiter vorn und überdeckt die anderen
            int bottomRow = b.Y + b.Height;
            if (bottomRow > bestBottom)
            {
                bestBottom = bottomRow;
                best = b;
            }
        }
        return best;
    }

    /// <summary>
    /// Wählt ein Gebäude aus, mit null keins.
    /// VERTRAG: hebt die Auswahl aller Einheiten auf (IsSelected false, selectedUnits leer),
    /// setzt selectedBuilding und beendet einen Setzmodus (placing = null).
    /// </summary>
    internal void SelectBuilding(Data.Building b)
    {
        // Gebäude und Einheiten sind nie zugleich ausgewählt
        ClearSelection();
        selectedBuilding = b;
        placing = null;
    }

    /// <summary>
    /// Aus einer gemischten Auswahl eine Gruppe (Einheitenart) für den nächsten Befehl wählen
    /// (Nutzer 2026-12-23): die Gruppe wird gelb, der nächste Klick auf die Karte gilt nur ihr,
    /// danach ist wieder die ganze Auswahl aktiv (LeftClick ruft RestoreSelection).
    /// VERTRAG: selectedUnits enthält danach nur die Einheiten der Art, _fullSelection die ganze
    /// Auswahl; IsSelected bleibt für alle true. Eine andere Art wechselt die Gruppe, dieselbe noch
    /// einmal hebt sie auf. Einheiten außerhalb der Auswahl bleiben unberührt.
    /// </summary>
    internal void SelectOnlyType(UnitType type)
    {
        bool same = _fullSelection != null && selectedUnits.Any(u => u.Type == type);
        RestoreSelection();
        if (same || !selectedUnits.Any(u => u.Type == type))
            return;
        _fullSelection = selectedUnits;
        selectedUnits = _fullSelection.Where(u => u.Type == type).ToList();
    }

    /// <summary>
    /// Nimmt eine Gruppe (Einheitenart) aus der Auswahl (Umschalt und Gruppentaste, Nutzer 2026-12-23). Eine andere
    /// gewählte (gelbe) Gruppe bleibt gewählt, solange noch mindestens zwei Arten übrig sind.
    /// </summary>
    private void RemoveGroup(UnitType type)
    {
        foreach (var u in (_fullSelection ?? selectedUnits).Where(u => u.Type == type).ToList())
            Deselect(u);
        if (_fullSelection?.Select(u => u.Type).Distinct().Count() == 1)
            RestoreSelection();
    }

    /// <summary>Hebt die Gruppe auf: die ganze Auswahl ist wieder aktiv. Ohne Gruppe geschieht nichts.</summary>
    private void RestoreSelection()
    {
        if (_fullSelection == null)
            return;
        selectedUnits = _fullSelection;
        _fullSelection = null;
    }

    /// <summary>Wählt alle Einheiten ab, auch die außerhalb der gewählten Gruppe.</summary>
    private void ClearSelection()
    {
        RestoreSelection();
        foreach (var u in selectedUnits)
            u.IsSelected = false;
        selectedUnits.Clear();
    }

    /// <summary>Nimmt eine Einheit aus der Auswahl (gefallen, bekehrt, an Bord). War sie die letzte der
    /// Gruppe, ist wieder die ganze Auswahl aktiv.</summary>
    private void Deselect(Unit unit)
    {
        unit.IsSelected = false;
        selectedUnits.Remove(unit);
        _fullSelection?.Remove(unit);
        if (selectedUnits.Count == 0)
            RestoreSelection();
    }

    /// <summary>Gehört die Einheit zur Gruppe, die den nächsten Befehl bekommt? Sie wird gelb umrandet.</summary>
    private bool InActiveGroup(Unit unit) => _fullSelection != null && selectedUnits.Contains(unit);

    /// <summary>Das ausgewählte Gebäude, wenn es ein fertiges eigenes Stadtzentrum ist,
    /// sonst null - nur dann gibt es Q (Dorfbewohner) und A (Zeitalter).</summary>
    private Data.Building SelectedOwnTownCenter()
        => selectedBuilding is { OwnerId: 0, IsComplete: true } b && b.Core.BuildingType == BuildingType.TownCenter
            ? b : null;

    /// <summary>
    /// Die eigene Einheit, deren Figur unter <paramref name="worldPos"/> liegt,
    /// oder null. Überlappen sich zwei, gewinnt die mit der größten Position.Y
    /// (die Füße am weitesten unten = in der Tiefenschicht zuletzt gezeichnet,
    /// also vorn); bei gleicher Position.Y die spätere in units. Die Tiefenschicht
    /// zeichnet nicht mehr in der Reihenfolge von units.
    /// </summary>
    private Unit OwnUnitAt(Vector2 worldPos) => UnitAt(worldPos, u => u.OwnerId == 0);

    /// <summary>Wie <see cref="OwnUnitAt"/>, aber die Einheit eines Verbündeten.</summary>
    private Unit AlliedUnitAt(Vector2 worldPos) => UnitAt(worldPos, u => u.OwnerId != 0 && sim.Allied(u.OwnerId, 0));

    private Unit UnitAt(Vector2 worldPos, System.Func<Unit, bool> counts)
    {
        var point = new Point((int)worldPos.X, (int)worldPos.Y);
        Unit best = null;
        foreach (var u in units)
        {
            if (!counts(u) || !UnitWorldRect(u).Contains(point))
                continue;
            if (best == null
                || u.Position.Y > best.Position.Y
                || (u.Position.Y == best.Position.Y))
                best = u;
        }
        return best;
    }
}
