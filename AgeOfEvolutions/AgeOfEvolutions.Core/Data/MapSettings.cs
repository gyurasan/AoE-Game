using System;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Die Kartenstile (Land) des Hauptmenüs: Europa ist die heutige Standardkarte,
/// Ägypten die Wüstenkarte (wenig Gras und Bäume, viel Sand, Palmen), Wiking die
/// Inselkarte (Inseln und Brücken, der größte Teil der Karte ist Wasser).
/// </summary>
public enum MapStyle { Europa, Egypten, Wiking }

/// <summary>Name des Stils im Hauptmenü.</summary>
public static class MapStyles
{
    public static string Name(MapStyle style) => style switch
    {
        MapStyle.Egypten => "Ägypten",
        MapStyle.Wiking => "Wiking",
        _ => "Europa",
    };
}

/// <summary>
/// Wie viel von jedem abbaubaren Rohstoff eine zufällige Karte trägt. Die
/// Kartengenerator-Funktionen (AddResourcePatches &amp; Co.) lesen ausschließlich
/// diese Werte, ein Menü kann sie also ändern und daraus eine neue Karte bauen,
/// ohne die Generatoren anzufassen.
/// </summary>
/// <remarks>
/// Zahlenpaare sind <c>Min</c>/<c>Max</c> (jeweils inclusive): die Karte streut
/// pro Zufallswert zwischen Min und Max. <c>Default</c> hält die reichere
/// Grundausstattung gegenüber der früheren festeren Werte — rund 30 % mehr
/// von jedem abbaubaren Klumpen, rund 50 % mehr Schafe.
/// </remarks>
public class MapSettings
{
    // --- Holz ----------------------------------------------------------
    /// <summary>Anzahl der Waldklumpen (Min/Max, inclusive).</summary>
    public int WoodClustersMin { get; set; } = 9;
    public int WoodClustersMax { get; set; } = 13;
    /// <summary>Radius eines Waldklumpens (Min/Max, inclusive, Kacheln).</summary>
    public int WoodRadiusMin { get; set; } = 3;
    public int WoodRadiusMax { get; set; } = 5;

    // --- Stein ---------------------------------------------------------
    public int StoneClustersMin { get; set; } = 3;
    public int StoneClustersMax { get; set; } = 5;
    public int StoneRadiusMin { get; set; } = 2;
    public int StoneRadiusMax { get; set; } = 4;

    // --- Gold ----------------------------------------------------------
    public int GoldClustersMin { get; set; } = 2;
    public int GoldClustersMax { get; set; } = 4;
    public int GoldRadiusMin { get; set; } = 1;
    public int GoldRadiusMax { get; set; } = 3;

    // --- Fisch ---------------------------------------------------------
    /// <summary>Trefferquote je Küstenkachel für einen Fischschwarm (0..1).</summary>
    public float FishChance { get; set; } = 0.20f;

    // --- Seen ----------------------------------------------------------
    /// <summary>Seen auf der Karte (Min/Max, inclusive).</summary>
    public int LakesMin { get; set; } = 2;
    public int LakesMax { get; set; } = 4;
    /// <summary>Faktor auf den Seeradius (gewürfelt 3 bis 5 Kacheln); Europa 1,4, Ägypten 2.</summary>
    public float LakeScale { get; set; } = 1f;

    /// <summary>
    /// Seeradius auf der Europa-Karte (Nutzer 2026-12-13: „die seen in Europa etwa um 40% jeweils
    /// grösser machen“, „die sind normalerweise recht klein“): 4,2 bis 7 statt 3 bis 5 Kacheln.
    /// </summary>
    public const float EUROPA_LAKE_SCALE = 1.4f;

    // --- Wiking: Inseln (nur im Stil Wiking wirksam) ---------------------
    /// <summary>Zusätzliche Inseln auf der Wiking-Karte (Min/Max, inclusive) —
    /// die beiden Startinseln kommen dazu.</summary>
    public int IslandsMin { get; set; } = 0;
    public int IslandsMax { get; set; } = 0;
    /// <summary>Radius einer zusätzlichen Wiking-Insel (Min/Max, inclusive, Kacheln).</summary>
    public int IslandRadiusMin { get; set; } = 5;
    public int IslandRadiusMax { get; set; } = 9;

