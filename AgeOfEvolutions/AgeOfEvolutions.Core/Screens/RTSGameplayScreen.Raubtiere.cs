using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using CorePosition = AoE.Core.Entities.Position;
using CoreVillager = AoE.Core.Entities.Villager;
using GatherJob = AoE.Core.Economy.GatherJob;

namespace AgeOfEvolutions.Core.Screens;

// Raubtiere (RT, Nutzer 2026-10-23): Bären und Wölfe schlagen zu, wenn ihnen eine Einheit zu
// nahe kommt, verfolgen aber niemanden (TileMap.UpdatePredators). Hier antwortet der
// Spielbildschirm darauf: Ton, Angriffswarnung, Gegenwehr der Soldaten, Angriffsbefehl auf ein
// Raubtier per Klick, Jagd bis zum Erlegen - ein erlegter Bär wird danach gleich zerlegt, wenn
// Dorfbewohner ihn erlegt haben. Dazu die Bilder: Stand-, Lauf- und Angriffsbilder, das Fleisch
// des Bären, der Lebensbalken und der umfallende Wolf.
public partial class RTSGameplayScreen
{
    // --- RT2 Kampf --------------------------------------------------------------------

    /// <summary>
    /// Anhalt-Abstand im Nahkampf gegen ein Raubtier, in Kacheln von der Mitte seiner Kachel: ein
    /// Bär ist breiter als eine Figur. Fernkämpfer halten ihre Bogenvorlage (Stats.Range).
    /// </summary>
    private const float PREY_MELEE_STOP_TILES = 0.75f;

    /// <summary>Mitte der Kachel (x, y) in Weltpixeln - dort steht das Raubtier.</summary>
    private Vector2 PreyCenter(int x, int y) => tileMap.GridToWorld(new Vector2(x, y));

    /// <summary>Anhalt-Entfernung gegen ein Raubtier in Weltpixeln.</summary>
    private float PreyStopDistance(Unit unit)
        => (unit.AttackRange > 0 ? unit.AttackRange : PREY_MELEE_STOP_TILES) * tileMap.TileSize;

    /// <summary>
    /// Steht die Einheit nah genug am Raubtier, um zuzuschlagen bzw. zu schießen? Wie
    /// InAttackRange: Anhalt plus Abstand im Verband plus 0,25 px Gleitkomma-Rand.
    /// </summary>
    private bool InPreyRange(Unit unit, Vector2 center)
        => Vector2.Distance(unit.Position, center)
           <= PreyStopDistance(unit) + _combatSpacingTiles * tileMap.TileSize + 0.25f;

    /// <summary>
    /// Wo das Raubtier, das unit angreift, gerade lebt - oder null.
    /// VERTRAG: unit.PreyTarget null → null; tileMap.LocatePredator(unit.PreyTarget) null → null;
    /// tileMap.IsLivePredator(p.X, p.Y) false → null; sonst p.
    /// </summary>
    internal (int X, int Y)? LivePrey(Unit unit)
    {
        if (unit.PreyTarget is null)
            return null;
        if (tileMap.LocatePredator(unit.PreyTarget) is not { } p)
            return null;
        // F11: auch Reh und Wildschwein sind Beute, solange sie leben.
        if (!tileMap.IsLiveHuntable(p.X, p.Y))
            return null;
        return p;
    }

    /// <summary>
    /// Der Punkt, an dem unit gegen das Raubtier antritt.
    /// VERTRAG: dir = unit.Position - center; ist dir.Length() kleiner 0.5f, dir = new Vector2(1, 0);
    /// dir.Normalize(); p = center + dir * PreyStopDistance(unit); Rückgabe p mit X auf 0 bis
    /// tileMap.Width * tileMap.TileSize und Y auf 0 bis tileMap.Height * tileMap.TileSize geklemmt.
    /// </summary>
    private Vector2 PreyStandPoint(Unit unit, Vector2 center)
    {
        // Richtung von der Einheit weg vom Tier; bei exakt gleicher Position eine Fallback-Richtung.
        Vector2 dir = unit.Position - center;
        if (dir.Length() < 0.5f)
            dir = new Vector2(1, 0);
        dir.Normalize();
        Vector2 p = center + dir * PreyStopDistance(unit);
        // Auf die Kartenfläche klemmen.
        p.X = Math.Clamp(p.X, 0f, tileMap.Width * tileMap.TileSize);
        p.Y = Math.Clamp(p.Y, 0f, tileMap.Height * tileMap.TileSize);
        return p;
    }

