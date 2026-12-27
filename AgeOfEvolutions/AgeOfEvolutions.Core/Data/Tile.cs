using System;
using Microsoft.Xna.Framework;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Tile types for the game world
/// </summary>
public enum TileType
{
    Grassland,      // Normal terrain, building allowed
    Water,          // Cannot walk or build
    Forest,         // Contains trees (wood resource)
    Mountain,       // Contains stone (stone resource)
    GoldMine,       // Contains gold
    Sand,           // Coastal terrain
    Snow,           // Frozen terrain
    Rock,           // Rocky terrain
    Wall,           // Defensive structure
    Base            // Starting position
}

/// <summary>
/// Art der Nahrungsquelle auf einer Kachel – bestimmt, wie sie gezeichnet wird
/// </summary>
// Krokodil, Schlange (WT), Rind (RI) und Leopard (LE, alle Ägypten) hinten angehängt: ein Spielstand speichert die Zahl.
public enum FoodSource { None, Sheep, Berries, Fish, Farm, Deer, Rabbit, Boar, Bear, Wolf, Crocodile, Snake, Cattle, Leopard }

/// <summary>Hilfen zu den Nahrungsquellen.</summary>
public static class FoodSources
{
    /// <summary>Ob die Quelle ein Tier ist, das wandert, gejagt und geschlachtet wird.</summary>
    public static bool IsWild(this FoodSource food)
        => food is FoodSource.Sheep or FoodSource.Deer or FoodSource.Rabbit or FoodSource.Boar
                or FoodSource.Bear or FoodSource.Wolf or FoodSource.Crocodile or FoodSource.Snake
                or FoodSource.Cattle or FoodSource.Leopard;

    /// <summary>
    /// Ob das Tier ein Raubtier ist (RT): Bär oder Wolf, auf Ägypten Krokodil oder Schlange (WT).
    /// Es greift an, wer ihm zu nahe kommt,
    /// verfolgt aber niemanden, und hält Abstand zu Gebäuden (TileMap.UpdatePredators).
    /// Lebend trägt seine Kachel keine Nahrung (ResourceType null) - man muss es erst erlegen;
    /// ein erlegter Bär liegt als Fleisch da, ein erlegter Wolf verschwindet.
    /// </summary>
    public static bool IsPredator(this FoodSource food)
        => food is FoodSource.Bear or FoodSource.Wolf or FoodSource.Crocodile or FoodSource.Snake
                or FoodSource.Leopard;   // LE: der Leopard ist auf Ägypten, was sonst der Wolf ist

    /// <summary>
    /// Ob das Raubtier groß ist (WT): Bär oder Krokodil. Sein Schlag trifft auch Dorfbewohner voll, und
    /// erlegt bleibt es als Fleisch liegen. Wolf und Schlange sind klein: sie beißen Dorfbewohner
    /// gedämpft (TileMap.Zivilistenschaden) und verschwinden, wenn sie erlegt sind.
    /// </summary>
    public static bool IsBigPredator(this FoodSource food) => food is FoodSource.Bear or FoodSource.Crocodile;

    /// <summary>
    /// Ob das Tier gejagt werden muss (F11): Reh oder Wildschwein. Es lässt sich nicht
    /// lebend ernten - erst Angriffe (AttackAnimal) erlegen es, dann liegt es als Fleisch
    /// da und verdirbt langsam (TileMap.UpdateSpoilage). Das Reh flieht vor Einheiten,
    /// das Wildschwein wehrt sich und folgt seinen Angreifern (TileMap.UpdatePredators).
    /// </summary>
    // Das Rind (RI, Ägypten) flieht wie das Reh und greift nie an.
    public static bool IsHuntable(this FoodSource food)
        => food is FoodSource.Deer or FoodSource.Boar or FoodSource.Cattle;

    /// <summary>Ob das Tier erlegt werden muss, bevor es Nahrung gibt (Raubtier oder Jagdwild, F11).</summary>
    public static bool MustBeKilled(this FoodSource food) => food.IsPredator() || food.IsHuntable();