    // --- Beeren --------------------------------------------------------
    /// <summary>Wahrscheinlichkeit (0..1), dass an einem Wald Büsche wachsen —
    /// der Radius des Waldes zählt mit, damit sie an den Rand gestellt werden (0..1).</summary>
    public float BerryChance { get; set; } = 0.95f;
    /// <summary>
    /// Büsche je Wald (Min/Max, inclusive) — seit 2026-10-04 doppelt so
    /// viele, seit 2026-10-09 noch mal spürbar mehr, damit Beeren gut auffindbar
    /// sind. Seit 2026-10-19 am Waldrand statt um die Klumpenmitte gesetzt —
    /// dort wurden fast alle verworfen und die Karte trug nur ~13 Büsche.
    /// </summary>
    public int BerriesMin { get; set; } = 9;
    public int BerriesMax { get; set; } = 16;

    // --- Schafe --------------------------------------------------------
    /// <summary>Anzahl der Schafherden auf der Karte (Min/Max, inclusive).</summary>
    public int SheepHerdsMin { get; set; } = 5;
    public int SheepHerdsMax { get; set; } = 9;
    /// <summary>
    /// Schafe je Herde (Min/Max, inclusive) — seit 2026-10-09 deutlich kleiner
    /// (vorher 6–14): die Karte war übersät von Schafen.
    /// </summary>
    public int SheepPerHerdMin { get; set; } = 6;
    public int SheepPerHerdMax { get; set; } = 8;
    /// <summary>Nahrung, die ein einzelnes Schaf trägt (Äquivalent zu ~100).</summary>
    public int SheepFood { get; set; } = 100;

    // --- Schaf-Wanderung ----------------------------------------------
    /// <summary>Sekunden bis ein unreserviertes Schaf die Kachel wechselt (Min/Max).</summary>
    public float SheepWanderSecondsMin { get; set; } = 1.5f;
    public float SheepWanderSecondsMax { get; set; } = 4.0f;
    /// <summary>
    /// Kacheln, in denen ein Schaf maximal wandern darf. 1 = nur die acht
    /// direkt benachbarten Kacheln - ein Sprung über den Hügel wirkt wie
    /// Teleportieren.
    /// </summary>
    public int SheepWanderRadius { get; set; } = 1;

    // --- Wild (Rehe) ----------------------------------------------------
    /// <summary>
    /// Anzahl der Reherden auf der Karte (Min/Max, inclusive). Die ersten beiden
    /// stehen je eine in Reichweite eines Stadtzentrums, siehe DeerStartDistanceMin.
    /// </summary>
    public int DeerHerdsMin { get; set; } = 5;
    public int DeerHerdsMax { get; set; } = 8;
    /// <summary>Rehe je Herde (Min/Max, inclusive).</summary>
    /// <remarks>
    /// Seit 2026-10-09 an die kleineren Schafherden angepasst: die Dichte bleibt
    /// ~70 % der Schaf-Dichte (schafseitig wurde die Herdengröße verkleinert).
    /// </remarks>
    public int DeerPerHerdMin { get; set; } = 3;
    public int DeerPerHerdMax { get; set; } = 5;
    /// <summary>
    /// Abstand der Startherde jedes Spielers zu seinem Stadtzentrum (Kacheln,
    /// waagerecht plus senkrecht) - in Reichweite, wie die Startjagd in AoE.
    /// </summary>
    public int DeerStartDistanceMin { get; set; } = 12;
    public int DeerStartDistanceMax { get; set; } = 20;
    /// <summary>Nahrung, die ein einzelnes Reh trägt — wertvoller als ein Schaf.</summary>
    public int DeerFood { get; set; } = 150;
    /// <summary>Sekunden bis ein unreserviertes Reh die Kachel wechselt (Min/Max).</summary>
    /// <remarks>Rehe sind rastloser als Schafe — kürzerer Takt, häufigere Sprünge.</remarks>
    public float DeerWanderSecondsMin { get; set; } = 1.0f;
    public float DeerWanderSecondsMax { get; set; } = 2.5f;
    /// <summary>Kacheln, in denen ein Reh maximal wandern darf (Rehe: 2 Sprünge weit).</summary>
    public int DeerWanderRadius { get; set; } = 1;