    /// <summary>
    /// Raubtiere takten und ihre Schläge beantworten. UpdateUnits ruft es jedes Bild direkt
    /// nach AutoRespond auf.
    /// VERTRAG: strikes = tileMap.UpdatePredators(dt, units). Für jeden Schlag s mit Damage
    /// größer 0: EmitSound("treffer", s.Victim.Position); RegisterDamageTaken(s.Victim.OwnerId, s.Victim.Position).
    /// Der Schaden selbst ist im Kern schon auf die Zuleitung begrenzt (Zivilistenschaden:
    /// Wolf und Wildschwein beißen einen Dorfbewohner gedämpft, mindestens 1), daher ist jeder
    /// hier sichtbare Schlag hörbar und meldet Beschuss. Gegenwehr nur für Soldaten:
    /// ist s.Killed false, s.Victim.AttackPower größer 0, s.Victim.Category weder
    /// UnitCategory.Worker noch UnitCategory.Civilian und sind UnitTarget, AttackTarget und
    /// PreyTarget des Opfers alle null, dann AttackAnimal(new List&lt;Unit&gt; { s.Victim }, s.X, s.Y).
    /// Dorfbewohner wehren sich nicht von selbst - sie fliehen (Nutzer 2026-11-13: „Raubtiere
    /// können übrigens auch Flucht auslösen“): ist s.Killed false, s.Victim.Core ein
    /// AoE.Core.Entities.Villager, sind UnitTarget, AttackTarget und PreyTarget des Opfers alle
    /// null, läuft das Opfer gerade nicht (State weder UnitState.Moving noch UnitState.Returning -
    /// wer vorbeiläuft, läuft weiter: Bär und Wolf verfolgen niemanden, und ein Laufbefehl bleibt)
    /// und steht auf tileMap.GetTile(s.X, s.Y) ein Tier (Animal nicht null), das das Opfer
    /// nicht selbst gereizt hat (Animal.ProvokedBy ist nicht s.Victim - wer ein Wildschwein lockt,
    /// läuft weiter), dann StartFleeAnimal(s.Victim, Animal, tileMap.GridToWorld(new Vector2(s.X,
    /// s.Y))). Wer das Tier jagt (PreyTarget), kämpft weiter.
    /// </summary>
    internal void UpdatePredators(float dt)
    {
        List<PredatorStrike> strikes = tileMap.UpdatePredators(dt, units);
        foreach (PredatorStrike s in strikes)
        {
            // Jeder Schlag trägt (gedämpften) Schaden ab - Trefferklang und Beschussmeldung.
            if (s.Damage > 0)
            {
                EmitSound("treffer", s.Victim.Position);
                RegisterDamageTaken(s.Victim.OwnerId, s.Victim.Position, byAnimal: true);
            }
            // Gegenwehr nur für Soldaten: Dorfbewohner wehren sich nicht von selbst.
            if (!s.Killed
                && s.Victim.AttackPower > 0
                && s.Victim.Category is not (UnitCategory.Worker or UnitCategory.Civilian)
                && s.Victim.UnitTarget is null
                && s.Victim.AttackTarget is null
                && s.Victim.PreyTarget is null)
            {
                AttackAnimal(new List<Unit> { s.Victim }, s.X, s.Y);
            }
            else if (!s.Killed
                && s.Victim.Core is AoE.Core.Entities.Villager
                && s.Victim.UnitTarget is null
                && s.Victim.AttackTarget is null
                && s.Victim.PreyTarget is null
                && s.Victim.State is not (UnitState.Moving or UnitState.Returning)
                && tileMap.GetTile(s.X, s.Y)?.Animal is { } tier
                && !ReferenceEquals(tier.ProvokedBy, s.Victim))
            {
                // Dorfbewohner fliehen vor dem Biss - außer Jäger und wer die Sau selbst gereizt hat
                StartFleeAnimal(s.Victim, tier, tileMap.GridToWorld(new Vector2(s.X, s.Y)));
            }
        }
    }

    /// <summary>
    /// Das lebende Tier unter einem Klick auf die Kachel gridPos, das ownerId gerade sieht -
    /// oder null: Raubtier (Bär, Wolf) oder seit F11 Jagdwild (Reh, Wildschwein). Ein Tier
    /// steht im unteren Teil seiner Kachel und ragt nach oben und zur Seite hinaus, deshalb
    /// zählen auch die Kachel darunter und die Nachbarn.
    /// VERTRAG: gx = (int)gridPos.X, gy = (int)gridPos.Y; der Reihe nach (gx, gy), (gx, gy + 1),
    /// (gx - 1, gy), (gx + 1, gy), (gx - 1, gy + 1), (gx + 1, gy + 1): die erste Kachel (x, y) mit
    /// tileMap.IsLiveHuntable(x, y) und tileMap.IsTileVisible(x, y, ownerId) → (x, y). Sonst null.
    /// </summary>
    internal (int X, int Y)? PredatorAt(Vector2 gridPos, int ownerId)
    {
        int gx = (int)gridPos.X;
        int gy = (int)gridPos.Y;
        // Das Tier ragt nach oben und zur Seite hinaus: Kachel darunter und Nachbarn zählen mit.
        (int x, int y)[] candidates = new[]
        {
            (gx, gy), (gx, gy + 1), (gx - 1, gy), (gx + 1, gy), (gx - 1, gy + 1), (gx + 1, gy + 1)
        };
        foreach ((int x, int y) in candidates)
        {
            if (tileMap.IsLiveHuntable(x, y) && tileMap.IsTileVisible(x, y, ownerId))
                return (x, y);
        }
        return null;
    }