    /// <summary>
    /// Ob auf der Kachel Aas liegt, das verdirbt (F11): erlegtes Reh, Wildschwein oder
    /// erlegter Bär - ein erlegter Wolf verschwindet, Schafe und Kaninchen verderben nicht.
    /// </summary>
    public static bool Spoils(this FoodSource food)
        => food is FoodSource.Deer or FoodSource.Boar or FoodSource.Bear or FoodSource.Crocodile
                or FoodSource.Cattle;
}

/// <summary>
/// Represents a single tile on the game map
/// </summary>
public class Tile
{
    public int X { get; set; }
    public int Y { get; set; }
    
    public TileType Type { get; set; }

    /// <summary>
    /// Der Boden der Kachel, wie die Kartenerzeugung ihn angelegt hat (G15). Er bleibt, wenn
    /// Bäume gefällt oder Stein und Gold abgebaut sind - die Wiese ändert sich dadurch nicht:
    /// wo Wald stand, bleibt Waldboden, und hohes Gras wächst nur, wo von Anfang an Wiese war.
    /// Der Konstruktor setzt ihn auf den Typ, TileMap nach der Erzeugung auf den fertigen Typ.
    /// </summary>
    public TileType GroundType { get; set; }

    /// <summary>Zählt mit, sooft sich auf einer Karte die Begehbarkeit ändert (<see cref="TileMap.FindPathKnown"/>).</summary>
    internal sealed class WalkChanges { public int Count; }
    internal WalkChanges Changes;
    private bool _walkable;

    public bool Walkable
    {
        get => _walkable;
        set
        {
            if (_walkable != value && Changes != null) Changes.Count++;
            _walkable = value;
        }
    }

    public bool Buildable { get; set; }
    
    // Resource information (if tile contains resources)
    public Resource? ResourceType { get; set; }
    public int ResourceAmount { get; set; }

    /// <summary>
    /// Wie viel Stein oder Gold die Kachel zu Anfang trug (R2): der Vorrat, den die
    /// Kartenerzeugung ihr gab (TileMap.StampResource). Daran misst <see cref="PileStage"/>,
    /// wie weit der Haufen abgetragen ist. 0 heißt unbekannt - dann gilt der Haufen als voll.
    /// </summary>
    public int ResourceStart { get; set; }

    /// <summary>
    /// Die Abbaustufe eines Stein- oder Goldhaufens (R2): 0 voll, 1 drei Viertel, 2 die
    /// Hälfte, 3 ein Viertel - das Bild für das angebrochene Viertel, in dem der Vorrat
    /// gerade steht. Bei 80 von 100 also noch voll, bei 75 schon drei Viertel, bei 1 ein
    /// Viertel; leer wird die Kachel zu Wiese (TileMap.ClearResource). Ohne bekannten
    /// Startvorrat (<see cref="ResourceStart"/> 0) und bei mehr als dem Startvorrat: 0.
    /// </summary>
    public int PileStage
    {
        get
        {
            if (ResourceStart <= 0 || ResourceAmount >= ResourceStart)
                return 0;
            // Angebrochene Viertel: 1 bis 4, ganzzahlig aufgerundet
            int quarters = Math.Max(1, (4 * Math.Max(0, ResourceAmount) + ResourceStart - 1) / ResourceStart);
            return 4 - quarters;
        }
    }

    /// <summary>Fällstufen eines Baums (Tile.TreeStage): stehend, gefällt, zwei Stammstücke,
    /// ein Stammstück, Stumpf.</summary>
    public const int TREE_STANDING = 0, TREE_FELLED = 1, TREE_TWO_LOGS = 2, TREE_ONE_LOG = 3, TREE_STUMP = 4;