    // --- Kaninchen und Wildschweine --------------------------------------
    /// <summary>Kaninchengruppen auf der Karte und Kaninchen je Gruppe (Min/Max, inclusive).</summary>
    public int RabbitGroupsMin { get; set; } = 4;
    public int RabbitGroupsMax { get; set; } = 6;
    public int RabbitsPerGroupMin { get; set; } = 3;
    public int RabbitsPerGroupMax { get; set; } = 6;
    /// <summary>Nahrung je Kaninchen — wenig, dafür viele und flink.</summary>
    public int RabbitFood { get; set; } = 50;
    /// <summary>Sekunden bis ein Kaninchen weiterhoppelt (Min/Max).</summary>
    public float RabbitWanderSecondsMin { get; set; } = 0.6f;
    public float RabbitWanderSecondsMax { get; set; } = 1.8f;
    public int RabbitWanderRadius { get; set; } = 1;
    /// <summary>Wildschwein-Rotten auf der Karte und Tiere je Rotte (Min/Max, inclusive).</summary>
    public int BoarGroupsMin { get; set; } = 3;
    public int BoarGroupsMax { get; set; } = 5;
    public int BoarsPerGroupMin { get; set; } = 1;
    public int BoarsPerGroupMax { get; set; } = 3;
    /// <summary>Nahrung je Wildschwein — das ergiebigste Wild.</summary>
    public int BoarFood { get; set; } = 300;
    /// <summary>Sekunden bis ein Wildschwein weiterzieht (Min/Max) — gemächlich.</summary>
    public float BoarWanderSecondsMin { get; set; } = 2.0f;
    public float BoarWanderSecondsMax { get; set; } = 5.0f;
    public int BoarWanderRadius { get; set; } = 1;
    /// <summary>Lebenspunkte, Schaden je Biss und Sekunden zwischen zwei Bissen des Wildschweins (F11).</summary>
    // 30 statt 60 (Nutzer 2026-12-17: „die Wildschweine sind übrigens zu stark. Hier sollten sie nur
    // halb so resistent gegen angriffe sein“) - ein Dorfbewohner erlegt es mit 10 statt 20 Schlägen
    public int BoarHealth { get; set; } = 30;
    public int BoarDamage { get; set; } = 5;
    public float BoarReloadSeconds { get; set; } = 2.0f;
    /// <summary>
    /// Kacheln, in denen das Wildschwein seinen letzten Angreifer verfolgt, und Sekunden,
    /// die es ihm nach jedem Treffer nachläuft (F11) - deshalb lässt es sich vors
    /// Stadtzentrum locken. Anders als Bär und Wolf hält es dabei keinen Abstand zu Gebäuden.
    /// </summary>
    public int BoarChaseRadiusTiles { get; set; } = 8;
    public float BoarProvokedSeconds { get; set; } = 6f;

    // --- Jagd: Reh flieht, Fleisch verdirbt (F11) -------------------------
    /// <summary>Volle Lebenspunkte eines Rehs - es will erlegt sein, bevor es Nahrung gibt.</summary>
    public int DeerHealth { get; set; } = 40;
    /// <summary>
    /// Kacheln (Chebyshev), in denen ein unverletztes Reh vor lebenden Einheiten flieht
    /// (F11). Fliehend tritt es alle DeerFleeStepSeconds einen Schritt - etwas langsamer
    /// als ein Dorfbewohner (1,13 Kacheln je Sekunde), damit ein Jäger es einholt.
    /// Verletzt (Health unter DeerHealth) steht es und lässt sich erlegen.
    /// </summary>
    public int DeerFleeRadiusTiles { get; set; } = 6;
    public float DeerFleeStepSeconds { get; set; } = 1.1f;

