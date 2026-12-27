using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Fake-World für die KI-Tests — hält in-memory-Zustand und zählt die
/// aufgerufenen Aktionen.
/// </summary>
public sealed class FakeWorld : IWorldState, IWorldActions
{
    /// <summary>Ausgeschiedene Spieler.</summary>
    public HashSet<int> Defeated { get; } = new();
    public bool IsDefeated(int owner) => Defeated.Contains(owner);

    public List<UnitSnapshot> AllUnits { get; } = new();
    public List<BuildingSnapshot> AllBuildings { get; } = new();

    public int Owner { get; init; } = 1;
    public int Width { get; init; } = 64;
    public int Height { get; init; } = 64;

    public ResourceVector Resources { get; set; } = new(300, 500, 100, 200);
    public Age Age { get; set; } = Age.Dark;
    public Age? AgeTarget { get; set; }
    public float AgeProgress => AgeTarget is null ? 0f : 1f;
    public int PopulationCount { get; set; } = 4;
    public int PopulationCapacity { get; set; } = 5;
    public int VillagerTrainingCount { get; set; }

    public BuildingSnapshot? TownCenter { get; set; }
    public IReadOnlyList<UnitSnapshot> Units => AllUnits;

    // Mönche und Reliquien (F16)
    public List<MonkSnapshot> AllMonks { get; } = new();
    public IReadOnlyList<MonkSnapshot> Monks => AllMonks;
    public List<(int X, int Y)> Relics { get; } = new();
    public IReadOnlyList<(int X, int Y)> KnownRelics => Relics;

    /// <summary>Wasser bei dieser Spalte trennt zwei Landmassen; null: alles hängt zusammen.</summary>
    public int? SplitLandAt { get; set; }
    public bool SameLand(int ax, int ay, int bx, int by) => SplitLandAt is not { } s || ax < s == bx < s;
    public IReadOnlyList<BuildingSnapshot> Buildings => AllBuildings;

    private readonly HashSet<(int X, int Y)> _notExplored = new();
    public void MarkNotExplored(int x, int y) => _notExplored.Add((x, y));
    public void MarkExplored(int x, int y) => _notExplored.Remove((x, y));
    public bool IsExplored(int x, int y) => !_notExplored.Contains((x, y));

    private readonly List<(int X, int Y)> _blocked = new();
    public void BlockPlace(int x, int y) => _blocked.Add((x, y));
    public bool CanPlace(BuildingType t, int x, int y, int size) =>
        !_blocked.Contains((x, y)) && IsExplored(x, y);

    // Begehbarkeit für die Aufstellung: innerhalb der Karte, nicht gesperrt
    private readonly HashSet<(int X, int Y)> _unwalkable = new();
    public void BlockWalk(int x, int y) => _unwalkable.Add((x, y));
    public bool IsWalkable(int x, int y) =>
        x >= 0 && y >= 0 && x < Width && y < Height && !_unwalkable.Contains((x, y));

    private List<(int X, int Y)> _explore = new();
    public void AddExploreTarget(int x, int y) => _explore.Add((x, y));
    public IReadOnlyList<(int X, int Y)> ExploreTargets() => _explore;

    private List<EnemyInfo> _enemies = new();
    public void AddEnemy(EnemyInfo e) => _enemies.Add(e);
    public void ClearEnemies() => _enemies.Clear();

    /// <summary>Soldaten in den Warteschlangen je Art (Standard: keine).</summary>
    public Dictionary<UnitKind, int> Queued { get; } = new();
    public int QueuedSoldiers(UnitKind kind) => Queued.GetValueOrDefault(kind);
    public IReadOnlyList<EnemyInfo> VisibleEnemies() => _enemies;

    /// <summary>Simuliere „gerade getroffen": der Zeitstempel, zu dem
    /// die Siedlung zuletzt Schaden kassiert hat. 0 = noch nie.</summary>
    public double LastDamageAt { get; set; }

    /// <summary>Weltzeit (Sekunden), mit der die KI die Frische eines
    /// Schadens bewertet. Im Fake frei wählbar.</summary>
    public double WorldTime { get; set; }

    // Jahreszeiten (JZ5): Standard wie ohne Jahreszeiten
    public AoE.Core.World.Season Season { get; set; } = AoE.Core.World.Season.Summer;
    public bool CanSow { get; set; } = true;
    public double SecondsUntilWinter { get; set; } = double.PositiveInfinity;
    public int FarmTiles { get; set; }
    public bool MapSpent { get; set; }
    public int TransportsMissing { get; set; }
    public bool IceThaws { get; set; }
    public IReadOnlyList<(int UnitId, int X, int Y)> OnThawingIce { get; set; } = Array.Empty<(int UnitId, int X, int Y)>();

    private Dictionary<Resource, (int X, int Y)> _sources = new();
    public void AddSource(Resource t, int x, int y) => _sources[t] = (x, y);
    /// <summary>Wie oft die KI nach einer Quelle gesucht hat (Aufwand je Takt).</summary>
    public int SourceQueries { get; private set; }
    public (int X, int Y)? FindSource(Resource r, int fx, int fy, int md)
    {
        SourceQueries++;
        if (!_sources.TryGetValue(r, out var src)) return null;
        int dist = Math.Max(Math.Abs(src.X - fx), Math.Abs(src.Y - fy));
        return dist <= md ? (src.X, src.Y) : null;
    }

    // --- Actions-Log
    public List<string> Log { get; } = new();
    public void Gather(int unitId, int x, int y) => Log.Add($"gather({unitId},{x},{y})");
    public void Move(int unitId, int x, int y) => Log.Add($"move({unitId},{x},{y})");
    public int? Build(BuildingType t, int x, int y, int[] builders)
    {
        Log.Add($"build({t},{x},{y},n={builders.Length})");
        // Wie im Spiel: die Baustelle existiert danach (unfertig) und die
        // genannten Arbeiter sind ihre Erbauer.
        var site = AddBuilding(t, x, y, complete: false);
        foreach (int builderId in builders)
            Log.Add($"assign({builderId}@{site.Id})");
        return site.Id;
    }
    public void TrainVillager() => Log.Add("train()");
    public void AdvanceAge()
    {
        if (AgeTarget is null)
            AgeTarget = Age == Age.Dark ? Age.Feudal : Age == Age.Feudal ? Age.Castle : Age.Imperial;
        Log.Add("ageup()");
    }
    public void AssignBuilder(int unitId, int buildingId) => Log.Add($"assign({unitId}@{buildingId})");
    public void Attack(int unitId, int x, int y) => Log.Add($"attack({unitId},{x},{y})");
    public void TrainSoldier(BuildingType b, UnitKind s) => Log.Add($"soldier({b},{s})");
    public void Trade(Resource good, bool buy) => Log.Add($"{(buy ? "buy" : "sell")}({good})");

    // Forschung: was gerade geht, und wie vielen eigenen Soldaten es hilft
    public HashSet<Tech> Researchable { get; } = new();
    public Dictionary<Tech, int> Improves { get; } = new();
    public bool CanResearch(Tech tech) => Researchable.Contains(tech);
    public int SoldiersImprovedBy(Tech tech) => Improves.GetValueOrDefault(tech);
    public void Research(Tech tech) => Log.Add($"research({tech})");

