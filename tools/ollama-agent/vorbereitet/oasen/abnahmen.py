"""Plan Ägypten-Oasen: spielt die vorbereiteten Abnahmen in einen Stand ein - die Gruppe oasen der Kartenprüfung
(Oasen.cs) und die strengere Palmenregel der Gruppe landart im Spielablauf (alle Haine am Wasser statt der Hälfte).
Aufruf: python3 tools/ollama-agent/vorbereitet/oasen/abnahmen.py [Wurzelordner, Vorgabe: dieser Stand]"""
import shutil
import sys
from pathlib import Path

HIER = Path(__file__).resolve().parent
ziel = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else HIER.parents[3]


def ersetze(datei: Path, alt: str, neu: str, schon: str) -> None:
    text = datei.read_text(encoding="utf-8")
    if schon in text:
        return
    assert text.count(alt) == 1, f"{datei.name}: Stelle nicht genau einmal gefunden: {alt[:60]!r}"
    datei.write_text(text.replace(alt, neu), encoding="utf-8")
    print("geändert:", datei.relative_to(ziel))


shutil.copyfile(HIER / "Oasen.cs", ziel / "tools/kartenpruefung/Oasen.cs")
print("kopiert: tools/kartenpruefung/Oasen.cs")
programm = ziel / "tools/kartenpruefung/Program.cs"
ersetze(programm, "\nif (verstoesse.Count > 0)\n{",
        "\n// Plan Ägypten-Oasen: Oasen wie die Wiking-Inseln, Palmen nur dort, Stein und Gold in der Wüste (Oasen.cs)\n"
        "if (gruppen.Contains(\"oasen\"))\n    Oasen.Pruefen(verstoesse);\n\nif (verstoesse.Count > 0)\n{",
        "Oasen.Pruefen(verstoesse)")
ersetze(programm, "// Jede genannte Regelgruppe wird geprüft; ohne Angabe nur die Statistik.\n",
        "// Jede genannte Regelgruppe wird geprüft; ohne Angabe nur die Statistik. oasen (Oasen.cs) prüft\n"
        "// Ägypten-Karten aller Größen: Oasen wie die Wiking-Inseln, Palmen nur dort, Stein und Gold in der Wüste.\n",
        "oasen (Oasen.cs)")

landart = ziel / "tools/spielablauf/Pruefungen.Landart.cs"
ersetze(landart,
        "                if (haine > 0 && haineAmWasser < (haine + 1) / 2)\n"
        "                    verstoesse.Add($\"{wer}: zu wenige Palmen stehen am Wasser ({haineAmWasser} von {haine} Hainen in 6 Kacheln am Wasser, erwartet die Hälfte oder mehr)\");\n",
        "                // Plan Ägypten-Oasen (Nutzer 2026-12-20: „Stellen wo es Wasser hat, gibt es Palmen“): alle Haine\n"
        "                if (haine > 0 && haineAmWasser < haine)\n"
        "                    verstoesse.Add($\"{wer}: Palmen stehen fern vom Wasser ({haine - haineAmWasser} von {haine} Hainen nicht in 6 Kacheln am Wasser, erwartet alle)\");\n",
        "haineAmWasser < haine)")
ersetze(landart,
        "                // Palmen meist am Wasser: mindestens die Hälfte der Palmenhaine (zusammenhängende\n"
        "                // Wälderkacheln) steht in 6 Kacheln am Wasser.\n",
        "                // Palmen am Wasser: jeder Palmenhain (zusammenhängende Waldkacheln) steht in 6 Kacheln am\n"
        "                // Wasser (seit dem Plan Ägypten-Oasen alle, vorher die Hälfte).\n",
        "jeder Palmenhain (zusammenhängende Waldkacheln)")