    // --- Leoparden (LE, nur Ägypten) --------------------------------------
    // Nutzer 2026-12-22: „und stadt wölfe gibt es da leoparden“. Einzelgänger auf Wiese und Sand, so viele
    // wie sonst Wolfsrudel; Lebenspunkte, Biss und Wandertakt wie der Wolf (WolfHealth, WolfDamage, ...).
    /// <summary>Leoparden auf der Karte (Min/Max, inclusive).</summary>
    public int LeopardsMin { get; set; } = 0;
    public int LeopardsMax { get; set; } = 0;

    // --- Rinder (RI, nur Ägypten) -----------------------------------------
    // Nutzer 2026-12-22: „Zudem gibt es keine Wildschweine in Egypten“, „nein machen wir lieber Rinder
    // und ja die laufen weg wie rehe dann“. So viele Gruppen und so viel Nahrung wie die Wildschweine,
    // Lebenspunkte, Flucht und Wandertakt wie das Reh. Ohne ForStyle(Egypten) gibt es keine.
    /// <summary>Rindergruppen auf der Karte und Rinder je Gruppe (Min/Max, inclusive).</summary>
    public int CattleGroupsMin { get; set; } = 0;
    public int CattleGroupsMax { get; set; } = 0;
    public int CattlePerGroupMin { get; set; } = 1;
    public int CattlePerGroupMax { get; set; } = 3;
    /// <summary>Nahrung und Lebenspunkte je Rind.</summary>
    public int CattleFood { get; set; } = 300;
    public int CattleHealth { get; set; } = 40;

    /// <summary>
    /// Nahrung, die ein erlegtes Stück Wild (Reh, Wildschwein, Bär) je Sekunde verliert
    /// (F11: Fleisch verdirbt) - die Sammelmannschaft muss groß genug sein.
    /// </summary>
    public float MeatSpoilPerSecond { get; set; } = 0.4f;

    // --- Raubtiere: Bären und Wölfe (RT) --------------------------------
    /// <summary>Bären auf der Karte - Einzelgänger - und Bären je Gruppe (Min/Max, inclusive).</summary>
    public int BearGroupsMin { get; set; } = 2;
    public int BearGroupsMax { get; set; } = 3;
    public int BearsPerGroupMin { get; set; } = 1;
    public int BearsPerGroupMax { get; set; } = 1;
    /// <summary>Wolfsrudel auf der Karte und Wölfe je Rudel (Min/Max, inclusive).</summary>
    public int WolfPacksMin { get; set; } = 2;
    public int WolfPacksMax { get; set; } = 3;
    public int WolvesPerPackMin { get; set; } = 2;
    public int WolvesPerPackMax { get; set; } = 3;
    /// <summary>Nahrung eines erlegten Bären. Ein erlegter Wolf gibt keine Nahrung, er verschwindet.</summary>
    public int BearFood { get; set; } = 400;
    /// <summary>Lebenspunkte, Schaden je Schlag und Sekunden zwischen zwei Schlägen des Bären.</summary>
    public int BearHealth { get; set; } = 80;
    public int BearDamage { get; set; } = 6;
    public float BearReloadSeconds { get; set; } = 2.0f;
    /// <summary>Lebenspunkte, Schaden je Biss und Sekunden zwischen zwei Bissen des Wolfs.</summary>
    public int WolfHealth { get; set; } = 20;
    public int WolfDamage { get; set; } = 3;
    public float WolfReloadSeconds { get; set; } = 1.5f;
    /// <summary>Sekunden bis ein Raubtier weiterzieht (Min/Max) - seltener als die Wildschweine.</summary>
    public float BearWanderSecondsMin { get; set; } = 6.0f;
    public float BearWanderSecondsMax { get; set; } = 12.0f;
    public float WolfWanderSecondsMin { get; set; } = 4.0f;
    public float WolfWanderSecondsMax { get; set; } = 9.0f;