    /// <summary>
    /// Schickt Einheiten gegen das Raubtier auf (x, y) - per Klick oder als Gegenwehr.
    /// VERTRAG: ist tileMap.IsLivePredator(x, y) false, nichts tun. tier = tileMap.GetTile(x, y).Animal,
    /// center = PreyCenter(x, y). Für jede Einheit a aus attackers mit a.AttackPower größer 0:
    /// a.Job = null, a.BuildSite = null, a.AttackTarget = null, a.UnitTarget = null,
    /// a.PreyTarget = tier, a.AttackTimer = 0f; stand = PreyStandPoint(a, center);
    /// a.TargetPosition = stand; a.Path = tileMap.FindPath(a.Position, stand). Ist a.Path.Count
    /// größer 0: a.State = UnitState.Moving. Sonst, wenn InPreyRange(a, center): a.State =
    /// UnitState.Attacking. Sonst a.PreyTarget = null und a.State = UnitState.Idle.
    /// </summary>
    internal void AttackAnimal(List<Unit> attackers, int x, int y)
    {
        // F11: nicht nur Raubtiere, auch Reh und Wildschwein wollen erlegt sein.
        if (!tileMap.IsLiveHuntable(x, y))
            return;
        WildAnimal tier = tileMap.GetTile(x, y).Animal;
        Vector2 center = PreyCenter(x, y);
        foreach (Unit a in attackers)
        {
            if (a.AttackPower <= 0)
                continue;
            a.Job = null;
            a.BuildSite = null;
            a.AttackTarget = null;
            a.UnitTarget = null;
            a.PreyTarget = tier;
            a.AttackTimer = 0f;
            _marchFactor.Remove(a);   // B3: ein Befehl macht den Marsch-Tempo-Faktor unbrauchbar
            Vector2 stand = PreyStandPoint(a, center);
            a.TargetPosition = stand;
            a.Path = tileMap.FindPath(a.Position, stand);
            if (a.Path.Count > 0)
            {
                a.State = UnitState.Moving;
            }
            else if (InPreyRange(a, center))
            {
                a.State = UnitState.Attacking;
            }
            else
            {
                a.PreyTarget = null;
                a.State = UnitState.Idle;
            }
        }
    }

