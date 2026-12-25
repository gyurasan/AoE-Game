using System;
using System.Collections.Generic;
using AoE.Core.Ai;
using AoE.Core.Economy;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Ein Spielstand: alles, was ein laufendes Spiel ausmacht, als reine Daten für
/// System.Text.Json (siehe <see cref="SaveGameStore"/>). Die Welt füllt
/// <see cref="SaveGameMapper.Capture"/>, Kamera, Spielzeit und KI der Spielbildschirm
/// (RTSGameplayScreen.CaptureSave).
/// </summary>
/// <remarks>
/// Keine Eigenschaft hat einen Startwert außer den Listen: der Speicher lässt
/// Standardwerte (0, false, null) weg, und beim Lesen müssen sie wieder genau diese
/// Standardwerte ergeben. Querverweise (Baustelle, Angriffsziel) stehen als Index in
/// <see cref="Buildings"/> bzw. <see cref="Units"/>.
/// </remarks>
public sealed class SaveGame
{
    /// <summary>Fassung des Formats; ein Spielstand mit anderer Fassung wird nicht geladen.</summary>
    public const int CURRENT_VERSION = 1;

    public int Version { get; set; }

    /// <summary>Wann gespeichert wurde (Ortszeit), für die Anzeige.</summary>
    public DateTime SavedAt { get; set; }

    public MapSize MapSize { get; set; }

    /// <summary>Der Kartenstil (Europa, Ägypten, Wiking) der Karte — ältere Spielstände
    /// ohne das Feld lesen als Europa (Standardwert 0) ein.</summary>
    public MapStyle MapStyle { get; set; }

    public int Width { get; set; }
    public int Height { get; set; }
    public int TileSize { get; set; }

    /// <summary>Die nächste freie NetId der Welt (TileMap.NextNetId); 0 in älteren Spielständen.</summary>
    public int NextNetId { get; set; }

    // --- vom Spielbildschirm ---------------------------------------------------

    /// <summary>Spielzeit in Sekunden (RTSGameplayScreen._gameSeconds).</summary>
    public double GameSeconds { get; set; }

    /// <summary>Takt der Animationen (Wind, Wasser), Sekunden seit Spielbeginn.</summary>
    public float AnimationTime { get; set; }

    /// <summary>Länge eines Spieljahrs in Sekunden (JZ2); 0 = keine Jahreszeiten - so laden
    /// ältere Spielstände ohne das Feld wie bisher. Die Jahreszeit selbst folgt aus
    /// <see cref="GameSeconds"/> (AoE.Core.World.SeasonClock).</summary>
    public float YearSeconds { get; set; }

    /// <summary>Der Weltpunkt in der Mitte des Spielfelds zwischen den Leisten.</summary>
    public float CameraCenterX { get; set; }
    public float CameraCenterY { get; set; }

    /// <summary>Zoom geteilt durch den Fensterfaktor (ZoomScale); 0 heißt: Startzoom.</summary>
    public float RelativeZoom { get; set; }

    /// <summary>KI-Stufe wie in den Einstellungen: 0 Defense, 1 Normal, 2 This is Sparta (ältere Stände: 3 = Sparta).</summary>
    public int AiDifficulty { get; set; }
    public bool AiEnabled { get; set; }
    public bool BothSidesAi { get; set; }

    // --- die Welt --------------------------------------------------------------

    /// <summary>Zwei bis Player.MAX_PLAYERS: Spieler 0 (Mensch), dann die Gegner.</summary>
    public List<PlayerSave> Players { get; set; } = new();

    /// <summary>Jede Kachel der Karte, Index y · Width + x.</summary>
    public List<TileSave> Tiles { get; set; } = new();

    /// <summary>Die Gebäude in der Reihenfolge von TileMap.Buildings.</summary>
    public List<BuildingSave> Buildings { get; set; } = new();

    /// <summary>Die Einheiten in der Reihenfolge von TileMap.Units.</summary>
    public List<UnitSave> Units { get; set; } = new();

    /// <summary>
    /// Die Kurse am Markt (TileMap.Market, F8); null in Spielständen von vor dem Markthandel -
    /// dann gelten die Startkurse.
    /// </summary>
    public MarketPricesState Market { get; set; }

    /// <summary>Die Reliquien der Karte (TileMap.Relics, F16); null in Spielständen von vor den
    /// Reliquien - dort gibt es keine.</summary>
    public List<RelicSave> Relics { get; set; }

    /// <summary>Die Zähler der Arbeitswege (TileMap.DeliveryCounts): je Eintrag Ecke x, Ecke y, Gebäude x,
    /// Gebäude y, Ablieferungen; null in älteren Spielständen, dann zählt alles von vorn.</summary>
    public List<int[]> Deliveries { get; set; }
}

/// <summary>Eine Reliquie (F16): am Boden auf ihrer Kachel, bei einem Mönch oder in einem Kloster.</summary>
public sealed class RelicSave
{
    public int X { get; set; }
    public int Y { get; set; }

    /// <summary>Index des Mönchs, der sie trägt, in <see cref="SaveGame.Units"/> (auch an Bord), oder null.</summary>
    public int? Carrier { get; set; }