    /// <summary>
    /// Die Fällstufe eines Baums einer Waldkachel (Holz abbauen, Nutzer 2026-11-07: „gefällter
    /// Baum und 1-2 Stände bis zum kompletten Abbau“). Die Kachel trägt <paramref name="trees"/>
    /// Bäume, die nacheinander fallen; <paramref name="order"/> 0 fällt zuerst. Jeder trägt den
    /// gleichen Teil des Startvorrats (<see cref="ResourceStart"/>).
    /// VERTRAG: 0 (TREE_STANDING), wenn ResourceType nicht Holz ist, ResourceStart ≤ 0, trees ≤ 0
    /// oder ResourceAmount ≥ ResourceStart. Sonst, in ganzen Zahlen mit dem trees-fachen Maßstab
    /// (ein Baum = ResourceStart): used = trees · (ResourceStart - max(0, ResourceAmount)) -
    /// order · ResourceStart. used ≤ 0: TREE_STANDING; used ≥ ResourceStart: TREE_STUMP; sonst
    /// 1 + 3 · used / ResourceStart (ganzzahlig) - im ersten Drittel des eigenen Teils gefällt
    /// mit Krone, im zweiten zwei Stammstücke, im letzten eines.
    /// </summary>
    public int TreeStage(int order, int trees)
    {
        if (ResourceType != Resource.Wood || ResourceStart <= 0 || trees <= 0 || ResourceAmount >= ResourceStart)
            return TREE_STANDING;
        // Abgeschlagen vom eigenen Teil, im trees-fachen Maßstab: ein Baum ist ResourceStart
        long used = (long)trees * (ResourceStart - Math.Max(0, ResourceAmount)) - (long)order * ResourceStart;
        if (used <= 0)
            return TREE_STANDING;
        if (used >= ResourceStart)
            return TREE_STUMP;
        return TREE_FELLED + (int)(3 * used / ResourceStart);
    }

    public FoodSource Food { get; set; }

    /// <summary>
    /// Das Schaf oder Reh auf dieser Kachel (Wandertakt, Blickrichtung,
    /// Aussehen); null, wenn keines hier steht. Wandert das Tier, zieht dieses
    /// Objekt mit ihm auf die neue Kachel.
    /// </summary>
    public WildAnimal Animal { get; set; }

    /// <summary>
    /// Wie ausgetreten der Boden ist, von 0 (unberührt) bis 1. Ab TileMap.ROAD_WEAR_MIN
    /// ist hier ein Trampelpfad (<see cref="IsPath"/>). Pfade
    /// entstehen als ganze Strecke, wo Dorfbewohner oft abliefern (TileMap.NoteDelivery).
    /// </summary>
    public float Wear { get; set; }

    /// <summary>
    /// Ob hier ein Trampelpfad entstanden ist (G15): ab TileMap.ROAD_WEAR_MIN. Ein Pfad
    /// sieht immer gleich aus; führt er ins Leere, wächst er langsam zu (TileMap.RegrowRoads).
    /// </summary>
    public bool IsPath => Wear >= TileMap.ROAD_WEAR_MIN - 0.001f;
    
    /// <summary>
    /// Ob die Kachel Teil eines angelegten Feldes ist (Farm). Jede Kachel eines
    /// Feldes ist eine unabhängige 175-Nahrungsquelle (AoE II: jede Zeile wächst
    /// und wird erneut geerntet). Nach der Ernte zählt <see cref="FarmRegrow"/>
    /// herunter; bei Null füllt sie sich wieder auf 175.
    /// </summary>
    public bool Farm { get; set; }

    /// <summary>
    /// Verbleibende Sekunden, bis die geerntete Farm-Kachel wieder 175 Nahrung
    /// trägt. Nur relevant, wenn <see cref="Farm"/> ist und der Vorrat leer ist;
    /// 0 während die Kachel noch Nahrung trägt.
    /// </summary>
    public float FarmRegrow { get; set; }

    /// <summary>
    /// Vorrat der vollen Feldkachel: <see cref="TileMap.FARM_FOOD"/>, mit Pferdekummet mehr
    /// (P2). Setzt <see cref="TileMap.PlantCrop"/>; nach der Ernte wächst die Kachel wieder
    /// bis hierher nach. 0, solange die Kachel kein Feld ist.
    /// </summary>
    public int FarmFood { get; set; }