    /// <summary>
    /// Eine Einheit im Zustand Attacking kämpft gegen ihr Raubtier (PreyTarget): heranlaufen,
    /// Schlagtakt, Treffer. UpdateUnits ruft es, wenn sie weder ein Gebäude noch eine Einheit
    /// angreift.
    /// VERTRAG:
    /// 1. prey = LivePrey(unit); ist es null: PreyDone(unit), zurück.
    /// 2. center = PreyCenter(prey.X, prey.Y). Ist InPreyRange(unit, center) false: unit.Path =
    ///    tileMap.FindPath(unit.Position, PreyStandPoint(unit, center)); ist unit.Path.Count größer 0,
    ///    unit.State = UnitState.Moving, sonst unit.PreyTarget = null und unit.State =
    ///    UnitState.Idle; zurück.
    /// 3. before = unit.AttackTimer; unit.AttackTimer += dt; MaybeLaunchArrow(unit, before). Ist
    ///    unit.AttackTimer mindestens AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS:
    ///    unit.AttackTimer -= RELOAD_SECONDS; ein Fernkämpfer (unit.AttackType == AttackType.Ranged)
    ///    EmitSound("bogen", unit.Position), sonst EmitSound("treffer", center); animal =
    ///    unit.PreyTarget; kind = tileMap.GetTile(prey.X, prey.Y).Food; liefert
    ///    tileMap.DamageAnimal(prey.X, prey.Y, unit.AttackPower, unit) true, dann
    ///    PredatorKilled(kind, prey.X, prey.Y, animal) und PreyDone(unit).
    /// </summary>
    private void HandleAnimalAttack(Unit unit, float dt)
    {
        // 1. Ist das Raubtier noch da?
        if (LivePrey(unit) is not { } prey)
        {
            PreyDone(unit);
            return;
        }
        Vector2 center = PreyCenter(prey.X, prey.Y);
        // 2. Noch nicht in Reichweite: hinlaufen. Ein fliehendes Reh steht gern an der
        // Kartenecke, wo der haltende Standpunkt außerhalb der Karte fällt - dann zielt
        // der Jäger auf die Kachelmitte, statt die Jagd abzubrechen (F11).
        if (!InPreyRange(unit, center))
        {
            unit.Path = tileMap.FindPath(unit.Position, PreyStandPoint(unit, center));
            if (unit.Path.Count == 0)
                unit.Path = tileMap.FindPath(unit.Position, center);
            if (unit.Path.Count > 0)
                unit.State = UnitState.Moving;
            else
            {
                unit.PreyTarget = null;
                unit.State = UnitState.Idle;
            }
            return;
        }
        // 3. Schlagtakt und Treffer.
        float before = unit.AttackTimer;
        unit.AttackTimer += dt;
        MaybeLaunchArrow(unit, before);
        if (unit.AttackTimer >= AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS)
        {
            unit.AttackTimer -= AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS;
            if (unit.AttackType == AttackType.Ranged)
                EmitSound("bogen", unit.Position);
            else
                EmitSound("treffer", center);
            WildAnimal animal = unit.PreyTarget;
            FoodSource kind = tileMap.GetTile(prey.X, prey.Y).Food;
            // F11: übergibt die angreifende Einheit - ein getroffenes Wildschwein folgt ihr.
            if (tileMap.DamageAnimal(prey.X, prey.Y, unit.AttackPower, unit))
            {
                PredatorKilled(kind, prey.X, prey.Y, animal);
                PreyDone(unit);
            }
        }
    }

    /// <summary>
    /// Die Jagd ist vorbei - das Raubtier ist erlegt oder fort. Ein Dorfbewohner zerlegt einen
    /// erlegten Bären gleich, wie ein Jäger in AoE.
    /// VERTRAG: cell = tileMap.LocatePredator(unit.PreyTarget); dann unit.PreyTarget = null und
    /// unit.Path.Clear(). Ist unit.Core ein CoreVillager, cell nicht null und trägt
    /// tileMap.GetTile(cell.X, cell.Y) Nahrung (ResourceType Resource.Food und ResourceAmount
    /// größer 0): unit.Job = new GatherJob(unit.OwnerId, Resource.Food, new CorePosition(cell.X,
    /// cell.Y)); FollowJob(unit). Sonst unit.State = UnitState.Idle.
    /// </summary>
    private void PreyDone(Unit unit)
    {
        CoreVillager? villager = unit.Core as CoreVillager;
        (int X, int Y)? cell = villager is not null ? tileMap.LocatePredator(unit.PreyTarget) : null;
        unit.PreyTarget = null;
        unit.Path.Clear();
        // Ein Dorfbewohner zerlegt einen erlegten Bären gleich, wie ein Jäger in AoE.
        if (villager is not null
            && cell is { } c
            && tileMap.GetTile(c.X, c.Y).ResourceType == Resource.Food
            && tileMap.GetTile(c.X, c.Y).ResourceAmount > 0)
        {
            unit.Job = new GatherJob(unit.OwnerId, Resource.Food, new CorePosition(c.X, c.Y));
            FollowJob(unit);
            return;
        }
        unit.State = UnitState.Idle;
    }

    /// <summary>
    /// Ein Raubtier ist eben erlegt worden.
    /// VERTRAG: EmitSound("tod", PreyCenter(x, y)); ist kind FoodSource.Wolf, dazu
    /// AddFallen(x, y, animal) - der Wolf sinkt zu Boden, statt einfach zu verschwinden (RT3).
    /// </summary>
    private void PredatorKilled(FoodSource kind, int x, int y, WildAnimal animal)
    {
        EmitSound("tod", PreyCenter(x, y));
        // Der Wolf sinkt zu Boden, statt einfach zu verschwinden (RT3).
        if (!kind.IsBigPredator() && kind.IsPredator())   // WT, LE: Schlange und Leopard sinken wie der Wolf
            Emit(new SimEvent.PredatorFell(kind, x, y, animal));   // der Bildschirm zeigt es
    }

    // --- RT3 Bilder -------------------------------------------------------------------

