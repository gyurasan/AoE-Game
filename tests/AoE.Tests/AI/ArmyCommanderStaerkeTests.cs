using System.Text.RegularExpressions;
using AoE.Core.Ai;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Kräftevergleich (<see cref="ArmyCommander"/>): bewehrte gegnerische Gebäude (Wachturm,
/// Stadtzentrum, Burg — <see cref="EnemyInfo.IsArmed"/>) zählen als Teil der Abwehr bei der
/// Welle mit, damit die Welle nicht in eine bewehrte Position geschickt wird, wo sie zerschellt.
/// Die Turmleine (KK3, <see cref="ArmyCommander.UnderFire"/>) hält die Welle zusätzlich aus dem
/// Feuer bewehrter Gebäude fern — beide Mechanismen stehen nebeneinander; hier wird geprüft, dass
/// die Stärke der Abwehr die bewehrten Gebäude mitzählt und das Wellenziel selbst nicht.
/// </summary>
public class ArmyCommanderStaerkeTests
{
    private static readonly Regex MoveRe = new(@"^move\((\d+),(-?\d+),(-?\d+)\)$");
    private static readonly Regex AttackRe = new(@"^attack\((\d+),(-?\d+),(-?\d+)\)$");

    /// <summary>Alle Laufbefehle ab <paramref name="from"/> ausführen: die Einheit steht danach untätig am Ziel.</summary>
    private static void Apply(FakeWorld w, int from)
    {
        for (int i = from; i < w.Log.Count; i++)
        {
            var m = MoveRe.Match(w.Log[i]);
            if (!m.Success)
            {
                // wie im Spiel: ein Angriff auf eine Kachel ohne Feind ist ein Laufbefehl
                m = AttackRe.Match(w.Log[i]);
                if (!m.Success) continue;
                int ax = int.Parse(m.Groups[2].Value), ay = int.Parse(m.Groups[3].Value);
                if (w.VisibleEnemies().Any(e => e.X == ax && e.Y == ay)) continue;
            }
            int id = int.Parse(m.Groups[1].Value);
            int k = w.AllUnits.FindIndex(u => u.Id == id);
            if (k < 0) continue;
            var u = w.AllUnits[k];
            w.AllUnits[k] = new UnitSnapshot { Id = u.Id, Owner = u.Owner, Kind = u.Kind, State = u.State == UnitStateKind.Dead ? u.State : UnitStateKind.Idle,
                                               X = int.Parse(m.Groups[2].Value), Y = int.Parse(m.Groups[3].Value),
                                               Health = u.Health, MaxHealth = u.MaxHealth };
        }
    }

    /// <summary>Takte zu je 0,5 s, Laufbefehle sofort ausgeführt; bricht ab, sobald <paramref name="until"/> gilt.</summary>
    private static void Run(ArmyCommander army, FakeWorld w, AiContext ctx, double seconds, Func<bool>? until = null)
    {
        for (double t = 0; t < seconds; t += 0.5)
        {
            int from = w.Log.Count;
            ctx.Time += 0.5;
            army.Tick(w, w, ctx);
            Apply(w, from);
            if (until?.Invoke() == true) return;
        }
    }

    /// <summary>Stadtzentrum bei (4, 4) (Mitte (6, 6)), Feind-Gebäude bei (50, 50).</summary>
    private static FakeWorld Dorf(bool enemyBase = true)
    {
        var w = new FakeWorld();
        w.AddBuilding(BuildingType.TownCenter, 4, 4, complete: true);
        if (enemyBase) w.AddEnemy(new EnemyInfo(50, 50, IsBuilding: true, Health: 500));
        return w;
    }

    private static List<int> Armee(FakeWorld w, int melee, int archers, int riders, int x = 8, int y = 8)
    {
        var ids = new List<int>();
        for (int i = 0; i < melee; i++) ids.Add(w.AddSoldier(x + i % 3, y, UnitKind.Militia));
        for (int i = 0; i < archers; i++) ids.Add(w.AddSoldier(x + i % 3, y + 1, UnitKind.Archer));
        for (int i = 0; i < riders; i++) ids.Add(w.AddSoldier(x + i % 3, y + 2, UnitKind.Cavalry));
        return ids;
    }

    private static (ArmyCommander Army, FakeWorld W, AiContext Ctx, List<int> Ids) Losgezogen(int melee = 5, int archers = 5, int riders = 2,
                                                                                               AiProfile? profile = null)
    {
        var w = Dorf();
        var ids = Armee(w, melee, archers, riders);
        var army = new ArmyCommander(profile ?? AiProfile.Sparta);
        var ctx = new AiContext(1);
        Run(army, w, ctx, 10, () => army.Phase == ArmyPhase.March);
        Assert.Equal(ArmyPhase.March, army.Phase);
        // ein Stück marschieren: aus dem Heimradius (14) heraus, sonst übernimmt die Heimabwehr
        Run(army, w, ctx, 60, () => Math.Max(Math.Abs(army.Anchor.X - 6), Math.Abs(army.Anchor.Y - 6)) >= 20);
        Assert.Equal(ArmyPhase.March, army.Phase);
        return (army, w, ctx, ids);
    }

    [Fact]
    public void Bewehrtes_Gebaeude_bei_der_Welle_zaehlt_zur_Abwehr()
    {
        // Welle: 2 Milizen + 3 Schützen (eine Miliz bleibt daheim), je 100 LP -> Kraft 2000, Schwelle 3000
        var (army, w, ctx, _) = Losgezogen(melee: 3, archers: 3, riders: 0);
        Assert.Equal(5, army.Wave.Count);
        var log = new List<string>();
        ctx.Log = log.Add;
        var a = army.Anchor;
        // zwei feindliche Milizen zu 100 LP vor der Welle: Kraft 800 - für sich allein keine Ausweichschwelle
        int fx = a.X + (int)MathF.Round(army.Facing.X * 5), fy = a.Y + (int)MathF.Round(army.Facing.Y * 5);
        w.AddEnemy(new EnemyInfo(fx, fy, IsBuilding: false, Health: 100, Kind: UnitKind.Militia));
        w.AddEnemy(new EnemyInfo(fx + 1, fy, IsBuilding: false, Health: 100, Kind: UnitKind.Militia));
        // Ein bewehrtes Stadtzentrum seitlich neben der Welle (nicht das Ziel und nicht im
        // Heimverteidigungsradius): zählt als Teil der Abwehr mit - zusammen klar stärker.
        int bx = a.X + 4, by = a.Y - 4;
        w.AddEnemy(new EnemyInfo(bx, by, IsBuilding: true, Health: 2400, IsTownCenter: true, IsArmed: true));
        Run(army, w, ctx, 1);
        Assert.Equal(ArmyPhase.Retreat, army.Phase);
        Assert.Contains(log, l => l.StartsWith("AUSWEICHEN"));
    }

    [Fact]
    public void Unbewehrtes_Gebaeude_bei_der_Welle_zaehlt_nicht_zur_Abwehr()
    {
        // dieselbe Welle und dieselben zwei Milizen wie im Gegenstück - nur das Gebäude ist unbewehrt:
        // es zählt nicht zur Abwehr, die Welle bleibt unter der Schwelle und kämpft
        var (army, w, ctx, _) = Losgezogen(melee: 3, archers: 3, riders: 0);
        Assert.Equal(5, army.Wave.Count);
        var log = new List<string>();
        ctx.Log = log.Add;
        var a = army.Anchor;
        int fx = a.X + (int)MathF.Round(army.Facing.X * 5), fy = a.Y + (int)MathF.Round(army.Facing.Y * 5);
        w.AddEnemy(new EnemyInfo(fx, fy, IsBuilding: false, Health: 100, Kind: UnitKind.Militia));
        w.AddEnemy(new EnemyInfo(fx + 1, fy, IsBuilding: false, Health: 100, Kind: UnitKind.Militia));
        int bx = a.X + 4, by = a.Y - 4;
        w.AddEnemy(new EnemyInfo(bx, by, IsBuilding: true, Health: 2400, IsTownCenter: true));   // IsArmed fehlt
        Run(army, w, ctx, 1);
        Assert.Equal(ArmyPhase.Engage, army.Phase);
        Assert.DoesNotContain(log, l => l.StartsWith("AUSWEICHEN"));
    }
}