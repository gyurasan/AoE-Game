"""Abnahme fuer das Zerlegen grosser Dateien (docs/Refactoring-Dateigroessen.md, Teil 1).

    python3 pruefe_zerlegung.py [--wurzel ORDNER] [--schritt N] [--basis COMMIT]

Vergleicht je Quelldatei aus plan.json den Stand im Commit (Vorgabe HEAD) mit den Dateien im Ordner:
1. Jede Codezeile kommt genauso oft vor wie vorher. Ausgenommen sind using, namespace, Klassenkopf, Klammern.
2. Die Zeilen stehen noch in derselben Reihenfolge: Zwei Zeilen, die vorher nicht aufeinander folgten, duerfen das nur
   auf der Ebene der Klassenmitglieder tun, also zwischen zwei Teilen und nie innerhalb einer Methode.
3. Alle Zieldateien sind da und hoechstens 250 Zeilen lang, ausser den Ausnahmen in GROSS.
Arbeitet mit Text und kennt das Werkzeug nicht, kann also dessen Fehler finden. Ende 0 = in Ordnung.
"""
import argparse, collections, json, re, subprocess, sys
from pathlib import Path

HIER = Path(__file__).resolve().parent
# Dateien mit einer einzigen langen Methode (Schritt 7 des Plans) oder einem einzelnen Typ knapp ueber der Grenze
GROSS = {"Pruefungen.Hafen.cs": 500, "Pruefungen.Schatten.cs": 470, "Pruefungen.UpdateMenue.cs": 430, "Pruefungen.Forschung.cs": 385,
         "Pruefungen.FormationMarsch.cs": 385, "Pruefungen.Tuerweg.cs": 370, "Pruefungen.Sichtkontakt.cs": 340, "Welt.cs": 300,
         "Pruefungen.Belagerung.cs": 280, "Pruefungen.Arbeitsklang.cs": 270, "RTSGameplayScreen.LadenInhalte.cs": 410,
         "RTSGameplayScreen.EinheitenZeichnen.cs": 375, "RTSGameplayScreen.EingabeSpiel.cs": 285, "TechEffects.cs": 280,
         "TechRules.cs": 280, "GatherJob.cs": 255, "Program.cs": 470}
EGAL = re.compile(r"^(using .*;|namespace .*;|[{}]|#nullable .*|)$")


def zeilen(text, klasse):
    kopf = re.compile(r"^(public |internal |static |sealed |partial |abstract )*class (%s|Pruefungen)\b" % (klasse or "-"))
    r = []
    for z in text.lstrip("\ufeff").replace("\r\n", "\n").split("\n"):
        z = re.sub(r"^internal static ", "static ", z.strip()) if klasse == "Pruefungen" else z.strip()
        if not EGAL.match(z) and not kopf.match(z):
            r.append(z)
    return r


def folge(text, klasse, datei):
    """Paare aufeinanderfolgender Zeilen mit Klammern, dazu ob dort zwei Teile aneinanderstossen duerfen"""
    ebene = 4 if klasse and (klasse != "Pruefungen" or "Anlegen" in datei) else 0
    L = [z for z in text.lstrip("\ufeff").replace("\r\n", "\n").split("\n") if z.strip()]
    kopf = next((i for i, z in enumerate(L) if z.startswith("static partial class Pruefungen")), None)
    if klasse == "Pruefungen" and kopf is not None and any(z.startswith("    internal static ") for z in L) and "Anlegen" not in datei:
        L = [z[4:] if i > kopf and z.startswith("    ") else z for i, z in enumerate(L)]
    r = collections.defaultdict(lambda: [0, True])
    for a, b in zip(L, L[1:]):
        k = tuple(re.sub(r"^internal static ", "static ", z.strip()) for z in (a, b))
        r[k][0] += 1
        ta, tb = (len(z) - len(z.lstrip()) for z in (a, b))
        # ein Teil endet auf Mitgliedsebene oder mit einer Folgezeile "=> ...;", danach beginnt ein Teil oder endet die Klasse
        r[k][1] &= tb <= ebene and (ta <= ebene or a.rstrip().endswith(";") and (b.strip() != "}" or tb < ebene))
    return r


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--wurzel", default=str(HIER.parents[3]))
    p.add_argument("--schritt", type=int)
    p.add_argument("--basis", default="HEAD")
    a = p.parse_args()
    wurzel, fehler = Path(a.wurzel), []
    for q in json.loads((HIER / "plan.json").read_text(encoding="utf-8"))["quellen"]:
        if a.schritt is not None and q["schritt"] != a.schritt:
            continue
        ordner = (wurzel / q["quelle"]).parent
        alt = subprocess.run(["git", "show", f"{a.basis}:{q['quelle']}"], cwd=wurzel, capture_output=True, check=True).stdout.decode("utf-8")
        v = zeilen(alt, q["klasse"])
        neu, paare, nah = [], folge(alt, q["klasse"], ""), 0
        for d in q["dateien"] + ([{"datei": "Program.cs", "teile": []}] if q["klasse"] == "Pruefungen" else []):
            f = ordner / d["datei"]
            if not f.exists():
                fehler.append(f"{d['datei']} fehlt")
                continue
            text = f.read_text(encoding="utf-8")
            n, grenze = text.count("\n"), GROSS.get(d["datei"], 250)
            if n > grenze:
                fehler.append(f"{d['datei']}: {n} Zeilen, erlaubt {grenze}")
            z = zeilen(text, q["klasse"])
            neu += z
            for (x, y), (_, rand) in folge(text, q["klasse"], d["datei"]).items():
                if (x, y) not in paare:
                    nah += 1
                    if not rand:
                        fehler.append(f"{d['datei']}: neue Reihenfolge innerhalb eines Teils: {x[:60]!r} -> {y[:60]!r}")
        a1, n1 = collections.Counter(v), collections.Counter(neu)
        for was, c in (("verloren", a1 - n1), ("neu", n1 - a1)):
            c.pop("using static Pruefungen;", None)
            if c:
                fehler.append(f"{q['quelle']}: {sum(c.values())} Zeilen {was}, z. B. {list(c)[:3]}")
        print(f"{q['quelle']}: {len(v)} Zeilen vorher, {len(neu)} nachher, {nah} neue Nahtstellen")
    for f in fehler:
        print("  -", f)
    print("NICHT IN ORDNUNG" if fehler else "In Ordnung")
    return 1 if fehler else 0


if __name__ == "__main__":
    sys.exit(main())
