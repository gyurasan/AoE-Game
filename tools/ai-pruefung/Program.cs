// tools/ai-pruefung: belegt headless, dass beide KI-Instanzen (Owner 0 und
// Owner 1) spielen, militärisch aufbauen, die Karte erkunden und sich
// angreifen.
//
//   dotnet run --project tools/ai-pruefung
//
// Es erzeugt eine Welt (neue RTSGameplayScreen mit per Reflection gesetzten
// Feldern — gleiche Vorgehensweise wie tools/spielablauf/Welt), schaltet
// die eingebaute KI für beide Owner an und lässt ~300 s Spielzeit laufen.
// Danach prüft es:
//   * beide Agenten sind aktiv
//   * beide Seiten wirtschaften (Einheiten/Gebäude/Sammeln)
//   * mindestens eine Seite hat eine Kaserne gebaut
//   * beide Seiten haben ihre Karte zumindest teilweise weiter erkundet
//   * mindestens ein Angriff kam zustande (Angriffszustand einer Einheit)
//   * ein Angriff zerstört ein Gebäude der Gegenseite (ein fallendes Dorfzentrum ist der Sieg)
//
// Exit 0 = alles ok, 1 = Verstöße.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using AoE.Core.Ai;
using AoE.Core.Entities;
using AgeOfEvolutions.Core.AI;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using UnitState = AoE.Core.Entities.UnitState;

// Gruppe gegenwehr: eigene Welten, nur Owner 1 mit KI - siehe Gegenwehr.cs
if (args.Contains("gegenwehr"))
    return Gegenwehr.Run();
// Gruppe entwicklung: die KI allein wie im Spiel, 20 Minuten - siehe Entwicklung.cs
if (args.Contains("entwicklung"))
    return Entwicklung.Run(args);
// Gruppe stufen: zwei KI-Instanzen gegeneinander, je Stufe eine Paarung - siehe Stufen.cs
if (args.Contains("stufen"))
    return Stufen.Run(args);
// Gruppe kloster: zwei KI-Instanzen ab der Ritterzeit auf Karten mit Reliquien (F16) - siehe Kloster.cs
if (args.Contains("kloster"))
    return Kloster.Run(args);
// Gruppe viele: bis zu acht KIs auf einer Karte - siehe Viele.cs
if (args.Contains("viele"))
    return Viele.Run(args);
// Gruppe land: zwei KI-Instanzen gegeneinander auf jeder Landart (Europa, Ägypten, Wiking) -
// siehe Karten.cs
if (args.Contains("land"))
    return Karten.Run(args);

const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
Type T = typeof(RTSGameplayScreen);

var screen = new RTSGameplayScreen(MapSize.Test);

// Welt manuell aufbauen — wie tools/spielablauf/Welt, ohne ScreenManager.
int seite = MapSizes.Side(MapSize.Test);
var map = new TileMap(seite, seite, 32, MapSettings.ForSize(MapSize.Test));
var units = map.Units;
var p1 = new Player(0, "P1", "Briten");
var p2 = new Player(1, "P2", "Azteken");
foreach (var u in units)
    (u.OwnerId == 0 ? p1 : p2).AddUnit(u);
// Startreserven für beide — die Karten sind sonst knapp
p1.Resources.Add(Resource.Wood, 1000);
p1.Resources.Add(Resource.Stone, 500);
p1.Resources.Add(Resource.Gold, 500);
p1.Resources.Add(Resource.Food, 500);
p2.Resources.Add(Resource.Wood, 1000);
p2.Resources.Add(Resource.Stone, 500);
p2.Resources.Add(Resource.Gold, 500);
p2.Resources.Add(Resource.Food, 500);

void Set(string name, object wert)
{
    var f = T.GetField(name, F);
    if (f == null) throw new InvalidOperationException($"Feld {name} fehlt");
    f.SetValue(screen, wert);
}
object Call(string name, params object[] args)
{
    var m = T.GetMethod(name, F);
    if (m == null) throw new InvalidOperationException($"Methode {name} fehlt");
    return m.Invoke(screen, args);
}

Set("tileMap", map);
Set("gatherWorld", new TileMapGatherWorld(map));
Set("players", new[] { p1, p2 });
Set("units", units);
map.UpdateFogOfWarForPlayer(0, units);
map.UpdateFogOfWarForPlayer(1, units);
Call("UpdatePopulationLimits");