    // Kurse am Markt (F8): im Fake je Gut frei wählbar, sonst die Startkurse 130 / 70
    public Dictionary<Resource, int> BuyCosts { get; } = new();
    public Dictionary<Resource, int> SellGains { get; } = new();
    public bool CampWoodMissing { get; set; }
    public int MarketBuyCost(Resource good) => BuyCosts.TryGetValue(good, out int c) ? c : 130;
    public int MarketSellGain(Resource good) => SellGains.TryGetValue(good, out int g) ? g : 70;

    // --- Factory-Helfer
    private int _next = 1;
    public int AddVillager(int x = 0, int y = 0, UnitStateKind s = UnitStateKind.Idle,
        (int X, int Y, Resource R)? gathering = null, int? site = null)
    {
        int id = _next++;
        AllUnits.Add(new UnitSnapshot { Id = id, Kind = UnitKind.Villager, X = x, Y = y,
                                        State = s, Gathering = gathering, BuildingId = site,
                                        Health = 25, MaxHealth = 25 });
        return id;
    }
    /// <summary>Milizsoldat im Feld — für die Zeitalter-/Angriffs-Gates.
    /// <paramref name="hasAttack"/>: er kämpft schon (Angriffsziel gesetzt).</summary>
    public int AddSoldier(int x = 0, int y = 0, UnitKind kind = UnitKind.Militia,
        UnitStateKind s = UnitStateKind.Idle, bool hasAttack = false)
    {
        int id = _next++;
        AllUnits.Add(new UnitSnapshot { Id = id, Kind = kind, X = x, Y = y,
                                        State = s, Health = 100, MaxHealth = 100,
                                        HasAttack = hasAttack });
        return id;
    }
    public BuildingSnapshot AddBuilding(BuildingType t, int x = 0, int y = 0, bool complete = false)
    {
        var b = new BuildingSnapshot { Id = AllBuildings.Count + 1, Type = t, X = x, Y = y,
                                       Width = 4, Height = 4, IsComplete = complete,
                                       ConstructionProgress = complete ? 1 : 0 };
        AllBuildings.Add(b);
        if (t == BuildingType.TownCenter && TownCenter is null)
            TownCenter = b;
        return b;
    }
}

/// <summary>Unit-Tests für <see cref="EconomyAi"/>.</summary>
public class EconomyAiTests
{
    // Instance-Feld (nicht static!), damit jede xUnit-Testmethode eine
    // frische KI bekommt — die KI hält Zustände (_scoutId, _lastRaidTime),
    // die sonst zwischen Methoden weiterlaufen würden.
    readonly EconomyAi ai = new();

    [Fact]
    public void FillSiteAssignsFreeWorkers()
    {
        var w = new FakeWorld { PopulationCapacity = 20, Resources = new ResourceVector(50,50,50,50) };
        var b = w.AddBuilding(BuildingType.House, 10, 10, complete: false);
        b.ActiveBuilders = 1;
        int w1 = w.AddVillager(); int w2 = w.AddVillager(); int w3 = w.AddVillager();

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Contains($"assign({w1}@{b.Id})", w.Log);
        Assert.Contains($"assign({w2}@{b.Id})", w.Log);
        Assert.Contains($"assign({w3}@{b.Id})", w.Log);
    }