    // Bären und Wölfe aus tools/bilder (Gruppen tiere, fleisch; Lauf- und Angriffsphasen aus
    // tieranim.py, Gruppe tieranim), nach rechts blickend. Ihre Breite als Anteil an der Kachel wie
    // bei den übrigen Tieren - ein Bär ist breiter als eine Kachel, ein Wolf so breit wie ein Reh
    private static readonly string[] BearAssets = { "Tiere/baer", "Tiere/baer2" };
    private static readonly string[] WolfAssets = { "Tiere/wolf", "Tiere/wolf2" };
    private const float BEAR_WIDTH = 1.3f;
    private const float WOLF_WIDTH = 1.0f;
    // Wüstentiere auf Ägypten (WT): das Krokodil ist lang und flach, die Schlange so breit wie ein Wolf
    private static readonly string[] CrocodileAssets = { "Tiere/krokodil", "Tiere/krokodil2" };
    private static readonly string[] SnakeAssets = { "Tiere/schlange", "Tiere/schlange2" };
    // Leopard (LE): Körperbau, Breite und Schritt wie der Wolf
    private static readonly string[] LeopardAssets = { "Tiere/leopard", "Tiere/leopard2" };
    private Texture2D[] _leopardSprites = Array.Empty<Texture2D>();
    private const float CROCODILE_WIDTH = 1.5f;
    private const float SNAKE_WIDTH = 1.0f;
    // Schrittlänge in Welteinheiten (wie Gait.VILLAGER_STRIDE): so weit kommt das Tier, während eine
    // Pfote am Boden steht - aus der Ausgabe von tieranim.py ("Schritt ... Bildbreiten" mal Bildbreite:
    // Bär 0,165 * 1,3 * 32, Wolf 0,177 bis 0,197 * 32). So rutschen die Pfoten nicht über das Gras
    private const float BEAR_STRIDE = 6.85f;
    private const float WOLF_STRIDE = 6.0f;
    // WT: Krokodil wie der Bär - tieranim.py meldet Schritt 90 px = 0,092 bis 0,094 Bildbreiten, mal
    // CROCODILE_WIDTH 1,5 mal Kachel 32. Schlange: ein Kriechzyklus (8 Bilder, 2 * Stride) schiebt die Welle
    // um eine Wellenlänge zurück - 0,7 Körperlängen (schlangenanim.json "welle") mal SNAKE_WIDTH 1,0 mal 32
    private const float CROCODILE_STRIDE = 4.5f;
    private const float SNAKE_STRIDE = 11.2f;
    // Wildschwein (F11): dasselbe Maß wie beim Bär - tieranim.py meldet Schritt 130 px bei
    // 900 px Figur (0,144 Bildbreiten) mal BOAR_WIDTH 0,85 mal Kachel 32
    private const float BOAR_STRIDE = 3.9f;
    // Rind (RI) und Leopard (LE), ebenso aus tieranim.py: Rind 0,115 mal CATTLE_WIDTH 1,3 mal 32,
    // Leopard 0,136 mal WOLF_WIDTH 1,0 mal 32
    private const float CATTLE_STRIDE = 4.8f;
    private const float LEOPARD_STRIDE = 4.4f;
    private Texture2D[] _bearSprites = Array.Empty<Texture2D>();
    private Texture2D[] _wolfSprites = Array.Empty<Texture2D>();
    private Texture2D _bearMeat;
    private Texture2D[] _crocodileSprites = Array.Empty<Texture2D>();
    private Texture2D[] _snakeSprites = Array.Empty<Texture2D>();
    private Texture2D _crocodileMeat;
    // Angriffsphasen je Standbild (Tiere/<name>_angriff1 bis _angriff8 aus tieranim.py), auf einer
    // größeren Leinwand im Maßstab des Standbilds - Sprung und Aufrichten ragen über es hinaus
    private readonly Dictionary<Texture2D, Texture2D[]> _animalAttack = new();
    private const int PREDATOR_ATTACK_FRAMES = 8;
    // So viele Sekunden vor dem nächsten Schlag holt ein Raubtier aus, wenn ein Opfer in Reichweite steht
    private const float PREDATOR_WINDUP_SECONDS = 0.3f;

