using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Server;

/// <summary>Ein Raum der Lobby: Einstellungen, Plätze und Leute. Läuft das Spiel, rechnet es <see cref="Game"/>.
/// Nur unter der Sperre der <see cref="Lobby"/> benutzen.</summary>
public sealed class Room(int id, RoomSettings settings)
{
    public int Id { get; } = id;
    public RoomSettings Settings { get; set; } = settings;
    public List<Session> Members { get; } = new();
    public RoomState State { get; set; } = RoomState.Open;
    public RunningGame? Game { get; set; }
    public DateTime EndedAt { get; set; }

    /// <summary>Wer den Raum angelegt hat; geht er, der Nächste.</summary>
    public Session? Host => Members.FirstOrDefault();

    public Session? At(int slot) => Members.FirstOrDefault(m => m.Slot == slot);

    public int? FreeSlot()
    {
        for (int i = 0; i < Settings.Slots.Length; i++)
            if (Settings.Slots[i].Kind == SlotKind.Open && At(i) == null)
                return i;
        return null;
    }

    public RoomSummary Summary() => new(Id, Settings.Name, State, Settings.MapSize, Settings.MapStyle,
        Settings.Slots.Where((s, i) => s.Kind == SlotKind.Ai || At(i) != null).Count(),
        Settings.Slots.Count(s => s.Kind != SlotKind.Closed), Members.Count(m => m.Slot == null));

    public CurrentRoom View() => new(new RoomView(Id, State, Settings,
        Members.Select(m => new Member(m.Name, m.Slot, m.IsReady, m == Host, m.IsConnected, m.PingMs)).ToArray()));

    /// <summary>Prüft Einstellungen, die ein Client geschickt hat. Unbekannte Werte sind eine <see cref="ProtocolException"/>:
    /// Das Spiel bietet sie nicht an.</summary>
    public static RoomSettings Checked(RoomSettings s, string fallbackName)
    {
        static void In(string what, int value, params int[] allowed)
        {
            if (!allowed.Contains(value))
                throw new ProtocolException($"{what} {value} gibt es nicht");
        }
        In("Kartengröße", s.MapSize, (int)MapSize.Standard, (int)MapSize.Continent, (int)MapSize.World);
        In("Land", s.MapStyle, Enum.GetValues<MapStyle>().Select(m => (int)m).ToArray());
        In("Startkapital", s.Capital, GameplayOptions.StartingCapital);
        In("Bevölkerungsgrenze", s.PopulationCap, GameplayOptions.PopulationCap);
        In("Jahreslänge", s.YearMinutes, GameplayOptions.SeasonYearMinutes);
        In("Tempo der Einheiten", s.UnitSpeed, GameplayOptions.UnitSpeed);
        In("Tempo beim Sammeln", s.GatherSpeed, GameplayOptions.GatherSpeed);
        In("Tempo beim Bauen", s.ProductionSpeed, GameplayOptions.ProductionSpeed);
        if (s.Slots.Length != Player.MAX_PLAYERS)
            throw new ProtocolException($"ein Raum hat {Player.MAX_PLAYERS} Plätze");
        foreach (var slot in s.Slots)
        {
            if (slot is null || !Enum.IsDefined(slot.Kind))
                throw new ProtocolException("unbekannte Art von Platz");
            In("KI-Stufe", slot.Level, GameplayOptions.AiDifficulty);
            In("Team", slot.Team, Enumerable.Range(0, Protocol.MAX_TEAMS + 1).ToArray());
        }
        return s with { Name = Lobby.CleanName(s.Name) is { Length: > 0 } name ? name : fallbackName };
    }
}
