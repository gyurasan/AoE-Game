using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Befehl gegen eine feindliche Einheit: Kämpfer greifen sie an (AttackUnit), Mönche bekehren sie
    /// (ConvertUnits, F16). Sind nur Mönche ausgewählt und lässt sie sich nicht bekehren, sagt es die Leiste.
    /// </summary>
    private void EngageUnit(int ownerId, List<Unit> attackers, Unit enemy)
    {
        AttackUnit(attackers, enemy);
        var monks = attackers.Where(a => AoE.Core.Combat.HealRules.IsHealer(a.Core)).ToList();
        if (monks.Count == 0)
            return;
        ConvertUnits(monks, enemy);
        if (ownerId == 0 && monks.Count == attackers.Count && !AoE.Core.Combat.MonkRules.CanConvert(enemy.Core))
            ShowHudMessage(Lang.T(CONVERT_IMPOSSIBLE_MESSAGE));
    }

    /// <summary>
    /// Schickt Einheiten gegen ein fremdes Gebäude (K2).
    /// VERTRAG: für jede Einheit aus <paramref name="attackers"/> mit Angriff (AttackPower
    /// größer 0): Sammelauftrag und Baustelle ab (Job null, BuildSite null), AttackTarget =
    /// target, AttackTimer = 0. Ihr Standplatz ist AttackStand(unit, target); gibt es keinen,
    /// bleibt sie stehen (AttackTarget null, Idle). Steht sie schon dort (weniger als 2 Pixel),
    /// greift sie sofort an (State Attacking, Path leer); sonst TargetPosition = Standplatz,
    /// Path = tileMap.FindPath(...), State Moving. Ist der Weg leer, steht sie aber schon auf
    /// der Kachel des Standplatzes, ist der Standplatz der einzige Wegpunkt (FindPath kennt
    /// keinen Weg innerhalb einer Kachel); ist der Weg sonst leer, auch AttackTarget null
    /// und Idle.
    /// </summary>
    internal void AttackBuilding(List<Unit> attackers, Building target)
    {
        foreach (var unit in attackers)
        {
            // Nur Einheiten mit einem Angriff greifen an
            if (unit.AttackPower <= 0)
                continue;

            // Schon auf dieses Gebäude angesetzt: derselbe Befehl noch einmal ändert nichts
            if (unit.AttackTarget == target
                && (unit.State == UnitState.Attacking || (unit.State == UnitState.Moving && unit.Path.Count > 0)))
                continue;

            // Sammelauftrag und Baustelle ab; eine laufende Flucht endet (B2)
            StopFlee(unit);
            _marchFactor.Remove(unit);   // B3: ein Befehl macht den Marsch-Tempo-Faktor unbrauchbar
            unit.Job = null;
            unit.BuildSite = null;
            unit.RepairTarget = null;     // F15: auch eine Geräte-Reparatur endet hier
            unit.AttackTarget = target;
            unit.PreyTarget = null;       // Raubtier-Angriff endet (RT)
            unit.AttackTimer = 0f;

            // Standplatz am Gebäude; gibt es keinen, bleibt die Einheit stehen
            var stand = AttackStand(unit, target);
            if (stand == null)
            {
                unit.AttackTarget = null;
                unit.State = UnitState.Idle;
                continue;
            }

            // Steht sie schon dort, greift sie sofort an
            if (Vector2.Distance(unit.Position, stand.Value) < 2f)
            {
                unit.Path.Clear();
                unit.State = UnitState.Attacking;
                continue;
            }

            unit.TargetPosition = stand.Value;
            unit.Path = unit.IsShip ? tileMap.FindShipPath(unit.Position, unit.TargetPosition)
                                    : tileMap.FindPath(unit.Position, unit.TargetPosition);
            // FindPath liefert innerhalb einer Kachel keinen Weg — die Einheit
            // steht aber schon auf der Kachel des Standplatzes. Dann wird der
            // Standplatz der einzige Wegpunkt: sie läuft die letzten Pixel,
            // statt den Angriff zu verlieren.
            if (unit.Path.Count == 0
                && tileMap.WorldToGrid(unit.Position) == tileMap.WorldToGrid(stand.Value))
                unit.Path = new List<Vector2> { stand.Value };
            if (unit.Path.Count > 0)
            {
                unit.State = UnitState.Moving;
            }
            else
            {
                // Kein Weg: der Standplatz ist nicht erreichbar
                unit.AttackTarget = null;
                unit.State = UnitState.Idle;
            }
        }
    }

    /// <summary>
    /// Schickt Einheiten gegen eine <paramref name="target"/>-Einheit (K2).
    /// VERTRAG: für jede Einheit aus <paramref name="attackers"/> mit Angriff
    /// (AttackPower größer 0): Sammelauftrag und Baustelle ab (Job null,
    /// BuildSite null), UnitTarget = target. Der Standplatz ist die Kachel
    /// direkt neben dem Ziel (Nahkampf) bzw. im Ring der Reichweite
    /// (Fernkampf); die Einheit läuft dorthin (State Moving) und greift an,
    /// sobald sie in Reichweite ist (UpdateUnits schaltet auf Attacking).
    /// Gibt es keinen Weg, greift sie gleich an, wenn das Ziel schon in
    /// Reichweite steht (<see cref="InAttackRange"/>, etwa auf derselben
    /// Kachel); sonst ist UnitTarget wieder null und sie bleibt untätig.
    /// </summary>
    internal void AttackUnit(List<Unit> attackers, Unit target)
    {
        foreach (var a in attackers)
        {
            if (a.AttackPower <= 0)
                continue;
            // Ein Schiff erreicht vom Land aus nur ein Fernkämpfer
            if (target.IsShip && !a.IsShip && a.AttackRange <= 0)
                continue;

            // F15: Der Tribok wirft nur gegen Gebäude — auf Einheitenbefehl
            // bleibt er, was er war (Gebäudeziele erreicht er weiter über
            // AttackBuilding), und die Leiste sagt es dem Spieler.
            if (AoE.Core.Combat.SiegeRules.OnlyBuildings(a.Core.Type))
            {
                if (a.OwnerId == 0)
                    ShowHudMessage(Lang.T(TRIBOK_BUILDINGS_ONLY));
                continue;
            }

            // Schon auf dieses Ziel angesetzt: derselbe Befehl noch einmal (ungeduldiges Klicken)
            // ändert nichts - sonst begänne der Schlagtakt jedes Mal von vorn
            if (a.UnitTarget == target && a.AttackTarget == null
                && (a.State == UnitState.Attacking || (a.State == UnitState.Moving && a.Path.Count > 0)))
            {
                a.AutoTarget = false;
                continue;
            }

            // Sammelauftrag und Baustelle ab; ein Dorfbewohner, der gerade
            // flieht, kämpft auf diesen Befehl weiter (B2: „auf Befehl kämpft
            // er weiter“) — die Flucht endet hier
            a.BoardShip = null;
            StopFlee(a);
            _marchFactor.Remove(a);   // B3: ein Befehl macht den Marsch-Tempo-Faktor unbrauchbar
            a.Job = null;
            a.BuildSite = null;
            a.RepairTarget = null;     // F15: auch eine Geräte-Reparatur endet hier
            a.AttackTarget = null;     // Gebäude-Angriff endet
            a.PreyTarget = null;       // Raubtier-Angriff endet (RT)
            a.UnitTarget = target;
            a.AutoTarget = false;      // ein Befehl verfolgt, solange der Besitzer das Ziel sieht, dann bis zur
                                       // Stelle, an der er es zuletzt sah (Bugliste 2026-12-19, 10; ChasePoint)
            a.ChaseSeenTarget = null;
            SeesTarget(a, target);
            a.AttackTimer = 0f;
            a.TargetPosition = target.Position;
            // Vollständige Karte statt FindPathKnown: das Ziel ist
            // feindlicherweise sichtbar aber nicht unbedingt bekannt —
            // der Weg darf über bekannte Kacheln führen, das Ziel
            // selbst muss nicht bekannt sein, sonst endet der Pfad an
            // einer Nebelkante und die Einheit läuft in den Winkel.
            // Endpunkt ist der STANDPUNKT (Abstand zum Gegner + Platz im
            // Verband), nicht das Ziel selbst — so halten Nahkämpfer
            // Abstand, Bogenschützen die Bogenvorlage, und niemand steht
            // auf dem Gegner (Nutzer 2026-10-11: Schlachten unübersichtlich,
            // alle an der gleichen Stelle). FindPath liefert die leere Liste,
            // wenn die Zielkachel nicht begehbar ist (z. B. Steilkante
            // dahinter) — dann herunterschrauben, bis die Kachel frei wird
            // (maximal bis direkt am Kantenrand), sonst könnte die Einheit
            // auf einer nicht-reichen Distanz stehen bleiben.
            a.Path = PathToAttack(a, target);
            if (a.Path.Count > 0)
                a.State = UnitState.Moving;
            else if (InAttackRange(a, target))
                // Kein Weg, aber das Ziel ist in Reichweite (z. B. dieselbe
                // Kachel): sofort angreifen, statt untätig zu stehen.
                a.State = UnitState.Attacking;
            else
            {
                // Kein Weg und außer Reichweite: kein Angriff. Das Ziel wird
                // zurückgesetzt — sonst bleibt die Einheit untätig mit gesetztem
                // Ziel stehen und bekommt von der KI nie wieder einen Befehl.
                a.UnitTarget = null;
                a.State = UnitState.Idle;
            }
        }
    }
}
