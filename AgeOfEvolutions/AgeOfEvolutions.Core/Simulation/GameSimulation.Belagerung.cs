using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using CoreVillager = AoE.Core.Entities.Villager;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Bilder der Belagerungswaffen (_blau und _rot) und ihre Breite in Welteinheiten: ein
    /// Dorfbewohner ist 24 hoch, eine Kachel 32 breit. Aspect ist Höhe durch Breite des
    /// Standbilds - für die Trefferfläche, die ohne geladenes Bild auskommen muss.
    /// </summary>
    internal static readonly (UnitType Unit, string Asset, float Length, float Aspect)[] SiegeSprites =
    {
        (UnitType.Ram, "Einheiten/rammbock", 44f, 1.04f),
        (UnitType.Catapult, "Einheiten/mangonel", 44f, 1.06f),
        (UnitType.Trebuchet, "Einheiten/trebuchet", 72f, 1.06f),
    };

    /// <summary>Wurfpunkt in Breiten des Standbilds, vom Fußpunkt aus, das Gerät nach rechts
    /// gewandt: der Becher des Katapults und die Schlinge des Tribok im höchsten Bild (Phase 4,
    /// Datei *_angriff5), am Bild gemessen.</summary>
    internal static Vector2 StoneLaunchOffset(UnitType type) => type == UnitType.Trebuchet
        ? new Vector2(-0.16f, -1.32f)
        : new Vector2(0.14f, -1.07f);

    internal static bool IsSiegeType(UnitType type)
        => type is UnitType.Ram or UnitType.Catapult or UnitType.Trebuchet;

    /// <summary>Leistenmeldung (F15): Tribok auf einen Einheitenbefehl gesetzt.</summary>
    internal const string TRIBOK_BUILDINGS_ONLY = "Der Tribok wirft nur gegen Gebäude";

    /// <summary>
    /// Tribok-Aufbau je Bild (F15): der Timer läuft ab, und am Ende wird aus der
    /// Absicht (<see cref="Unit.Deploying"/>) der Zustand (<see cref="Unit.Deployed"/>).
    /// Wird für alle Einheiten gerufen — Nicht-Triboks und Geräte ohne laufenden
    /// Auf-/Abbau gehen sofort zurück.
    /// </summary>
    internal static void UpdateSiegeDeploy(Unit unit, float dt)
    {
        if (unit.Type != UnitType.Trebuchet || unit.DeployTimer <= 0f)
            return;
        unit.DeployTimer -= dt;
        if (unit.DeployTimer > 0f)
            return;
        unit.DeployTimer = 0f;
        unit.Deployed = unit.Deploying;   // der Aufbau ist fertig, der Abbau vorbei
        unit.Deploying = false;
    }

    /// <summary>
    /// Die Regel hinter Taste S (F15; Netzwerkspiel, Etappe 1: gehört der Simulation): jeder
    /// Tribok von <paramref name="ownerId"/> in <paramref name="devices"/> baut ab, wenn er steht
    /// oder gerade aufbaut (danach fahrbar, Dauer SiegeRules.PACK_SECONDS), sonst baut er auf
    /// (SiegeRules.SETUP_SECONDS). Fremde Einheiten und andere Typen bleiben unberührt.
    /// </summary>
    internal void ToggleSiegeDeploy(int ownerId, List<Unit> devices)
    {
        foreach (var d in devices)
        {
            if (d.OwnerId != ownerId || d.Type != UnitType.Trebuchet)
                continue;
            if (d.Deployed || d.Deploying)
            {
                d.Deployed = false;
                d.Deploying = false;                                  // Abbau, auch aus dem Aufbau
                d.DeployTimer = AoE.Core.Combat.SiegeRules.PACK_SECONDS;
            }
            else
            {
                d.Deploying = true;
                d.DeployTimer = AoE.Core.Combat.SiegeRules.SETUP_SECONDS;
            }
        }
    }

    /// <summary>Welchen Stein eine Einheit wirft: 1 das Katapult, 2 der Tribok (der große), sonst 0
    /// (Pfeil oder gar nichts).</summary>
    internal static int StoneOf(UnitType type) => type switch
    {
        UnitType.Catapult => 1,
        UnitType.Trebuchet => 2,
        _ => 0,
    };

    internal static float SiegeLength(UnitType type)
    {
        foreach (var (unit, _, length, _) in SiegeSprites)
            if (unit == type) return length;
        return 44f;
    }

    /// <summary>Wo der Stein das Gerät verlässt, wenn es auf <paramref name="to"/> wirft.</summary>
    internal static Vector2 StoneLaunchPoint(Unit unit, Vector2 to)
    {
        var offset = StoneLaunchOffset(unit.Type) * SiegeLength(unit.Type);
        if (to.X < unit.Position.X)
            offset.X = -offset.X;
        return unit.Position + offset;
    }

    // --- Geräte-Reparatur (F15): Dorfbewohner flicken beschädigte Belagerungsgeräte -------------

    /// <summary>Laufende Reparatur-Aufträge für Belagerungsgeräte: Gerät zu Auftrag
    /// (Kosten einmalig vorher abgezogen, wie bei der Gebäude-Reparatur). Gebäude
    /// haben ihren eigenen Auftrag (Building.Repair) — hier laufen nur die Geräte.</summary>
    internal readonly Dictionary<Unit, AoE.Core.Economy.Repair> _deviceRepairs = new();

    /// <summary>
    /// Reparatur-Angebot für ein Gerät: Kosten = Ausbildungspreis × fehlender
    /// Anteil (je Rohstoff mindestens 1), Dauer = Ausbildungszeit × fehlender
    /// Anteil — genau die anteilige Regel der Gebäude-Reparatur, nur auf den
    /// Ausbildungs-Eintrag in <see cref="Products"/> gelegt. Für Typen ohne
    /// Ausbildungseintrag null.
    /// </summary>
    internal static (Dictionary<Resource, int> Cost, float Seconds)? DeviceRepairQuote(Unit device)
    {
        foreach (var entry in Products)
        {
            if (entry.Unit != device.Type)
                continue;
            float fraction = BuildingRules.MissingFraction(device.Health, device.MaxHealth);
            if (fraction <= 0f)
                return null;
            var cost = new Dictionary<Resource, int>();
            foreach (var (res, amount) in entry.Cost)
                cost[res] = Math.Max(1, (int)Math.Ceiling(amount * fraction));
            return (cost, entry.Seconds * fraction);
        }
        return null;
    }

    /// <summary>Das eigene beschädigte Belagerungsgerät auf der angeklickten
    /// Kachel, oder null (F15).</summary>
    internal Unit DamagedDeviceAt(Vector2 gridPos, int ownerId)
    {
        foreach (var u in units)
        {
            if (u.OwnerId != ownerId || !IsSiegeType(u.Type) || u.IsShip
                || u.State == UnitState.Dead || u.Health >= u.MaxHealth)
                continue;
            var cell = tileMap.WorldToGrid(u.Position);
            if ((int)cell.X == (int)gridPos.X && (int)cell.Y == (int)gridPos.Y)
                return u;
        }
        return null;
    }

    /// <summary>
    /// Reparatur-Auftrag für ein Gerät (F15), Spiegel von
    /// <see cref="RepairBuildingFor"/>: Kosten anteilig zum Schaden und einmalig
    /// vorher abgezogen; die Dauer läuft wie an der Gebäudefront mit
    /// SpeedFactor über die angekommenen Dorfbewohner. Ist der Auftrag schon
    /// da (weitere Arbeiter kommen dazu), kostet es nichts mehr. Rückgabe true,
    /// wenn der Auftrag angelegt oder beigetreten wurde.
    /// </summary>
    internal bool RepairDeviceFor(int ownerId, Unit device, List<Unit> workers)
    {
        if (device == null || device.OwnerId != ownerId || !IsSiegeType(device.Type))
            return false;
        if (device.Health >= device.MaxHealth)
            return false;   // kein Schaden — nichts zu reparieren und nichts zu zahlen

        if (!_deviceRepairs.ContainsKey(device))
        {
            var quote = DeviceRepairQuote(device);
            if (quote == null)
                return false;
            var owner = PlayerById(ownerId);
            if (!owner.Resources.PayCost(quote.Value.Cost))
            {
                if (ownerId == 0)
                {
                    var fehlt = new List<string>();
                    foreach (var (res, amt) in quote.Value.Cost)
                        if (owner.Resources[res] < amt)
                            fehlt.Add($"{amt} {ResourceName(res)}");
                    Notify(Lang.F("Zur Reparatur fehlen: {0}", string.Join(" + ", fehlt)));
                }
                return false;
            }
            _deviceRepairs[device] =
                new AoE.Core.Economy.Repair(quote.Value.Seconds, device.MaxHealth - device.Health);
            if (ownerId == 0)
                Notify(Lang.F("{0} wird repariert ({1})", Lang.T(device.Name), CostText(quote.Value.Cost)));
        }

        foreach (var u in workers ?? new List<Unit>())
            if (u.OwnerId == ownerId && u.Core is CoreVillager)
                SendToRepairDevice(u, device);
        return true;
    }

    /// <summary>Der Dorfbewohner bekommt den Weg zum Gerät; am Gerät stellt er
    /// sich im selben Abstand hin, in dem er auch an einer Wand steht. Ein
    /// laufender Sammelauftrag oder Baustelle endet (Befehl wie an der Baustelle).</summary>
    internal void SendToRepairDevice(Unit worker, Unit device)
    {
        worker.Job = null;
        worker.BuildSite = null;
        worker.RepairTarget = device;
        var dir = worker.Position - device.Position;
        if (dir.Length() < 0.5f)
            dir = new Vector2(-1, 0);
        dir.Normalize();
        worker.TargetPosition = device.Position + dir * (0.9f * tileMap.TileSize);
        worker.Path = PathToStand(worker, worker.TargetPosition);
        worker.State = worker.Path.Count > 0 ? UnitState.Moving : UnitState.Building;
    }

    /// <summary>
    /// Geräte-Reparatur je Bild, Spiegel von <see cref="UpdateRepair"/>: gezählt
    /// werden nur Dorfbewohner, die am Gerät stehen (State Building). Die Stärke
    /// steigt mit dem Fortschritt über die Ausgangsstärke hinaus, nie über das
    /// Maximum. Ein totes oder weggefahrenes Gerät verliert den Auftrag, die
    /// Arbeiter werden untätig.
    /// </summary>
    internal void UpdateDeviceRepair(float dt)
    {
        foreach (var (device, repair) in _deviceRepairs.ToList())
        {
            if (device.State == UnitState.Dead || !units.Contains(device))
            {
                _deviceRepairs.Remove(device);
                ReleaseDeviceRepairers(device);
                continue;
            }
            int repairers = units.Count(u => u.RepairTarget == device && u.State == UnitState.Building);
            if (repair.Update(dt * _productionSpeed, repairers))
            {
                device.Health = Math.Min(device.MaxHealth, repair.HpAt(repair.Progress, device.MaxHealth));
                _deviceRepairs.Remove(device);
                ReleaseDeviceRepairers(device);
            }
            else if (repairers > 0)
            {
                int targetHp = repair.HpAt(repair.Progress, device.MaxHealth);
                if (targetHp > device.Health)
                    device.Health = Math.Min(device.MaxHealth, targetHp);
            }
        }
    }

    /// <summary>Geräte-Reparatur beendet (fertig, Gerät tot oder gefahren): die
    /// Arbeiter lassen ab und werden untätig.</summary>
    internal void ReleaseDeviceRepairers(Unit device)
    {
        foreach (var u in units.Where(u => u.RepairTarget == device).ToList())
        {
            u.RepairTarget = null;
            u.Path.Clear();
            u.State = UnitState.Idle;
        }
    }
}
