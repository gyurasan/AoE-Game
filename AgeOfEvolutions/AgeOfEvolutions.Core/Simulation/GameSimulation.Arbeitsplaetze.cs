using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using CorePosition = AoE.Core.Entities.Position;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Die Kachel, auf die sich eine Einheit stellt, um an <paramref name="cell"/>
    /// zu arbeiten. Die Figuren zeigen sich nur von der Seite - wer über oder unter
    /// seiner Arbeit steht, schlägt seitlich ins Leere. Deshalb:
    /// VERTRAG:
    /// - Auf Feldern (Tile.Farm) und bei Tieren (Tile.Animal nicht null) die Kachel
    ///   selbst, wenn sie begehbar ist.
    /// - Sonst (Bäume, Stein, Gold, Beeren, Fisch, alles Unbegehbare) eine begehbare
    ///   Nachbarkachel: bevorzugt eine links oder rechts davon (dx ungleich 0, auch
    ///   schräg), davon die, die <paramref name="from"/> am nächsten liegt; nur wenn
    ///   keine solche begehbar ist, die nächste darüber oder darunter. So wird Fisch vom
    ///   Ufer aus gefangen.
    /// - Ist keine Nachbarkachel begehbar, die Kachel selbst, wenn sie begehbar ist,
    ///   sonst null.
    /// </summary>
    internal Vector2? StandCell(CorePosition cell, Vector2 from) => StandCellIn(cell, from, null);

    /// <summary>Wie <see cref="StandCell"/>, aber nur unter den Kacheln aus <paramref name="allowed"/> (null: alle).</summary>
    internal Vector2? StandCellIn(CorePosition cell, Vector2 from, System.Collections.Generic.ISet<Point> allowed)
    {
        var source = tileMap.GetTile(cell.X, cell.Y);
        bool onTile = source != null && (source.Farm || source.Animal != null);
        if (tileMap.IsWalkable(cell.X, cell.Y) && onTile && allowed?.Contains(new Point(cell.X, cell.Y)) != false)
            return new Vector2(cell.X, cell.Y);

        Vector2? best = null;
        float bestDistance = float.MaxValue;
        for (int dx = -1; dx <= 1; dx++)
        {
            for (int dy = -1; dy <= 1; dy++)
            {
                var neighbour = new Vector2(cell.X + dx, cell.Y + dy);
                if ((dx == 0 && dy == 0) || !tileMap.IsWalkable((int)neighbour.X, (int)neighbour.Y)
                    || allowed?.Contains(new Point(cell.X + dx, cell.Y + dy)) == false)
                    continue;

                float distance = Vector2.DistanceSquared(GridToWorld(neighbour), from);
                // Kacheln darüber oder darunter (dx == 0) zurückstellen: die
                // Figuren zeigen sich nur von der Seite und würden seitlich ins
                // Leere schlagen - sie kommen nur dran, wenn keine seitliche
                // begehbar ist.
                if (dx == 0)
                    distance += 1e9f;
                if (distance < bestDistance)
                {
                    best = neighbour;
                    bestDistance = distance;
                }
            }
        }
        if (best == null && tileMap.IsWalkable(cell.X, cell.Y) && allowed?.Contains(new Point(cell.X, cell.Y)) != false)
            return new Vector2(cell.X, cell.Y);
        return best;
    }

    /// <summary>
    /// Der Arbeitsstandpunkt des Dorfbewohners an einer Quelle: steht er auf der
    /// Quellenkachel selbst (Feld, Tier), die Kachelmitte wie bisher. Sonst eine
    /// halbe Kachel von der Quellenmitte entfernt — der Mittelpunkt zwischen seiner
    /// Kachel und der Quelle. Das ist näher als die frühere volle Kachel, und die
    /// Kachel unter dem Punkt ist begehbar, denn Wald, Steinbruch, Goldberg und
    /// Beerenbusch sind begehbar. Ist die Kachel unter dem Punkt trotzdem nicht
    /// begehbar (Fisch — Wasser), bleibt es bei der Kachelmitte von <paramref
    /// name="cell"/>, damit FindPath keinen leeren Weg liefert und der Auftrag nicht
    /// „unerreichbar" wird.
    /// Schräg zur Quelle liegt der Mittelpunkt auf der Ecke von vier Kacheln und zählt zu einer
    /// anderen als der Quelle: Steht dort ein Haus, bleibt er knapp vor der Ecke auf seiner eigenen
    /// Kachel, statt fast anderthalb Kacheln entfernt ins Leere zu schlagen.
    /// VERTRAG: cell == source ? GridToWorld(cell) : midpoint = GridToWorld(cell) +
    /// (GridToWorld(source) - GridToWorld(cell)) * 0.5; IsWalkable(WorldToGrid(midpoint))
    /// ? midpoint : IsWalkable(source) ? GridToWorld(cell) + (GridToWorld(source) -
    /// GridToWorld(cell)) * 0.45 : GridToWorld(cell).
    /// </summary>
    internal Vector2 WorkStandPoint(Vector2 cell, Vector2 source)
    {
        var cellCenter = GridToWorld(cell);
        if (cell.X == source.X && cell.Y == source.Y)
            return cellCenter;
        var midpoint = cellCenter + (GridToWorld(source) - cellCenter) * 0.5f;
        var tile = WorldToGrid(midpoint);
        if (tileMap.IsWalkable((int)tile.X, (int)tile.Y))
            return midpoint;
        return tileMap.IsWalkable((int)source.X, (int)source.Y)
            ? cellCenter + (GridToWorld(source) - cellCenter) * 0.45f : cellCenter;
    }

    /// <summary>
    /// Der Arbeitsstandpunkt eines Bauarbeiters an der Baustelle: eine viertel Kachel
    /// von der Wand entfernt — näher als die frühere halbe Kachel. Der Punkt liegt
    /// immer auf der eigenen Ringkachel (begehbar), nie auf einer Kachel des
    /// Gebäudes (nicht begehbar): je berührter Gebäudekante eine viertel Kachel zur
    /// Wand hin.
    /// VERTRAG: p = GridToWorld(cell); cell.X == site.X - 1 → p.X += TileSize/4,
    /// cell.X == site.X + site.Width → p.X -= TileSize/4; cell.Y == site.Y - 1 →
    /// p.Y += TileSize/4, cell.Y == site.Y + site.Height → p.Y -= TileSize/4.
    /// </summary>
    internal Vector2 BuildStandPoint(Building site, Vector2 cell)
    {
        var p = GridToWorld(cell);
        if (cell.X == site.X - 1)
            p.X += tileMap.TileSize * 0.25f;
        else if (cell.X == site.X + site.Width)
            p.X -= tileMap.TileSize * 0.25f;
        if (cell.Y == site.Y - 1)
            p.Y += tileMap.TileSize * 0.25f;
        else if (cell.Y == site.Y + site.Height)
            p.Y -= tileMap.TileSize * 0.25f;
        return p;
    }
}
