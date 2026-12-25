"""Plan Inselerweiterung (docs/Plan-Inselerweiterung.md): trägt die Aufträge IE1 bis IE6 in tools/ollama-agent/tasks.json
ein; vorhandene IE* werden ersetzt. Aufruf aus dem Wurzelordner: python3 tools/ollama-agent/vorbereitet/inseln/eintragen.py"""
import json
import re
from pathlib import Path

HIER = Path(__file__).resolve().parent
WURZEL = HIER.parents[3]
BAU = "dotnet build AgeOfEvolutions/AgeOfEvolutions.DesktopGL/AgeOfEvolutions.DesktopGL.csproj -v q --nologo"
KERN = "dotnet build src/AoE.Core -v q --nologo"
TEST = "dotnet test tests/AoE.Tests/AoE.Tests.csproj --nologo -v q"
NEU = ("Rufe read_file und list_dir NICHT auf. Beginne gleich mit write_file. Nichts anderes ändern, danach sofort finish.")
KURZ = ("Rufe read_file und list_dir NICHT auf. Beginne gleich mit replace_in_file. Nichts anderes ändern, danach sofort "
        "finish.")

planner = (HIER / "geruest_OutpostPlanner.cs").read_text(encoding="utf-8")
outpost = (HIER / "geruest_AiOutpost.cs").read_text(encoding="utf-8")


def vertrag(methode: str) -> str:
    """Der Kommentarblock mit dem VERTRAG und die Signatur einer Methode aus dem AiOutpost-Gerüst."""
    m = re.search(r"((?:    ///[^\n]*\n)+)(    private [^\n]*\b" + methode + r"\([^\n]*\n)", outpost)
    assert m, methode
    return m.group(1) + m.group(2)


HILFEN = """In der Klasse gibt es schon (nicht neu schreiben, nur benutzen):
- Felder: _screen (RTSGameplayScreen; _screen.tileMap, _screen.units, _screen.CanPlace(owner, typ, Vector2),
  _screen.PlaceBuildingFor(owner, typ, Vector2, List<Unit>)), _ferry (AiFerry; IslandMap, IsWaiting(u),
  Request(u, x, y), Cancel(u)), _time, _failedUntil (Dictionary<int, float>), Active, Log, Owner.
- Methoden: OwnerPlayer (Player; .Resources.HasEnough(Dictionary)), Cell(u) (Point), RegionOf(u) (int),
  Aboard(u) (bool), HomeAmount(r, region), HasOutpost(r, home), Excluded() (HashSet<int>),
  Candidates(home, units) (List<TeamCandidate>), TryStart(), Advance(dt), Fail(reason).
- Klasse Expedition mit den Feldern Resource, Camp, Target, Site, Region, Team, Building, Age.
- OutpostPlanner (AoE.Core.Ai): Order, CampFor(r), NeedsOutpost(...), ChooseTarget(...), CampSite(...),
  PickTeam(...), Retry, Timeout, PlanInterval. BuildingRules (AoE.Core.Economy): CostOf(typ), SizeOf(typ).
- tileMap: Width, Height, GetTile(x, y) (Tile oder null; ResourceType, ResourceAmount), LandRegion(x, y),
  LandRegionAround(x, y), IsTileExplored(x, y, owner), Buildings (List<Building>; OwnerId, X, Y, Width, Height,
  IsComplete, Core.BuildingType).
- Unit: State (UnitState; tot heißt State == UnitState.Dead, es gibt kein IsDead), OwnerId, Type, Position, IsShip,
  Passengers. ChooseTarget und CampSite liefern (int X, int Y)? - erst auf null prüfen, dann .Value.X und .Value.Y."""

