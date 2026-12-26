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
    private readonly Slot[] _slots;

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
    /// Ob mindestens ein Gegner vorhanden ist.
    /// </summary>
    public bool IsValid => Opponents >= 1;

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
    /// Schaltet einen Platz zwischen geschlossen und KI-Stufen um.
    /// </summary>
    public void NextSlot(int index)
    {
        if (index <= 0 || index >= Seats)
        {
            return;
        }

        Slot slot = _slots[index];
        switch (slot.Kind)
        {
            case SlotKind.Closed:
                _slots[index] = new Slot(SlotKind.Ai, 0);
                break;
            case SlotKind.Ai when slot.Level == 0:
                _slots[index] = new Slot(SlotKind.Ai, 1);
                break;
            case SlotKind.Ai when slot.Level == 1:
                _slots[index] = new Slot(SlotKind.Ai, 2);
                break;
            default:
                _slots[index] = new Slot(SlotKind.Closed);
                break;
        }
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
