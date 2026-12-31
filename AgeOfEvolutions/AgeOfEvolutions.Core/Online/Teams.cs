using System.Linq;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Core.Online;

/// <summary>Wie die Plätze eines Raums auf Teams verteilt sind.</summary>
public enum TeamMode
{
    HumansAgainstAi,
    EveryoneAlone,
    Custom,
}

/// <summary>Die Teams beim Anlegen und im Warteraum (docs/Plan-Koop.md). Ändert nie die übergebenen Plätze, sondern liefert neue.</summary>
public static class Teams
{
    private const int HUMANS = 1, AIS = 2;

    private static int SideOf(Slot slot) => slot.Kind == SlotKind.Ai ? AIS : HUMANS;

    /// <summary>Wie die besetzbaren Plätze gerade verteilt sind.</summary>
    public static TeamMode ModeOf(Slot[] slots)
    {
        var open = slots.Where(s => s.Kind != SlotKind.Closed).ToArray();
        return open.All(s => s.Team == SideOf(s)) ? TeamMode.HumansAgainstAi
             : open.All(s => s.Team == 0) ? TeamMode.EveryoneAlone : TeamMode.Custom;
    }

    /// <summary>Von „Menschen gegen KI“ zu „jeder gegen jeden“, von allem anderen zu „Menschen gegen KI“.</summary>
    public static Slot[] Next(Slot[] slots)
    {
        bool alone = ModeOf(slots) == TeamMode.HumansAgainstAi;
        return slots.Select(s => s with { Team = alone ? 0 : SideOf(s) }).ToArray();
    }

    /// <summary>Schaltet einen Platz um (<see cref="RoomDraft.After"/>) und behält dabei die Verteilung der Teams.</summary>
    public static Slot[] Switch(Slot[] slots, int index)
    {
        var mode = ModeOf(slots);
        return slots.Select((s, i) =>
        {
            if (i != index)
                return s;
            var after = RoomDraft.After(s);
            return after with { Team = mode switch { TeamMode.HumansAgainstAi => SideOf(after), TeamMode.EveryoneAlone => 0, _ => s.Team } };
        }).ToArray();
    }

    /// <summary>Das nächste Team für einen Platz: 1 bis <see cref="Protocol.MAX_TEAMS"/>, dann ohne Team. Leere Plätze haben keins.</summary>
    public static Slot[] NextOf(Slot[] slots, int index)
        => slots.Select((s, i) => i == index && s.Kind != SlotKind.Closed ? s with { Team = (s.Team + 1) % (Protocol.MAX_TEAMS + 1) } : s).ToArray();

    /// <summary>Ob sich mindestens zwei Seiten gegenüberstehen.</summary>
    public static bool HaveOpponents(Slot[] slots)
    {
        var open = slots.Where(s => s.Kind != SlotKind.Closed).ToArray();
        return open.Length > 1 && !(open[0].Team != 0 && open.All(s => s.Team == open[0].Team));
    }
}