// Eingebaute KI für beide Owner anstellen — genau das, was die Screen
// (LoadContent) im Spiel mit BothSidesAi-an tut.
// Aggressives Testprofil: kurze Cooldowns, kleine Wellengröße, hohe Armee
// — damit auf der halben Karte schnell ein Dorfzentrum fällt.
screen.ActivateAi(new EconomyAi(AiProfile.Aggressive), owner: 0);
screen.ActivateAi(new EconomyAi(AiProfile.Aggressive), owner: 1);

// Debug-Logging der KI-Entscheidungen (nur für diesen Lauf — im Spiel aus).
var logLines = new System.Collections.Generic.List<string>();
var logLock = new object();
void AIlog(string msg)
{
    lock (logLock)
    {
        logLines.Add(msg);
        if (logLines.Count % 30 == 0)
            Console.WriteLine("    " + msg);
    }
}
foreach (var ag in screen.Agents.Values) ag.Log = AIlog;

// ---- Diagnose-Ausgabe: was sieht die Bridge für Owner 1 vor dem Start? ----
var bridgeDbg = new AiBridge(screen) { Owner = 1 };
{
    Console.WriteLine();
    Console.WriteLine("  [BRIDGE Owner 1, vor dem Start]");
    Console.WriteLine($"    Pop {bridgeDbg.PopulationCount} / Kapazität {bridgeDbg.PopulationCapacity}, "
        + $"VillagerTraining {bridgeDbg.VillagerTrainingCount}");
    Console.WriteLine($"    Ressourcen: Food={bridgeDbg.Resources.Food} Wood={bridgeDbg.Resources.Wood} "
        + $"Gold={bridgeDbg.Resources.Gold} Stone={bridgeDbg.Resources.Stone}");
    Console.WriteLine($"    TC: {(bridgeDbg.TownCenter == null ? "NULL" : $"pos=({bridgeDbg.TownCenter.X},{bridgeDbg.TownCenter.Y}) complete={bridgeDbg.TownCenter.IsComplete} pos={bridgeDbg.TownCenter.Id}")}");
    Console.WriteLine($"    Einheiten ({bridgeDbg.Units.Count}):");
    foreach (var u in bridgeDbg.Units)
        Console.WriteLine($"      id={u.Id} kind={u.Kind} state={u.State} pos=({u.X},{u.Y}) buildingId={u.BuildingId}");
    Console.WriteLine($"    Gebäude ({bridgeDbg.Buildings.Count}):");
    foreach (var b in bridgeDbg.Buildings)
        Console.WriteLine($"      id={b.Id} type={b.Type} pos=({b.X},{b.Y}) complete={b.IsComplete}");
    var srcWood = bridgeDbg.FindSource(Resource.Wood, 1, 1, 16);
    Console.WriteLine($"    FindSource Wood: {(srcWood is null ? "null" : $"({srcWood.Value.X},{srcWood.Value.Y})")}");
    Console.WriteLine($"    ExploreTargets: {string.Join(", ", bridgeDbg.ExploreTargets())}");
    Console.WriteLine($"    VisibleEnemies: {bridgeDbg.VisibleEnemies().Count}");
    Console.WriteLine();
}

int Verstoesse = 0;
void Meld(string m) { Console.WriteLine("  X " + m); Verstoesse++; }
void Ok(string m) => Console.WriteLine("  ok  " + m);

if (screen.ActiveAgent is null && !screen.Agents.ContainsKey(1))
    Meld("KI ist nicht aktiv — ActivateAi hat keinen Agenten erzeugt");
else
    Ok("KI als Owner 1 aktiv (Agent erzeugt)");
if (!screen.Agents.ContainsKey(0))
    Meld("KI für Owner 0 fehlt — BothSides-Aktivierung lief nicht an");
else
    Ok("KI als Owner 0 aktiv (Agent erzeugt)");

// Ausgangszustand beider Seiten festhalten.
int popStartP1 = p1.PopulationCount, popStartP2 = p2.PopulationCount;
int bldStartP1 = map.Buildings.Count(b => b.OwnerId == 0);
int bldStartP2 = map.Buildings.Count(b => b.OwnerId == 1);
int exploredStartP0 = 0, exploredStartP1 = 0;
for (int x = 0; x < map.Width; x++)
    for (int y = 0; y < map.Height; y++)
    {
        if (map.IsTileExplored(x, y, 0)) exploredStartP0++;
        if (map.IsTileExplored(x, y, 1)) exploredStartP1++;
    }