auftraege = [
    {
        "id": "IE1", "title": "Inselerweiterung 1: OutpostPlanner - wann, wohin, wo und wer",
        "allow_write": ["src/AoE.Core/Ai/OutpostPlanner.cs"],
        "verify": [KERN, TEST + ' --filter "FullyQualifiedName~OutpostPlannerTests"'],
        "prompt": "Aufgabe IE1: Lege mit write_file die neue Datei src/AoE.Core/Ai/OutpostPlanner.cs an. Übernimm das Gerüst "
                  "unten wörtlich (Kommentare, Namen, Signaturen, Konstanten, enum und record struct) und ersetze nur die "
                  "Zeilen throw new NotImplementedException(); durch Code nach dem VERTRAG darüber. Keine weiteren "
                  "öffentlichen Methoden, private Hilfen sind erlaubt.\n\nGERÜST:\n" + planner + "\n" + NEU,
    },
    {
        "id": "IE2", "title": "Inselerweiterung 2: Fährdienst meldet Wartende und Inselkarte",
        "allow_write": ["AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiFerry.cs"],
        "verify": [BAU],
        "prompt": "Aufgabe IE2: Datei AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiFerry.cs (groß - NICHT lesen). Eine Ersetzung "
                  "mit replace_in_file, der SUCHTEXT kommt genau einmal vor.\n\nSUCHTEXT:\n"
                  "    public int Waiting => _wanted.Count;\n\nERSATZ:\n"
                  "    public int Waiting => _wanted.Count;\n\n"
                  "    /// <summary>Der Fährdienst hat einen Wunsch für diese Einheit: sie wartet, läuft zum Schiff oder fährt\n"
                  "    /// (Plan Inselerweiterung).</summary>\n"
                  "    public bool IsWaiting(Unit unit) => _wanted.ContainsKey(unit);\n\n"
                  "    /// <summary>Ob die Karte eine Inselkarte ist, zuletzt im Takt berechnet (alle 5 s).</summary>\n"
                  "    public bool IslandMap => _islandMap;\n\n" + KURZ,
    },
    {
        "id": "IE6", "title": "Inselerweiterung 6: bei gleichem Rohstoff zuerst, wer die Quelle in der Nähe hat",
        "allow_write": ["src/AoE.Core/Ai/EconomyAi.cs"],
        "verify": [KERN, TEST + ' --filter "FullyQualifiedName~SammlerVorOrtTests|FullyQualifiedName~LagerNachziehenTests'
                         '|FullyQualifiedName~EconomyAiTests|FullyQualifiedName~VieleUntaetigeTests"'],
        "prompt": "Aufgabe IE6: Datei src/AoE.Core/Ai/EconomyAi.cs (groß - NICHT lesen), Methode SendToSources. Drei "
                  "Ersetzungen mit replace_in_file, jeder SUCHTEXT kommt genau einmal vor.\n\n1) SUCHTEXT:\n"
                  "            double bestRatio = double.MaxValue;\n"
                  "            int bestOrder = int.MaxValue;\n"
                  "ERSATZ:\n"
                  "            double bestRatio = double.MaxValue;\n"
                  "            int bestOrder = int.MaxValue;\n"
                  "            bool bestLocal = false;\n\n2) SUCHTEXT:\n"
                  "                    var src = state.FindSource(r, worker.X, worker.Y, SourceSearchRadius) ?? AmLager(r);\n"
                  "                    if (src is null) continue;\n"
                  "ERSATZ:\n"
                  "                    var near = state.FindSource(r, worker.X, worker.Y, SourceSearchRadius);\n"
                  "                    var src = near ?? AmLager(r);\n"
                  "                    if (src is null) continue;\n"
                  "                    bool local = near is not null;\n\n3) SUCHTEXT:\n"
                  "                    if (ratio < bestRatio - 1e-9\n"
                  "                        || (Math.Abs(ratio - bestRatio) <= 1e-9 && ordinal < bestOrder))\n"
                  "                    {\n"
                  "                        bestRatio = ratio;\n"
                  "                        bestOrder = ordinal;\n"
                  "ERSATZ:\n"
                  "                    // Plan Inselerweiterung: bei gleichem Rohstoff zuerst, wer die Quelle in seiner Nähe hat -\n"
                  "                    // sonst fährt einer vom Außenposten zum Nahrungsholen heim und ein anderer hinüber\n"
                  "                    if (ratio < bestRatio - 1e-9\n"
                  "                        || (Math.Abs(ratio - bestRatio) <= 1e-9 && ordinal < bestOrder)\n"
                  "                        || (Math.Abs(ratio - bestRatio) <= 1e-9 && ordinal == bestOrder && local && !bestLocal))\n"
                  "                    {\n"
                  "                        bestRatio = ratio;\n"
                  "                        bestOrder = ordinal;\n"
                  "                        bestLocal = local;\n\n" + KURZ,
    },
    {
        "id": "IE3a", "title": "Inselerweiterung 3a: AiOutpost anlegen, Hilfsmethoden",
        "allow_write": ["AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiOutpost.cs"],
        "verify": [BAU, "py tools/ollama-agent/checks/ie3_stand.py a"],
        "prompt": "Aufgabe IE3a: Lege mit write_file die neue Datei AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiOutpost.cs an. "
                  "Übernimm das Gerüst unten wörtlich und ersetze NUR in den vier Methoden HomeAmount, HasOutpost, Excluded "
                  "und Candidates die Zeile throw new NotImplementedException(\"IE3a: ...\"); durch Code nach dem VERTRAG "
                  "darüber. Die Methoden TryStart, Advance und Fail behalten ihre Zeile throw new "
                  "NotImplementedException(\"IE3b: ...\") bzw. (\"IE3c: ...\") genau so - die kommen in späteren Aufträgen.\n\n"
                  "GERÜST:\n" + outpost + "\n" + NEU,
    },
    {
        "id": "IE3b", "title": "Inselerweiterung 3b: AiOutpost.TryStart",
        "allow_write": ["AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiOutpost.cs"],
        "verify": [BAU, "py tools/ollama-agent/checks/ie3_stand.py b"],
        "prompt": "Aufgabe IE3b: Datei AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiOutpost.cs (NICHT lesen), Methode TryStart. "
                  "Eine Ersetzung mit replace_in_file, der SUCHTEXT kommt genau einmal vor.\n\nSUCHTEXT:\n"
                  "        throw new NotImplementedException(\"IE3b: TryStart\");\n\n"
                  "ERSATZ: der Rumpf der Methode nach diesem VERTRAG (der Kommentar steht schon in der Datei):\n"
                  + vertrag("TryStart") + "\n" + HILFEN + "\n\n" + KURZ,
    },
    {
        "id": "IE3c", "title": "Inselerweiterung 3c: AiOutpost.Advance und Fail",
        "allow_write": ["AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiOutpost.cs"],
        "verify": [BAU, "py tools/ollama-agent/checks/ie3_stand.py c"],
        "prompt": "Aufgabe IE3c: Datei AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiOutpost.cs (NICHT lesen), Methoden Advance "
                  "und Fail. Zwei Ersetzungen mit replace_in_file, jeder SUCHTEXT kommt genau einmal vor.\n\n1) SUCHTEXT:\n"
                  "        throw new NotImplementedException(\"IE3c: Advance\");\n\n"
                  "ERSATZ: der Rumpf von Advance nach diesem VERTRAG (der Kommentar steht schon in der Datei):\n"
                  + vertrag("Advance") + "\n2) SUCHTEXT:\n"
                  "        throw new NotImplementedException(\"IE3c: Fail\");\n\n"
                  "ERSATZ: der Rumpf von Fail nach diesem VERTRAG:\n" + vertrag("Fail") + "\n" + HILFEN + "\n\n" + KURZ,
    },
    {
        "id": "IE3d", "title": "Inselerweiterung 3d: AiOutpost protokolliert nur, wenn jemand zuhört",
        "allow_write": ["AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiOutpost.cs"],
        "verify": [BAU, "py tools/ollama-agent/checks/ie3_stand.py c"],
        "prompt": "Aufgabe IE3d: Datei AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiOutpost.cs. Log ist ein Action<string>? und im "
                  "Spiel meist null - ein direkter Aufruf Log(...) wirft dann eine NullReferenceException. Lies die Datei mit "
                  "read_file und ersetze mit replace_in_file JEDEN Aufruf der Form Log($\"...\") durch Log?.Invoke($\"...\") - "
                  "der Text in den Klammern bleibt genau gleich. Sonst nichts ändern, danach finish.",
    },
    {
        "id": "IE4", "title": "Inselerweiterung 4: Brücke - Außenposten, Sammeln über die Fähre, Wartende sind unterwegs",
        "allow_write": ["AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiBridge.cs"],
        "verify": [BAU, TEST],
        "prompt": "Aufgabe IE4: Datei AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiBridge.cs (groß - NICHT lesen). Drei "
                  "Ersetzungen mit replace_in_file, jeder SUCHTEXT kommt genau einmal vor.\n\n1) SUCHTEXT:\n"
                  "    public AiFerry Ferry => _ferry ??= new AiFerry(_screen, Owner);\n"
                  "ERSATZ:\n"
                  "    public AiFerry Ferry => _ferry ??= new AiFerry(_screen, Owner);\n\n"
                  "    private AiOutpost? _outpost;\n\n"
                  "    /// <summary>Die Außenposten dieses Spielers auf Inselkarten (AiOutpost, Plan Inselerweiterung).</summary>\n"
                  "    public AiOutpost Outpost => _outpost ??= new AiOutpost(_screen, Ferry, Owner);\n\n"
                  "    // Wartet auf die Fähre oder ist für einen Außenposten eingeteilt: für die KI unterwegs, ohne Sammelauftrag\n"
                  "    private bool InTransit(Unit u) => (_ferry?.IsWaiting(u) ?? false) || (_outpost?.IsReserved(u) ?? false);\n\n"
                  "2) SUCHTEXT:\n"
                  "    public void Gather(int unitId, int x, int y)\n"
                  "    {\n"
                  "        var u = UnitOf(unitId);\n"
                  "        if (u is null) return;\n"
                  "ERSATZ:\n"
                  "    public void Gather(int unitId, int x, int y)\n"
                  "    {\n"
                  "        if (RiderOf(unitId) is { } rider)\n"
                  "        {\n"
                  "            // an Bord: nur das Ziel der Fahrt ändert sich (gilt beim nächsten Anlegen)\n"
                  "            if (UseFerry) Ferry.Request(rider, x, y);\n"
                  "            return;\n"
                  "        }\n"
                  "        var u = UnitOf(unitId);\n"
                  "        if (u is null) return;\n"
                  "        // Plan Inselerweiterung: liegt die Quelle auf einer anderen Insel, bringt der Fährdienst den Sammler\n"
                  "        // hin; beim Absetzen wird daraus ein Sammelauftrag\n"
                  "        if (Ferried(u, x, y)) return;\n\n"
                  "3) SUCHTEXT:\n"
                  "            State = FromState(u.State),\n"
                  "            Gathering = gathering,\n"
                  "ERSATZ:\n"
                  "            // Plan Inselerweiterung: wer auf die Fähre wartet, ist unterwegs - sonst schickt EconomyAi ihn\n"
                  "            // jede halbe Sekunde woanders hin, und er fällt aus der Fahrt\n"
                  "            State = InTransit(u) ? UnitStateKind.Moving : FromState(u.State),\n"
                  "            Gathering = InTransit(u) ? null : gathering,\n\n" + KURZ,
    },
    {
        "id": "IE5", "title": "Inselerweiterung 5: der KI-Agent taktet die Außenposten",
        "allow_write": ["AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiAgent.cs"],
        "verify": [BAU, "dotnet run --project tools/spielablauf -- saat=100 aussenposten"],
        "prompt": "Aufgabe IE5: Datei AgeOfEvolutions/AgeOfEvolutions.Core/AI/AiAgent.cs. Eine Ersetzung mit replace_in_file, "
                  "der SUCHTEXT kommt genau einmal vor.\n\nSUCHTEXT:\n"
                  "                _bridge.Ferry.Log = log;\n"
                  "            }\n"
                  "            // Hafen, Schiffe und Übersetzen auf Inselkarten (AiFerry)\n"
                  "            _bridge.Ferry.Tick(_tickInterval);\n"
                  "ERSATZ:\n"
                  "                _bridge.Ferry.Log = log;\n"
                  "                _bridge.Outpost.Log = log;\n"
                  "            }\n"
                  "            // Hafen, Schiffe und Übersetzen auf Inselkarten (AiFerry)\n"
                  "            _bridge.Ferry.Tick(_tickInterval);\n"
                  "            // Außenposten auf anderen Inseln (AiOutpost, Plan Inselerweiterung)\n"
                  "            _bridge.Outpost.Tick(_tickInterval);\n\n" + KURZ,
    },
]

datei = WURZEL / "tools" / "ollama-agent" / "tasks.json"
daten = json.loads(datei.read_text(encoding="utf-8"))
daten["tasks"] = [t for t in daten["tasks"] if not t["id"].startswith("IE")]
for a in auftraege:
    daten["tasks"].append({"id": a["id"], "title": a["title"], "auto": False, "max_turns": 10 if "write_file" in a["prompt"] else 8,
                           "think": "low", "context_files": [], "allow_write": a["allow_write"], "verify": a["verify"],
                           "prompt": a["prompt"]})
    print(a["id"], "eingetragen")
datei.write_text(json.dumps(daten, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
