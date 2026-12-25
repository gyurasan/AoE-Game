using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using TechEffects = AoE.Core.Economy.TechEffects;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private void UpdateUnits(GameTime gameTime)
    {
        var dt = (float)gameTime.ElapsedGameTime.TotalSeconds;

        // Untätige Soldaten verteidigen ihr Stadtzentrum (K6)
        DefendTownCenters(dt);

        // Sichtbare, angreifende Feinde beantworten die nahen Soldaten (2026-10-18)
        AutoRespond(dt);

        // Mönche erholen sich, bringen Reliquien heim, bekehren und heilen von selbst (F16)
        UpdateMonks(dt);

        // Bären und Wölfe schlagen zu, wer ihnen zu nahe kommt; Soldaten wehren sich (RT)
        UpdatePredators(dt);

        // Wachtürme, Stadtzentren und Burgen schießen auf sichtbare Feinde (F1)
        UpdateBombard(dt);

        // (Pfeile, Einstürze und erlegte Tiere altern seit Etappe 1 in PresentStep - sie sind
        // nur zum Ansehen da)

        // Beide Spieler: die owner-generic Kernlogik (Sammeln, Bauen,
        // Zurückkehren) unterscheidet sich nicht — nur die UI gehört dem
        // Menschen. Der KI-Gegner (Owner 1) würde sonst stehen bleiben.
        foreach (var unit in units)
        {
            // In diesem Bild gefallen (ein Angreifer weiter vorn in der Liste): nichts mehr tun, der
            // Aufräumer unten nimmt die Einheit heraus. Sonst setzte die Flucht einen Toten wieder
            // auf „läuft“, und er rannte mit 0 Lebenspunkten ewig weiter.
            if (unit.State == UnitState.Dead)
                continue;

            // Flucht (B2): ein fliehender Dorfbewohner flieht weiter, kehrt zur
            // Arbeit zurück oder beendet sie — VOR der Zustandsmaschine, damit
            // ein befohlener Befehl im selben Bild sofort gilt
            UpdateFlee(unit, dt);
            UpdateSiegeDeploy(unit, dt);   // F15: Tribok-Aufbau/-Abbau zählt herunter
            switch (unit.State)
            {
                case UnitState.Moving:
                case UnitState.Returning:
                    // Kommt sein Bekehrungsziel unterwegs in Reichweite, bleibt der Mönch stehen (F16) -
                    // sonst liefe er dem Feind in die Klinge
                    if (unit.ConvertTarget is { } convert0 && InConvertRange(unit, convert0, CONVERT_STAND_TILES))
                    {
                        unit.Path.Clear();
                        unit.State = UnitState.Converting;
                        break;
                    }
                    if (StepAlongPath(unit, dt))
                    {
                        if (unit.Job != null)
                            ArriveWithJob(unit);
                        else if (unit.AttackTarget != null && tileMap.Buildings.Contains(unit.AttackTarget))
                            unit.State = UnitState.Attacking;   // am Gebäude angekommen
                        else if (unit.UnitTarget is { } ut0 && ut0.State != UnitState.Dead
                                 && unit.AttackPower > 0)
                            unit.State = UnitState.Attacking;   // am Einheiten-Ziel angekommen
                        else if (unit.PreyTarget != null && unit.AttackPower > 0)
                        {
                            // am Raubtier angekommen (RT) - oder es ist inzwischen erlegt
                            if (LivePrey(unit) != null)
                                unit.State = UnitState.Attacking;
                            else
                                PreyDone(unit);
                        }
                        else if (unit.BuildSite != null && (!unit.BuildSite.IsComplete || unit.BuildSite.Repair != null))
                            unit.State = UnitState.Building;   // am Bauplatz angekommen (oder zur Reparatur)
                        else if (unit.RepairTarget is { } device && device.State != UnitState.Dead
                                 && Vector2.Distance(unit.Position, device.Position) <= 1.5f * tileMap.TileSize)
                            unit.State = UnitState.Building;   // am Gerät angekommen (F15)
                        else if (unit.HealTarget is { } patient0 && patient0.State != UnitState.Dead)
                            unit.State = UnitState.Healing;    // beim Patienten angekommen (F16) - HandleHeal prüft den Rest
                        else if (unit.ConvertTarget != null)
                            unit.State = UnitState.Converting; // am Standplatz angekommen (F16) - HandleConvert prüft den Rest
                        else if (unit.RelicGoal != null || unit.Relic != null)
                            ArriveWithRelic(unit);             // bei der Reliquie oder mit ihr am Kloster (F16)
                        else
                        {
                            unit.BuildSite = null;
                            unit.RepairTarget = null;   // F15: Gerät doch nicht erreicht - Auftrag fallen lassen
                            unit.HealTarget = null;     // F16: Patient gestorben - der Mönch sucht neu
                            unit.State = UnitState.Idle;
                        }
                    }
                    break;

                case UnitState.Attacking:
                    // Gebäude-Angriff?
                    if (unit.AttackTarget is { } building && tileMap.Buildings.Contains(building))
                    {
                        // F15: Der Tribok wirft erst aus dem Aufbau — ist er noch nicht
                        // bereit, baut er sich von selbst auf (Taste S tut dasselbe
                        // manuell, jeder Laufbefehl baut ihn wieder ab).
                        if (unit.Type == UnitType.Trebuchet && !unit.Deployed)
                        {
                            if (!unit.Deploying)
                            {
                                unit.Deploying = true;
                                unit.DeployTimer = AoE.Core.Combat.SiegeRules.SETUP_SECONDS;
                            }
                            break;
                        }
                        float before = unit.AttackTimer;
                        unit.AttackTimer += dt;
                        // Ein Schütze lässt den Pfeil so los, dass er beim Treffer ankommt (A3)
                        MaybeLaunchArrow(unit, before);
                        if (unit.AttackTimer >= AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS)
                        {
                            unit.AttackTimer -= AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS;
                            // Hörbar beim Angreifer: der Bogen oder der Schlag an der Wand
                            EmitSound(unit.AttackType == AttackType.Ranged ? "bogen" : "gebaeude", unit.Position);
                            // F15: Vor dem Schlag die Hauptschlag-Stärke merken —
                            // die Hälfte davon bekommen Gegner im Einschlagradius ab.
                            int primaryHit = AoE.Core.Combat.BuildingCombat.DamagePerHit(unit.Core, building.Core);
                            bool buildingFalls = AoE.Core.Combat.BuildingCombat.Hit(unit.Core, building.Core);
                            ApplySiegeSplash(unit, new Vector2(
                                    (building.X + building.Width / 2f) * tileMap.TileSize,
                                    (building.Y + building.Height / 2f) * tileMap.TileSize),
                                AoE.Core.Combat.SiegeRules.SplashDamage(primaryHit));
                            if (buildingFalls)
                            {
                                RegisterDamageTaken(building.OwnerId, BuildingCenter(building));
                                DestroyBuilding(building);   // zerstört
                            }
                            else
                                RegisterDamageTaken(building.OwnerId, BuildingCenter(building));
                        }
                    }
                    else if (unit.UnitTarget is not null && unit.UnitTarget.State != UnitState.Dead)
                    {
                        // Einheiten-Angriff: Ziel läuft weiter, Reichweite
                        // prüfen, Schlagtakt, Schaden.
                        HandleAttack(unit, dt);
                    }
                    else if (unit.PreyTarget != null)
                    {
                        // Raubtier-Angriff: heranlaufen, Schlagtakt, Treffer (RT)
                        HandleAnimalAttack(unit, dt);
                    }
                    else
                    {
                        // Beide Ziele weg — aus dem Angriffs-Zustand heraus
                        unit.AttackTarget = null;
                        unit.UnitTarget = null;
                        unit.Path.Clear();
                        unit.State = UnitState.Idle;
                    }
                    break;

                case UnitState.Healing:
                    // Ein Mönch heilt seinen Patienten oder läuft ihm nach (F16)
                    HandleHeal(unit, dt);
                    break;

                case UnitState.Converting:
                    // Ein Mönch bekehrt einen Feind oder läuft ihm nach (F16)
                    HandleConvert(unit, dt);
                    break;

                case UnitState.Building:
                    // Gebaut wird je Baustelle in UpdateConstruction, repariert in
                    // UpdateRepair; Geräte-Reparatur (F15) tickt in UpdateDeviceRepair.
                    // Hier nur aufräumen, wenn die Arbeit weg ist.
                    if (unit.RepairTarget != null)
                    {
                        if (unit.RepairTarget.State == UnitState.Dead || !_deviceRepairs.ContainsKey(unit.RepairTarget))
                        {
                            unit.RepairTarget = null;
                            unit.State = UnitState.Idle;
                        }
                        break;   // der Arbeiter steht am Gerät — UpdateDeviceRepair zählt ihn
                    }
                    if (unit.BuildSite == null || (unit.BuildSite.IsComplete && unit.BuildSite.Repair == null))
                    {
                        unit.BuildSite = null;
                        unit.State = UnitState.Idle;
                    }
                    break;

                case UnitState.Gathering:
                    if (unit.Job == null)
                    {
                        unit.State = UnitState.Idle;
                        break;
                    }
                    // Doppelaxt und Goldbergbau (P2): der Auftrag läuft schneller,
                    // je nach den Forschungen des Besitzers und der gesammelten Ressource
                    // Das Fischerboot fängt schneller als ein Dorfbewohner am Ufer und sucht auf dem Wasser
                    unit.Job.Update(dt * _gatherSpeed * GatherFactorOf(unit)
                                    * TechEffects.GatherFactor(unit.OwnerId == 0 ? player1.Techs : player2.Techs, unit.Job.Resource),
                                    GatherWorldFor(unit));
                    if (unit.Job.Phase != GatherPhase.Gathering)
                        FollowJob(unit);
                    break;
            }
        }

        // Ein- und Aussteigen (Schiffe) - ändert units, deshalb nach der Schleife
        UpdateShips();

        // Tote Einheiten endgültig entfernen. NICHT in der Schleife oben —
        // dann würde units während der Iteration verändert (EnumerationException).
        for (int i = units.Count - 1; i >= 0; i--)
        {
            if (units[i].State != AoE.Core.Entities.UnitState.Dead)
                continue;
            DestroyUnit(units[i]);
        }
    }
}