    // --- Wüstentiere auf Ägypten: Krokodile und Schlangen (WT) -----------
    // Nutzer 2026-12-21: „auf der Egypten Karte machen bären und wölfe keinen sinn. Hier müssten
    // wir Tiere wie Krokodile verwenden und Schlangen verwenden". Das Krokodil lebt am Oasenufer
    // und ist stark wie der Bär, die Schlange liegt im Sand und beißt schwach wie der Wolf. Ohne
    // ForStyle(Egypten) gibt es keine (Gruppen 0).
    /// <summary>Krokodile auf der Karte - Einzelgänger am Oasenufer - und Krokodile je Gruppe (Min/Max, inclusive).</summary>
    public int CrocodileGroupsMin { get; set; } = 0;
    public int CrocodileGroupsMax { get; set; } = 0;
    public int CrocodilesPerGroupMin { get; set; } = 1;
    public int CrocodilesPerGroupMax { get; set; } = 1;
    /// <summary>Schlangengruppen auf der Karte und Schlangen je Gruppe: allein oder zu zweit (Min/Max, inclusive).</summary>
    public int SnakeGroupsMin { get; set; } = 0;
    public int SnakeGroupsMax { get; set; } = 0;
    public int SnakesPerGroupMin { get; set; } = 1;
    public int SnakesPerGroupMax { get; set; } = 2;
    /// <summary>Nahrung eines erlegten Krokodils, wie beim Bären. Eine erlegte Schlange verschwindet.</summary>
    public int CrocodileFood { get; set; } = 400;
    /// <summary>Lebenspunkte, Schaden je Biss und Sekunden zwischen zwei Bissen des Krokodils (wie der Bär).</summary>
    public int CrocodileHealth { get; set; } = 80;
    public int CrocodileDamage { get; set; } = 6;
    public float CrocodileReloadSeconds { get; set; } = 2.0f;
    /// <summary>Lebenspunkte, Schaden je Biss und Sekunden zwischen zwei Bissen der Schlange (wie der Wolf).</summary>
    public int SnakeHealth { get; set; } = 20;
    public int SnakeDamage { get; set; } = 3;
    public float SnakeReloadSeconds { get; set; } = 1.5f;
    /// <summary>Sekunden bis Krokodil und Schlange weiterziehen (Min/Max) - wie Bär und Wolf.</summary>
    public float CrocodileWanderSecondsMin { get; set; } = 6.0f;
    public float CrocodileWanderSecondsMax { get; set; } = 12.0f;
    public float SnakeWanderSecondsMin { get; set; } = 4.0f;
    public float SnakeWanderSecondsMax { get; set; } = 9.0f;
    /// <summary>So weit (Kacheln, Chebyshev) entfernt sich ein Krokodil höchstens vom Wasser - beim Aufstellen und beim Wandern.</summary>
    public int CrocodileWaterTiles { get; set; } = 3;
    /// <summary>
    /// Kacheln, die ein Raubtier mindestens von jedem Gebäude entfernt bleibt: Chebyshev-Abstand
    /// seiner Kachel zur nächsten Kachel eines Gebäudes (auch Baustellen, beide Spieler).
    /// Wunsch des Nutzers: „mindestens 4-5 Kacheln".
    /// </summary>
    public int PredatorBuildingDistance { get; set; } = 5;
    /// <summary>
    /// Abstand der Raubtiere zu beiden Startplätzen beim Aufstellen, gemessen wie
    /// TooCloseToStart: die Mitte einer Gruppe waagerecht plus senkrecht mindestens das Doppelte
    /// von der Ecke des Stadtzentrums - weiter als die Start-Rehe (12 bis 20), damit die erste
    /// Jagd nicht im Rudel endet.
    /// </summary>
    public int PredatorStartDistance { get; set; } = 12;
    /// <summary>
    /// Wie nah eine Einheit einem Raubtier kommen darf, bevor es zuschlägt: Kacheln, euklidisch
    /// von der Mitte seiner Kachel bis zur Position der Einheit. Wer weiter weg ist, bleibt
    /// unbehelligt - Raubtiere verfolgen niemanden.
    /// </summary>
    public float PredatorReachTiles { get; set; } = 1.25f;

    /// <summary>Die reichere Standardausstattung.</summary>
    public static MapSettings Default => new();

