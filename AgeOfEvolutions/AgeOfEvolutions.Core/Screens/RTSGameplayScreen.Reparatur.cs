using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using CoreVillager = AoE.Core.Entities.Villager;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Repariert alle Gebäude mit einem Reparatur-Auftrag. Es zählen nur
    /// Dorfbewohner, die dort schon arbeiten (Zustand Building) - wer noch
    /// hinläuft, repariert noch nicht. Steht kein Arbeiter, steht der Auftrag
    /// still (SpeedFactor 0), bis wieder jemand kommt. Ist die Reparatur
    /// fertig, ist das Gebäude wieder vollstandig (HpAt(1) = MaxHealth), und
    /// ReleaseRepairers schickt die Arbeiter weiter.
    /// </summary>
    private void UpdateRepair(float dt)
    {
        foreach (var b in tileMap.Buildings.Where(b => b.Repair != null).ToList())
        {
            var repair = b.Repair;
            int repairers = units.Count(u => u.BuildSite == b && u.State == UnitState.Building);
            if (repair.Update(dt * _productionSpeed, repairers))
            {
                b.Health = Math.Min(b.MaxHealth, repair.HpAt(repair.Progress, b.MaxHealth));
                b.Repair = null;
                ReleaseRepairers(b);
            }
            else if (repairers > 0)
            {
                // Teilfortschritt: die Standfestigkeit steigt mit dem Fortschritt,
                // nie über die der Baseline (Startpunkt + Auftrag) hinaus.
                int targetHp = repair.HpAt(repair.Progress, b.MaxHealth);
                if (targetHp > b.Health)
                    b.Health = Math.Min(b.MaxHealth, targetHp);
            }
        }
    }

    /// <summary>
    /// Eine Reparatur ist fertig: die Arbeiter hören auf und gehen zur nächsten
    /// unfertigen eigenen Baustelle, wenn es eine gibt; sonst werden sie untätig.
    /// </summary>
    private void ReleaseRepairers(Building b)
    {
        var nextSite = NearestUnfinishedSite(b);
        foreach (var unit in units.Where(u => u.BuildSite == b).ToList())
        {
            unit.BuildSite = null;
            unit.Path.Clear();
            if (nextSite != null)
                AssignBuilder(unit, nextSite);
            else
                unit.State = UnitState.Idle;
        }
    }

    /// <summary>
    /// Owner-generic Reparaturbefehl: das Gebäude muss fertig gebaut sein und
    /// Schaden haben (Health unter MaxHealth). Die Kosten — anteilig zum
    /// fehlenden Schadensvolumen (Baupreis × fehlender Anteil, je Rohstoff
    /// mindestens 1) — werden dem Besitzer VOR dem Auftrag einmalig abgezogen,
    /// wie beim Bauen; kommen sie nicht zusammen, gibt es false und es wird
    /// nicht repariert. Ist der Auftrag bereits angelegt (Worker dazukommen),
    /// kostet es nichts Mehr. <paramref name="workers"/> liefert die
    /// Dorfbewohner, die geschickt werden (nur CoreVillager desselben
    /// Eigentümers, wie AssignBuilder). Rückgabe true, wenn der Auftrag
    /// angelegt (oder beigetreten) wurde.
    /// </summary>
    internal bool RepairBuildingFor(int ownerId, Building target, List<Unit> workers)
    {
        if (target == null || target.OwnerId != ownerId)
            return false;
        if (!target.IsComplete)
            return false;   // Baustellen werden an der Baustelle fertig, nicht repariert
        if (target.Health >= target.MaxHealth)
            return false;   // kein Schaden — nichts zu reparieren (und nichts zu zahlen)

        if (target.Repair == null)
        {
            var owner = ownerId == 0 ? player1 : player2;
            var cost = BuildingRules.RepairCostOf(target.Core.BuildingType, target.Health, target.MaxHealth);
            if (!owner.Resources.PayCost(cost))
            {
                if (ownerId == 0)
                {
                    var fehlt = new List<string>();
                    foreach (var (res, amt) in cost)
                        if (owner.Resources[res] < amt)
                            fehlt.Add($"{amt} {ResourceName(res)}");
                    ShowHudMessage(Lang.F("Zur Reparatur fehlen: {0}", string.Join(" + ", fehlt)));
                }
                return false;
            }
            target.Repair = new AoE.Core.Economy.Repair(
                BuildingRules.RepairSecondsOf(target.Core.BuildingType, target.Health, target.MaxHealth),
                target.MaxHealth - target.Health);
            if (ownerId == 0)
                ShowHudMessage(Lang.F("{0} wird repariert ({1})", Lang.T(target.Type), CostText(cost)));
        }

        var villagers = (workers ?? new List<Unit>())
            .Where(u => u.OwnerId == ownerId && u.Core is CoreVillager).ToList();
        foreach (var u in villagers)
            AssignBuilder(u, target);
        return true;
    }
}
