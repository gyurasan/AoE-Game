using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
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
            return ShipWorldRect(unit);
        // Belagerungswaffen so groß wie ihr Standbild (RTSGameplayScreen.Belagerung)
        if (IsSiegeType(unit.Type))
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

    private void SelectUnitsInRectangle(Rectangle selectionRect)
    {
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
            else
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

    private void SelectSingleUnit(Vector2 worldPos)
    {
        // Clear previous selection
        foreach (var unit in selectedUnits)
            unit.IsSelected = false;
        selectedUnits.Clear();

        var u = OwnUnitAt(worldPos);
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
        foreach (var u in selectedUnits)
            u.IsSelected = false;
        selectedUnits.Clear();
        selectedBuilding = b;
        placing = null;
    }

    /// <summary>
    /// In einer gemischten Auswahl auf eine Einheitenart filtern: alle übrigen
    /// ausgewählten Einheiten werden abgewählt, die Einheiten dieser Art bleiben
    /// ausgewählt (SelectOnlyType hinter den Auswahl-Filter-Tasten in der Leiste).
    /// VERTRAG: selectedUnits enthält danach nur noch Einheiten der Art und
    /// IsSelected ist für alle synchron (true für die Art, false für den Rest);
    /// die Gebäudeauswahl ist bei einer Einheitenwahl ohnehin null und bleibt
    /// es; Einheiten außerhalb der Auswahl — auch derselben Art — bleiben
    /// unberührt.
    /// </summary>
    internal void SelectOnlyType(UnitType type)
    {
        foreach (var u in selectedUnits)
            if (u.Type != type)
                u.IsSelected = false;
        selectedUnits.RemoveAll(u => u.Type != type);
    }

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
    private Unit OwnUnitAt(Vector2 worldPos)
    {
        var point = new Point((int)worldPos.X, (int)worldPos.Y);
        Unit best = null;
        foreach (var u in units)
        {
            if (u.OwnerId != 0 || !UnitWorldRect(u).Contains(point))
                continue;
            if (best == null
                || u.Position.Y > best.Position.Y
                || (u.Position.Y == best.Position.Y))
                best = u;
        }
        return best;
    }
}
