"""Prüft flotte.py ohne laufendes Spiel an einer kleinen Karte mit drei Inseln: python3 tools/partie/flotte_pruefen.py"""
import math, os, sys, tempfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from flotte import Flotte

KARTE = ["~" * 60] * 4 + ["~~" + "." * 14 + "~" * 6 + "...ggg......" + "~" * 6 + "." * 14 + "~" * 6] * 10 + ["~" * 60] * 4


class Probe(Flotte):
    kundschafter = None

    def __init__(self, land, plan=None):
        self.LAUF = tempfile.mkdtemp()
        with open(os.path.join(self.LAUF, "land.txt"), "w") as f:
            f.write(land + "\n")
        self.plan, self.karte, self.t, self.befehle, self.zeilen = {"flotte": plan or {}}, KARTE, 0.0, [], []
        self.s = {"units": [], "ships": [], "enemies": [], "age": "feudal", "width": 60, "height": 18,
                  "resources": {"wood": 1000, "gold": 1000, "stone": 1000, "food": 1000}}
        self.haefen = []

    def zeit(self): return self.t
    def mitte(self): return 8, 8
    def gegnerort(self): return 46, 8
    def log(self, datei, text): self.zeilen.append((datei, text))
    def meine(self, typ): return self.haefen
    def leute(self): return [u for u in self.s["units"] if u["type"] == "Villager" and not self.flotte_fuehrt(u)]
    def soldaten(self): return [u for u in self.s["units"] if u["type"] == "Militia" and not self.flotte_fuehrt(u)]
    def kann(self, k): return all(self.s["resources"][g] >= m for g, m in k.items())
    def felder(self, z): return ((x, y) for y, r in enumerate(self.karte) for x, c in enumerate(r) if c in z)
    def frage(self, *a): raise AssertionError("/place kennt nur die Heimatinsel")

    def baue(self, typ, *a, **k):
        self.befehle.append({"action": "build", "type": typ})
        return True

    def befehl(self, *orders, leise=False):
        self.befehle += orders
        return [{"ok": True} for _ in orders]

    def einheit(self, i, typ, x, y, aboard=None):
        return {"id": i, "type": typ, "kind": typ.lower(), "x": x, "y": y, "state": "idle", "aboard": aboard,
                "buildingId": None, "passengers": []}

    def runde(self, dt=2.0):
        self.t += dt
        self.s["resources"].update(wood=self.s["resources"].get("echt", self.s["resources"]["wood"]))
        self.flotte()
        assert not [z for z in self.zeilen if z[0] == "spieler-fehler.log"], self.zeilen


def bauten(p):
    return [b["type"] for b in p.befehle if b["action"] == "build"]


def pruefe():
    p = Probe("europa")
    p.runde()
    assert not p.befehle and p.zu_fuss(40, 8), "auf Europa bleibt die Flotte aus"

    p = Probe("wiking")
    p.runde()
    assert bauten(p) == ["Dock"], "auf Wiking zuerst der Hafen"

    p = Probe("wiking")   # zu wenig Holz: auch zwischen den Durchgängen aufheben
    p.s["units"] = [p.einheit(i, "Villager", 5, 6) for i in range(20)]
    p.s["resources"]["echt"] = 100
    for dt in (2.0, 0.3, 0.3):
        p.runde(dt)
        assert p.s["resources"]["wood"] == 0, "Holz für den Hafen aufheben"

    p = Probe("wiking")   # Siedler: einsteigen, landen, Lager bauen, abbauen
    p.haefen = [{"x": 15, "y": 8, "complete": True, "training": []}]
    p.s["units"] = [p.einheit(i, "Villager", 5, 6) for i in range(20)]
    schiff = p.einheit(100, "TransportShip", 16, 8)
    p.s["ships"] = [schiff]
    p.runde()
    s = p.fl["siedlungen"][0]
    assert len(s["leute"]) == 4 and len(p.leute()) == 16 and p.insel_bei(*s["ziel"]) not in (p.heimat(), None)
    an_bord = [u for u in p.s["units"] if u["id"] in s["leute"]]
    for u in an_bord: u["aboard"] = 100
    schiff["passengers"] = [u["id"] for u in an_bord]
    p.runde()
    assert p.fl["fahrten"][100]["phase"] == "fahrt"
    for u in an_bord: u.update(aboard=None, x=23, y=8)
    schiff["passengers"] = []
    for _ in range(20): p.runde()
    assert bauten(p)[:3] == ["MiningCamp", "House", "Tower"], bauten(p)
    for b in p.befehle:
        if b["action"] == "build" and "x" in b:
            assert all(p.karte[b["y"] + j][b["x"] + i] == "." for i in (0, 1) for j in (0, 1)), b
    assert any(b["action"] == "gather" and 25 <= b["x"] <= 27 for b in p.befehle)

    p = Probe("wiking")   # der Nebel (?) teilt die Nachbarinsel scheinbar in zwei
    p.karte = ["~" * 60] * 4 + ["~~" + "." * 14 + "~~" + "....gg?gg...." + "~" * 29] * 10 + ["~" * 60] * 4
    p.zaehle_inseln()
    erste = p.neue_insel()
    p.fl["siedlungen"].append({"ziel": erste, "leute": set(), "gebaut": set()})
    assert erste and p.neue_insel() is None, "vom Nebel geteilte Insel nur einmal besiedeln"

    p = Probe("wiking", {"inseln": 0, "landung": 28})   # Landung erst mit genug Soldaten
    p.haefen = [{"x": 15, "y": 8, "complete": True, "training": []}]
    p.s["ships"] = [p.einheit(100 + i, "TransportShip", 16, 6 + i) for i in range(4)]
    p.s["units"] = [p.einheit(i, "Militia", 5, 6) for i in range(27)]
    p.runde()
    assert not p.fl["sturm"], "27 Soldaten sind zu wenig"
    p.s["units"].append(p.einheit(27, "Militia", 5, 6))
    p.runde()
    assert len(p.fl["sturm"]) == 20 and len(p.soldaten()) == 8, "vier Schiffe mit je fünf"
    for u in p.s["units"]: u.update(x=40, y=8)
    p.befehle.clear()
    p.runde(4)
    assert any(b["action"] == "attack" and (b["x"], b["y"]) == (46, 8) for b in p.befehle), "zu zwölft aufs Stadtzentrum"


pruefe()
print("flotte.py: alles ok")