    /// <summary>
    /// Die Ausstattung für eine Karte der Größe size: Wälder, Steinbrüche,
    /// Goldadern, Seen, Herden und Gruppen wachsen mit der Fläche relativ zur
    /// <see cref="MapSizes.BaseSide"/>-Referenz (64 Kacheln), damit jede
    /// Größenstufe genau den Inhalt behält, den sie hatte — Standard ist die alte
    /// Groß-Karte, Kontinent die alte Maximal-Karte, World deren doppelte Fläche.
    /// Radien, Tiere je Herde und die Startausstattung bleiben, wie sie sind.
    /// </summary>
    public static MapSettings ForSize(MapSize size)
    {
        int side = MapSizes.Side(size), standard = MapSizes.BaseSide;
        float flaeche = side * side / (float)(standard * standard);
        int Mehr(int n) => Math.Max(1, (int)Math.Round(n * flaeche));
        var s = new MapSettings();
        s.WoodClustersMin = Mehr(s.WoodClustersMin);
        s.WoodClustersMax = Mehr(s.WoodClustersMax);
        s.StoneClustersMin = Mehr(s.StoneClustersMin);
        s.StoneClustersMax = Mehr(s.StoneClustersMax);
        s.GoldClustersMin = Mehr(s.GoldClustersMin);
        s.GoldClustersMax = Mehr(s.GoldClustersMax);
        s.LakesMin = Mehr(s.LakesMin);
        s.LakesMax = Mehr(s.LakesMax);
        s.SheepHerdsMin = Mehr(s.SheepHerdsMin);
        s.SheepHerdsMax = Mehr(s.SheepHerdsMax);
        s.DeerHerdsMin = Mehr(s.DeerHerdsMin);
        s.DeerHerdsMax = Mehr(s.DeerHerdsMax);
        s.RabbitGroupsMin = Mehr(s.RabbitGroupsMin);
        s.RabbitGroupsMax = Mehr(s.RabbitGroupsMax);
        s.BoarGroupsMin = Mehr(s.BoarGroupsMin);
        s.BoarGroupsMax = Mehr(s.BoarGroupsMax);
        s.BearGroupsMin = Mehr(s.BearGroupsMin);
        s.BearGroupsMax = Mehr(s.BearGroupsMax);
        s.WolfPacksMin = Mehr(s.WolfPacksMin);
        s.WolfPacksMax = Mehr(s.WolfPacksMax);
        return s;
    }

    /// <summary>
    /// Die Ausstattung einer Karte der Größe <paramref name="size"/> im Stil
    /// <paramref name="style"/>. Europa bleibt <see cref="ForSize"/> unverändert.
    /// Ägypten: wenige Seen ohne Fische (Oasen), die Palmen stehen am Ufer, rund um
    /// das Wasser mehr Wiese als sonst (Nutzer 2026-11-07: „auf der Egypt Karte sollte
    /// in der nähe von Palmen auch meist etwas Wasser sein“, „und um das wasser etwas
    /// mehr grün drum herum“), deutlich weniger Wald (die Palmen), dafür 50 % mehr
    /// Schafherden (die Wiese wird knapp). Wiking: keine Seen
    /// (die Karte ist selbst Wasser), mehr Fische an der Küste, kleinere Wälder,
    /// dazu die zusätzlichen Inseln (Anzahl und Radien wachsen mit der Fläche).
    /// </summary>
    /// <summary>Inseln auf der Wiking-Karte insgesamt, Startinseln eingeschlossen: mindestens so viele.</summary>
    public const int WIKING_ISLANDS_MIN = 4;

    /// <summary>Höchstens so viele Inseln insgesamt auf Standard und Kontinent.</summary>
    public const int WIKING_ISLANDS_MAX = 10;

    /// <summary>Höchstens so viele Inseln insgesamt auf der größten Karte (World).</summary>
    public const int WIKING_ISLANDS_MAX_WORLD = 12;

    /// <summary>Seeradius auf der Ägypten-Karte (Nutzer 2026-12-23: „die Oasen bitte doppelt so gross machen“;
    /// 2026-12-25: „etwa 80% grösser“ - die Fläche, der Radius also mal Wurzel 1,8).</summary>
    public const float EGYPT_LAKE_SCALE = 2.7f;