    [Fact]
    public void DoesNotTrainWhenPopulationCapReached()
    {
        var w = new FakeWorld { PopulationCount = 5, PopulationCapacity = 5,
                                 Resources = new ResourceVector(500, 500, 100, 200) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddVillager();

        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.DoesNotContain("train()", w.Log);
    }

    [Fact]
    public void TrainsVillagersWhenPossible()
    {
        var w = new FakeWorld { PopulationCount = 4, PopulationCapacity = 5,
                                 Resources = new ResourceVector(500, 500, 100, 200) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddVillager(0, 0, UnitStateKind.Gathering, gathering: (10, 10, Resource.Wood));

        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains("train()", w.Log);
    }

    [Fact]
    public void DoesNotTrainWhileAgeUpRunning()
    {
        var w = new FakeWorld { PopulationCapacity = 20, AgeTarget = Age.Feudal,
                                 Resources = new ResourceVector(500, 500, 100, 200) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddVillager();

        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.DoesNotContain("train()", w.Log);
    }

    [Fact]
    public void SendsIdleWorkersToSources()
    {
        var w = new FakeWorld { Resources = new ResourceVector(50, 50, 50, 50), PopulationCapacity = 20 };
        int wId = w.AddVillager(x: 4, y: 4);
        w.AddSource(Resource.Wood, 10, 10);

        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"gather({wId},10,10)", w.Log);
    }

    [Fact]
    public void DoesNotSendAlreadyWorkingWorkers()
    {
        var w = new FakeWorld { Resources = new ResourceVector(50, 50, 50, 50), PopulationCapacity = 20 };
        w.AddVillager(x: 4, y: 4, s: UnitStateKind.Gathering, gathering: (10, 10, Resource.Wood));
        w.AddSource(Resource.Wood, 10, 10);

        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.DoesNotContain("gather(", w.Log);
    }

    [Fact]
    public void PrefersFoodOverWood()
    {
        var w = new FakeWorld { Resources = new ResourceVector(50, 50, 50, 50), PopulationCapacity = 20 };
        int wId = w.AddVillager(x: 4, y: 4);
        w.AddSource(Resource.Wood, 10, 10);
        w.AddSource(Resource.Food, 6, 6);

        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"gather({wId},6,6)", w.Log);
        Assert.DoesNotContain($"gather({wId},10,10)", w.Log);
    }

    [Fact]
    public void AgeUpCostCheckFeudal()
    {
        // Neue Doktrin: Aufstieg erst mit wehrbereiter Armee (Kaserne +
        // Soll-Soldaten), Kosten aufführbar UND 100 Nahrung Reserve danach.
        void ArmWorld(FakeWorld w)
        {
            w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
            w.AddBuilding(BuildingType.Barracks, 12, 12, complete: true);
            for (int i = 0; i < AiProfile.Standard.SoldierTarget; i++)
                w.AddSoldier();
        }

        // 1) Nahrung reicht für den Kauf, aber Reserve fehlt (< 500+100) → nein.
        var shortReserve = new FakeWorld { Resources = new ResourceVector(550, 500, 100, 200), PopulationCapacity = 30 };
        ArmWorld(shortReserve);
        ai.Tick(shortReserve, shortReserve, 0.1f, new AiContext(1));
        Assert.DoesNotContain("ageup()", shortReserve.Log);

        // 2) Nahrung reicht gar nicht für die 500 Kosten → nein.
        var broke = new FakeWorld { Resources = new ResourceVector(300, 500, 100, 200), PopulationCapacity = 30 };
        ArmWorld(broke);
        ai.Tick(broke, broke, 0.1f, new AiContext(1));
        Assert.DoesNotContain("ageup()", broke.Log);

        // 3) Kosten + 100 Reserve + wehrbereit → Aufstieg.
        var ok = new FakeWorld { Resources = new ResourceVector(650, 500, 100, 200), PopulationCapacity = 30 };
        ArmWorld(ok);
        // Spielzeit nach allen Mindestzeiten der Stufen (AiProfile.EarliestAgeUpSeconds)
        ai.Tick(ok, ok, 0.1f, new AiContext(1) { Time = 3600 });
        Assert.Contains("ageup()", ok.Log);
    }

    [Fact]
    public void AgeUpBlockedWithoutBarracksAndArmy()
    {
        // Reiche Wirtschaft, aber kein Militär → der Aufstieg bleibt WARTEN.
        var rich = new FakeWorld { Resources = new ResourceVector(5000, 5000, 500, 500), PopulationCapacity = 30 };
        rich.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        ai.Tick(rich, rich, 0.1f, new AiContext(1));
        Assert.DoesNotContain("ageup()", rich.Log);

        // Kaserne da, aber die Soll-Armee fehlt → weiterhin WARTEN.
        var onlyBarracks = new FakeWorld { Resources = new ResourceVector(5000, 5000, 500, 500), PopulationCapacity = 30 };
        onlyBarracks.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        onlyBarracks.AddBuilding(BuildingType.Barracks, 12, 12, complete: true);
        ai.Tick(onlyBarracks, onlyBarracks, 0.1f, new AiContext(1));
        Assert.DoesNotContain("ageup()", onlyBarracks.Log);
    }

    [Fact]
    public void AgeUpStopsAtImperial()
    {
        var w = new FakeWorld { Age = Age.Imperial, Resources = new ResourceVector(5000, 5000, 5000, 5000),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.DoesNotContain("ageup()", w.Log);
    }

    [Fact]
    public void AgeUpWhileRunningDoesNotRepeat()
    {
        var w = new FakeWorld { AgeTarget = Age.Feudal, Resources = new ResourceVector(5000, 5000, 5000, 5000),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.DoesNotContain("ageup()", w.Log);
    }

    [Fact]
    public void WorkerStaysIdleIfSourceOutOfRange()
    {
        var w = new FakeWorld { PopulationCapacity = 20 };
        int wId = w.AddVillager(x: 0, y: 0);
        w.AddSource(Resource.Wood, 30, 30);   // Chebyshev 30 > 16 (Radius)

        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.DoesNotContain($"gather({wId},", w.Log);
    }

    [Fact]
    public void WorkerStaysIdleIfSourceNotExplored()
    {
        var w = new FakeWorld { PopulationCapacity = 20 };
        int wId = w.AddVillager(x: 4, y: 4);
        w.AddSource(Resource.Wood, 10, 10);   // in Reichweite ...
        w.MarkNotExplored(10, 10);            // ...aber im Nebel

        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.DoesNotContain($"gather({wId},10,10)", w.Log);
    }

    // -----------------------------------------------------------------
    // Gebäudeplanung
    // -----------------------------------------------------------------
    [Fact]
    public void BuildsHouseWhenPopulationAtCap()
    {
        // Pop 5/5: ohne Haus kann niemand mehr ausgebildet werden.
        var w = new FakeWorld { PopulationCount = 5, PopulationCapacity = 5,
                                 Resources = new ResourceVector(100, 300, 100, 200) };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddVillager(18, 22, UnitStateKind.Gathering, gathering: (30, 30, Resource.Food));
        int free = w.AddVillager(18, 21);   // freier Dorfbewohner

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.True(w.Log.Any(s => s.StartsWith("build(House,")), string.Join(" | ", w.Log));
        Assert.True(w.Log.Any(s => s.StartsWith($"assign({free}@")), string.Join(" | ", w.Log));
    }

    [Fact]
    public void HousePullsWorkersFromGatheringWhenNoneFree()
    {
        // Der reale Deadlock: alle sammeln, Pop am Limit, niemand frei.
        var w = new FakeWorld { PopulationCount = 5, PopulationCapacity = 5,
                                 Resources = new ResourceVector(80, 250, 50, 200) };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        for (int i = 0; i < 3; i++)
            w.AddVillager(18 + i, 22, UnitStateKind.Gathering, gathering: (30, 30 + i, Resource.Wood));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        // Das Haus muss trotzdem stehen — aus dem Sammelpool abgezogen
        Assert.True(w.Log.Any(s => s.StartsWith("build(House,")), string.Join(" | ", w.Log));
    }

    [Fact]
    public void DoesNotBuildSecondHouseWhileOneIsUnderConstruction()
    {
        var w = new FakeWorld { PopulationCount = 5, PopulationCapacity = 5,
                                 Resources = new ResourceVector(80, 400, 50, 200) };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        var house = w.AddBuilding(BuildingType.House, 16, 20, complete: false);
        house.ConstructionProgress = 0.2f;
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        // Kein Haus darf mehr gebaut werden — es steht eines (im Bau)
        Assert.DoesNotContain(w.Log, s => s.StartsWith("build(House,"));
    }

    [Fact]
    public void BuildsFarmWhenFoodLow()
    {
        var w = new FakeWorld { Resources = new ResourceVector(100, 300, 50, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        int free = w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.True(w.Log.Any(s => s.StartsWith("build(Farm,")), string.Join(" | ", w.Log));
        Assert.True(w.Log.Any(s => s.StartsWith($"assign({free}@")), string.Join(" | ", w.Log));
    }

    [Fact]
    public void DoesNotBuildFarmWhenFoodComfortable()
    {
        var w = new FakeWorld { Resources = new ResourceVector(700, 300, 50, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.True(!w.Log.Any(s => s.StartsWith("build(Farm,")), string.Join(" | ", w.Log));
    }

    /// <summary>Nutzer 2026-12-23: nur so viele Felder wie nötig, bis zu neun Bauern arbeiten auf einem.
    /// Dunkle Zeit: die Hälfte der Dorfbewohner holt Nahrung - 18 brauchen ein Feld, 20 brauchen zwei.</summary>
    [Theory]
    [InlineData(18, 0, true)]
    [InlineData(18, 9, false)]
    [InlineData(20, 9, true)]
    [InlineData(20, 18, false)]
    public void BuildsOnlyAsManyFarmsAsTheFarmersFill(int dorfbewohner, int feldkacheln, bool baut)
    {
        var w = new FakeWorld { Resources = new ResourceVector(50, 300, 50, 200), FarmTiles = feldkacheln,
                                 PopulationCapacity = 60, PopulationCount = dorfbewohner };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        for (int i = 0; i < dorfbewohner; i++)
            w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Equal(baut, w.Log.Any(s => s.StartsWith("build(Farm,")));
    }

    [Fact]
    public void BuildsLumberCampOnceWoodAtTwoHundred()
    {
        var w = new FakeWorld { Resources = new ResourceVector(700, 210, 50, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddSource(Resource.Wood, 23, 20);   // nahe Quelle — das Lager verankert hier
        w.AddVillager(18, 22);
        w.AddVillager(18, 21);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        var build = w.Log.Where(s => s.StartsWith("build(LumberCamp,"))
                         .Select(s => { var parts = s.Split(','); return (int.Parse(parts[1]), int.Parse(parts[2])); })
                         .FirstOrDefault();
        Assert.True(w.Log.Any(s => s.StartsWith("build(LumberCamp,")), string.Join(" | ", w.Log));
        // Direkt an die Quelle, nicht am TC (20,20).
        Assert.True(Math.Max(Math.Abs(build.Item1 - 23), Math.Abs(build.Item2 - 20)) <= 2,
                    $"Lager soll an der Quelle (23,20) stehen, nicht am TC — ist bei {build}");
    }

    [Fact]
    public void DoesNotBuildLumberCampWithoutSourceNearby()
    {
        // Ohne nahe Quelle ist das Lager wertlos — es darf nicht am TC stehen.
        var w = new FakeWorld { Resources = new ResourceVector(500, 150, 50, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddSource(Resource.Wood, 60, 60);   // sehr weit weg (> 20)
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.True(!w.Log.Any(s => s.StartsWith("build(LumberCamp,")), string.Join(" | ", w.Log));
    }

    [Fact]
    public void BuildsMillNearFoodSource()
    {
        var w = new FakeWorld { Resources = new ResourceVector(700, 210, 50, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddSource(Resource.Food, 22, 23);   // Naher Schafherde — Mühle verankert hier
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        var build = w.Log.Where(s => s.StartsWith("build(Mill,"))
                         .Select(s => { var parts = s.Split(','); return (int.Parse(parts[1]), int.Parse(parts[2])); })
                         .FirstOrDefault();
        Assert.True(w.Log.Any(s => s.StartsWith("build(Mill,")), string.Join(" | ", w.Log));
        Assert.True(Math.Max(Math.Abs(build.Item1 - 22), Math.Abs(build.Item2 - 23)) <= 2,
                    $"Mühle soll an der Nahrung (22,23) stehen — ist bei {build}");
    }

    [Fact]
    public void DoesNotBuildMillWithoutFoodSource()
    {
        var w = new FakeWorld { Resources = new ResourceVector(500, 210, 50, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddSource(Resource.Wood, 23, 20);   // nur Holz, keine Nahrung
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.True(!w.Log.Any(s => s.StartsWith("build(Mill,")), string.Join(" | ", w.Log));
    }

    [Fact]
    public void DoesNotBuildLumberCampBelowTwoHundredWood()
    {
        var w = new FakeWorld { Resources = new ResourceVector(500, 150, 50, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.True(!w.Log.Any(s => s.StartsWith("build(LumberCamp,")), string.Join(" | ", w.Log));
    }

    [Fact]
    public void HouseHasPriorityOverFarmAndCamp()
    {
        // Alle drei Bedingungen gleichzeitig erfüllt: es muss das Haus zuerst
        // gebaut werden (einziger Baubefehl).
        var w = new FakeWorld { PopulationCount = 5, PopulationCapacity = 5,
                                 Resources = new ResourceVector(100, 300, 50, 200) };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.True(w.Log.Any(s => s.StartsWith("build(House,")), string.Join(" | ", w.Log));
        Assert.DoesNotContain(w.Log, s => s.StartsWith("build(Farm,"));
        Assert.DoesNotContain(w.Log, s => s.StartsWith("build(LumberCamp,"));
    }

    // -----------------------------------------------------------------
    // Verteidigung: Dorfbewohner werden nicht zum Kämpfen befohlen (B2)
    // -----------------------------------------------------------------
    [Fact]
    public void IdleVillagerDoesNotAttackVisibleEnemyUnit()
    {
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        int v = w.AddVillager(30, 30);
        w.AddEnemy(new EnemyInfo(32, 30, IsBuilding: false, Health: 30));   // feindlicher DB

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, s => s.StartsWith($"attack({v},"));
    }

    [Fact]
    public void IdleVillagerDoesNotAttackVisibleEnemyBuilding()
    {
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        int v = w.AddVillager(30, 30);
        w.AddEnemy(new EnemyInfo(34, 33, IsBuilding: true, Health: 400));   // feindliches Lager, nah

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, s => s.StartsWith($"attack({v},"));
    }

    [Fact]
    public void VillagerDoesNotAttackFarAwayEnemy()
    {
        // Über der Verteidigungsreichweite (8) bleibt der Arbeiter im Dorf —
        // er wird nicht aus der eigenen Basis gerissen.
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        int v = w.AddVillager(20, 20);
        w.AddEnemy(new EnemyInfo(55, 55, IsBuilding: false, Health: 30));   // 35 Kacheln

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, s => s.StartsWith($"attack({v},"));
    }

    [Fact]
    public void WorkingVillagerNotPulledIntoCombat()
    {
        // Ein Dorfbewohner, der gerade sammelt, bleibt an seiner Quelle —
        // Verteidigung trifft nur untätige Einheiten.
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200),
                                 PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        int working = w.AddVillager(20, 20, s: UnitStateKind.Gathering,
                                    gathering: (23, 20, Resource.Wood));
        w.AddEnemy(new EnemyInfo(25, 25, IsBuilding: false, Health: 30));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, s => s.StartsWith($"attack({working},"));
    }

    [Fact]
    public void VillagersDoNotCounterAttackWhenSettlementThreatened()
    {
        // Auch bei frischem Schaden werden Dorfbewohner nicht zum Kämpfen
        // befohlen (B2): Sie arbeiten weiter oder fliehen von selbst.
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200),
                                 PopulationCapacity = 20, LastDamageAt = 100d, WorldTime = 101d };
        w.AddBuilding(BuildingType.TownCenter, 32, 32, complete: true);
        int v1 = w.AddVillager(30, 30);
        int v2 = w.AddVillager(33, 33);
        w.AddEnemy(new EnemyInfo(38, 32, IsBuilding: false, Health: 100));   // 6 Kacheln, sichtbar

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, s => s.StartsWith($"attack({v1},"));
        Assert.DoesNotContain(w.Log, s => s.StartsWith($"attack({v2},"));
    }

    [Fact]
    public void NoCounterAttackWhenNoDamageTaken()
    {
        // Ein sichtbarer Feind in Sichtweite ist noch kein Angriff auf die
        // Siedlung — ohne einen Treffer (LastDamageAt = 0) bleibt die
        // Ökonomie ungestört, und die KI zieht ihre Arbeiter nicht weg.
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200),
                                 PopulationCapacity = 20, LastDamageAt = 0d, WorldTime = 10d };
        w.AddBuilding(BuildingType.TownCenter, 32, 32, complete: true);
        int v = w.AddVillager(35, 35);
        w.AddEnemy(new EnemyInfo(55, 55, IsBuilding: false, Health: 100)); // 20 Kacheln: auch DefenseRadius verfehlt

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, s => s.StartsWith($"attack({v},"));
    }

    [Fact]
    public void NoCounterAttackWhenDamageIsOld()
    {
        // Ein Treffer, der älter als das 6-s-Fenster ist, zählt als
        // abgeklungen — die KI kehrt zur Ökonomie zurück und zerrt
        // nicht jede Einheit aus der Arbeit.
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200),
                                 PopulationCapacity = 20, LastDamageAt = 100d, WorldTime = 120d };
        w.AddBuilding(BuildingType.TownCenter, 32, 32, complete: true);   // TC-Zentrum (34,34)
        int v = w.AddVillager(35, 35);
        // Feind 10 Kacheln vom TC, aber > 8 vom Arbeiter: außerhalb der
        // lokalen Defense, innnerhalb der ThreatRadius — fällt also nur
        // auf die „unter Angriff"-Klausel an, und die ist hier abgelaufen.
        w.AddEnemy(new EnemyInfo(44, 34, IsBuilding: false, Health: 100));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, s => s.StartsWith($"attack({v},"));
    }

    // -----------------------------------------------------------------
    // Gegenwehr (2026-10-11): greift der Spieler ein Gebäude abseits des
    // Stadtzentrums an, schlagen die Soldaten zurück - gegen die Angreifer
    // -----------------------------------------------------------------
    [Fact]
    public void SoldiersDefendAgainstAttackerFarFromTownCenter()
    {
        // Angreifer 18 Kacheln vom Stadtzentrum (weit über ThreatRadius und
        // HomeDefenseRadius), kein frischer Treffer gemeldet - er greift aber an.
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200), PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);   // Mitte (22,22)
        int s = w.AddSoldier(22, 25);
        w.AddEnemy(new EnemyInfo(40, 22, IsBuilding: false, Health: 50, IsAttackingUs: true));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Contains($"attack({s},40,22)", w.Log);
    }

    [Fact]
    public void CounterAttackTargetsAttackerNotEnemyTownCenter()
    {
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200), PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        int s = w.AddSoldier(22, 25);
        w.AddEnemy(new EnemyInfo(50, 50, IsBuilding: true, Health: 2400, IsTownCenter: true));
        w.AddEnemy(new EnemyInfo(36, 22, IsBuilding: false, Health: 50, IsAttackingUs: true));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Contains($"attack({s},36,22)", w.Log);
        Assert.DoesNotContain($"attack({s},50,50)", w.Log);
    }

