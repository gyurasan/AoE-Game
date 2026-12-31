using System;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Net;
using BuildingType = AoE.Core.Entities.BuildingType;
using FormationLayout = AoE.Core.Ai.FormationLayout;
using Resource = AoE.Core.Entities.Resource;
using Tech = AoE.Core.Economy.Tech;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AgeOfEvolutions.Core.Online;

/// <summary>
/// Ein <see cref="Command"/> als Bytes: <see cref="MessageType.Command"/>, ein Byte Art, die Felder in der Reihenfolge des Records.
/// Der Besitzer steht nicht darin - den setzt der Server aus der Verbindung.
/// </summary>
public static class CommandCodec
{
    /// <summary>Mehr Einheiten nimmt ein Befehl nicht an.</summary>
    public const int MAX_UNITS = 1000;

    // Art eines Befehls; die Zahlen gehören zum Protokoll
    private const byte ORDER = 1, ATTACK_UNIT = 2, ATTACK_BUILDING = 3, HEAL = 4, TOGGLE_SIEGE = 5, SET_FORMATION = 6, BUILD = 7,
        BUILD_WALL = 8, DEMOLISH = 9, TRAIN = 10, CANCEL_TRAINING = 11, RESEARCH = 12, ADVANCE_AGE = 13, TRADE = 14, SEND_RESOURCES = 15;