    public static MapSettings ForStyle(MapStyle style, MapSize size)
    {
        var s = ForSize(size);
        switch (style)
        {
            case MapStyle.Europa:
                s.LakeScale = EUROPA_LAKE_SCALE;
                break;
            case MapStyle.Egypten:
                s.WoodClustersMin = Math.Max(2, s.WoodClustersMin / 3);
                s.WoodClustersMax = Math.Max(3, s.WoodClustersMax / 3);
                s.WoodRadiusMin = 2;
                s.WoodRadiusMax = 3;
                // Oasen (Nutzer 2026-11-07): die Wüste trägt ein paar Seen, an deren
                // Ufer die Palmen stehen; rund um das Wasser wächst mehr Wiese
                // (TileMap.AddGreenBanks). Fische fehlen weiter (Fang im Sand wäre
                // seltsam).
                s.LakesMin = Math.Max(1, s.LakesMin / 2);
                s.LakesMax = Math.Max(2, s.LakesMax / 2);
                s.LakeScale = EGYPT_LAKE_SCALE;
                s.FishChance = 0f;
                s.SheepHerdsMin = Math.Max(1, (int)Math.Ceiling(s.SheepHerdsMin * 1.5f));
                s.SheepHerdsMax = Math.Max(1, (int)Math.Ceiling(s.SheepHerdsMax * 1.5f));
                // Wüstentiere (WT, Nutzer 2026-12-21: „auf der Egypten Karte machen bären und wölfe
                // keinen sinn"): Krokodile statt Bären - so viele Gruppen wie sonst Bären, am Oasenufer -
                // und Schlangen statt Wolfsrudeln: allein oder zu zweit, dafür anderthalbmal so viele
                // Gruppen, damit etwa so viele Bisse drohen wie von den Wölfen.
                s.CrocodileGroupsMin = s.BearGroupsMin;
                s.CrocodileGroupsMax = s.BearGroupsMax;
                s.SnakeGroupsMin = (int)MathF.Ceiling(s.WolfPacksMin * 1.5f);
                s.SnakeGroupsMax = (int)MathF.Ceiling(s.WolfPacksMax * 1.5f);
                s.BearGroupsMin = 0;
                s.BearGroupsMax = 0;
                // Leoparden statt Wölfe (LE, Nutzer 2026-12-22): je Rudel ein Einzelgänger
                s.LeopardsMin = s.WolfPacksMin;
                s.LeopardsMax = s.WolfPacksMax;
                s.WolfPacksMin = 0;
                s.WolfPacksMax = 0;
                // Rinder statt Wildschweine (RI, Nutzer 2026-12-22)
                s.CattleGroupsMin = s.BoarGroupsMin;
                s.CattleGroupsMax = s.BoarGroupsMax;
                s.BoarGroupsMin = 0;
                s.BoarGroupsMax = 0;
                break;
            case MapStyle.Wiking:
                // Keine Bären auf den Inseln (Nutzer 2026-12-21: „auch auf der Wikinger Karte kann man
                // Bären weglassen"); die Wolfsrudel bleiben.
                s.BearGroupsMin = 0;
                s.BearGroupsMax = 0;
                s.LakesMin = 0;
                s.LakesMax = 0;
                s.FishChance = 0.35f;
                s.WoodRadiusMin = 2;
                s.WoodRadiusMax = 3;
                // Inseln insgesamt (Nutzer 2026-11-07): „die Anzahl inseln würde ich so
                // zwischen 4-12 halten“, „12 nur bei der grössten Karte“, „10 bei den anderen
                // beiden“ - mit den beiden Startinseln also 2 bis 8 zusätzliche, auf World bis 10.
                // Die Radien wachsen mit der Wurzel der Seitenlänge - sonst wächse die
                // Landfläche mit der Karte schneller als das Wasser, und Wiking wäre Land
                float f = Math.Clamp(MapSizes.Side(size) / (float)MapSizes.BaseSide, 0.5f, 2.5f);
                s.IslandsMin = WIKING_ISLANDS_MIN - 2;
                s.IslandsMax = (size == MapSize.World ? WIKING_ISLANDS_MAX_WORLD : WIKING_ISLANDS_MAX) - 2;
                s.IslandRadiusMin = Math.Max(3, (int)Math.Round(6 * MathF.Sqrt(f)));
                s.IslandRadiusMax = Math.Max(4, (int)Math.Round(9 * MathF.Sqrt(f)));
                break;
        }
        return s;
    }
}

