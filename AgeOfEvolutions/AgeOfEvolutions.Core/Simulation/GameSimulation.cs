using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;

namespace AgeOfEvolutions.Core.Simulation;

/// <summary>
/// Die Spielwelt mit allen Regeln, ohne Bildschirm (Netzwerkspiel, Etappe 1, Abschnitt 6.1 der
/// Spezifikation): Karte, Spieler, Einheiten, Wirtschaft, Kampf, Tiere, Nebel und KI. Sie kennt keine
/// Grafik, keinen Klang und keine Eingabe; was die Darstellung angeht, meldet sie als
/// <see cref="SimEvent"/>. Der Spielbildschirm und später der Server benutzen dieselbe Klasse.
/// </summary>
public sealed partial class GameSimulation
{
    public GameSimulation(MapSize mapSize = MapSize.Standard, MapStyle style = MapStyle.Europa)
    {
        _mapSize = mapSize;
        _mapStyle = style;
    }

    // Game state
    internal TileMap tileMap;
    /// <summary>Alle Spieler, Index = OwnerId: 0 ist der Mensch, danach die Gegner (2 bis
    /// <see cref="Data.Player.MAX_PLAYERS"/>).</summary>
    internal Data.Player[] players = new Data.Player[2];
    internal Data.Player player1 { get => players[0]; set => players[0] = value; }
    internal Data.Player player2 { get => players[1]; set => players[1] = value; }

    /// <summary>Der Spieler mit dieser OwnerId.</summary>
    internal Data.Player PlayerById(int ownerId) => players[ownerId];

    /// <summary>Freund oder Feind: derselbe Besitzer oder dasselbe Team. Nummern ohne Spieler sind mit niemandem verbündet.</summary>
    internal bool Allied(int a, int b)
        => a == b || (uint)a < (uint)players.Length && (uint)b < (uint)players.Length && players[a].Team == players[b].Team;
    internal List<Unit> units;

    // Sammeln: die Karte aus Sicht der Sammelaufträge (GatherJob, AoE.Core)
    internal TileMapGatherWorld gatherWorld;

    /// <summary>Alle aktiven KI-Instanzen, je eine pro Owner (0 oder 1).</summary>
    public IReadOnlyDictionary<int, AgeOfEvolutions.Core.AI.AiAgent> Agents => _agents;

    /// <summary>Für Tests/Reflexion: der Owner-1-Agent (der „Gegner"), oder null.</summary>
    public AgeOfEvolutions.Core.AI.AiAgent ActiveAgent
        => _agents.TryGetValue(1, out var a) ? a
         : _agents.TryGetValue(0, out var b) ? b
         : null;
    internal double _gameSeconds;
    internal readonly MapStyle _mapStyle; // Landart aus dem Hauptmenü (Europa, Ägypten, Wiking)

    /// <summary>
    /// Wenn an, bekommen auch Spieler 0 und Spieler 1 eine KI — beide Seiten
    /// werden von der KI gespielt (zwei <see cref="EconomyAi"/>-Instanzen),
    /// statt nur die Gegnerseite. Damit kann man die KI als Gegenpartei testen.
    /// Hat <c>AiEnabled</c> Vorrang; ist es aus, bleibt beides aus.
    /// </summary>
    public bool BothSidesAi { get; set; } = false;

    /// <summary>
    /// Anhalt-Abstand in Kacheln (Zentrum zu Zentrum): Nahkampf 0.5 Kachel
    /// (bei 32-Pixel-Kacheln 16 px — die Figuren stehen fast berührungnah,
    /// Waffe an Waffe; Nutzer 2026-10-11: „mach lieber 0.5 Kacheln"),
    /// Bogenschützen ihre volle Bogenvorlage (Stats.Range).
    /// </summary>
    internal const float MELEE_STOP_TILES = 0.5f;

    /// <summary>Abstand zwischen zwei Kämpfern (Zentrum zu Zentrum,
    /// bei 32-Pixel-Kacheln 0.5 Kachel), ob Verbündete oder Gegner — damit
    /// im Kampf niemand auf einem anderen steht (Nutzer 2026-10-11: „Abstand
    /// nicht nur zu den eigenen Soldaten sondern auch zu den Gegern"), aber
    /// das Gefecht dicht zusammenbleibt. Gleiche Größe wie der Nahkampf-
    /// Anhalt. Dient auch als Rand für die Verbands-Ausweichung, damit die
    /// Einheit in der (stop + spacing)-Reichweite bleiben kann.</summary>
    internal const float COMBAT_SPACING_TILES = 0.5f;
    internal readonly float _combatSpacingTiles = COMBAT_SPACING_TILES;
    internal float _unitSpeed = 1f;
    internal float _productionSpeed = 1f;

    /// <summary>Aktuelle Spielzeit in Sekunden — die Zeitskala, auf der
    /// <see cref="LastDamageReceivedAt(int)"/> und die KI-Welt laufen.</summary>
    internal double GameSeconds => _gameSeconds;
}
