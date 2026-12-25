"""Abnahme AE4: Canny-ControlNet ("cn") und --weiter in tools/bilder/qwen_image.py.

Ohne ComfyUI: hochladen, ausfuehren und anfrage werden ersetzt, die Graphen nur gebaut und verglichen.
  - CONTROLNET ist der Dateiname aus arbeit_malen.py;
  - mit_controlnet(graph, cn) hängt die Knoten 20 (ControlNetLoader), 21 (Canny der Vorlage, Knoten 11) und
    22 (ControlNetApplyAdvanced, Stärke cn über die ganze Laufzeit) an und führt den Sampler 8 über 22 -
    genau wie der Graph der Probe vom 2026-12-22; der Rest des Graphen bleibt gleich, die Eingabe wird
    nicht verändert (eine neue Kopie oder dieselbe, aber dann ohne Seiteneffekt auf andere Knoten);
  - erzeuge(): ein Eintrag mit vorlage, maske und cn bekommt das ControlNet, ohne cn nicht, ein Eintrag ohne
    vorlage nie;
  - main(): ohne --weiter wird jedes Bild gemalt; mit --weiter nur die fehlenden Rohbilder und nur die
    fehlenden freigestellten Bilder.

    python3 tools/ollama-agent/checks/aeg_cn.py
"""
import copy
import importlib.util
import json
import sys
import tempfile
from pathlib import Path

WURZEL = Path(__file__).resolve().parents[3]
BILDER = WURZEL / "tools/bilder"
fehler = []


def pruefe(bed, text):
    if not bed:
        fehler.append(text)
    return bed


def lade(name):
    spec = importlib.util.spec_from_file_location(name, BILDER / f"{name}.py")
    mod = importlib.util.module_from_spec(spec)
    sys.path.insert(0, str(BILDER))
    spec.loader.exec_module(mod)
    return mod


def erwartet(graph, cn):
    g = copy.deepcopy(graph)
    g.update({
        "20": {"class_type": "ControlNetLoader", "inputs": {"control_net_name": "Qwen-Image-InstantX-ControlNet-Union.safetensors"}},
        "21": {"class_type": "Canny", "inputs": {"image": ["11", 0], "low_threshold": 0.15, "high_threshold": 0.35}},
        "22": {"class_type": "ControlNetApplyAdvanced",
               "inputs": {"positive": ["5", 0], "negative": ["6", 0], "control_net": ["20", 0],
                          "image": ["21", 0], "strength": cn, "start_percent": 0.0, "end_percent": 1.0,
                          "vae": ["3", 0]}},
    })
    g["8"]["inputs"].update({"positive": ["22", 0], "negative": ["22", 1]})
    return g


def main():
    q = lade("qwen_image")
    am = lade("arbeit_malen")
    pruefe(getattr(q, "CONTROLNET", None) == am.CONTROLNET, f"qwen_image.CONTROLNET {getattr(q, 'CONTROLNET', None)!r} statt {am.CONTROLNET!r}")
    if not pruefe(callable(getattr(q, "mit_controlnet", None)), "qwen_image.mit_controlnet fehlt"):
        return
    basis = q.ausbesser_graph("p", "n", "v.png", "m.png", 7, 30, 3.0, "aoe_x", 0.85)
    vorher = copy.deepcopy(basis)
    for cn in (0.5, 0.7):
        g = q.mit_controlnet(copy.deepcopy(basis), cn)
        pruefe(g == erwartet(basis, cn), f"mit_controlnet(..., {cn}) weicht vom Graphen der Probe ab: "
               f"{json.dumps({k: g.get(k) for k in ('8', '20', '21', '22')}, ensure_ascii=False)[:600]}")
    pruefe(basis == vorher, "ausbesser_graph-Ergebnis wurde beim Prüfen verändert (Kopie erwartet)")

    gebaut = []
    q.hochladen = lambda pfad: Path(pfad).name
    q.anfrage = lambda pfad, daten=None: {}

    def ausfuehren(graph, ziel):
        gebaut.append((Path(ziel).name, graph))
        Path(ziel).parent.mkdir(parents=True, exist_ok=True)
        Path(ziel).write_bytes(b"x")
        return 1.0
    q.ausfuehren = ausfuehren

    with tempfile.TemporaryDirectory() as tmp:
        tmp = Path(tmp)
        q.HIER = tmp
        q.AUSGABE = tmp / "ausgabe"
        ordner = tmp / "ausgabe" / "g"
        ordner.mkdir(parents=True)
        gruppe = {"groesse": [64, 64], "schritte": 30, "cfg": 3.0, "stil": "S", "negativ": "N"}
        mit = {"name": "a", "seed": 1, "prompt": "P", "vorlage": "a_v.png", "maske": {"datei": "a_m.png"}, "staerke": 0.85, "cn": 0.5}
        ohne = {k: v for k, v in mit.items() if k != "cn"}
        ohne["name"] = "b"
        frei = {"name": "c", "seed": 1, "prompt": "P"}
        for e in (mit, ohne, frei):
            q.erzeuge(e, gruppe, 1, ordner / f"{e['name']}_1_roh.png")
        g = {n: gr for n, gr in gebaut}
        pruefe("20" in g.get("a_1_roh.png", {}) and g["a_1_roh.png"]["22"]["inputs"]["strength"] == 0.5,
               "erzeuge: Eintrag mit cn ohne ControlNet")
        pruefe(g.get("a_1_roh.png", {}).get("8", {}).get("inputs", {}).get("positive") == ["22", 0],
               "erzeuge: Sampler läuft nicht über das ControlNet")
        pruefe("20" not in g.get("b_1_roh.png", {"20": 1}), "erzeuge: Eintrag ohne cn bekommt ein ControlNet")
        pruefe("20" not in g.get("c_1_roh.png", {"20": 1}), "erzeuge: Eintrag ohne vorlage bekommt ein ControlNet")

        # main(): --weiter
        katalog = {"g": dict(gruppe, freistellen=True, bilder=[mit, ohne, frei])}
        (tmp / "bilder.json").write_text(json.dumps(katalog), encoding="utf-8")
        for f in ordner.iterdir():
            f.unlink()
        (ordner / "a_1_roh.png").write_bytes(b"x")
        (ordner / "a_1.png").write_bytes(b"x")
        (ordner / "b_1_roh.png").write_bytes(b"x")
        gebaut.clear()
        alt = sys.argv
        try:
            sys.argv = ["qwen_image.py", "g", "--weiter"]
            q.main()
        finally:
            sys.argv = alt
        namen = [n for n, _ in gebaut]
        roh = [n for n in namen if n.endswith("_roh.png")]
        fertig = [n for n in namen if not n.endswith("_roh.png")]
        pruefe(roh == ["c_1_roh.png"], f"--weiter malt {roh} statt nur ['c_1_roh.png']")
        pruefe(sorted(fertig) == ["b_1.png", "c_1.png"], f"--weiter stellt {sorted(fertig)} frei statt ['b_1.png', 'c_1.png']")
        gebaut.clear()
        try:
            sys.argv = ["qwen_image.py", "g"]
            q.main()
        finally:
            sys.argv = alt
        roh = [n for n, _ in gebaut if n.endswith("_roh.png")]
        pruefe(roh == ["a_1_roh.png", "b_1_roh.png", "c_1_roh.png"], f"ohne --weiter malt es {roh} statt alle drei")


if __name__ == "__main__":
    main()
    if fehler:
        print(f"NICHT ERFÜLLT ({len(fehler)}):")
        for f in fehler:
            print("  - " + f)
        sys.exit(1)
    print("ok: ControlNet-Feld cn und --weiter in qwen_image.py")
