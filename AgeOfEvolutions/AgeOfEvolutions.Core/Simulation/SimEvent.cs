using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Simulation;

/// <summary>
/// Was in einem Simulationsschritt passiert ist und die Darstellung interessiert
/// (Netzwerkspiel, Etappe 1, Abschnitt 6.2 der Spezifikation). Die Simulation ruft keine
/// Anzeige, keinen Klang und keine Auswahl direkt auf, sondern meldet ein Ereignis; der
/// Bildschirm holt die Ereignisse nach dem Schritt ab und stellt sie dar. Später verschickt
/// der Server sie gezielt an die Spieler, die sie betreffen.
/// </summary>
public abstract record SimEvent
{
    /// <summary>Owner-Wert für „geht alle an“.</summary>
    public const int AnyOwner = -1;

    /// <summary>
    /// Eine kurze Meldung in der Leiste. <paramref name="Owner"/>: für wen, oder <see cref="AnyOwner"/>. Mit
    /// <paramref name="At"/> (Weltpixel) gehört sie zu einem Ort: Der Server schickt sie nur denen, die ihn sehen.
    /// </summary>
    public sealed record HudMessage(int Owner, string Text, Vector2? At = null) : SimEvent;

    /// <summary>Ein Geräusch der Spielwelt an <paramref name="WorldPos"/> (Weltpixel).</summary>
    public sealed record Sound(string Name, Vector2 WorldPos) : SimEvent;

    /// <summary>
    /// Spieler <paramref name="Owner"/> hat einen Treffer kassiert, an <paramref name="WorldPos"/>
    /// (Weltpixel: der Getroffene bzw. die Gebäudemitte), zur Spielzeit <paramref name="Time"/>.
    /// Die Darstellung zeigt dafür die Angriffswarnung und den Kreis auf der Minikarte, nach einem Tierbiss
    /// (<paramref name="ByAnimal"/>) nur den Kreis.
    /// </summary>
    public sealed record DamageTaken(int Owner, Vector2 WorldPos, double Time, bool ByAnimal = false) : SimEvent;

    /// <summary>Ein Gebäude ist zerstört (schon aus der Karte genommen) – es stürzt sichtbar ein.</summary>
    public sealed record BuildingDestroyed(Building Building) : SimEvent;

    /// <summary>Eine Einheit ist gestorben und aus der Welt genommen.</summary>
    public sealed record UnitRemoved(Unit Unit) : SimEvent;

    /// <summary>Eine Einheit hat die Seite gewechselt (F16) und gehört jetzt einem anderen Spieler.</summary>
    public sealed record UnitConverted(Unit Unit) : SimEvent;

    /// <summary>Eine Einheit ist an Bord eines Schiffs gegangen und steht nicht mehr auf der Karte.</summary>
    public sealed record UnitBoarded(Unit Unit, Unit Ship) : SimEvent;

    /// <summary>
    /// Ein Pfeil oder Stein fliegt los, von <paramref name="From"/> nach <paramref name="To"/>
    /// (Weltpixel), und kommt nach <paramref name="Flight"/> Sekunden an – rein zum Ansehen, der
    /// Schaden fällt beim Schlag. <paramref name="Stone"/> &gt; 0: Stein von Katapult bzw. Tribok.
    /// </summary>
    public sealed record Projectile(Vector2 From, Vector2 To, float Flight, bool Fletched, int Stone) : SimEvent;

    /// <summary>Ein Raubtier ist auf Kachel (<paramref name="X"/>, <paramref name="Y"/>) erlegt worden und sinkt zu Boden.</summary>
    public sealed record PredatorFell(FoodSource Kind, int X, int Y, WildAnimal Animal) : SimEvent;

    /// <summary>Spieler <paramref name="Owner"/> hat eine Baustelle angelegt (oder ein Feld).</summary>
    public sealed record BuildingPlaced(int Owner, BuildingType Type) : SimEvent;

    /// <summary>Das Spiel ist zu Ende; <paramref name="Winner"/> null: Der Spieler hat verloren, mehrere Gegner sind noch übrig.</summary>
    public sealed record GameOver(int? Winner, int Loser) : SimEvent;
}