    /// <summary>
    /// Lädt die Bilder der Raubtiere; LoadContent ruft es nach den Laufbildern der übrigen Tiere.
    /// Fehlt ein Bild, zeichnet das Spiel das Tier nicht bzw. ohne Lauf- oder Angriffsphasen.
    /// VERTRAG: _bearSprites = BearAssets.Select(LoadOptional).Where(t =&gt; t != null).ToArray(),
    /// _wolfSprites ebenso aus WolfAssets; _bearMeat = LoadOptional("Tiere/fleisch_baer"). Für jedes
    /// asset aus BearAssets und dann WolfAssets mit stand = LoadOptional(asset) nicht null: gibt es
    /// LoadOptional(asset + "_lauf" + i) für alle i von 1 bis Gait.WALK_FRAMES, dann
    /// _animalWalk[stand] = diese Bilder in dieser Reihenfolge; gibt es LoadOptional(asset +
    /// "_angriff" + i) für alle i von 1 bis PREDATOR_ATTACK_FRAMES, dann _animalAttack[stand] = diese.
    /// </summary>
    private void LoadPredatorSprites()
    {
        _bearSprites = BearAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _wolfSprites = WolfAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _bearMeat = LoadOptional("Tiere/fleisch_baer");
        _leopardSprites = LeopardAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        if (_leopardSprites.Length == 0)
            _leopardSprites = _wolfSprites;   // fehlen seine Bilder, das des Wolfs - sonst bisse er unsichtbar
        _crocodileSprites = CrocodileAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _snakeSprites = SnakeAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _crocodileMeat = LoadOptional("Tiere/fleisch_krokodil");
        // F11: Wildschweine gehen wie die Raubtiere in acht Phasen und greifen in acht an -
        // erst wenn alle acht Laufbilder da sind, verdrängen sie die alten zwei Laufbilder
        // (vierer-Eintrag aus LoadContent); fehlen sie, bleibt der alte Wechsel erhalten.
        foreach (string asset in BearAssets.Concat(WolfAssets).Concat(CrocodileAssets).Concat(SnakeAssets).Concat(BoarAssets).Concat(CattleAssets).Concat(LeopardAssets))
        {
            if (LoadOptional(asset) is not { } stand)
                continue;
            var lauf = Enumerable.Range(1, Gait.WALK_FRAMES).Select(i => LoadOptional(asset + "_lauf" + i)).ToArray();
            if (lauf.All(t => t != null))
                _animalWalk[stand] = lauf;
            var angriff = Enumerable.Range(1, PREDATOR_ATTACK_FRAMES).Select(i =>
                CattleAssets.Contains(asset) ? null : LoadOptional(asset + "_angriff" + i)).ToArray();   // Rinder greifen nie an
            if (angriff.All(t => t != null))
                _animalAttack[stand] = angriff;
        }
    }

    /// <summary>
    /// Welches Laufbild ein Raubtier zeigt (RT): die acht Phasen aus tieranim.py nach der weich
    /// gegangenen Strecke seines Schritts - so setzt es die Pfoten, ohne dass sie über den Boden
    /// rutschen; -1, solange es steht.
    /// VERTRAG: -1, wenn tile.Animal null ist oder Glide kleiner oder gleich 0. Sonst schritt =
    /// tileMap.TileSize * Länge von (FromX, FromY) (diagonal länger), gelaufen = Gait.Ease(1 -
    /// Glide / TileMap.WILD_STEP_SECONDS, auf 0 bis 1 begrenzt) * schritt; Ergebnis
    /// Gait.WalkFrame(gelaufen, Bär: BEAR_STRIDE, Wildschwein: BOAR_STRIDE, sonst WOLF_STRIDE,
    /// Gait.WALK_FRAMES).
    /// </summary>
    private int PredatorWalkFrame(Data.Tile tile)
    {
        var tier = tile.Animal;
        if (tier is null || tier.Glide <= 0f)
            return -1;
        float schritt = tileMap.TileSize * MathF.Sqrt(tier.FromX * tier.FromX + tier.FromY * tier.FromY);
        float gelaufen = Gait.Ease(1f - MathHelper.Clamp(tier.Glide / TileMap.WILD_STEP_SECONDS, 0f, 1f)) * schritt;
        float stride = tile.Food switch
        {
            FoodSource.Bear => BEAR_STRIDE,
            FoodSource.Crocodile => CROCODILE_STRIDE,
            FoodSource.Snake => SNAKE_STRIDE,
            FoodSource.Boar => BOAR_STRIDE,
            FoodSource.Cattle => CATTLE_STRIDE,
            FoodSource.Leopard => LEOPARD_STRIDE,
            _ => WOLF_STRIDE,
        };
        return Gait.WalkFrame(gelaufen, stride, Gait.WALK_FRAMES);
    }