    /// <summary>
    /// Lage der Kachel in ihrem Feld: Spalte und Zeile ab der linken oberen
    /// Ecke, 0 bis <see cref="FarmSize"/> - 1. Der Spielbildschirm schneidet
    /// daraus ihren Teil des Feldbilds, das so über das ganze Feld reicht.
    /// </summary>
    public int FarmCol { get; set; }
    public int FarmRow { get; set; }

    /// <summary>Seitenlänge des Felds in Kacheln; 0, solange die Kachel kein Feld ist.</summary>
    public int FarmSize { get; set; }

    /// <summary>
    /// Wegqualität dieser Kachel (C12 neu): 0 = keine Wege (nur Trampelpfad,
    /// falls <see cref="Wear"/> &gt; 0), 1 = Pflasterstraße aus Stein und Zement
    /// (Feudalzeit), 2 = Weg aus Erde, Schlamm und Kies (Ritterzeit), 3 = verdichteter
    /// Schotter (Imperialzeit). Bei jedem Zeitaufstieg rücken die vorhandenen
    /// Trampelpfade auf (TileMap.UpgradeRoads); neu ausgetretene Pfade entstehen direkt
    /// auf der aktuellen Stufe, und ab der Feudalzeit bekommt jedes fertige Gebäude
    /// einen Weg bis ans Stadtzentrum (TileMap.ConnectBuilding, C16, C16c).
    /// Auf Stufen 1 und höher laufen Einheiten 20 % schneller als auf der Wiese.
    /// </summary>
    public int RoadLevel { get; set; }

    // Building on this tile
    public string Building
    {
        get => _building;
        set
        {
            if (_building != value && Changes != null) Changes.Count++;
            _building = value;
        }
    }

    private string _building;
    
    // Fog of war visibility
    public bool Visible { get; set; }
    public bool Explored { get; set; }
    
    // Tile properties
    public bool IsWater => Type == TileType.Water;
    public bool IsForest => Type == TileType.Forest;
    public bool IsMountain => Type == TileType.Mountain;
    public bool IsGoldMine => Type == TileType.GoldMine;
    
    // Constructor
    public Tile(int x, int y, TileType type)
    {
        X = x;
        Y = y;
        Type = type;
        GroundType = type;
        SetupTileProperties();
    }
    
    private void SetupTileProperties()
    {
        // Default walkable and buildable states
        Walkable = Type != TileType.Water;
        Buildable = Type == TileType.Grassland || Type == TileType.Sand;
        
        // Determine resource type if applicable
        switch (Type)
        {
            case TileType.Forest:
                ResourceType = Resource.Wood;
                ResourceAmount = TileMap.WOOD_AMOUNT; // zwei Bäume je Waldkachel
                break;
            case TileType.Mountain:
                ResourceType = Resource.Stone;
                ResourceAmount = 80;
                break;
            case TileType.GoldMine:
                ResourceType = Resource.Gold;
                ResourceAmount = 60;
                break;
        }
        ResourceStart = ResourceAmount;
    }
}

/// <summary>
/// Ein Schaf oder Reh, das mit seiner Kachel wandert: eigener Wandertakt,
/// Blickrichtung und Aussehen, damit das Tier bei jedem Schritt dasselbe
/// bleibt. Die Nahrung trägt weiter die Kachel (Food, ResourceAmount).
/// </summary>
public class WildAnimal
{
    /// <summary>
    /// Kompakte, für die Lebensdauer feste Nummer des Tiers, vergeben von der Welt
    /// (<see cref="TileMap"/>) - wie <see cref="Unit.NetId"/>; wandert mit dem Tier von
    /// Kachel zu Kachel.
    /// </summary>
    public int NetId { get; set; }

    /// <summary>Bildvariante und Versatz in der Kachel, fest ab dem Aufstellen.</summary>
    public int Look { get; set; }

    /// <summary>Blickt nach links; sonst nach rechts, wie die Sprites gemalt sind.</summary>
    public bool FacingLeft { get; set; }

