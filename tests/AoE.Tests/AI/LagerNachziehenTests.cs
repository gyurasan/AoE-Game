using AoE.Core.Ai;
using AoE.Core.Economy;
using AoE.Core.Entities;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Bugliste 2026-12-20, Punkt 2: die KI baute jedes Lager nur einmal. Hat keines der fertigen Lager einer
/// Art mehr eine Quelle in <see cref="EconomyAi.CampReach"/> Kacheln, kommt ein weiteres an die nächste
/// Quelle bis <see cref="EconomyAi.FarAnchorRadius"/> Kacheln vom Stadtzentrum, höchstens
/// <see cref="EconomyAi.MaxCampsPerType"/> je Art. Untätige Dorfbewohner ohne Quelle in ihrer Nähe suchen
/// auch rund um die eigenen Lager - einmal je Takt und Rohstoff.
/// </summary>
public class LagerNachziehenTests
{
    // Stadtzentrum (10,10), Mitte (12,12); Holz 500, Nahrung reichlich (kein Feld), kein Haus nötig
    private static FakeWorld Dorf(int holz = 500)
    {
        var w = new FakeWorld { Width = 80, Height = 64, PopulationCount = 10, PopulationCapacity = 60,
                                Resources = new ResourceVector(5000, holz, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        for (int i = 0; i < 3; i++) w.AddVillager(12, 12);
        return w;
    }

    private static List<string> Tick(FakeWorld w)
    {
        new EconomyAi(AiProfile.Standard).Tick(w, w, 0.1f, new AiContext(1));
        return w.Log;
    }

    private static bool BautLager(List<string> log, out int x)
    {
        var zeile = log.FirstOrDefault(l => l.StartsWith("build(LumberCamp,"));
        x = zeile is null ? -1 : int.Parse(zeile.Split(',')[1]);
        return zeile is not null;
    }

    [Fact]
    public void Die_Werte()
    {
        Assert.Equal(10, EconomyAi.CampReach);
        Assert.Equal(60, EconomyAi.FarAnchorRadius);
        Assert.Equal(4, EconomyAi.MaxCampsPerType);
    }

    [Fact]
    public void Erstes_Lager_wie_bisher_nur_nahe_am_Stadtzentrum()
    {
        var nah = Dorf();
        nah.AddSource(Resource.Wood, 20, 12);
        Assert.True(BautLager(Tick(nah), out _));

        var fern = Dorf();
        fern.AddSource(Resource.Wood, 35, 12);    // 23 Kacheln: weiter als AnchorSearchRadius
        Assert.False(BautLager(Tick(fern), out _));
    }

    [Fact]
    public void Neues_Lager_wenn_das_alte_kein_Holz_mehr_hat()
    {
        var w = Dorf();
        w.AddBuilding(BuildingType.LumberCamp, 14, 10, complete: true);   // Mitte (16,12)
        w.AddSource(Resource.Wood, 50, 12);                               // 34 vom Lager, 38 vom Zentrum
        Assert.True(BautLager(Tick(w), out int x), string.Join(" ", w.Log));
        Assert.True(x >= 40, $"das neue Lager steht bei x={x}, erwartet an der Quelle (50,12)");
    }

    [Fact]
    public void Kein_neues_Lager_solange_ein_altes_Holz_hat()
    {
        var w = Dorf();
        w.AddBuilding(BuildingType.LumberCamp, 14, 10, complete: true);   // Mitte (16,12)
        w.AddSource(Resource.Wood, 24, 12);                               // 8 vom Lager
        Assert.False(BautLager(Tick(w), out _));
    }

    [Fact]
    public void Nicht_waehrend_ein_Lager_im_Bau_ist()
    {
        var w = Dorf();
        w.AddBuilding(BuildingType.LumberCamp, 14, 10, complete: true);
        w.AddBuilding(BuildingType.LumberCamp, 30, 30, complete: false);
        w.AddSource(Resource.Wood, 50, 12);
        Assert.False(BautLager(Tick(w), out _));
    }

    [Fact]
    public void Hoechstens_vier_Lager_je_Art()
    {
        var w = Dorf();
        foreach (var (x, y) in new[] { (14, 10), (14, 30), (24, 30), (34, 30) })
            w.AddBuilding(BuildingType.LumberCamp, x, y, complete: true);
        w.AddSource(Resource.Wood, 50, 12);
        Assert.False(BautLager(Tick(w), out _));
    }

    [Fact]
    public void Hoechstens_sechzig_Kacheln_vom_Stadtzentrum()
    {
        var w = Dorf();
        w.AddBuilding(BuildingType.LumberCamp, 14, 10, complete: true);
        w.AddSource(Resource.Wood, 62, 12);                               // 50 vom Zentrum, wie auf Ägypten gemessen
        Assert.True(BautLager(Tick(w), out _));

        var fern = Dorf();
        fern.AddBuilding(BuildingType.LumberCamp, 14, 10, complete: true);
        fern.AddSource(Resource.Wood, 75, 12);                            // 63 vom Zentrum
        Assert.False(BautLager(Tick(fern), out _));
    }

    [Fact]
    public void Untaetige_finden_Holz_am_fernen_Lager()
    {
        var w = Dorf(holz: 50);                                           // zu wenig für ein Lager
        w.AddBuilding(BuildingType.LumberCamp, 46, 10, complete: true);   // Mitte (48,12)
        w.AddSource(Resource.Wood, 50, 12);                               // 38 von den Dorfbewohnern
        Assert.Contains(Tick(w), l => l.StartsWith("gather(") && l.EndsWith(",50,12)"));
    }

    [Fact]
    public void Ohne_Lager_bleibt_es_wie_bisher()
    {
        var w = Dorf(holz: 50);
        w.AddSource(Resource.Wood, 50, 12);
        Assert.DoesNotContain(Tick(w), l => l.StartsWith("gather("));
    }

    [Fact]
    public void Die_Suche_an_den_Lagern_kostet_je_Takt_wenig()
    {
        // 20 Untätige; je vier Lager jeder Art, nur das letzte Holzlager hat Holz in der Nähe
        var w = new FakeWorld { Width = 80, Height = 64, PopulationCount = 20, PopulationCapacity = 60,
                                Resources = new ResourceVector(5000, 0, 0, 0) };
        w.AddBuilding(BuildingType.TownCenter, 10, 10, complete: true);
        for (int i = 0; i < 20; i++) w.AddVillager(12, 12);
        foreach (var (x, y) in new[] { (14, 30), (24, 30), (34, 30), (46, 10) })
            w.AddBuilding(BuildingType.LumberCamp, x, y, complete: true);
        foreach (var (x, y) in new[] { (14, 40), (24, 40), (34, 40), (44, 40) })
            w.AddBuilding(BuildingType.MiningCamp, x, y, complete: true);
        foreach (var (x, y) in new[] { (14, 50), (24, 50), (34, 50), (44, 50) })
            w.AddBuilding(BuildingType.Mill, x, y, complete: true);
        w.AddSource(Resource.Wood, 50, 12);
        Tick(w);
        Assert.InRange(w.Log.Count(l => l.StartsWith("gather(") && l.EndsWith(",50,12)")), 19, 20);
        Assert.InRange(w.SourceQueries, 1, 2000);
    }
}