    /// <summary>
    /// Welche Angriffsphase (0 bis 7) ein Raubtier zeigt, oder -1 für sein Stand- oder Laufbild.
    /// Die Phasen aus tieranim.py: der Wolf duckt sich (0, 1), springt (2), beißt zu (3), fasst
    /// nach (4) und nimmt zurück (5 bis 7); der Bär richtet sich auf (0, 1), hebt die Pranke (2),
    /// schlägt zu (3, 4) und nimmt zurück. Wie bei den Soldaten (AttackTimeline) trifft der Biss
    /// genau mit dem Schlag (TileMap.UpdatePredators): danach laufen die Phasen 3 bis 7 über
    /// PREDATOR_STRIKE_SECONDS ab; steht ein Opfer in Reichweite (Engaged), holt das Tier in den
    /// letzten PREDATOR_WINDUP_SECONDS vor dem nächsten Schlag mit 0 bis 2 aus. Den ersten Schlag
    /// gegen jemanden, der eben herankommt, führt es ohne Ausholen.
    /// VERTRAG: tier.Strike größer 0: t = 1 - Strike / TileMap.PREDATOR_STRIKE_SECONDS auf 0 bis 1
    /// begrenzt, Phase 3 + Math.Min(4, (int)(t * 5)). Sonst, wenn tier.Engaged, Glide gleich 0 und
    /// AttackCooldown größer 0 und kleiner PREDATOR_WINDUP_SECONDS: w = 1 - AttackCooldown /
    /// PREDATOR_WINDUP_SECONDS, Phase Math.Min(2, (int)(w * 3)). Sonst -1.
    /// </summary>
    private int PredatorAttackFrame(WildAnimal tier)
    {
        if (tier.Strike > 0f)
        {
            float t = Math.Clamp(1f - tier.Strike / TileMap.PREDATOR_STRIKE_SECONDS, 0f, 1f);
            return 3 + Math.Min(4, (int)(t * 5));
        }
        if (tier.Engaged && tier.Glide == 0f && tier.AttackCooldown > 0f && tier.AttackCooldown < PREDATOR_WINDUP_SECONDS)
        {
            float w = 1f - tier.AttackCooldown / PREDATOR_WINDUP_SECONDS;
            return Math.Min(2, (int)(w * 3));
        }
        return -1;
    }

    /// <summary>
    /// Ein erlegter Wolf, der zu Boden sinkt und verblasst: sein Bild, wo seine Pfoten standen
    /// (Weltpixel), seine Kachel, Blickrichtung, Breite in Weltpixeln und Alter in Sekunden.
    /// </summary>
    private struct FallenAnimal
    {
        public Texture2D Sprite;
        public Vector2 Foot;
        public int X, Y;
        public bool FacingLeft;
        public float Width;
        public float Age;
    }
    private readonly List<FallenAnimal> _fallen = new();
    /// <summary>Sekunden, in denen ein erlegter Wolf zu Boden sinkt, und danach, bis er verblasst ist.</summary>
    private const float FALL_SECONDS = 0.4f;
    private const float FADE_SECONDS = 1.2f;

    /// <summary>
    /// Ein Wolf ist eben auf (x, y) erlegt worden - er soll nicht einfach verschwinden.
    /// VERTRAG: nichts, wenn animal null oder _wolfSprites leer ist. Sonst _fallen.Add(new
    /// FallenAnimal { Sprite = _wolfSprites[animal.Look % _wolfSprites.Length], Foot = PreyCenter(x, y)
    /// + new Vector2(0, tileMap.TileSize / 4f), X = x, Y = y, FacingLeft = animal.FacingLeft,
    /// Width = WOLF_WIDTH * tileMap.TileSize, Age = 0f }).
    /// </summary>
    private void AddFallen(FoodSource kind, int x, int y, WildAnimal animal)
    {
        // WT: die Schlange sinkt mit ihrem eigenen Bild und ihrer Breite, sonst wie der Wolf.
        Texture2D[] sprites = kind switch
        {
            FoodSource.Snake => _snakeSprites,
            FoodSource.Leopard => _leopardSprites,
            _ => _wolfSprites,
        };
        if (animal is null || sprites.Length == 0)
            return;
        _fallen.Add(new FallenAnimal
        {
            Sprite = sprites[animal.Look % sprites.Length],
            Foot = PreyCenter(x, y) + new Vector2(0, tileMap.TileSize / 4f),
            X = x,
            Y = y,
            FacingLeft = animal.FacingLeft,
            Width = (kind == FoodSource.Snake ? SNAKE_WIDTH : WOLF_WIDTH) * tileMap.TileSize,
            Age = 0f
        });
    }

    /// <summary>
    /// Die erlegten Wölfe altern; UpdateUnits ruft es direkt nach UpdatePredators.
    /// VERTRAG: für jeden Eintrag von _fallen Age += dt (es ist ein struct: den Eintrag per Index
    /// lesen, ändern und zurückschreiben); danach alle mit Age größer oder gleich
    /// FALL_SECONDS + FADE_SECONDS aus _fallen entfernen.
    /// </summary>
    internal void UpdateFallen(float dt)
    {
        for (int i = 0; i < _fallen.Count; i++)
        {
            var f = _fallen[i];
            f.Age += dt;
            _fallen[i] = f;
        }
        _fallen.RemoveAll(f => f.Age >= FALL_SECONDS + FADE_SECONDS);
    }