    /// <summary>Index ihres Klosters in <see cref="SaveGame.Buildings"/>, oder null.</summary>
    public int? Home { get; set; }
}

/// <summary>Ein Spieler: Rohstoffe, Zeitalter, Forschungen und was er von der Karte kennt.</summary>
public sealed class PlayerSave
{
    public int Id { get; set; }
    public string Name { get; set; }
    public string Civilization { get; set; }

    /// <summary>Schon ausgeschieden; ältere Spielstände ohne das Feld: nein.</summary>
    public bool Defeated { get; set; }

    public int Food { get; set; }
    public int Wood { get; set; }
    public int Gold { get; set; }
    public int Stone { get; set; }

    public AgeProgressState Ages { get; set; }
    public TechProgressState Techs { get; set; }

    /// <summary>
    /// Eine Ziffer je Kachel, Index y · Width + x: '1' schon erkundet (auch gerade sichtbar),
    /// '0' unerforscht.
    /// </summary>
    public string Explored { get; set; }

    /// <summary>
    /// Das Lagebild der KI dieses Spielers (F2): das zuletzt gesehene gegnerische Heer.
    /// Nach dem Laden kontert die KI sofort weiter, ohne erst wieder Soldaten sehen zu
    /// müssen. Ältere Spielstände ohne das Feld: das leere Standardbild (0, 0, 0) — die KI
    /// baut es auf, sobald sie wieder gegnerische Soldaten sieht.
    /// </summary>
    public EnemyPicture AiSeen { get; set; }
}

/// <summary>Eine Kachel mit allem, was sich im Spiel an ihr ändert. Das Gebäude steht in den Gebäuden.</summary>
public sealed class TileSave
{
    public TileType Type { get; set; }

    /// <summary>
    /// Der Boden der Kachel bei der Kartenerzeugung (Tile.GroundType, G15); null in
    /// Spielständen von vorher - dann gilt beim Laden <see cref="Type"/>.
    /// </summary>
    public TileType? GroundType { get; set; }

    public bool Walkable { get; set; }
    public bool Buildable { get; set; }
    public Resource? ResourceType { get; set; }
    public int ResourceAmount { get; set; }

    /// <summary>
    /// Der Startvorrat der Kachel (Tile.ResourceStart, R2); null in Spielständen von
    /// vorher - dann gilt beim Laden für Stein und Gold der mittlere Startvorrat.
    /// </summary>
    public int? ResourceStart { get; set; }

    public FoodSource Food { get; set; }

    /// <summary>Das Tier auf der Kachel, oder null.</summary>
    public AnimalSave Animal { get; set; }

    public float Wear { get; set; }
    public bool Farm { get; set; }
    public float FarmRegrow { get; set; }
    public int FarmFood { get; set; }
    public int FarmCol { get; set; }
    public int FarmRow { get; set; }
    public int FarmSize { get; set; }

    /// <summary>
    /// Wegqualität der Kachel (C12): 0 = keine Wege, sonst Stufe 1–3 —
    /// Trampelpfade rücken bei jedem Zeitaufstieg auf, see Tile.RoadLevel.
    /// </summary>
    public int RoadLevel { get; set; }
}

/// <summary>Ein Tier (<see cref="WildAnimal"/>) mit Takt, Blick und Schritt, ein Raubtier dazu mit
/// Lebenspunkten und Schlagtakt. Das Angriffsbild (Strike) zählt nicht - es ist nach einem Bild vorbei.</summary>
public sealed class AnimalSave
{
    /// <summary>Die NetId des Tiers; 0 in älteren Spielständen (bekommt beim Laden eine neue).</summary>
    public int NetId { get; set; }
    public int Look { get; set; }
    public bool FacingLeft { get; set; }
    public float WanderTimer { get; set; }
    public int FromX { get; set; }
    public int FromY { get; set; }
    public float Glide { get; set; }
    public bool Slaughtered { get; set; }
    /// <summary>Lebenspunkte und Schlagtakt eines Raubtiers (RT); 0 bei allem anderen Wild.</summary>
    public int Health { get; set; }
    public float AttackCooldown { get; set; }
}

/// <summary>Ein Gebäude: Lage, Besitzer, Lebenspunkte, Baustelle, Ausbildung und Forschung.</summary>
public sealed class BuildingSave
{
    /// <summary>Linke obere Kachel der Grundfläche.</summary>
    public int X { get; set; }
    public int Y { get; set; }

    /// <summary>Gebäudetyp, wie TileMap.AddBuilding ihn nimmt ("Stadtzentrum", "Haus", …).</summary>
    public string Type { get; set; }

    /// <summary>Seitenlänge der quadratischen Grundfläche in Kacheln.</summary>
    public int Size { get; set; }

    public int OwnerId { get; set; }
    public int Health { get; set; }

    /// <summary>Die NetId des Gebäudes; 0 in älteren Spielständen (bekommt beim Laden eine neue).</summary>
    public int NetId { get; set; }

    /// <summary>Die Baustelle; null bei fertigen Gebäuden.</summary>
    public ConstructionState Construction { get; set; }