    /// <summary>Sekunden bis zum nächsten Wanderschritt.</summary>
    public float WanderTimer { get; set; }

    /// <summary>
    /// Woher der letzte Schritt kam, in Kacheln relativ zur jetzigen Kachel,
    /// und wie viele Sekunden das Tier noch unterwegs ist. Solange
    /// <see cref="Glide"/> über 0 liegt, zeichnet der Spielbildschirm es
    /// zwischen alter und neuer Kachel und es beginnt keinen neuen Schritt.
    /// </summary>
    public int FromX { get; set; }
    public int FromY { get; set; }
    public float Glide { get; set; }

    /// <summary>
    /// Geschlachtet: ein Dorfbewohner hat angefangen, das Tier abzubauen. Ab da
    /// liegt es als Fleisch an seiner Stelle und wandert nie mehr weiter.
    /// </summary>
    public bool Slaughtered { get; set; }

    /// <summary>
    /// Lebenspunkte eines Raubtiers (Bär, Wolf - RT); 0 bei allen anderen Tieren. Fällt
    /// sie auf 0, ist das Raubtier erlegt (TileMap.DamagePredator).
    /// </summary>
    public int Health { get; set; }

    /// <summary>
    /// Sekunden, bis das Raubtier wieder zuschlagen kann; 0 heißt bereit. Nach jedem
    /// Schlag die Nachladezeit seiner Art (MapSettings.BearReloadSeconds, WolfReloadSeconds).
    /// </summary>
    public float AttackCooldown { get; set; }

    /// <summary>
    /// Sekunden, die das Raubtier noch zuschlägt (seine Angriffsphasen nach dem Treffer); nach
    /// jedem Schlag TileMap.PREDATOR_STRIKE_SECONDS. Nur für das Bild, nicht im Spielstand.
    /// </summary>
    public float Strike { get; set; }

    /// <summary>
    /// Ein Opfer steht in seiner Reichweite (TileMap.UpdatePredators) - dann holt das Raubtier
    /// kurz vor dem nächsten Schlag sichtbar aus. Nur für das Bild, nicht im Spielstand.
    /// </summary>
    public bool Engaged { get; set; }

    /// <summary>
    /// Das Reh flieht gerade vor einer Einheit (F11, TileMap.UpdateDeer) - der Spielbildschirm
    /// zeigt dann die Sprungbilder <c>Tiere/reh_flucht1/2</c> statt der Laufbilder.
    /// Nur für das Bild, nicht im Spielstand.
    /// </summary>
    public bool Fleeing { get; set; }

    /// <summary>
    /// Sekunden, die das Wildschwein seinem letzten Angreifer noch folgt (F11); nach jedem
    /// Treffer auf ihn Settings.BoarProvokedSeconds, dann vergisst es ihn. Auch für das
    /// Ausweichen des Rehs genutzt (Fluchttempo, F11). Nur für das Bild und die Verfolgung,
    /// nicht im Spielstand.
    /// </summary>
    public float ProvokedSeconds { get; set; }

    /// <summary>
    /// Das Raubtier oder Wildschwein (F11) folgt dieser Einheit, solange ProvokedSeconds läuft -
    /// deshalb lässt sich das Wildschwein bis ans Stadtzentrum locken. Nicht im Spielstand.
    /// </summary>
    public Unit ProvokedBy { get; set; }
}

/// <summary>
/// Helper class for tilemap operations
/// </summary>
public static class TileMapHelper
{
    // Default map dimensions
    public const int DefaultWidth = 64;
    public const int DefaultHeight = 64;
    public const int TileSize = 32; // pixels per tile
    
    // Get tile type from resource type
    public static TileType GetTileTypeFromResource(Resource resource)
    {
        return resource switch
        {
            Resource.Wood => TileType.Forest,
            Resource.Stone => TileType.Mountain,
            Resource.Gold => TileType.GoldMine,
            _ => TileType.Grassland
        };
    }
    
    // Check if a tile can be built on
    public static bool CanBuildOn(TileType type)
    {
        return type == TileType.Grassland || type == TileType.Sand;
    }
}