    [Fact]
    public void MovingSoldierJoinsCounterAttack()
    {
        // Ein Soldat, der gerade läuft (Erkundung, Rückweg), kommt mit
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200), PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        int s = w.AddSoldier(22, 25, s: UnitStateKind.Moving);
        w.AddEnemy(new EnemyInfo(40, 22, IsBuilding: false, Health: 50, IsAttackingUs: true));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Contains($"attack({s},40,22)", w.Log);
    }

    [Fact]
    public void FightingSoldierIsNotReorderedInCounterAttack()
    {
        // Wer schon kämpft, bekommt keinen neuen Befehl - der setzte seinen
        // Schlagtakt zurück
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200), PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        int s = w.AddSoldier(38, 22, hasAttack: true);
        w.AddEnemy(new EnemyInfo(40, 22, IsBuilding: false, Health: 50, IsAttackingUs: true));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, l => l.StartsWith($"attack({s},"));
    }

    [Fact]
    public void GatheringVillagerStaysWhenAttackerFarAway()
    {
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200), PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        int v = w.AddVillager(25, 20, s: UnitStateKind.Gathering, gathering: (26, 20, Resource.Wood));
        w.AddEnemy(new EnemyInfo(40, 22, IsBuilding: false, Health: 50, IsAttackingUs: true));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, l => l.StartsWith($"attack({v},"));
    }

    [Fact]
    public void HomeDefenseTargetsIntruderNotEnemyTownCenter()
    {
        // Feind 9 Kacheln vom Stadtzentrum (über ThreatRadius 8, in
        // HomeDefenseRadius 10), er greift (noch) nicht an; das feindliche
        // Stadtzentrum ist sichtbar. Die Heimverteidigung gilt dem Eindringling.
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200), PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 32, 32, complete: true);   // Mitte (34,34)
        int s = w.AddSoldier(34, 37);
        w.AddEnemy(new EnemyInfo(60, 60, IsBuilding: true, Health: 2400, IsTownCenter: true));
        w.AddEnemy(new EnemyInfo(43, 34, IsBuilding: false, Health: 50));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Contains($"attack({s},43,34)", w.Log);
        Assert.DoesNotContain($"attack({s},60,60)", w.Log);
    }

    [Fact]
    public void HomeDefenseDoesNotReorderFightingSoldier()
    {
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200), PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 32, 32, complete: true);
        int s = w.AddSoldier(42, 34, hasAttack: true);
        w.AddEnemy(new EnemyInfo(43, 34, IsBuilding: false, Health: 50));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, l => l.StartsWith($"attack({s},"));
    }

    [Fact]
    public void HomeDefensePrefersUnitOverCloserBuilding()
    {
        // Feindliches Gebäude 9 Kacheln vom Stadtzentrum, feindlicher Soldat 10:
        // die Heimverteidigung gilt dem Soldaten, nicht dem näheren Gebäude
        var w = new FakeWorld { Resources = new ResourceVector(500, 500, 100, 200), PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 32, 32, complete: true);   // Mitte (34,34)
        int s = w.AddSoldier(34, 37);
        w.AddEnemy(new EnemyInfo(43, 34, IsBuilding: true, Health: 600));
        w.AddEnemy(new EnemyInfo(34, 44, IsBuilding: false, Health: 50));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Contains($"attack({s},34,44)", w.Log);
        Assert.DoesNotContain($"attack({s},43,34)", w.Log);
    }

    // -----------------------------------------------------------------
    // Entwicklung (2026-10-11): die KI kam nie aus der Dunklen Zeit
    // -----------------------------------------------------------------
    [Fact]
    public void VillagerQueueStaysShort()
    {
        // Jeder Platz in der Schlange bindet 25 Nahrung - zwei genügen
        var full = new FakeWorld { Resources = new ResourceVector(500, 0, 0, 0), PopulationCount = 5,
                                   PopulationCapacity = 20, VillagerTrainingCount = 2 };
        full.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        ai.Tick(full, full, 0.1f, new AiContext(1));
        Assert.DoesNotContain("train()", full.Log);

        var one = new FakeWorld { Resources = new ResourceVector(500, 0, 0, 0), PopulationCount = 5,
                                  PopulationCapacity = 20, VillagerTrainingCount = 1 };
        one.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        new EconomyAi().Tick(one, one, 0.1f, new AiContext(1));
        Assert.Contains("train()", one.Log);
    }

    [Fact]
    public void NewWorkerGoesWhereFewestAlreadyGather()
    {
        // Drei sammeln schon Nahrung, keiner Holz: der neue geht ins Holz,
        // obwohl Nahrung bei Gleichstand Vorrang hätte
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0), PopulationCapacity = 20 };
        for (int i = 0; i < 3; i++)
            w.AddVillager(5, 5, s: UnitStateKind.Gathering, gathering: (6, 6, Resource.Food));
        int free = w.AddVillager(4, 4);
        w.AddSource(Resource.Food, 6, 6);
        w.AddSource(Resource.Wood, 10, 10);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Contains($"gather({free},10,10)", w.Log);
    }

    [Fact]
    public void DarkAgeSendsWorkersToGold()
    {
        // Die Miliz kostet Gold: auch in der Dunklen Zeit sammelt jemand Gold
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0), PopulationCapacity = 20 };
        for (int i = 0; i < 5; i++)
            w.AddVillager(5, 5, s: UnitStateKind.Gathering, gathering: (6, 6, Resource.Food));
        for (int i = 0; i < 4; i++)
            w.AddVillager(9, 9, s: UnitStateKind.Gathering, gathering: (10, 10, Resource.Wood));
        int free = w.AddVillager(4, 4);
        w.AddSource(Resource.Food, 6, 6);
        w.AddSource(Resource.Wood, 10, 10);
        w.AddSource(Resource.Gold, 12, 4);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Contains($"gather({free},12,4)", w.Log);
    }

    [Fact]
    public void AgeUpNeedsRaidGroupNotFullArmy()
    {
        // Kaserne + Angriffsgruppe (RaidMinSoldiers) + Kosten mit Reserve
        // genügen; die volle Soll-Armee (SoldierTarget) muss nicht stehen
        var w = new FakeWorld { Resources = new ResourceVector(650, 500, 100, 200), PopulationCapacity = 30 };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        w.AddBuilding(BuildingType.Barracks, 16, 16, complete: true);
        for (int i = 0; i < AiProfile.Standard.RaidMinSoldiers; i++)
            w.AddSoldier();
        Assert.True(AiProfile.Standard.RaidMinSoldiers < AiProfile.Standard.SoldierTarget);

        ai.Tick(w, w, 0.1f, new AiContext(1) { Time = 3600 });   // nach allen Mindestzeiten der Stufen

        Assert.Contains("ageup()", w.Log);
    }

    [Fact]
    public void NoFarmInWinter()
    {
        // JZ5: im Winter wird nicht gesät - die Farm ließe sich gar nicht anlegen
        var w = new FakeWorld { Resources = new ResourceVector(100, 300, 50, 200), PopulationCapacity = 20,
                                Season = AoE.Core.World.Season.Winter, CanSow = false, SecondsUntilWinter = 1100 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.DoesNotContain(w.Log, l => l.StartsWith("build(Farm,"));
    }

    [Theory]
    [InlineData(60.0, false)]    // der Frost käme, bevor das Feld sich lohnt
    [InlineData(89.0, false)]
    [InlineData(120.0, true)]
    public void NoFarmShortlyBeforeWinter(double bisWinter, bool baut)
    {
        var w = new FakeWorld { Resources = new ResourceVector(100, 300, 50, 200), PopulationCapacity = 20,
                                Season = AoE.Core.World.Season.Autumn, SecondsUntilWinter = bisWinter };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Equal(baut, w.Log.Any(l => l.StartsWith("build(Farm,")));
    }

    [Theory]
    [InlineData(AoE.Core.World.Season.Summer, false)]
    [InlineData(AoE.Core.World.Season.Autumn, true)]
    public void AutumnBuildsFarmsForTheWinterReserve(AoE.Core.World.Season zeit, bool baut)
    {
        // 700 Nahrung reichen im Sommer (Schwelle 600 für die Feudalzeit); im Herbst kommt die
        // Wintervorrat-Reserve dazu (900), und die KI legt noch ein Feld an
        var w = new FakeWorld { Resources = new ResourceVector(700, 300, 50, 200), PopulationCapacity = 20,
                                Season = zeit, SecondsUntilWinter = 200 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Equal(baut, w.Log.Any(l => l.StartsWith("build(Farm,")));
    }

    [Fact]
    public void BuildsFarmsUntilAgeUpFoodIsReached()
    {
        // 400 Nahrung reichen nicht für die Feudalzeit (500 + 100 Reserve):
        // Beeren und Wild sind bald weg, die Felder müssen weiterwachsen
        var w = new FakeWorld { Resources = new ResourceVector(400, 300, 50, 200), PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Contains(w.Log, l => l.StartsWith("build(Farm,"));
    }

    [Fact]
    public void NobodyOnFoodPullsGathererOntoFarm()
    {
        // Keine Nahrung, kein freier Arbeiter, alle im Holz: ohne Bauern gäbe
        // es nie wieder Nahrung und damit keinen neuen Dorfbewohner
        var w = new FakeWorld { Resources = new ResourceVector(0, 300, 0, 0), PopulationCapacity = 20 };
        w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        for (int i = 0; i < 4; i++)
            w.AddVillager(30, 30, s: UnitStateKind.Gathering, gathering: (31, 31, Resource.Wood));

        ai.Tick(w, w, 0.1f, new AiContext(1));

        Assert.Contains(w.Log, l => l.StartsWith("build(Farm,") && l.EndsWith(",n=1)"));
    }

    [Fact]
    public void NewBuildingKeepsOneTileFromOwnBuildings()
    {
        // Dicht an dicht mauerten Haus und Kaserne das Stadtzentrum ein - eine
        // Kachel bleibt frei, damit die Sammler die Abgabestelle erreichen
        var w = new FakeWorld { PopulationCount = 5, PopulationCapacity = 5,
                                Resources = new ResourceVector(100, 300, 50, 200) };
        var tc = w.AddBuilding(BuildingType.TownCenter, 20, 20, complete: true);
        w.AddVillager(18, 22);

        ai.Tick(w, w, 0.1f, new AiContext(1));

        var build = w.Log.FirstOrDefault(l => l.StartsWith("build(House,"));
        Assert.True(build != null, string.Join(" | ", w.Log));
        var parts = build.Substring("build(House,".Length).Split(',');
        int x = int.Parse(parts[0]), y = int.Parse(parts[1]);
        int size = BuildingRules.SizeOf(BuildingType.House);
        bool touches = x - 1 < tc.X + tc.Width && x + size + 1 > tc.X
                    && y - 1 < tc.Y + tc.Height && y + size + 1 > tc.Y;
        Assert.False(touches, $"Haus bei ({x},{y}) liegt keine Kachel vom Stadtzentrum ({tc.X},{tc.Y}) entfernt");
    }

    // --- Erkundung ohne Vorwissen (K8, Nutzer 2026-10-11: "Aktuell scheint der Gegner zu
    // wissen, wo ich bin, das darf so nicht sein"): der Scout fuhr geradewegs in die
    // gegenüberliegende Ecke, wohin der Kartengenerator das andere Stadtzentrum setzt.

    /// <summary>Eine Welt ohne Rohstoffe, in der nur das Quadrat 0 bis erkundet - 1 erkundet ist,
    /// mit zwei untätigen Dorfbewohnern bei (5, 8) und (6, 8); der erste wird der Scout.</summary>
    static (FakeWorld W, int Scout) ScoutWorld(int erkundet)
    {
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 3, 3, complete: true);
        for (int x = 0; x < w.Width; x++)
            for (int y = 0; y < w.Height; y++)
                if (x >= erkundet || y >= erkundet)
                    w.MarkNotExplored(x, y);
        int scout = w.AddVillager(5, 8);
        w.AddVillager(6, 8);
        return (w, scout);
    }

    /// <summary>Die Laufbefehle an den Scout.</summary>
    static int ScoutMoves(FakeWorld w, int scout) => w.Log.Count(l => l.StartsWith($"move({scout},"));

    /// <summary>Setzt den Scout auf (x, y) in den Zustand state - UnitSnapshot ist unveränderlich.</summary>
    static void SetScout(FakeWorld w, int id, int x, int y, UnitStateKind state)
    {
        int i = w.AllUnits.FindIndex(u => u.Id == id);
        var s = w.AllUnits[i];
        w.AllUnits[i] = new UnitSnapshot { Id = s.Id, Kind = s.Kind, X = x, Y = y, State = state,
                                           Health = s.Health, MaxHealth = s.MaxHealth };
    }

    [Fact]
    public void ScoutExploresNearestFogInsteadOfEnemyCorner()
    {
        var (w, scout) = ScoutWorld(12);
        ai.Tick(w, w, 0.1f, new AiContext(1));
        // Die nächste Kachel im Nebel von (5, 8) aus ist (5, 12) - nicht die Ecke des Gegners
        Assert.Contains($"move({scout},5,12)", w.Log);
        Assert.Equal(1, ScoutMoves(w, scout));
    }

    [Fact]
    public void ScoutKeepsTargetWhileUnderway()
    {
        var (w, scout) = ScoutWorld(12);
        var ctx = new AiContext(1);
        ai.Tick(w, w, 0.1f, ctx);
        SetScout(w, scout, 5, 9, UnitStateKind.Moving);
        ai.Tick(w, w, 0.5f, ctx);
        ai.Tick(w, w, 0.5f, ctx);
        // Unterwegs zu einem Ziel, das noch im Nebel liegt: kein neuer Befehl
        Assert.Equal(1, ScoutMoves(w, scout));
    }

    [Fact]
    public void ScoutPicksNextFogTileWhenTargetExplored()
    {
        var (w, scout) = ScoutWorld(12);
        var ctx = new AiContext(1);
        ai.Tick(w, w, 0.1f, ctx);
        SetScout(w, scout, 5, 11, UnitStateKind.Moving);
        w.MarkExplored(5, 12);
        ai.Tick(w, w, 0.5f, ctx);
        // Von (5, 11) aus liegen (4, 12) und (6, 12) gleich nah: die mit dem kleineren x
        Assert.Contains($"move({scout},4,12)", w.Log);
        Assert.Equal(2, ScoutMoves(w, scout));
    }

    [Fact]
    public void ScoutGivesUpUnreachableTarget()
    {
        var (w, scout) = ScoutWorld(12);
        var ctx = new AiContext(1);
        ai.Tick(w, w, 0.1f, ctx);
        // Er steht noch, das Ziel (5, 12) liegt weiter im Nebel: er kommt nicht hin
        ai.Tick(w, w, 0.5f, ctx);
        Assert.Contains($"move({scout},4,12)", w.Log);
        ai.Tick(w, w, 0.5f, ctx);
        Assert.Contains($"move({scout},6,12)", w.Log);
        Assert.Equal(3, ScoutMoves(w, scout));
    }

    [Fact]
    public void ScoutHoldsWhenEnemyBuildingVisible()
    {
        var (w, scout) = ScoutWorld(12);
        w.AddEnemy(new EnemyInfo(30, 30, IsBuilding: true, Health: 600));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Equal(0, ScoutMoves(w, scout));
    }

    [Fact]
    public void ScoutStaysWhenMapExplored()
    {
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 3, 3, complete: true);
        int scout = w.AddVillager(5, 8);
        w.AddVillager(6, 8);
        ai.Tick(w, w, 0.1f, new AiContext(1));
        // Alles erkundet: nichts mehr zu erkunden, und die Ecke des Gegners kennt er nicht
        Assert.Equal(0, ScoutMoves(w, scout));
    }

    // Bugliste 2026-12-22-2, Fehler 1: war nichts mehr zu erkunden, stand der Scout bis zum Ende
    // untätig in der Kartenecke - er war von jeder Arbeit ausgenommen.

    [Fact]
    public void ScoutWorksAgainWhenMapExplored()
    {
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 3, 3, complete: true);
        int scout = w.AddVillager(5, 8);
        w.AddVillager(6, 8);
        w.AddSource(Resource.Food, 7, 9);
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"gather({scout},7,9)", w.Log);
    }

    [Fact]
    public void ScoutWorksAgainAfterTooManyUnreachableTargets()
    {
        // Wie auf der Wiking-Karte: jenseits des Wassers liegt alles im Nebel, er kommt nirgends hin
        var (w, scout) = ScoutWorld(12);
        w.AddSource(Resource.Food, 7, 9);
        var ctx = new AiContext(1);
        for (int i = 0; i < EconomyAi.ScoutMaxFails; i++)
            ai.Tick(w, w, 0.5f, ctx);
        Assert.Equal(EconomyAi.ScoutMaxFails, ScoutMoves(w, scout));
        Assert.DoesNotContain($"gather({scout},7,9)", w.Log);
        for (int i = 0; i < 5; i++)
            ai.Tick(w, w, 0.5f, ctx);
        Assert.Equal(EconomyAi.ScoutMaxFails, ScoutMoves(w, scout));
        Assert.Contains($"gather({scout},7,9)", w.Log);
        Assert.DoesNotContain(w.Log, l => l.StartsWith("move(") && !l.StartsWith($"move({scout},"));   // kein neuer Scout
    }

    [Fact]
    public void ScoutKeepsExploringWhenATargetSucceedsInBetween()
    {
        var (w, scout) = ScoutWorld(12);
        w.AddSource(Resource.Food, 7, 9);
        var ctx = new AiContext(1);
        for (int i = 0; i < EconomyAi.ScoutMaxFails - 5; i++)
            ai.Tick(w, w, 0.5f, ctx);
        // Das letzte Ziel ist erkundet: die Zählung der Fehlschläge beginnt von vorn
        var ziel = w.Log.Last(l => l.StartsWith($"move({scout},")).Split('(', ',', ')');
        w.MarkExplored(int.Parse(ziel[2]), int.Parse(ziel[3]));
        for (int i = 0; i < 20; i++)
            ai.Tick(w, w, 0.5f, ctx);
        Assert.DoesNotContain($"gather({scout},7,9)", w.Log);
        Assert.Equal(EconomyAi.ScoutMaxFails - 5 + 20, ScoutMoves(w, scout));
    }

    // --- Erst das eigene Dorf erkunden (Bugliste 2026-12-22, Fehler 1): auf Ägypten liegt der
    // Start-Palmenhain 11 bis 14 Kacheln vor dem Stadtzentrum, knapp außerhalb der Startsicht.
    // Der Scout lief zur nächsten Nebelkachel bei sich, am Kartenrand entlang, und kam nie zurück;
    // die KI fand kein Holz und baute weder Haus noch Holzlager.

    /// <summary>Eine erkundete Welt mit Stadtzentrum bei (3, 3) (Mitte (5, 5)); nur die
    /// angegebenen Kacheln liegen im Nebel. Der Scout steht bei (sx, sy), ein zweiter Dorfbewohner
    /// bei (6, 8).</summary>
    static (FakeWorld W, int Scout) FogWorld(int sx, int sy, params (int X, int Y)[] nebel)
    {
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 3, 3, complete: true);
        foreach (var (x, y) in nebel)
            w.MarkNotExplored(x, y);
        int scout = w.AddVillager(sx, sy);
        w.AddVillager(6, 8);
        return (w, scout);
    }

    [Fact]
    public void ScoutExploresAroundHomeFirst()
    {
        // (40, 8) liegt dem Scout am nächsten, (5, 20) aber 15 Kacheln von der Dorfmitte
        var (w, scout) = FogWorld(30, 8, (40, 8), (5, 20));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"move({scout},5,20)", w.Log);
        Assert.Equal(1, ScoutMoves(w, scout));
    }

    [Fact]
    public void ScoutRoamsOnceHomeIsExplored()
    {
        // (5, 22) liegt 17 Kacheln von der Dorfmitte: außerhalb des Heimquadrats, also gilt
        // wieder die nächste Nebelkachel beim Scout
        var (w, scout) = FogWorld(30, 8, (40, 8), (5, 22));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"move({scout},40,8)", w.Log);
    }

    [Fact]
    public void ScoutHomeSearchStaysOnMap()
    {
        // Jenseits des Kartenrands meldet das Spiel „unerkundet" - dorthin darf er nie laufen
        var (w, scout) = FogWorld(5, 8, (-3, 5), (5, -2), (5, 20));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"move({scout},5,20)", w.Log);
        Assert.DoesNotContain(w.Log, l => l.StartsWith($"move({scout},-") || l.Contains(",-"));
    }

    // Nur solange beim Dorf kein Holz bekannt ist: sonst fände er das feindliche Dorf später, und
    // Spartas erste Welle (sie braucht ein gesichtetes Gebäude) käme zwei Minuten später
    // (Messung 2026-12-22, tools/ai-pruefung stufen, Saat 100 und 200).

    [Fact]
    public void ScoutRoamsWhenWoodKnownNearHome()
    {
        var (w, scout) = FogWorld(30, 8, (40, 8), (5, 20));
        w.AddSource(Resource.Wood, 8, 8);     // erkundet, 3 Kacheln von der Dorfmitte
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"move({scout},40,8)", w.Log);
    }

    [Fact]
    public void ScoutExploresHomeWhileNearbyWoodUnexplored()
    {
        var (w, scout) = FogWorld(30, 8, (40, 8), (5, 20), (12, 12));
        w.AddSource(Resource.Wood, 12, 12);   // im Nebel: noch unbekannt
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"move({scout},12,12)", w.Log);
    }

    // --- Ziel der Angriffswelle (K9, Nutzer 2026-10-11: "eventuell sollte der Gegner nicht
    // direkt das Dorfzentrum angreifen, sondern das erste Gebäude, das er sieht").

    /// <summary>Eine Welt mit eigenem Stadtzentrum bei (3, 3) und sechs untätigen Soldaten
    /// bei (8, 8) - genug für eine Welle (RaidMinSoldiers 5, eine Heimwache).</summary>
    static (FakeWorld W, List<int> Soldiers) RaidWorld()
    {
        var w = new FakeWorld { Resources = new ResourceVector(0, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 3, 3, complete: true);
        var soldiers = Enumerable.Range(0, 6).Select(_ => w.AddSoldier(8, 8)).ToList();
        return (w, soldiers);
    }

    [Fact]
    public void RaidTargetsNearestBuildingNotTownCenter()
    {
        var (w, soldiers) = RaidWorld();
        w.AddEnemy(new EnemyInfo(50, 50, IsBuilding: true, Health: 2400, IsTownCenter: true));
        w.AddEnemy(new EnemyInfo(30, 30, IsBuilding: true, Health: 550));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"attack({soldiers[0]},30,30)", w.Log);
        Assert.DoesNotContain(w.Log, l => l.StartsWith("attack(") && l.EndsWith(",50,50)"));
    }

    [Fact]
    public void RaidPrefersBuildingOverUnit()
    {
        var (w, soldiers) = RaidWorld();
        w.AddEnemy(new EnemyInfo(25, 25, IsBuilding: false, Health: 25));
        w.AddEnemy(new EnemyInfo(40, 40, IsBuilding: true, Health: 550));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"attack({soldiers[0]},40,40)", w.Log);
        Assert.DoesNotContain(w.Log, l => l.StartsWith("attack(") && l.EndsWith(",25,25)"));
    }

    [Fact]
    public void RaidAvoidsArmedBuildingWhenAnotherVisible()
    {
        // F1: Wachtürme, Stadtzentren und Burgen schießen zurück (IsArmed) —
        // die Welle weicht ihnen aus, solange es ein anderes sichtbares Gebäude gibt
        var (w, soldiers) = RaidWorld();
        w.AddEnemy(new EnemyInfo(30, 30, IsBuilding: true, Health: 2400, IsTownCenter: true, IsArmed: true));
        w.AddEnemy(new EnemyInfo(45, 45, IsBuilding: true, Health: 550));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"attack({soldiers[0]},45,45)", w.Log);
        Assert.DoesNotContain(w.Log, l => l.StartsWith("attack(") && l.EndsWith(",30,30)"));
    }

    [Fact]
    public void RaidAttacksArmedBuildingWhenItIsTheOnlyTarget()
    {
        // Nur bewehrte Gebäude sichtbar: die Welle zieht trotzdem dagegen —
        // meiden heißt nicht weglassen
        var (w, soldiers) = RaidWorld();
        w.AddEnemy(new EnemyInfo(30, 30, IsBuilding: true, Health: 2400, IsTownCenter: true, IsArmed: true));
        w.AddEnemy(new EnemyInfo(50, 50, IsBuilding: true, Health: 550, IsArmed: true));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"attack({soldiers[0]},30,30)", w.Log);
    }

    [Fact]
    public void RaidTargetsNearestUnitWhenNoBuildingVisible()
    {
        // Bis K9 lieferte FirstOrDefault(e => e.IsTownCenter) auf dem Struct EnemyInfo ohne
        // sichtbares Stadtzentrum default, also (0, 0): die Welle zog in die Ecke oben links,
        // wo das Stadtzentrum des Spielers steht - ohne es je gesehen zu haben
        var (w, soldiers) = RaidWorld();
        w.AddEnemy(new EnemyInfo(40, 40, IsBuilding: false, Health: 25));
        w.AddEnemy(new EnemyInfo(30, 30, IsBuilding: false, Health: 25));
        ai.Tick(w, w, 0.1f, new AiContext(1));
        Assert.Contains($"attack({soldiers[0]},30,30)", w.Log);
    }
}
