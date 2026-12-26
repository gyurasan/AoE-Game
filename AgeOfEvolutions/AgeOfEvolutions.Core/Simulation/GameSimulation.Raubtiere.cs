using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using CorePosition = AoE.Core.Entities.Position;
using CoreVillager = AoE.Core.Entities.Villager;
using GatherJob = AoE.Core.Economy.GatherJob;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

// Raubtiere (RT, Nutzer 2026-10-23): Bären und Wölfe schlagen zu, wenn ihnen eine Einheit zu
// nahe kommt, verfolgen aber niemanden (TileMap.UpdatePredators). Hier antwortet der
// Spielbildschirm darauf: Ton, Angriffswarnung, Gegenwehr der Soldaten, Angriffsbefehl auf ein
// Raubtier per Klick, Jagd bis zum Erlegen - ein erlegter Bär wird danach gleich zerlegt, wenn
// Dorfbewohner ihn erlegt haben. Dazu die Bilder: Stand-, Lauf- und Angriffsbilder, das Fleisch
// des Bären, der Lebensbalken und der umfallende Wolf.
public sealed partial class GameSimulation
{
    // --- RT2 Kampf --------------------------------------------------------------------

    /// <summary>
    /// Anhalt-Abstand im Nahkampf gegen ein Raubtier, in Kacheln von der Mitte seiner Kachel: ein
    /// Bär ist breiter als eine Figur. Fernkämpfer halten ihre Bogenvorlage (Stats.Range).
    /// </summary>
    internal const float PREY_MELEE_STOP_TILES = 0.75f;

    /// <summary>Mitte der Kachel (x, y) in Weltpixeln - dort steht das Raubtier.</summary>
    internal Vector2 PreyCenter(int x, int y) => tileMap.GridToWorld(new Vector2(x, y));

    /// <summary>Anhalt-Entfernung gegen ein Raubtier in Weltpixeln.</summary>
    internal float PreyStopDistance(Unit unit)
        => (unit.AttackRange > 0 ? unit.AttackRange : PREY_MELEE_STOP_TILES) * tileMap.TileSize;

    /// <summary>
    /// Steht die Einheit nah genug am Raubtier, um zuzuschlagen bzw. zu schießen? Wie
    /// InAttackRange: Anhalt plus Abstand im Verband plus 0,25 px Gleitkomma-Rand.
    /// </summary>
    internal bool InPreyRange(Unit unit, Vector2 center)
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
    internal Vector2 PreyStandPoint(Unit unit, Vector2 center)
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
    internal void HandleAnimalAttack(Unit unit, float dt)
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
    internal void PreyDone(Unit unit)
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
    internal void PredatorKilled(FoodSource kind, int x, int y, WildAnimal animal)
    {
        EmitSound("tod", PreyCenter(x, y));
        // Der Wolf sinkt zu Boden, statt einfach zu verschwinden (RT3).
        if (!kind.IsBigPredator() && kind.IsPredator())   // WT, LE: Schlange und Leopard sinken wie der Wolf
            Emit(new SimEvent.PredatorFell(kind, x, y, animal));   // der Bildschirm zeigt es
    }
}
