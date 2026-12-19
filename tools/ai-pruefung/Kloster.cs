// Kloster: zwei Computergegner (Normal gegen Sparta) auf Karten mit Reliquien (F16). Beide beginnen in der
// Ritterzeit mit einem Lager für die ersten Gebäude, sonst wie im Spiel. Verlangt über alle Karten:
//   * jede Seite baut ein Kloster und bildet Mönche aus, sobald ihre Armee eine Minute lang stark genug
//     ist (AiProfile.AgeUpArmy) - wer nur um sein Leben kämpft, stellt keine auf
//   * mindestens eine Reliquie kommt in ein Kloster, und es wird geheilt und bekehrt
//   * die Spielstände bleiben gültig: eine Reliquie ist immer entweder am Boden, getragen oder im Kloster
//
//   dotnet run --project tools/ai-pruefung -- kloster [minuten] [karten N] [seed S]
using System.Reflection;
using AoE.Core.Ai;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using Age = AoE.Core.Economy.Age;
using BuildingType = AoE.Core.Entities.BuildingType;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

static class Kloster
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Type T = typeof(RTSGameplayScreen);

    sealed class Seite
    {
        public double KlosterAb = -1, MoenchAb = -1, ReliquieAb = -1;
        public int MaxMoenche, Geheilt, Bekehrt, ImKloster, MitArmee;
    }

    static int Zahl(string[] args, string name, int sonst)
    {
        int i = Array.IndexOf(args, name);
        return i >= 0 && i + 1 < args.Length && int.TryParse(args[i + 1], out int n) ? n : sonst;
    }

    public static int Run(string[] args)
    {
        int minuten = args.Length > 1 && int.TryParse(args[1], out int m) ? m : 20;
        int karten = Zahl(args, "karten", 3), seed = Zahl(args, "seed", 100);
        var verstoesse = new List<string>();
        int reliquien = 0, geheilt = 0, bekehrt = 0;
        for (int k = 1; k <= karten; k++)
        {
            TileMap.TestSeed = seed + k;
            var seiten = Spiel(k, minuten, verstoesse);
            reliquien += seiten.Sum(s => s.ImKloster);
            geheilt += seiten.Sum(s => s.Geheilt);
            bekehrt += seiten.Sum(s => s.Bekehrt);
        }
        if (reliquien == 0) verstoesse.Add("keine Reliquie kam in ein Kloster");
        if (geheilt == 0) verstoesse.Add("kein Mönch hat geheilt");
        if (bekehrt == 0) verstoesse.Add("kein Mönch hat bekehrt");
        if (verstoesse.Count > 0)
        {
            Console.WriteLine($"\nNICHT ERFÜLLT ({verstoesse.Count}):");
            foreach (var v in verstoesse)
                Console.WriteLine("  - " + v);
            return 1;
        }
        Console.WriteLine($"\nKloster-KI stimmt ({karten} Karten, je {minuten} min).");
        return 0;
    }

    static Seite[] Spiel(int karte, int minuten, List<string> verstoesse)
    {
        var screen = new RTSGameplayScreen(MapSize.Standard);
        var dims = MapSizes.Dimensions(MapSize.Standard, 16f / 9f);
        var map = new TileMap(dims.Width, dims.Height, 32, MapSettings.ForSize(MapSize.Standard));
        map.PlaceRelics();
        var units = map.Units;
        var p1 = new Player(0, "P1", "Briten");
        var p2 = new Player(1, "P2", "Azteken");
        foreach (var u in units)
            (u.OwnerId == 0 ? p1 : p2).AddUnit(u);
        void Set(string name, object wert) => (T.GetField(name, F)
            ?? throw new InvalidOperationException($"Feld {name} nicht gefunden")).SetValue(screen, wert);
        object? Call(string name, params object[] a)
            => (T.GetMethods(F).FirstOrDefault(x => x.Name == name && x.GetParameters().Length == a.Length)
                ?? throw new InvalidOperationException($"Methode {name} nicht gefunden")).Invoke(screen, a);
        Set("tileMap", map);
        Set("gatherWorld", new TileMapGatherWorld(map));
        Set("player1", p1);
        Set("player2", p2);
        Set("units", units);
        foreach (var p in new[] { p1, p2 })
        {
            foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
                p.Resources.Add(r, 5000);
            while (p.Ages.Current < Age.Castle)
            {
                p.Ages.TryStart(p.Resources);
                p.Ages.Update(1000f);
            }
        }
        map.UpdateFogOfWarForPlayer(0, units);
        map.UpdateFogOfWarForPlayer(1, units);
        Call("UpdatePopulationLimits");
        var seiten = new[] { new Seite(), new Seite() };
        screen.ActivateAi(new EconomyAi(AiProfile.Standard), owner: 0);
        screen.ActivateAi(new EconomyAi(AiProfile.Sparta), owner: 1);
        Console.WriteLine($"  Karte {karte} (Saat {TileMap.TestSeed}), {map.Width}×{map.Height}, {map.Relics.Count} Reliquien: "
                          + string.Join(" ", map.Relics.Select(r => $"({r.X},{r.Y})")));

        const float dt = 1f / 60f;
        double zeit = 0, nebel = 0, probe = 0;
        int minute = 0;
        var besitzer = units.ToDictionary(u => u, u => u.OwnerId);
        bool laeuft = true;
        while (minute < minuten && laeuft)
        {
            zeit += dt;
            Set("_gameSeconds", zeit);
            var gt = new GameTime(TimeSpan.FromSeconds(zeit), TimeSpan.FromSeconds(dt));
            Call("UpdateSheepClaims");
            Call("UpdateUnits", gt);
            Call("UpdatePopulationLimits");
            Call("UpdateTraining", dt);
            Call("UpdateResearch", dt);
            Call("UpdateAges", dt);
            Call("UpdateConstruction", dt);
            Call("UpdateRepair", dt);
            map.Market.Update(dt);
            map.RegrowCrop(dt);
            map.RegrowGrass(dt);
            map.UpdateSheep(dt); map.UpdateDeer(dt, units); map.UpdateRabbits(dt); map.UpdateSpoilage(dt);
            nebel -= dt;
            if (nebel <= 0)
            {
                nebel = 0.25;
                map.UpdateFogOfWarForPlayer(0, units);
                map.UpdateFogOfWarForPlayer(1, units);
            }
            Call("DrainOrders");
            screen.Agents[0].Tick(dt);
            screen.Agents[1].Tick(dt);

            probe -= dt;
            if (probe <= 0)
            {
                probe = 0.5;
                foreach (var r in map.Relics)
                    if (r.Carrier != null && (r.Home != null || r.Carrier.State == UnitState.Dead || r.Carrier.Relic != r)
                        || r.Home != null && !map.Buildings.Contains(r.Home))
                        verstoesse.Add($"Karte {karte}: Reliquie bei ({r.X},{r.Y}) in ungültigem Zustand nach {zeit / 60:0.0} min");
                foreach (var u in units)
                {
                    if (besitzer.TryGetValue(u, out int alt) && alt != u.OwnerId)
                        seiten[u.OwnerId].Bekehrt++;
                    besitzer[u] = u.OwnerId;
                    if (u.State == UnitState.Healing)
                        seiten[u.OwnerId].Geheilt++;
                }
                for (int o = 0; o < 2; o++)
                {
                    var s = seiten[o];
                    int moenche = units.Count(u => u.OwnerId == o && u.Type == UnitType.Monk);
                    if (s.KlosterAb < 0 && map.Buildings.Any(b => b.OwnerId == o && b.IsComplete && b.Core.BuildingType == BuildingType.Monastery))
                        s.KlosterAb = zeit;
                    if (s.MoenchAb < 0 && moenche > 0) s.MoenchAb = zeit;
                    var profil = o == 0 ? AiProfile.Standard : AiProfile.Sparta;
                    if (s.KlosterAb >= 0 && units.Count(u => u.OwnerId == o && u.State != UnitState.Dead
                            && u.Type is not (UnitType.Villager or UnitType.Monk)) >= profil.AgeUpArmy)
                        s.MitArmee++;
                    s.MaxMoenche = Math.Max(s.MaxMoenche, moenche);
                    s.ImKloster = map.Relics.Count(r => r.Home?.OwnerId == o);
                    if (s.ReliquieAb < 0 && s.ImKloster > 0) s.ReliquieAb = zeit;
                }
                laeuft = new[] { 0, 1 }.All(o => map.Buildings.Any(b => b.OwnerId == o && b.Core.BuildingType == BuildingType.TownCenter));
            }
            if (zeit >= (minute + 1) * 60)
                minute++;
        }
        string M(double s) => s < 0 ? "nie" : $"{s / 60:0.0} min";
        for (int o = 0; o < 2; o++)
        {
            var s = seiten[o];
            string wer = $"Karte {karte}, {(o == 0 ? "Normal" : "Sparta")}";
            int dorf = units.Count(u => u.OwnerId == o && u.Type == UnitType.Villager);
            Console.WriteLine($"    {wer} nach {zeit / 60:0.0} min: Kloster {M(s.KlosterAb)}, 1. Mönch {M(s.MoenchAb)}, höchstens {s.MaxMoenche} Mönche, "
                + $"{s.ImKloster} Reliquien im Kloster (ab {M(s.ReliquieAb)}), {s.Geheilt / 2} s geheilt, {s.Bekehrt} bekehrt; {s.MitArmee / 2} s mit genug Soldaten, "
                + $"{dorf} Dorfbewohner, {units.Count(u => u.OwnerId == o) - dorf} andere");
            if (minute >= minuten && s.KlosterAb < 0) verstoesse.Add($"{wer}: kein Kloster in {minuten} min");
            if (s.MitArmee > 120 && s.MoenchAb < 0) verstoesse.Add($"{wer}: kein Mönch in {minuten} min trotz {s.MitArmee / 2} s mit genug Soldaten");
        }
        return seiten;
    }
}
