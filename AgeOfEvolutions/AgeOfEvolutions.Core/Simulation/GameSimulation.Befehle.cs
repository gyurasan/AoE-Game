using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Simulation;

/// <summary>
/// Befehle als Daten annehmen (<see cref="Command"/>): prüfen, was ein Client fälschen könnte, dann die
/// Regel rufen, die auch der Einzelspieler benutzt.
/// </summary>
public sealed partial class GameSimulation
{
    /// <summary>
    /// Prüft einen Befehl und führt ihn sofort aus - nur im Spiel-Faden; von außen <see cref="Enqueue"/>.
    /// Rückgabe: wie viele Einheiten, Mauerstücke oder Lose er betraf, 0 für abgelehnt. Ein abgelehnter Befehl
    /// ändert nichts, höchstens sagt eine Meldung dem Spieler den Grund.
    /// </summary>
    public int Apply(Command command)
    {
        // Wer nicht (mehr) mitspielt, befiehlt nichts
        if (command == null || command.Owner < 0 || command.Owner >= players.Length
            || GameOver || PlayerById(command.Owner).Defeated)
            return 0;
        int owner = command.Owner;
        switch (command)
        {
            case Command.Order c:
                return ApplyOrder(c);
            case Command.AttackUnit c:
                return ApplyAttackUnit(c);
            case Command.AttackBuilding c:
                return ApplyAttackBuilding(c);
            case Command.Heal c:
                return ApplyHeal(c);
            case Command.ToggleSiege c:
                return ApplyToggleSiege(c);
            case Command.SetFormation c:
                if (!Enum.IsDefined(c.Layout))
                    return 0;
                SetFormation(owner, c.Layout);
                return 1;
            case Command.Build c:
                return ApplyBuild(c);
            case Command.BuildWall c:
                return ApplyBuildWall(c);
            case Command.Demolish c:
                return OwnBuilding(owner, c.Building) is { } ruin && DemolishBuilding(owner, ruin) ? 1 : 0;
            case Command.Train c:
                return OwnBuilding(owner, c.Building) is { } school && Train(owner, school, c.Unit) ? 1 : 0;
            case Command.CancelTraining c:
                return CancelTraining(owner, OwnBuilding(owner, c.Building), c.Unit, c.Count, c.First, c.Last);
            case Command.Research c:
                return Enum.IsDefined(c.Tech) && OwnBuilding(owner, c.Building) is { } lab && Research(owner, lab, c.Tech) ? 1 : 0;
            case Command.AdvanceAge:
                return StartAgeAdvance(owner) ? 1 : 0;
            case Command.Trade c:
                return TradeAtMarket(owner, OwnBuilding(owner, c.Building), c.Good, c.Buy, Math.Min(c.Lots, MAX_TRADE_LOTS));
            case Command.SendResources c:
                return SendResources(owner, c.To, c.Good, c.Amount) ? 1 : 0;
            default:
                return 0;
        }
    }

    /// <summary>So viele Lose handelt ein Befehl höchstens.</summary>
    internal const int MAX_TRADE_LOTS = 100;

    /// <summary>Reiht einen Befehl für den nächsten Schritt ein. Thread-sicher (Netz, HTTP-Schnittstelle).</summary>
    public void Enqueue(Command command) => EnqueueOrder(() => Apply(command));

    /// <summary>Ermittelt die eigenen lebenden Einheiten in der Reihenfolge der IDs.</summary>
    private List<Unit> OwnUnits(int owner, int[] ids)
    {
        if (ids == null)
        {
            return new List<Unit>();
        }

        var byId = new Dictionary<int, Unit>();
        foreach (Unit u in units)
        {
            byId[u.NetId] = u;
        }

        var result = new List<Unit>();
        foreach (int id in ids.Distinct())
        {
            Unit u;
            if (byId.TryGetValue(id, out u) && u.OwnerId == owner && u.State != UnitState.Dead)
            {
                result.Add(u);
            }
        }
        return result;
    }

    /// <summary>Findet ein Gebäude mit der angegebenen Netzwerk-ID und Besitzer-ID.</summary>
    private Building OwnBuilding(int owner, int netId)
    {
        foreach (Building b in tileMap.Buildings)
        {
            if (b.NetId == netId && b.OwnerId == owner)
            {
                return b;
            }
        }
        return null;
    }

    /// <summary>Prüft, ob die Koordinaten innerhalb der Kartengrenzen liegen.</summary>
    private bool OnMap(int x, int y)
    {
        return x >= 0 && x < tileMap.Width && y >= 0 && y < tileMap.Height;
    }

    /// <summary>Führt einen Bewegungs- oder Aktionsbefehl für ausgewählte Einheiten aus.</summary>
    private int ApplyOrder(Command.Order c)
    {
        if (!OnMap(c.X, c.Y))
        {
            return 0;
        }

        List<Unit> chosen = OwnUnits(c.Owner, c.Units);
        if (chosen.Count == 0)
        {
            return 0;
        }

        int count = chosen.Count;
        IssueCommand(c.Owner, chosen, new Vector2(c.X, c.Y));
        return count;
    }