    /// <summary>Die Reparatur; null, wenn das Gebäude nicht repariert wird.</summary>
    public RepairState Repair { get; set; }

    public TrainingQueueState<UnitType> Training { get; set; }
    public ResearchSlotState Research { get; set; }
}

/// <summary>Ein Punkt in Weltkoordinaten (Wegpunkte).</summary>
public readonly record struct PointSave(float X, float Y);

/// <summary>Eine Einheit: Lage, Weg, Zustand, Auftrag und Ziele.</summary>
public sealed class UnitSave
{
    public Guid Id { get; set; }

    /// <summary>Die NetId der Einheit; 0 in älteren Spielständen (bekommt beim Laden eine neue).</summary>
    public int NetId { get; set; }
    public UnitType Type { get; set; }
    public int OwnerId { get; set; }

    /// <summary>Lage und Ziel in Weltkoordinaten.</summary>
    public float X { get; set; }
    public float Y { get; set; }
    public float TargetX { get; set; }
    public float TargetY { get; set; }

    public List<PointSave> Path { get; set; } = new();
    public float Pace { get; set; }
    public UnitState State { get; set; }
    public int Health { get; set; }
    public float AttackTimer { get; set; }

    /// <summary>Der Sammelauftrag, oder null.</summary>
    public GatherJobState Job { get; set; }

    /// <summary>Index der Baustelle in <see cref="SaveGame.Buildings"/>, oder null.</summary>
    public int? BuildSite { get; set; }

    /// <summary>Index des angegriffenen Gebäudes in <see cref="SaveGame.Buildings"/>, oder null.</summary>
    public int? AttackTarget { get; set; }

    /// <summary>Index der angegriffenen Einheit in <see cref="SaveGame.Units"/>, oder null.</summary>
    public int? UnitTarget { get; set; }

    /// <summary>Die Einheit hat UnitTarget oder ConvertTarget von selbst gewählt (Unit.AutoTarget); fehlt in
    /// alten Ständen = false.</summary>
    public bool AutoTarget { get; set; }

    /// <summary>Mönch (F16): Index der Einheit, die er heilt (Unit.HealTarget), in
    /// <see cref="SaveGame.Units"/>, oder null; fehlt in alten Ständen.</summary>
    public int? HealTarget { get; set; }

    /// <summary>Mönch (F16): Index der Einheit, die er bekehrt (Unit.ConvertTarget), in
    /// <see cref="SaveGame.Units"/>, oder null; dazu die vergangenen und die nötigen Sekunden.
    /// Fehlt in alten Ständen.</summary>
    public int? ConvertTarget { get; set; }
    public float ConvertTime { get; set; }
    public float ConvertNeed { get; set; }

    /// <summary>Mönch (F16): Sekunden Erholung bis zur nächsten Bekehrung (Unit.RestTimer).</summary>
    public float RestTimer { get; set; }

    /// <summary>Mönch (F16): Index der Reliquie, die er holen geht (Unit.RelicGoal), in
    /// <see cref="SaveGame.Relics"/>, oder null. Wer eine trägt, steht dort (RelicSave.Carrier).</summary>
    public int? RelicGoal { get; set; }

    /// <summary>Tribok: aufgebaut (Unit.Deployed, F15); fehlt in alten Ständen = false.
    /// Ein laufender Auf-/Abbau wird nicht getragen — geladen steht das Gerät
    /// abgebaut und baut sich beim nächsten Gebäudeangriff von selbst wieder auf.</summary>
    public bool Deployed { get; set; }

    /// <summary>Passagier: Index seines Schiffs in <see cref="SaveGame.Units"/>, oder null (an Land).</summary>
    public int? Aboard { get; set; }

    /// <summary>Schiff: die Landkachel, an der es absetzen soll (Unit.UnloadAt), oder null.</summary>
    public int? UnloadX { get; set; }
    public int? UnloadY { get; set; }

    /// <summary>
    /// Die Arbeit vor einer Flucht (Unit.ResumeJob), oder null - fehlt in alten Ständen.
    /// </summary>
    public GatherJobState ResumeJob { get; set; }

    /// <summary>Die Baustelle vor einer Flucht (Unit.ResumeSite): Index in <see cref="SaveGame.Buildings"/>, oder null.</summary>
    public int? ResumeSite { get; set; }

    /// <summary>Die Einheit flieht gerade (B2, Raubflucht); fehlt in alten Ständen = false.</summary>
    public bool Fleeing { get; set; }

    /// <summary>Flucht vor einer Einheit: deren Index in <see cref="SaveGame.Units"/>, sonst null.</summary>
    public int? FleeFrom { get; set; }

    /// <summary>Flucht vor einem Tier: dessen Kachel, sonst null.</summary>
    public int? FleeAnimalX { get; set; }
    public int? FleeAnimalY { get; set; }

    /// <summary>Der Fluchtpunkt in Weltkoordinaten.</summary>
    public float FleePointX { get; set; }
    public float FleePointY { get; set; }

    /// <summary>Sekunden Ruhe am Fluchtpunkt.</summary>
    public float FleeCalm { get; set; }
}
