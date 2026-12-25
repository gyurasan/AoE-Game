"""Plan Inselerweiterung: spielt die vorbereiteten Abnahmen in einen Stand ein (Testprojekt und tools/spielablauf).
Erst aufrufen, wenn umgesetzt wird - die Tests brauchen OutpostPlanner, die Prüfgruppe AiOutpost.
Aufruf: python3 tools/ollama-agent/vorbereitet/inseln/abnahmen.py [Wurzelordner, Vorgabe: dieser Stand]"""
import shutil
import sys
from pathlib import Path

HIER = Path(__file__).resolve().parent
ziel = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else HIER.parents[3]
for name, wohin in [("OutpostPlannerTests.cs", "tests/AoE.Tests/AI"), ("SammlerVorOrtTests.cs", "tests/AoE.Tests/AI"),
                    ("Aussenposten.cs", "tools/spielablauf")]:
    shutil.copyfile(HIER / name, ziel / wohin / name)
    print("kopiert:", f"{wohin}/{name}")

programm = ziel / "tools/spielablauf/Program.cs"
text = programm.read_text(encoding="utf-8")
if "aussenposten" not in text:
    anker = '    if (gruppen.Contains("tasche"))\n        Pruefe($"Karte {karte}, Tasche", () => Tasche.Pruefen(karte, verstoesse));\n'
    assert text.count(anker) == 1, "Anker für die Gruppe tasche nicht gefunden"
    text = text.replace(anker, anker +
        '    // Plan Inselerweiterung: die KI holt auf der Wiking-Karte Rohstoffe von anderen Inseln\n'
        '    if (gruppen.Contains("aussenposten"))\n'
        '        Pruefe($"Karte {karte}, Außenposten", () => Aussenposten.Pruefen(karte, verstoesse));\n')
    kopf = "// Stadtzentrum, nie ein fremdes Gebäude. Bären und\n"
    assert text.count(kopf) == 1, "Kopfkommentar nicht gefunden"
    text = text.replace(kopf,
        "// Stadtzentrum, nie ein fremdes Gebäude. aussenposten (Plan Inselerweiterung, Aussenposten.cs): ohne\n"
        "// Gold, Stein oder Holz auf der Heiminsel baut die KI auf der Wiking-Karte ein Lager auf einer anderen\n"
        "// Insel und holt den Rohstoff von dort; Gegenproben mit allem daheim und auf Europa. Bären und\n")
    programm.write_text(text, encoding="utf-8")
    print("eingetragen: Gruppe aussenposten in tools/spielablauf/Program.cs")
