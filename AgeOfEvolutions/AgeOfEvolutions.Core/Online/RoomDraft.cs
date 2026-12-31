using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Net;

namespace AgeOfEvolutions.Core.Online;

/// <summary>
/// Enthält die Einstellungen für ein neues Online-Spiel.
/// </summary>
public sealed class RoomDraft
{
    private readonly AgeOfEvolutionsSettings _settings;
    private Slot[] _slots;

    /// <summary>
    /// Erstellt einen Spielentwurf; Platz 0 gehört dem Anlegenden.
    /// </summary>
    public RoomDraft(string name, MapStyle style, MapSize size, AgeOfEvolutionsSettings settings)
    {
        _settings = settings;
        Name = new TextEntry(Protocol.MAX_NAME, false, name);
        Style = style;
        Size = size;
        Capital = Math.Clamp(settings.StartingCapital, 0, 2);

        _slots = new Slot[Player.MAX_PLAYERS];
        for (int i = 0; i < _slots.Length; i++)
        {
            _slots[i] = new Slot(SlotKind.Closed);
        }

        _slots[0] = new Slot(SlotKind.Open);
        _slots[1] = new Slot(SlotKind.Ai, Math.Clamp(settings.AiDifficulty, 0, 2));
        _slots = Teams.Next(_slots);   // Vorgabe: Menschen gegen KI
    }

    /// <summary>
    /// Name des Spiels.
    /// </summary>
    public TextEntry Name { get; }

    /// <summary>
    /// Gewählte Kartenart.
    /// </summary>
    public MapStyle Style { get; private set; }

    /// <summary>
    /// Gewählte Kartengröße.
    /// </summary>
    public MapSize Size { get; private set; }

    /// <summary>
    /// Gewählter Startkapital-Stufenwert.
    /// </summary>
    public int Capital { get; private set; }

    /// <summary>
    /// Liefert die Einstellungen eines Platzes.
    /// </summary>
    public Slot SlotAt(int index)
    {
        return _slots[index];
    }

    /// <summary>
    /// Anzahl der KI-Plätze.
    /// </summary>
    public int Opponents => _slots.Count(slot => slot.Kind == SlotKind.Ai);

    /// <summary>
    /// Ob noch Plätze für andere Menschen offen sind.
    /// </summary>
    public bool HasOpenSeats => _slots.Skip(1).Any(slot => slot.Kind == SlotKind.Open);

    /// <summary>
    /// Ob mindestens ein Gegner vorhanden ist, KI oder Mensch. Sind noch Plätze offen, lassen sich
    /// die Teams auch erst im Warteraum verteilen; der Server startet nicht, wenn alle im selben Team sind.
    /// </summary>
    public bool IsValid => HasOpenSeats || Opponents >= 1 && Teams.HaveOpponents(_slots);

    /// <summary>
    /// Alle Plätze mit ihren Teams.
    /// </summary>
    public Slot[] Slots => _slots;

    /// <summary>
    /// Wechselt zwischen „Menschen gegen KI“ und „jeder gegen jeden“.
    /// </summary>
    public void NextTeams()
    {
        _slots = Teams.Next(_slots);
    }

    /// <summary>
    /// Gibt einem Platz das nächste Team.
    /// </summary>
    public void NextTeam(int index)
    {
        _slots = Teams.NextOf(_slots, index);
    }

    /// <summary>
    /// Anzahl der im Menü angezeigten Plätze.
    /// </summary>
    public int Seats => Math.Min(MapSizes.MaxPlayers(Size), Player.MAX_PLAYERS);

    /// <summary>
    /// Wechselt zur nächsten Kartenart.
    /// </summary>
    public void NextStyle()
    {
        Style = Style switch
        {
            MapStyle.Europa => MapStyle.Egypten,
            MapStyle.Egypten => MapStyle.Wiking,
            _ => MapStyle.Europa
        };
    }

    /// <summary>
    /// Wechselt zur nächsten Kartengröße und schließt äußere Plätze.
    /// </summary>
    public void NextSize()
    {
        Size = Size switch
        {
            MapSize.Standard => MapSize.Continent,
            MapSize.Continent => MapSize.World,
            _ => MapSize.Standard
        };

        for (int i = Seats; i < _slots.Length; i++)
        {
            _slots[i] = new Slot(SlotKind.Closed);
        }
    }

    /// <summary>
    /// Wechselt zur nächsten Startkapital-Stufe.
    /// </summary>
    public void NextCapital()
    {
        Capital = (Capital + 1) % 3;
    }

    /// <summary>
    /// Schaltet einen Platz um: geschlossen, offen für einen Menschen, dann die KI-Stufen.
    /// </summary>
    public void NextSlot(int index)
    {
        if (index <= 0 || index >= Seats)
        {
            return;
        }

        _slots = Teams.Switch(_slots, index);
    }

    /// <summary>
    /// Was auf einen freien Platz beim Umschalten folgt; auch der Warteraum schaltet so.
    /// </summary>
    public static Slot After(Slot slot)
    {
        return slot.Kind switch
        {
            SlotKind.Closed => new Slot(SlotKind.Open),
            SlotKind.Open => new Slot(SlotKind.Ai, 0),
            SlotKind.Ai when slot.Level < 2 => new Slot(SlotKind.Ai, slot.Level + 1),
            _ => new Slot(SlotKind.Closed)
        };
    }

    /// <summary>
    /// Überträgt den Entwurf in unveränderliche Raum-Einstellungen.
    /// </summary>
    public RoomSettings ToSettings()
    {
        return new RoomSettings(
            Name.Text.Trim(),
            (int)Size,
            (int)Style,
            Capital,
            _settings.PopulationCap,
            _settings.SeasonYearMinutes,
            _settings.UnitSpeed,
            _settings.GatherSpeed,
            _settings.ProductionSpeed,
            _slots.ToArray());
    }
}