    /// <summary>
    /// Zeichnet die erlegten Wölfe, die Spieler 0 gerade sieht: sie sinken in FALL_SECONDS zu
    /// Boden (werden flacher, neigen sich und dunkeln nach) und verblassen dann in FADE_SECONDS.
    /// Draw ruft es direkt nach DrawTileMap - sie liegen am Boden, ohne Schlagschatten.
    /// VERTRAG: für jedes f aus _fallen mit tileMap.IsTileVisible(f.X, f.Y, 0):
    /// sink = Math.Min(1f, f.Age / FALL_SECONDS); alpha = 1f - Math.Clamp((f.Age - FALL_SECONDS) /
    /// FADE_SECONDS, 0f, 1f); foot = WorldToScreen(f.Foot); width = f.Width * cameraZoom; height =
    /// width * f.Sprite.Height / f.Sprite.Width * (1f - 0.55f * sink); shade = 1f - 0.35f * sink;
    /// spriteBatch.Draw(f.Sprite, new Rectangle((int)foot.X, (int)foot.Y, (int)width, (int)height),
    /// null, new Color(shade, shade, shade) * alpha, 0.35f * sink * (f.FacingLeft ? -1f : 1f),
    /// new Vector2(f.Sprite.Width / 2f, f.Sprite.Height), f.FacingLeft ?
    /// SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f) - der Ursprung unten in der Mitte
    /// des Bilds liegt auf foot.
    /// </summary>
    private void DrawFallen(SpriteBatch spriteBatch)
    {
        foreach (var f in _fallen)
        {
            if (!tileMap.IsTileVisible(f.X, f.Y, 0))
                continue;
            float sink = Math.Min(1f, f.Age / FALL_SECONDS);
            float alpha = 1f - Math.Clamp((f.Age - FALL_SECONDS) / FADE_SECONDS, 0f, 1f);
            Vector2 foot = WorldToScreen(f.Foot);
            float width = f.Width * cameraZoom;
            float height = width * f.Sprite.Height / f.Sprite.Width * (1f - 0.55f * sink);
            float shade = 1f - 0.35f * sink;
            spriteBatch.Draw(f.Sprite, new Rectangle((int)foot.X, (int)foot.Y, (int)width, (int)height),
                null, new Color(shade, shade, shade) * alpha, 0.35f * sink * (f.FacingLeft ? -1f : 1f),
                new Vector2(f.Sprite.Width / 2f, f.Sprite.Height),
                f.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }
    }

    /// <summary>
    /// Lebensbalken über einem verwundeten Raubtier, wie bei den Einheiten, aber rot - es ist
    /// keine eigene Figur. DrawAnimal ruft es am Ende mit dem Zielrechteck des Tierbilds.
    /// VERTRAG: nichts, wenn tile.Food.MustBeKilled() nicht gilt, tile.Animal null ist, Slaughtered
    /// gilt, Health kleiner oder gleich 0 ist oder Health mindestens tileMap.PredatorMaxHealth(tile.Food).
    /// Sonst barHeight = Math.Max(3, (int)(3 * cameraZoom)); barWidth = Math.Max(8, target.Width / 2);
    /// bar = new Rectangle(target.Center.X - barWidth / 2, target.Y - barHeight - 2, barWidth,
    /// barHeight); spriteBatch.Draw(px, bar, new Color(20, 20, 20)); dann der Anteil Health /
    /// (float)PredatorMaxHealth als Rechteck von bar.X mit Breite (int)(barWidth * Anteil) und Höhe
    /// barHeight in new Color(200, 50, 40).
    /// </summary>
    private void DrawPredatorHealth(SpriteBatch spriteBatch, Data.Tile tile, Rectangle target)
    {
        if (!tile.Food.MustBeKilled()   // F11: auch verwundete Rehe und Wildschweine zeigen den Balken
            || tile.Animal is null
            || tile.Animal.Slaughtered
            || tile.Animal.Health <= 0
            || tile.Animal.Health >= tileMap.PredatorMaxHealth(tile.Food))
            return;
        int barHeight = Math.Max(3, (int)(3 * cameraZoom));
        int barWidth = Math.Max(8, target.Width / 2);
        Rectangle bar = new(target.Center.X - barWidth / 2, target.Y - barHeight - 2, barWidth, barHeight);
        spriteBatch.Draw(px, bar, new Color(20, 20, 20));
        float anteil = tile.Animal.Health / (float)tileMap.PredatorMaxHealth(tile.Food);
        spriteBatch.Draw(px, new Rectangle(bar.X, bar.Y, (int)(barWidth * anteil), barHeight), new Color(200, 50, 40));
    }
}