    /// <summary>Schreibt einen Befehl als Bytefolge.</summary>
    public static byte[] Write(Command command)
    {
        PacketWriter w = new PacketWriter(MessageType.Command);
        switch (command)
        {
            case Command.Order c:
                w.Byte(ORDER);
                w.Ints(c.Units);
                w.Int(c.X);
                w.Int(c.Y);
                break;
            case Command.AttackUnit c:
                w.Byte(ATTACK_UNIT);
                w.Ints(c.Units);
                w.Int(c.Target);
                break;
            case Command.AttackBuilding c:
                w.Byte(ATTACK_BUILDING);
                w.Ints(c.Units);
                w.Int(c.Target);
                break;
            case Command.Heal c:
                w.Byte(HEAL);
                w.Ints(c.Units);
                w.Int(c.Patient);
                break;
            case Command.ToggleSiege c:
                w.Byte(TOGGLE_SIEGE);
                w.Ints(c.Units);
                break;
            case Command.SetFormation c:
                w.Byte(SET_FORMATION);
                w.Int((int)c.Layout);
                break;
            case Command.Build c:
                w.Byte(BUILD);
                w.Int((int)c.Type);
                w.Int(c.X);
                w.Int(c.Y);
                w.Ints(c.Builders);
                break;
            case Command.BuildWall c:
                w.Byte(BUILD_WALL);
                w.Int((int)c.Type);
                w.Int(c.FromX);
                w.Int(c.FromY);
                w.Int(c.ToX);
                w.Int(c.ToY);
                w.Ints(c.Builders);
                break;
            case Command.Demolish c:
                w.Byte(DEMOLISH);
                w.Int(c.Building);
                break;
            case Command.Train c:
                w.Byte(TRAIN);
                w.Int(c.Building);
                w.Int((int)c.Unit);
                break;
            case Command.CancelTraining c:
                w.Byte(CANCEL_TRAINING);
                w.Int(c.Building);
                w.Int((int)c.Unit);
                w.Int(c.Count);
                w.Int(c.First);
                w.Int(c.Last);
                break;
            case Command.Research c:
                w.Byte(RESEARCH);
                w.Int(c.Building);
                w.Int((int)c.Tech);
                break;
            case Command.AdvanceAge c:
                w.Byte(ADVANCE_AGE);
                break;
            case Command.Trade c:
                w.Byte(TRADE);
                w.Int(c.Building);
                w.Int((int)c.Good);
                w.Bool(c.Buy);
                w.Int(c.Lots);
                break;
            case Command.SendResources c:
                w.Byte(SEND_RESOURCES);
                w.Int(c.To);
                w.Int((int)c.Good);
                w.Int(c.Amount);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(command));
        }
        return w.ToArray();
    }

    /// <summary>Liest einen Befehl aus einer Bytefolge.</summary>
    public static Command Read(int owner, ReadOnlySpan<byte> message)
    {
        var r = new PacketReader(message);
        if (r.Byte() != (byte)MessageType.Command) throw new ProtocolException("kein Befehl");
        byte kind = r.Byte();
        Command command;
        switch (kind)
        {
            case ORDER:
            {
                int[] units = Units(ref r);
                int x = r.Int();
                int y = r.Int();
                command = new Command.Order(owner, units, x, y);
                break;
            }
            case ATTACK_UNIT:
            {
                int[] units = Units(ref r);
                int target = r.Int();
                command = new Command.AttackUnit(owner, units, target);
                break;
            }
            case ATTACK_BUILDING:
            {
                int[] units = Units(ref r);
                int target = r.Int();
                command = new Command.AttackBuilding(owner, units, target);
                break;
            }
            case HEAL:
            {
                int[] units = Units(ref r);
                int patient = r.Int();
                command = new Command.Heal(owner, units, patient);
                break;
            }
            case TOGGLE_SIEGE:
            {
                int[] units = Units(ref r);
                command = new Command.ToggleSiege(owner, units);
                break;
            }
            case SET_FORMATION:
            {
                FormationLayout layout = Known<FormationLayout>(r.Int());
                command = new Command.SetFormation(owner, layout);
                break;
            }
            case BUILD:
            {
                BuildingType type = Known<BuildingType>(r.Int());
                int x = r.Int();
                int y = r.Int();
                int[] builders = Units(ref r);
                command = new Command.Build(owner, type, x, y, builders);
                break;
            }
            case BUILD_WALL:
            {
                BuildingType type = Known<BuildingType>(r.Int());
                int fromX = r.Int();
                int fromY = r.Int();
                int toX = r.Int();
                int toY = r.Int();
                int[] builders = Units(ref r);
                command = new Command.BuildWall(owner, type, fromX, fromY, toX, toY, builders);
                break;
            }
            case DEMOLISH:
            {
                int building = r.Int();
                command = new Command.Demolish(owner, building);
                break;
            }
            case TRAIN:
            {
                int building = r.Int();
                UnitType unit = Known<UnitType>(r.Int());
                command = new Command.Train(owner, building, unit);
                break;
            }
            case CANCEL_TRAINING:
            {
                int building = r.Int();
                UnitType unit = Known<UnitType>(r.Int());
                int count = r.Int();
                int first = r.Int();
                int last = r.Int();
                command = new Command.CancelTraining(owner, building, unit, count, first, last);
                break;
            }
            case RESEARCH:
            {
                int building = r.Int();
                Tech tech = Known<Tech>(r.Int());
                command = new Command.Research(owner, building, tech);
                break;
            }
            case ADVANCE_AGE:
            {
                command = new Command.AdvanceAge(owner);
                break;
            }
            case TRADE:
            {
                int building = r.Int();
                Resource good = Known<Resource>(r.Int());
                bool buy = r.Bool();
                int lots = r.Int();
                command = new Command.Trade(owner, building, good, buy, lots);
                break;
            }
            case SEND_RESOURCES:
            {
                int to = r.Int();
                Resource good = Known<Resource>(r.Int());
                int amount = r.Int();
                command = new Command.SendResources(owner, to, good, amount);
                break;
            }
            default:
                throw new ProtocolException($"Befehl {kind} gibt es nicht");
        }
        r.End();
        return command;
    }

    /// <summary>Ein Aufzählungswert als Zahl; Unbekanntes ist eine <see cref="ProtocolException"/>.</summary>
    private static T Known<T>(int value) where T : struct, Enum
    {
        var result = (T)Enum.ToObject(typeof(T), value);
        return Enum.IsDefined(result) ? result : throw new ProtocolException($"{typeof(T).Name} {value} gibt es nicht");
    }

    private static int[] Units(ref PacketReader r)
    {
        int[] units = r.Ints();
        return units.Length <= MAX_UNITS ? units : throw new ProtocolException("zu viele Einheiten in einem Befehl");
    }
}
