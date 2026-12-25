namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Eine Reliquie (F16): sie liegt am Boden, ein Mönch trägt sie, oder sie steht in einem Kloster und
/// bringt dessen Besitzer laufend Gold (AoE.Core.Economy.RelicRules). Nie zwei davon zugleich.
/// </summary>
public sealed class Relic
{
    /// <summary>Die Kachel, auf der sie liegt - gilt nur, solange <see cref="OnGround"/>.</summary>
    public int X { get; set; }
    public int Y { get; set; }

    /// <summary>Der Mönch, der sie trägt (dessen <see cref="Unit.Relic"/> zeigt zurück), oder null.</summary>
    public Unit Carrier { get; set; }

    /// <summary>Das Kloster, in dem sie steht, oder null.</summary>
    public Building Home { get; set; }

    /// <summary>Liegt sie frei am Boden? Dann kann ein Mönch sie aufheben.</summary>
    public bool OnGround => Carrier == null && Home == null;

    /// <summary>Wo jeder Spieler sie zuletzt am Boden gesehen haben, oder null
    /// (<see cref="TileMap.UpdateKnownRelics"/>); steht nicht im Spielstand.</summary>
    public readonly Microsoft.Xna.Framework.Point?[] Seen = new Microsoft.Xna.Framework.Point?[Player.MAX_PLAYERS];
}
