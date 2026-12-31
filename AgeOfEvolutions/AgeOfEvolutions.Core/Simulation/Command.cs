using BuildingType = AoE.Core.Entities.BuildingType;
using FormationLayout = AoE.Core.Ai.FormationLayout;
using Resource = AoE.Core.Entities.Resource;
using Tech = AoE.Core.Economy.Tech;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AgeOfEvolutions.Core.Simulation;

/// <summary>
/// Ein Befehl eines Spielers als reine Daten (Netzwerkspiel, Etappe 1d, Abschnitt 6.3 der Spezifikation).
/// Einheiten und Gebäude stehen nur als NetId darin: so kann ihn die Maus, die HTTP-Schnittstelle oder ein
/// Spieler übers Netz schicken. <see cref="GameSimulation.Apply"/> prüft ihn und führt ihn aus - dem Inhalt
/// ist nicht zu trauen, dem <paramref name="Owner"/> schon: den setzt der Server, nie der Client.
/// </summary>
public abstract record Command(int Owner)
{
    /// <summary>Der Klick auf eine Kachel: laufen, sammeln, bauen helfen, angreifen, reparieren, einsteigen -
    /// was dort zu tun ist, entscheidet <see cref="GameSimulation.IssueCommand(int, System.Collections.Generic.List{Data.Unit}, Microsoft.Xna.Framework.Vector2)"/>.</summary>
    public sealed record Order(int Owner, int[] Units, int X, int Y) : Command(Owner);

    /// <summary>Eine feindliche Einheit angreifen; Mönche bekehren sie.</summary>
    public sealed record AttackUnit(int Owner, int[] Units, int Target) : Command(Owner);

    /// <summary>Ein fremdes Gebäude angreifen.</summary>
    public sealed record AttackBuilding(int Owner, int[] Units, int Target) : Command(Owner);

    /// <summary>Einem Verbündeten Rohstoffe schicken.</summary>
    public sealed record SendResources(int Owner, int To, Resource Good, int Amount) : Command(Owner);

    /// <summary>Mönche heilen eine eigene oder verbündete Einheit.</summary>
    public sealed record Heal(int Owner, int[] Units, int Patient) : Command(Owner);

    /// <summary>Triboks auf- oder abbauen.</summary>
    public sealed record ToggleSiege(int Owner, int[] Units) : Command(Owner);

    /// <summary>Die Aufstellung der nächsten Märsche.</summary>
    public sealed record SetFormation(int Owner, FormationLayout Layout) : Command(Owner);

    /// <summary>Eine Baustelle oder ein Feld anlegen; (X, Y) ist die linke obere Kachel.</summary>
    public sealed record Build(int Owner, BuildingType Type, int X, int Y, int[] Builders) : Command(Owner);

    /// <summary>Eine Mauer von Kachel zu Kachel ziehen.</summary>
    public sealed record BuildWall(int Owner, BuildingType Type, int FromX, int FromY, int ToX, int ToY, int[] Builders) : Command(Owner);

    /// <summary>Ein eigenes Gebäude oder eine Baustelle abreißen.</summary>
    public sealed record Demolish(int Owner, int Building) : Command(Owner);

    /// <summary>Eine Einheit ausbilden.</summary>
    public sealed record Train(int Owner, int Building, UnitType Unit) : Command(Owner);

    /// <summary>Bis zu <paramref name="Count"/> eingereihte Einheiten einer Art abbrechen, von hinten, nur an den
    /// Stellen <paramref name="First"/> bis <paramref name="Last"/> der Warteschlange.</summary>
    public sealed record CancelTraining(int Owner, int Building, UnitType Unit, int Count, int First = 0, int Last = int.MaxValue) : Command(Owner);

    /// <summary>Eine Forschung beginnen.</summary>
    public sealed record Research(int Owner, int Building, Tech Tech) : Command(Owner);

    /// <summary>Ins nächste Zeitalter aufsteigen.</summary>
    public sealed record AdvanceAge(int Owner) : Command(Owner);

    /// <summary>Am eigenen Markt handeln, <paramref name="Lots"/> Lose zu je 100.</summary>
    public sealed record Trade(int Owner, int Building, Resource Good, bool Buy, int Lots) : Command(Owner);
}