/// <summary>
/// Die Kartengrößen, die das Hauptmenü anbietet (Umbau 2026-10-23: die frühere
/// Standard 64 ist entfernt). Standard (90) ist die frühere Groß-Karte,
/// Kontinent (128) die frühere Maximal-Karte, World (181) die größte —
/// doppelte Fläche einer Kontinent-Karte. <c>Test</c> ist die halbe 64er
/// Referenz — für schnelle KI-vs-KI-Tests (tools/ai-pruefung), nicht im Menü.
/// </summary>
public enum MapSize { Standard, Continent, World, Test }

/// <summary>Seitenlänge und Name der Kartengrößen.</summary>
public static class MapSizes
{
    /// <summary>
    /// Dichte-Referenz (festgeschrieben 2026-10-23): die frühere Standardkarte
    /// (64 Kacheln). So behält jede Größenstufe genau den Inhalt, den sie hatte —
    /// Standard (90) ist die frühere Groß-Karte, Kontinent (128) die frühere
    /// Maximal-Karte, World (181) die doppelte Fläche einer Kontinent-Karte.
    /// </summary>
    public static readonly int BaseSide = 64;

    /// <summary>
    /// Seitenlänge der quadratischen Referenzkarte: Standard 90 (doppelte Fläche
    /// der 64er Referenz), Kontinent 128 (vierfache), World 181 (acht-fache),
    /// Test 32 (ein Viertel der Referenzfläche, für kurze Testläufe).
    /// </summary>
    public static int Side(MapSize size) => size switch
    {
        MapSize.Continent => 128,
        MapSize.World => 181,
        MapSize.Test => 32,
        _ => 90,
    };

    /// <summary>
    /// Seitenlänge bei willkürlicher Referenzseite (z. B. <see cref="BaseSide"/>) —
    /// dieselbe Rechnung wie <see cref="Dimensions(MapSize, float)"/>.
    /// </summary>
    public static (int Width, int Height) Dimensions(int seite, float aspect)
    {
        float area = seite;
        area *= seite;
        if (aspect <= 0f)
            aspect = 1f;
        int w = Math.Max(1, (int)Math.Round(Math.Sqrt(area * aspect)));
        int h = Math.Max(1, (int)Math.Round(area / w));
        return (w, h);
    }

    /// <summary>
    /// Kartenabmessungen (Kacheln, Breite × Höhe) in einem gegebenen Seitenverhältnis
    /// <paramref name="aspect"/> (Breite/Höhe, z. B. das Bildschirmformat 16/9):
    /// Standard 90, Kontinent 128, World 181 Kacheln je Seite.
    ///
    /// Die Fläche bleibt exakt Side(size)² Kacheln, nur das Seitenverhältnis
    /// passt sich dem Bild an. So bleibt die Rohstoffdichte je Stufe identisch
    /// (MapSettings.ForSize rechnet über die Fläche), während die Karte wie der
    /// Bildschirm breit statt quadratisch ist.
    /// </summary>
    public static (int Width, int Height) Dimensions(MapSize size, float aspect)
        => Dimensions(Side(size), aspect);

    /// <summary>So viele Spieler passen auf die Karte: ab 5 Spielern mindestens „Kontinent“.</summary>
    public static int MaxPlayers(MapSize size) => size is MapSize.Continent or MapSize.World ? Player.MAX_PLAYERS : 4;

    /// <summary>Die Karte für so viele Spieler: die gewählte, oder „Kontinent“, wenn sie dort nicht passen.</summary>
    public static MapSize ForPlayers(MapSize chosen, int players) => players <= MaxPlayers(chosen) ? chosen : MapSize.Continent;

    /// <summary>Name der Größe im Hauptmenü.</summary>
    public static string Name(MapSize size) => size switch
    {
        MapSize.Continent => "Kontinent",
        MapSize.World => "World",
        _ => "Standard",
    };
}