    /// <summary>Lässt ausgewählte Einheiten einen sichtbaren gegnerischen Gegner angreifen.</summary>
    private int ApplyAttackUnit(Command.AttackUnit c)
    {
        Unit target = null;
        foreach (Unit u in units)
        {
            if (u.NetId == c.Target)
            {
                target = u;
                break;
            }
        }

        if (target == null || Allied(target.OwnerId, c.Owner) || target.State == UnitState.Dead || !SeesUnit(c.Owner, target))
        {
            return 0;
        }

        List<Unit> chosen = OwnUnits(c.Owner, c.Units);
        if (chosen.Count == 0)
        {
            return 0;
        }

        EngageUnit(c.Owner, chosen, target);
        return chosen.Count;
    }

    /// <summary>Prüft, ob ein Besitzer die Position einer Einheit sehen kann.</summary>
    internal bool SeesUnit(int owner, Unit unit)
    {
        Vector2 cell = tileMap.WorldToGrid(unit.Position);
        return tileMap.IsTileVisible((int)cell.X, (int)cell.Y, owner);
    }

    /// <summary>Lässt ausgewählte Einheiten ein erkundetes gegnerisches Gebäude angreifen.</summary>
    private int ApplyAttackBuilding(Command.AttackBuilding c)
    {
        Building target = null;
        foreach (Building b in tileMap.Buildings)
        {
            if (b.NetId == c.Target)
            {
                target = b;
                break;
            }
        }

        if (target == null || Allied(target.OwnerId, c.Owner) || !KnowsBuilding(c.Owner, target))
        {
            return 0;
        }

        List<Unit> chosen = OwnUnits(c.Owner, c.Units);
        if (chosen.Count == 0)
        {
            return 0;
        }

        AttackBuilding(chosen, target);
        return chosen.Count;
    }

    /// <summary>Heilt eine eigene oder verbündete Einheit mit den ausgewählten Mönchen.</summary>
    private int ApplyHeal(Command.Heal c)
    {
        Unit patient = null;
        foreach (Unit u in units)
        {
            if (u.NetId == c.Patient && Allied(u.OwnerId, c.Owner))
            {
                patient = u;
                break;
            }
        }

        if (patient == null)
        {
            return 0;
        }
        return HealUnit(OwnUnits(c.Owner, c.Units), patient);
    }

    /// <summary>Schaltet den Einsatzmodus des ausgewählten Triboks um.</summary>
    private int ApplyToggleSiege(Command.ToggleSiege c)
    {
        List<Unit> devices = OwnUnits(c.Owner, c.Units).Where(u => u.Type == UnitType.Trebuchet).ToList();
        if (devices.Count == 0)
        {
            return 0;
        }

        ToggleSiegeDeploy(c.Owner, devices);
        if (devices[0].Deploying)
        {
            Notify(c.Owner, AgeOfEvolutions.Core.Localization.Lang.T("Der Tribok baut auf"));
        }
        else
        {
            Notify(c.Owner, AgeOfEvolutions.Core.Localization.Lang.T("Der Tribok fährt zusammen"));
        }
        return devices.Count;
    }

    /// <summary>Platziert ein Gebäude mit den ausgewählten Bauarbeitern.</summary>
    private int ApplyBuild(Command.Build c)
    {
        if (!OnMap(c.X, c.Y) || BuildingNameOrNull(c.Type) == null)
        {
            return 0;
        }
        return PlaceBuilding(c.Owner, c.Type, new Vector2(c.X, c.Y), OwnUnits(c.Owner, c.Builders)) ? 1 : 0;
    }

    /// <summary>Platziert einen Mauerabschnitt zwischen zwei gültigen Kartenkacheln.</summary>
    private int ApplyBuildWall(Command.BuildWall c)
    {
        if (c.Type != BuildingType.PalisadeWall && c.Type != BuildingType.StoneWall)
        {
            return 0;
        }
        if (!OnMap(c.FromX, c.FromY) || !OnMap(c.ToX, c.ToY))
        {
            return 0;
        }
        return PlaceWall(c.Owner, c.Type, new Vector2(c.FromX, c.FromY), new Vector2(c.ToX, c.ToY), OwnUnits(c.Owner, c.Builders));
    }

    /// <summary>Prüft, ob ein Besitzer mindestens eine Kachel der Gebäudegrundfläche erkundet hat.</summary>
    private bool KnowsBuilding(int owner, Building b)
    {
        for (int y = b.Y; y < b.Y + b.Height; y++)
        {
            for (int x = b.X; x < b.X + b.Width; x++)
            {
                if (tileMap.IsTileExplored(x, y, owner))
                {
                    return true;
                }
            }
        }
        return false;
    }
}