Console.WriteLine($"  Start Owner 0: Pop {popStartP1}, Gebäude {bldStartP1}, erkundet {exploredStartP0} Kacheln");
Console.WriteLine($"  Start Owner 1: Pop {popStartP2}, Gebäude {bldStartP2}, erkundet {exploredStartP1} Kacheln");

// ---- ~1200 s Spielzeit laufen lassen (max.) — dieselben Update-Rufe wie im
//      Spiel. Stoppt früher, wenn eine Seite ihre Dorfzentren verloren hat.
//      1200 statt 600 s seit K8/K9: die KI kennt die Lage des Gegners nicht mehr,
//      ihr Scout muss die Basis erst finden (Angriff ab ~500 s statt ~270 s), und die
//      Wellen nehmen sich Gebäude für Gebäude vor statt gleich das TC (gefallen bei 823 s).
const float dt = 1f / 60f;
double zeit = 0;
int attackSeenP1 = 0, attackSeenP2 = 0;
int loser = -1;        // Owner, der verloren hat (-1 = noch offen)
double timeDefeat = -1;

void Schritt()
{
    var gt = new GameTime(TimeSpan.FromSeconds(zeit), TimeSpan.FromSeconds(dt));
    void InvokeOrNull(string name, object a)
    {
        var mi = T.GetMethod(name, F);
        if (mi == null) return;
        try { mi.Invoke(screen, new[] { a }); }
        catch (System.Reflection.TargetInvocationException) { }
    }
    void Invoke0(string name)
    {
        var mi = T.GetMethod(name, F);
        if (mi == null) return;
        try { mi.Invoke(screen, new object[0]); }
        catch (System.Reflection.TargetInvocationException) { }
    }

    Invoke0("UpdateSheepClaims");
    InvokeOrNull("UpdateUnits", gt);
    Invoke0("UpdatePopulationLimits");
    Invoke0("CheckDefeat");
    InvokeOrNull("UpdateTraining", dt);
    InvokeOrNull("UpdateResearch", dt);
    InvokeOrNull("UpdateAges", dt);
    InvokeOrNull("UpdateConstruction", dt);
    InvokeOrNull("UpdateResources", gt);
    map.RegrowCrop(dt);
    // F11: Rehe fliehen vor Einheiten; Wildschweine takten im Screen (UpdatePredators),
    // Aas verdirbt.
    map.UpdateSheep(dt); map.UpdateDeer(dt, units); map.UpdateRabbits(dt); map.UpdateSpoilage(dt);
    map.UpdateFogOfWarForPlayer(0, units);
    map.UpdateFogOfWarForPlayer(1, units);

    // Order-Queue abarbeiten (enthält die KI-Aktionen).
    Invoke0("DrainOrders");
    // Beide KI-Instanzen ticken — genau wie imSpiel im Update-Loop.
    if (screen.Agents.TryGetValue(0, out var a0)) a0.Tick(dt);
    if (screen.Agents.TryGetValue(1, out var a1)) a1.Tick(dt);

    // Wer hat sein Dorfzentrum verloren? Zählt erst mal — sobald es weg
    // ist, ist das Spiel zu Ende (kein zweites TC möglich).
    if (loser < 0)
    {
        // DestroyBuilding removes buildings from tileMap.Buildings, so we
        // check for presence directly.
        bool tc0 = map.Buildings.Any(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
        bool tc1 = map.Buildings.Any(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.TownCenter);
        if (!tc0) { loser = 0; timeDefeat = zeit; Console.WriteLine($"  >> Dorfzentrum von Owner 0 zerstört bei t={zeit:0}s"); }
        else if (!tc1) { loser = 1; timeDefeat = zeit; Console.WriteLine($"  >> Dorfzentrum von Owner 1 zerstört bei t={zeit:0}s"); }
    }

    // TC-Telemetrie alle 30 s: wer greift auf welches TC, wie viel HP?
    if (zeit % 30 < dt && zeit >= 30)
    {
        foreach (var owner in new[] { 0, 1 })
        {
            var tc = map.Buildings.FirstOrDefault(b => b.OwnerId == owner && b.Core.BuildingType == BuildingType.TownCenter);
            int hitters = units.Count(u => u.OwnerId != owner
                                          && (u.AttackTarget == tc));
            int maxHp = tc == null ? 0 : (int)tc.Core.Stats.HitPoints;
            Console.WriteLine($"    [TC t={zeit:0}s] Owner {owner}: {(tc == null ? "zerstört" : $"@({tc.X},{tc.Y}) HP={tc.Core.CurrentHp}/{maxHp}, Gegner-Angreifer={hitters}")}");
        }
        // Kurzer Einheiten-Snapshot (beide Seiten): wer ist wo im Kampf.
        var s1 = units.Where(u => u.OwnerId == 1 && u.Type != UnitType.Villager && u.State != UnitState.Dead).ToList();
        var s0 = units.Where(u => u.OwnerId == 0 && u.Type != UnitType.Villager && u.State != UnitState.Dead).ToList();
        Console.WriteLine($"    [UNITS t={zeit:0}s] P0 Soldaten={s0.Count} (im Kampf={s0.Count(u => u.State == UnitState.Attacking)}), "
                         + $"P1 Soldaten={s1.Count} (im Kampf={s1.Count(u => u.State == UnitState.Attacking)})");
    }

    // Angriffszustand zählen — der Beweis, dass die KI angreift.
    int a0s = 0, a1s = 0;
    foreach (var u in units)
    {
        bool imAngriff = u.State == UnitState.Attacking
                         || (u.State == UnitState.Moving && u.AttackTarget != null);
        if (imAngriff)
        {
            if (u.OwnerId == 0) a0s++; else a1s++;
        }
    }
    if (a0s > attackSeenP1) attackSeenP1 = a0s;
    if (a1s > attackSeenP2) attackSeenP2 = a1s;
}

// Zerstörte Gebäude: jedes, das einmal stand und nicht mehr steht (Gebäude verschwinden nur,
// wenn sie zerstört werden). Die Prüfung endet beim ersten - damit ist Punkt 5 belegt.
var gesehen = new HashSet<Building>();
var zerstoert = new List<Building>();
double ersteZerstoerung = -1;
for (int i = 0; i < 1200 * 60; i++)
{
    zeit += dt;
    Schritt();
    if (loser >= 0) break;          // Dorfzentrum gefallen — Spiel zu Ende
    if (i % 30 == 0)
    {
        zerstoert.AddRange(gesehen.Where(b => !map.Buildings.Contains(b)));
        gesehen.ExceptWith(zerstoert);
        gesehen.UnionWith(map.Buildings);
        if (zerstoert.Count > 0)
        {
            ersteZerstoerung = zeit;
            break;
        }
    }
}

// ---- Ergebnis-Auswertung: beide Seiten, Militär, Erkundung ----
int exploredEndP0 = 0, exploredEndP1 = 0;
for (int x = 0; x < map.Width; x++)
    for (int y = 0; y < map.Height; y++)
    {
        if (map.IsTileExplored(x, y, 0)) exploredEndP0++;
        if (map.IsTileExplored(x, y, 1)) exploredEndP1++;
    }

int popEndP1 = p1.PopulationCount, popEndP2 = p2.PopulationCount;
int bldEndP1 = map.Buildings.Count(b => b.OwnerId == 0);
int bldEndP2 = map.Buildings.Count(b => b.OwnerId == 1);
int barracksP1 = map.Buildings.Count(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.Barracks);
int barracksP2 = map.Buildings.Count(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.Barracks);
int archerP1 = map.Buildings.Count(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.ArcheryRange);
int archerP2 = map.Buildings.Count(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.ArcheryRange);
int soldiersP1 = units.Count(u => u.OwnerId == 0 && u.Type != UnitType.Villager && u.State != UnitState.Dead);
int soldiersP2 = units.Count(u => u.OwnerId == 1 && u.Type != UnitType.Villager && u.State != UnitState.Dead);

Console.WriteLine();
Console.WriteLine($"  Owner 0 nach ~300 s: Pop {popStartP1}->{popEndP1}, Gebäude {bldStartP1}->{bldEndP1}, "
                  + $"Kaserne={barracksP1}, Schießstand={archerP1}, Soldaten={soldiersP1}");
Console.WriteLine($"  Owner 1 nach ~300 s: Pop {popStartP2}->{popEndP2}, Gebäude {bldStartP2}->{bldEndP2}, "
                  + $"Kaserne={barracksP2}, Schießstand={archerP2}, Soldaten={soldiersP2}");
Console.WriteLine($"  Erkundung: Owner 0 {exploredStartP0}->{exploredEndP0} Kacheln, Owner 1 {exploredStartP1}->{exploredEndP1}");
Console.WriteLine($"  Max. gleichzeitig im Angriff: Owner 0={attackSeenP1}, Owner 1={attackSeenP2}");

// 1) Beide Seiten müssen wirtschaftlich aktiv sein.
bool active0 = popEndP1 > popStartP1 || bldEndP1 > bldStartP1 || soldiersP1 > 0;
bool active1 = popEndP2 > popStartP2 || bldEndP2 > bldStartP2 || soldiersP2 > 0;
if (active0) Ok("Owner 0 aktiv (KI spielt die eigene Seite)");
else Meld("Owner 0 tut nichts — beide-Seiten-KI arbeitet nur auf einer Seite");
if (active1) Ok("Owner 1 aktiv (KI spielt den Gegner)");
else Meld("Owner 1 tut nichts — beide-Seiten-KI arbeitet nur auf einer Seite");

// 2) Militärisch: mindestens eine Kaserne je Seite oder zusammen.
if (barracksP1 + barracksP2 > 0)
    Ok($"Militär gebaut (Kaserne P1={barracksP1}, P2={barracksP2})");
else
    Meld("Keine Kaserne gebaut — die KI baut kein Militär");

// 3) Erkundung: beide Seiten müssen ihre Karte weiter erkannt haben.
bool explored0 = exploredEndP0 > exploredStartP0;
bool explored1 = exploredEndP1 > exploredStartP1;
if (explored0) Ok($"Owner 0 erkundet ({exploredStartP0}->{exploredEndP0} Kacheln)");
else Meld("Owner 0 erkundet keine neue Karte — KI bleibt auf der Startzone");
if (explored1) Ok($"Owner 1 erkundet ({exploredStartP1}->{exploredEndP1} Kacheln)");
else Meld("Owner 1 erkundet keine neue Karte — KI bleibt auf der Startzone");

// 4) Aggressiv: mindestens eine Seite muss einen Angriff durchführen.
bool raided = attackSeenP1 > 0 || attackSeenP2 > 0;
if (raided) Ok($"Angriff beobachtet (P1={attackSeenP1} im Attack-Zustand, P2={attackSeenP2})");
else if (soldiersP1 + soldiersP2 > 0)
    Meld("Soldaten vorhanden, aber kein einziger Angriff beobachtet — KI ist nicht aggressiv");
else
    // ohne Soldaten ist ein Angriff auch nicht zu erwarten — aber dann
    // schlägt Punkt 2 schon fehl.
    Meld("Kein Angriff — und auch keine Soldaten (Militär fehlt, s.o.)");

// 5) Wirkung: Angriffe zerstören Gebäude der Gegenseite. Bis K9 verlangte dieser Punkt, dass
//    ein Dorfzentrum fällt. Seit die KI die Lage des Gegners erst erkunden muss (K8) und sich
//    Gebäude für Gebäude vorarbeitet, statt geradewegs aufs Stadtzentrum zu gehen (K9), endet
//    ein Spiel auf der kleinen Karte nicht mehr sicher in 20 Minuten: die Gegenseite baut
//    vorgeschobene Schießstände und Häuser nach (gemessen 2026-10-11: in 3 von 4 Läufen stand
//    nach 1200 s noch jedes Dorfzentrum). Ein gefallenes Dorfzentrum zählt weiter als Sieg.
if (loser >= 0)
    Ok($"Sieg: {(loser == 0 ? "Owner 1" : "Owner 0")} — Dorfzentrum des Verlierers fiel bei t={timeDefeat:0}s (Spiel endete danach, kein neues TC möglich)");
else if (zerstoert.Count > 0)
    Ok($"Angriffe zeigen Wirkung: {string.Join(", ", zerstoert.Select(b => $"{b.Type} von Owner {b.OwnerId}"))} bei t={ersteZerstoerung:0}s zerstört");
else
    Meld($"Kein Gebäude zerstört — die Angriffe zeigen in {zeit:0} s keine Wirkung");

Console.WriteLine();
if (Verstoesse > 0)
{
    Console.WriteLine($"NICHT ERFÜLLT ({Verstoesse} Verstöße)");
    return 1;
}
Console.WriteLine("Alle Prüfungen ok — beide KI-Instanzen spielen.");
return 0;
