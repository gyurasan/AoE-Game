# Spieler für Seite 0 über die HTTP-Schnittstelle (docs/KI-Partie.md). Die Strategie steht in
# lauf/plan.json und wird bei jedem Durchgang neu gelesen - so lässt sich während der Partie
# umsteuern. Alles Auffällige landet in lauf/auffaellig.log, der Verlauf in lauf/verlauf.log.
import json, time, math, urllib.request, urllib.error, os, collections, ctypes
from flotte import Flotte, SCHIFFE

HIER = os.path.join(os.path.dirname(os.path.abspath(__file__)), "lauf")


def _port():
    try:
        with open(os.path.join(HIER, "port.txt"), encoding="utf-8-sig") as f:
            return int(f.read())
    except (OSError, ValueError):
        return 8091


BASE = f"http://127.0.0.1:{_port()}"
PLAN = os.path.join(HIER, "plan.json")


def frage(pfad, body=None, timeout=10):
    req = urllib.request.Request(BASE + pfad, data=None if body is None else json.dumps(body).encode())
    try:
        with urllib.request.urlopen(req, timeout=timeout) as r:
            return r.status, json.loads(r.read())
    except urllib.error.HTTPError as e:
        try:
            return e.code, json.loads(e.read())
        except Exception:
            return e.code, {}


def log(datei, text):
    with open(os.path.join(HIER, datei), "a", encoding="utf-8") as f:
        f.write(text + "\n")


class Spieler(Flotte):
    # für flotte.py, das spieler.py nicht einbinden kann
    LAUF = HIER
    frage = staticmethod(frage)
    log = staticmethod(log)

    def __init__(self):
        self.s = None
        self.karte = None
        self.karte_t = -99
        self.gemeldet = {}
        self.spur = collections.defaultdict(lambda: collections.deque(maxlen=40))
        self.auftrag = {}      # id -> (aktion, ziel, spielzeit)
        self.gesperrt = {}     # Kachel -> bis wann nicht mehr anfahren
        self.bau_t = {}
        self.kamera_t = 0
        self.alt = {}
        self.kundschafter = None
        self.ecken = []
        self.angriff = False
        self.feind_geb = {}
        self.letzte_hp = {}
        self.kaputt = set()
        self.lst = None
        self.greift_an = False

    # --- Hilfen ---
    def zeit(self):
        return self.s["gameSeconds"]

    def auffaellig(self, schluessel, text, pause=60):
        t = self.zeit()
        if t - self.gemeldet.get(schluessel, -9999) < pause:
            return
        self.gemeldet[schluessel] = t
        log("auffaellig.log", f"[{t/60:5.1f} min] {text}")

    def befehl(self, *orders, leise=False):
        orders = [o for o in orders if o]
        if not orders:
            return []
        code, a = frage("/order?owner=0", orders)
        if code != 200:
            self.auffaellig(f"code{code}", f"Befehlsliste: HTTP {code} {a}")
            return []
        for o, r in zip(orders, a["results"]):
            if not r["ok"] and not leise:
                k = o["action"] + str(o.get("type", o.get("tech", "")))
                self.auffaellig("abl" + k, f"abgelehnt: {json.dumps(o)[:140]} -> {r['error']}", 90)
        return a["results"]

    def lade_karte(self, immer=False):
        if immer or self.karte is None or self.zeit() - self.karte_t > 5:
            code, k = frage("/map?owner=0")
            if code == 200:
                self.karte = k["rows"]
                self.karte_t = self.zeit()

    def felder(self, zeichen):
        for y, r in enumerate(self.karte):
            for x, c in enumerate(r):
                if c in zeichen:
                    yield x, y

    def meine(self, typ, fertig=None):
        return [b for b in self.s["buildings"] if b["type"] == typ.lower() and (fertig is None or b["complete"] == fertig)]

    def leute(self):
        return [u for u in self.s["units"] if u["kind"] == "villager" and u["type"] not in SCHIFFE and not self.flotte_fuehrt(u)]

    def soldaten(self):
        return [u for u in self.s["units"] if u["kind"] not in ("villager", "monk") and u["type"] not in SCHIFFE
                and not u["aboard"] and not self.flotte_fuehrt(u)]

    def kann(self, kosten, rest=None):
        r = self.s["resources"]
        rest = rest or {}
        return all(r[k] - rest.get(k, 0) >= v for k, v in kosten.items())

    # --- Wirtschaft ---
    def mitte(self):
        tc = self.s["townCenter"]
        return (tc["x"] + 2, tc["y"] + 2) if tc else (60, 34)

    def gegnerort(self):
        """Wohin der Angriff zieht: Vorgabe, sonst das Stadtzentrum eines Gegners - des nächsten, und erst wenn er
        ausgeschieden ist, des nächsten danach. Fragt höchstens alle 10 Spielsekunden nach."""
        if self.plan.get("angriffsziel"):
            return tuple(self.plan["angriffsziel"])
        t = self.zeit()
        if getattr(self, "gegner_tc", None) is None or t - self.gegner_t > 10:
            orte = {}
            for o in range(1, self.s.get("players", 2)):
                code, g = frage(f"/state?owner={o}")
                if code == 200 and g.get("townCenter") and not g.get("defeated"):
                    orte[o] = (g["townCenter"]["x"] + 1, g["townCenter"]["y"] + 1)
            alt = getattr(self, "gegner", None)
            if alt not in orte:
                self.gegner = min(orte, key=lambda o: math.dist(orte[o], self.mitte()), default=None)
                self.sammel_k = None
                log("verlauf.log", f"[{t/60:5.1f}] Gegner: Spieler {self.gegner}, übrig {sorted(orte)}")
            self.gegner_t = t
            self.gegner_tc = orte.get(self.gegner, (self.s["width"] // 2, self.s["height"] // 2))
        return self.gegner_tc

    def sammelort(self):
        """Wo die Truppen stehen: Vorgabe, sonst sieben Kacheln vor dem Stadtzentrum zum Gegner hin."""
        if self.plan.get("sammeln"):
            return tuple(self.plan["sammeln"])
        if getattr(self, "sammel_k", None) is None:
            (mx, my), (zx, zy) = self.mitte(), self.gegnerort()
            d = math.dist((mx, my), (zx, zy)) or 1
            w = (mx + (zx - mx) / d * 7, my + (zy - my) / d * 7)
            frei = [q for q in self.felder(".") if math.dist(q, w) < 8]
            self.sammel_k = min(frei, key=lambda q: math.dist(q, w)) if frei else (int(w[0]), int(w[1]))
        return self.sammel_k

    def ring(self, r=18):
        """Acht Erkundungspunkte um das Stadtzentrum, auf der Karte gehalten."""
        mx, my = self.mitte()
        return [(int(min(max(mx + r * math.cos(i * math.pi / 4), 3), self.s["width"] - 4)),
                 int(min(max(my + r * math.sin(i * math.pi / 4), 3), self.s["height"] - 4))) for i in range(8)]

    def phase(self):
        """Beim ersten Durchgang in einem Zeitalter dessen Änderungen aus plan["phasen"] in plan.json mischen."""
        ph = self.plan.get("phasen") or {}
        if self.s["age"] not in ph:
            return
        self.plan.update(ph.pop(self.s["age"]))
        self.plan["phasen"] = ph
        with open(PLAN, "w", encoding="utf-8") as f:
            json.dump(self.plan, f, indent=1, ensure_ascii=False)
        log("verlauf.log", f"[{self.zeit()/60:5.1f}] Plan weitergeschaltet: {self.s['age']}")

    def angriff_jetzt(self, sold):
        """angriff: true/false, oder "auto" = los ab "mindest" Soldaten, zurück unter einem Drittel davon."""
        a = self.plan["angriff"]
        if self.flotte_aktiv():   # über Wasser greift der Landungstrupp der Flotte an
            self.greift_an = False
        elif a != "auto":
            self.greift_an = bool(a)
        elif not self.greift_an and len(sold) >= self.plan.get("mindest", 25):
            self.greift_an = True
            log("verlauf.log", f"[{self.zeit()/60:5.1f}] Angriff mit {len(sold)} Soldaten auf {self.gegnerort()}")
        elif self.greift_an and len(sold) < self.plan.get("mindest", 25) / 3:
            self.greift_an = False
            log("verlauf.log", f"[{self.zeit()/60:5.1f}] Rückzug mit {len(sold)} Soldaten")
        return self.greift_an

    def lager(self, res):
        typen = {"food": ("towncenter", "mill"), "wood": ("towncenter", "lumbercamp"),
                 "gold": ("towncenter", "miningcamp"), "stone": ("towncenter", "miningcamp")}[res]
        return [(b["x"] + b["size"] / 2, b["y"] + b["size"] / 2, b["size"]) for b in self.s["buildings"] if b["type"] in typen and b["complete"]]

    ZEICHEN = {"food": "f", "wood": "w", "gold": "g", "stone": "s"}

    def quelle(self, u, res, belegt):
        """Nächste Quelle: Weg Einheit->Quelle zählt wenig, Weg Quelle->Lager viel."""
        lager = self.lager(res) or [(*self.mitte(), 4)]
        t = self.zeit()
        best, bw = None, 1e9
        winter = self.s["season"] == "winter"
        for x, y in self.felder(self.ZEICHEN[res] + ("a" if res == "food" and not winter else "")):
            if self.gesperrt.get((x, y), 0) > t or not self.zu_fuss(x, y):
                continue
            # Ein Feld hat neun Kacheln, jede trägt einen eigenen Bauern
            if self.karte[y][x] == "a" and belegt.get((x, y)):
                continue
            dl = min(max(0, math.dist((x + .5, y + .5), (lx, ly)) - g / 2) for lx, ly, g in lager)
            du = math.dist((x, y), (u["x"], u["y"]))
            w = dl * 1.6 + du * 0.5 + belegt.get((x, y), 0) * 2.5
            if self.gefahr(x, y):
                w += 40
            if w < bw:
                best, bw = (x, y), w
        return best, bw

    def gefahr(self, x, y):
        for e in self.s["enemies"]:
            if e["armed"] and not e["building"] and math.dist((x, y), (e["x"], e["y"])) < 7:
                return True
        return False

    def verteile(self):
        p = self.plan
        ziel = p["anteil"]
        leute = [u for u in self.leute() if u["id"] != self.kundschafter]
        zahl = collections.Counter()
        belegt = collections.Counter()
        for u in leute:
            if u["gathering"]:
                zahl[u["gathering"]] += 1
                belegt[(u["gatheringX"], u["gatheringY"])] += 1
        t = self.zeit()
        for u in leute:
            if u["state"] != "idle" or u["aboard"]:
                continue
            a = self.auftrag.get(u["id"])
            if a and t - a[2] < 2.5:
                continue
            if a and a[0] == "gather" and t - a[2] < 12:
                # Auftrag erteilt und gleich wieder untätig: Kachel sperren und melden
                self.gesperrt[a[1]] = t + 60
                self.auffaellig(f"idle{a[1]}", f"Dorfbewohner {u['id']} bei ({u['x']},{u['y']}) nach Sammelbefehl auf {a[1]} ({a[3]}) nach {t-a[2]:.0f} s wieder untätig", 30)
            summe = sum(ziel.values()) or 1
            n = max(1, sum(zahl.values()) + 1)
            res = max(ziel, key=lambda r: ziel[r] / summe * n - zahl[r])
            folge = [res] + [r for r in sorted(ziel, key=lambda r: -ziel[r]) if r != res]
            for r in folge:
                if r == "food":
                    self.lade_karte(True)   # Schafe laufen, erlegtes Wild ist irgendwann alle
                q, w = self.quelle(u, r, belegt)
                if q is None or w > p.get("weit", 45):
                    continue
                self.befehl({"action": "gather", "unit": u["id"], "x": q[0], "y": q[1]})
                self.auftrag[u["id"]] = ("gather", q, t, r)
                belegt[q] += 1
                zahl[r] += 1
                break
            else:
                self.auffaellig("nix", f"keine Quelle für untätigen Dorfbewohner {u['id']}", 60)
        self.zahl = zahl
        if p.get("jagd") and t - self.bau_t.get("jagd", -99) > 20:
            sau = [(x, y) for x, y in self.felder("e") if math.dist((x, y), self.mitte()) < 16]
            if sau:
                z = min(sau, key=lambda q: math.dist(q, self.mitte()))
                wer = sorted([u for u in leute if u["hp"] >= 18], key=lambda u: math.dist((u["x"], u["y"]), z))[:3]
                self.befehl({"action": "attack", "units": [u["id"] for u in wer], "x": z[0], "y": z[1]})
                for u in wer:
                    self.auftrag[u["id"]] = ("jagd", z, t, "food")
                self.bau_t["jagd"] = t
                log("verlauf.log", f"[{t/60:5.1f}] Jagd auf Wildschwein bei {z} mit {len(wer)}")
        # Umschichten: höchstens einer je Durchgang von der überbesetzten zur unterbesetzten Ressource
        n = sum(zahl.values())
        if n >= 6 and t - self.bau_t.get("um", -99) > 6:
            summe = sum(ziel.values()) or 1
            diff = {r: zahl[r] - ziel[r] / summe * n for r in ziel}
            viel, wenig = max(diff, key=diff.get), min(diff, key=diff.get)
            if diff[viel] >= 1.5 and diff[wenig] <= -1.5:
                kand = [u for u in leute if u["gathering"] == viel]
                if kand:
                    u = kand[0]
                    q, w = self.quelle(u, wenig, belegt)
                    if q:
                        self.befehl({"action": "gather", "unit": u["id"], "x": q[0], "y": q[1]})
                        self.auftrag[u["id"]] = ("gather", q, t, wenig)
                        self.bau_t["um"] = t

    def baue(self, typ, x, y, kosten, radius=12, helfer=1, pause=8):
        t = self.zeit()
        if t - self.bau_t.get(typ, -99) < pause or not self.kann(kosten):
            return False
        code, a = frage(f"/place?owner=0&type={typ}&x={int(x)}&y={int(y)}&radius={radius}")
        if code != 200:
            self.auffaellig("place" + typ, f"kein Platz für {typ} um ({int(x)},{int(y)}) r{radius}: {code} {a.get('error')}")
            self.bau_t[typ] = t
            return False
        leute = [u for u in self.leute() if u["id"] != self.kundschafter and u["state"] not in ("building", "constructing") and not u["buildingId"]
                 and not (self.auftrag.get(u["id"], ("",))[0] == "build" and t - self.auftrag[u["id"]][2] < 6)]
        leute.sort(key=lambda u: math.dist((u["x"], u["y"]), (a["x"], a["y"])) + (0 if u["state"] == "idle" else 3))
        wer = [u["id"] for u in leute[:helfer]]
        if not wer:
            return False
        r = self.befehl({"action": "build", "type": typ, "x": a["x"], "y": a["y"], "builders": wer})
        self.bau_t[typ] = t
        if r and r[0]["ok"]:
            for k, v in kosten.items():   # im selben Durchgang nicht noch einmal ausgeben
                self.s["resources"][k] -= v
            log("verlauf.log", f"[{t/60:5.1f}] baue {typ} bei ({a['x']},{a['y']}) mit {len(wer)}")
            for w in wer:
                self.auftrag[w] = ("build", (a["x"], a["y"]), t, typ)
            return True
        return False

    def bauten(self):
        s, p = self.s, self.plan
        mx, my = self.mitte()
        t = self.zeit()
        # verwaiste Baustellen und beschädigte Gebäude wieder besetzen
        for b in s["buildings"]:
            if not b["complete"] and b["builders"] == 0 and not any(u["buildingId"] == b["id"] for u in s["units"]) \
                    and t - self.bau_t.get(b["id"], t if self.bau_t.setdefault(b["id"], t) else 0) > 10:
                frei = sorted([u for u in self.leute() if not u["buildingId"] and u["id"] != self.kundschafter], key=lambda u: math.dist((u["x"], u["y"]), (b["x"], b["y"])))
                if frei:
                    self.auffaellig(f"waise{b['id']}", f"Baustelle {b['type']} ({b['x']},{b['y']}) ohne Bauarbeiter - schicke {frei[0]['id']}", 40)
                    self.befehl({"action": "assign", "unit": frei[0]["id"], "building": b["id"]})
                    self.bau_t[b["id"]] = t
        schlange = sum(len(b["training"]) for b in s["buildings"])
        im_bau = len(self.meine("house", False))
        if s["popCap"] + 5 * im_bau - s["popCount"] - min(schlange, 6) < p.get("hauspuffer", 2) and im_bau < 2 and s["popCap"] < p["max_bev"]:
            # Häuser abseits der Arbeitswege: hinter dem Stadtzentrum
            hx, hy = p.get("hausplatz", [mx, my - 7])
            self.baue("House", hx, hy, {"wood": 25}, 14, pause=5)
        # Lager an den Quellen
        for typ, res, kosten in (("LumberCamp", "wood", 100), ("Mill", "food", 100), ("MiningCamp", "gold", 100), ("MiningCamp", "stone", 100)):
            if typ == "MiningCamp":   # Gold- und Steinlager getrennt zählen, nach dem Vorkommen daneben
                nah = [1 for b in self.meine(typ) if any(math.dist((b["x"] + 1, b["y"] + 1), q) < 5 for q in self.felder(self.ZEICHEN[res]))]
                if len(nah) >= p["lager"].get(res, 0):
                    continue
            elif len(self.meine(typ)) >= p["lager"].get(typ, 0):
                continue
            if self.meine(typ, False):
                continue
            ort = self.bester_lagerort(res)
            if ort:
                self.baue(typ, ort[0], ort[1], {"wood": kosten}, 5, pause=15)
        # Felder: eines je "bauern_je_feld" Nahrungssammler (neun Kacheln, abgeerntete wachsen
        # 100 s nach - sieben Bauern lasten ein Feld aus), höchstens "farmen". Fertige Felder
        # fehlen in /state, deshalb aus der Karte gezählt.
        felder = sum(1 for _ in self.felder("a")) / 9 + len(self.meine("farm", False))
        ziel = p["anteil"]
        bauern = len(self.leute()) * ziel.get("food", 0) / (sum(ziel.values()) or 1)
        noetig = min(p["farmen"], math.ceil(bauern / p.get("bauern_je_feld", 7)))
        if len(self.leute()) >= 8 and felder < noetig and not self.meine("farm", False) and s["season"] != "winter":
            muehle = self.meine("mill", True)
            ort = min([(mx, my)] + [(m["x"] + 1, m["y"] + 1) for m in muehle],
                      key=lambda o: sum(math.dist(o, (f["x"], f["y"])) < 8 for f in self.meine("farm")))
            self.baue("Farm", ort[0], ort[1], {"wood": 60}, 10, pause=6)
        for typ, n in p["gebaeude"].items():
            if len(self.meine(typ)) < n:
                k = {"Barracks": {"wood": 175}, "ArcheryRange": {"wood": 175}, "Stable": {"wood": 175}, "Market": {"wood": 175},
                     "Monastery": {"wood": 175}, "Blacksmith": {"wood": 150}, "SiegeWorkshop": {"wood": 200}, "University": {"wood": 200},
                     "Castle": {"stone": 650}, "Tower": {"wood": 50, "stone": 125}}[typ]
                ox, oy = p.get("orte", {}).get(typ, self.sammelort())
                if self.baue(typ, ox, oy, k, 14, helfer=p.get("helfer", 2), pause=20):
                    break

    def bester_lagerort(self, res):
        lager = self.lager(res)
        kand = [q for q in self.felder(self.ZEICHEN[res]) if self.zu_fuss(*q)]
        offen = [(b["x"] + 1, b["y"] + 1) for b in self.s["buildings"] if not b["complete"]]
        mx, my = self.mitte()
        best, bw = None, -1e9
        for x, y in kand[:: max(1, len(kand) // 250)]:
            dl = min(math.dist((x, y), (lx, ly)) - g / 2 for lx, ly, g in lager) if lager else 99
            if dl < self.plan.get("lagerabstand", 5) or any(math.dist((x, y), o) < 6 for o in offen):
                continue
            dichte = sum(1 for a, b in kand if abs(a - x) <= 3 and abs(b - y) <= 3)
            w = min(dichte, 18) * 1.0 - math.dist((x, y), (mx, my)) * 0.9
            if math.dist((x, y), (mx, my)) > self.plan.get("lagerweite", 24) or self.gefahr(x, y):
                continue
            if w > bw:
                best, bw = (x, y), w
        return best

    def ausbildung(self):
        s, p = self.s, self.plan
        leute = len(self.leute()) + s["villageTrain"]
        if leute < p["dorf"] and s["villageTrain"] < 2 and s["resources"]["food"] >= 25 and not s["ageTarget"]:
            if s["popCount"] < s["popCap"] or s["villageTrain"] == 0:
                self.befehl({"action": "train", "villagers": 1}, leise=s["popCount"] >= s["popCap"])
        if p["aufstieg"] and not s["ageTarget"]:
            stufe = {"dark": ("feudal", {"food": 500}), "feudal": ("castle", {"food": 800, "gold": 200}),
                     "castle": ("imperial", {"food": 1000, "gold": 800})}.get(s["age"])
            if stufe and stufe[0] in p["aufstieg"] and self.kann(stufe[1]):
                r = self.befehl({"action": "age"})
                if r and r[0]["ok"]:
                    log("verlauf.log", f"[{self.zeit()/60:5.1f}] Aufstieg nach {stufe[0]}")
        spare = p.get("spare", {})
        # Markt: Überschuss gegen das, was fehlt ("handel": {"kaufe": "food", "bis": 800, "gold": 250})
        h = p.get("handel")
        if h and self.meine("market", True) and self.zeit() - self.bau_t.get("handel", -99) > 4:
            r = s["resources"]
            m = s["market"]
            if r[h["kaufe"]] < h["bis"] and r["gold"] - m[h["kaufe"]]["buy"] >= h.get("gold", 0):
                a = self.befehl({"action": "trade", "resource": h["kaufe"], "buy": True, "lots": 1})
                self.bau_t["handel"] = self.zeit()
                log("verlauf.log", f"[{self.zeit()/60:5.1f}] kaufe 100 {h['kaufe']} für {m[h['kaufe']]['buy']} Gold: {a and a[0]['ok']}")
        # Von selbst tauschen: {"unter": 200, "ab": 1500} = fehlt Nahrung, Holz oder Gold (weniger als "unter") und
        # liegt von einem anderen Gut mehr als "ab" herum, wird das größte Lager verkauft und dafür gekauft
        t = p.get("tausch")
        if t and self.meine("market", True) and self.zeit() - self.bau_t.get("tausch", -99) > 4:
            r, m = s["resources"], s["market"]
            fehlt = min(("food", "wood", "gold"), key=lambda k: r[k])
            reich = max(("food", "wood", "stone"), key=lambda k: r[k])
            if r[fehlt] < t["unter"] and r[reich] > t["ab"]:
                preis = 0 if fehlt == "gold" else m[fehlt]["buy"]
                if fehlt == "gold" or r["gold"] < preis + 200:
                    self.befehl({"action": "trade", "resource": reich, "buy": False, "lots": 3})
                if fehlt != "gold" and r["gold"] >= preis:
                    self.befehl({"action": "trade", "resource": fehlt, "buy": True, "lots": 1})
                self.bau_t["tausch"] = self.zeit()
                log("verlauf.log", f"[{self.zeit()/60:5.1f}] Markt: tausche {reich} gegen {fehlt}")
        # Überschuss verkaufen: {"wood": 900} = je ein Los, solange mehr als 900 Holz da sind
        for res, ab in (p.get("verkaufen") or {}).items():
            if s["resources"][res] > ab and self.meine("market", True) and self.zeit() - self.bau_t.get("verkauf", -99) > 4:
                self.befehl({"action": "trade", "resource": res, "buy": False, "lots": 1})
                self.bau_t["verkauf"] = self.zeit()
        zahl = collections.Counter(u["type"] for u in s["units"])
        for b in s["buildings"]:
            zahl.update(b["training"])
        for typ, n in p["truppen"].items():
            k = {"Militia": {"food": 60, "gold": 20}, "SpearMan": {"food": 35, "wood": 25}, "Archer": {"wood": 25, "gold": 45},
                 "Skirmisher": {"food": 25, "wood": 35}, "Scout": {"food": 80}, "Cavalry": {"food": 60, "gold": 75}, "Ram": {"wood": 160, "gold": 75},
                 "Catapult": {"wood": 160, "gold": 135}, "Monk": {"gold": 100}, "Trebuchet": {"wood": 200, "gold": 200}, "Longbowman": {"wood": 35, "gold": 40}}[typ]
            geb = {"Militia": "barracks", "SpearMan": "barracks", "Archer": "archeryrange", "Skirmisher": "archeryrange", "Scout": "stable",
                   "Cavalry": "stable", "Ram": "siegeworkshop", "Catapult": "siegeworkshop", "Monk": "monastery", "Trebuchet": "castle", "Longbowman": "castle"}[typ]
            hs = self.meine(geb, True)
            if zahl[typ] < n and hs and min(len(h["training"]) for h in hs) < 2 and self.kann(k, spare):
                self.befehl({"action": "trainsoldier", "type": typ, "count": 1})
                return
        for tech in p["forschung"]:
            if tech in s["researchable"] and s["resources"]["food"] >= spare.get("food", 0):
                self.befehl({"action": "research", "tech": tech}, leise=True)
                break

    # --- Militär ---
    def feinde(self):
        return [e for e in self.s["enemies"]]

    def kampf(self):
        s, p = self.s, self.plan
        t = self.zeit()
        for e in s["enemies"]:
            if e["building"]:
                self.feind_geb[(e["x"], e["y"])] = (e["kind"], e["townCenter"], t, e["hp"])
        angriff = self.angriff_jetzt(self.soldaten())
        sold = [u for u in self.soldaten() if u["id"] != self.kundschafter or angriff]
        if not sold:
            return
        mx, my = self.mitte()
        nah = [e for e in s["enemies"] if not e["building"] and (math.dist((e["x"], e["y"]), (mx, my)) < p.get("wache", 22))]
        if t - self.bau_t.get("kampf", -9) < 2:
            return
        self.bau_t["kampf"] = t
        if not angriff:
            weg = [u["id"] for u in sold if math.dist((u["x"], u["y"]), (mx, my)) > p.get("wache", 22) + 6]
            if weg and t - self.bau_t.get("heim", -99) > 6:
                self.bau_t["heim"] = t
                self.befehl({"action": "move", "units": weg, "x": self.sammelort()[0], "y": self.sammelort()[1]})
        if nah and not angriff:
            nah.sort(key=lambda e: (not e["attacking"], not e["armed"], math.dist((e["x"], e["y"]), (sold[0]["x"], sold[0]["y"]))))
            z = nah[0]
            frei = [u["id"] for u in sold if u["state"] not in ("attacking",)]
            if frei:
                self.befehl({"action": "attack", "units": frei, "x": z["x"], "y": z["y"]}, leise=True)
            return
        if angriff:
            zx, zy = self.gegnerort()
            sicht = [e for e in s["enemies"]]
            frei = [u for u in sold if u["state"] != "attacking"]
            if not frei:
                return
            cx = sum(u["x"] for u in sold) / len(sold); cy = sum(u["y"] for u in sold) / len(sold)
            nahe = [e for e in sicht if math.dist((e["x"], e["y"]), (cx, cy)) < 14]
            if nahe:
                def wert(e):
                    d = math.dist((e["x"], e["y"]), (cx, cy))
                    if e["building"]:
                        return 20 + d + (-12 if e["townCenter"] else 0)
                    return d + (0 if e["armed"] else 4)
                z = min(nahe, key=wert)
                self.befehl({"action": "attack", "units": [u["id"] for u in frei], "x": z["x"], "y": z["y"]}, leise=True)
            elif t - self.bau_t.get("marsch", -99) > 8:
                self.befehl({"action": "move", "units": [u["id"] for u in sold], "x": zx, "y": zy})
                self.bau_t["marsch"] = t
        elif t - self.bau_t.get("sammel", -99) > 12:
            sx, sy = self.sammelort()
            fern = [u["id"] for u in sold if math.dist((u["x"], u["y"]), (sx, sy)) > 6 and u["state"] == "idle"]
            if fern:
                self.befehl({"action": "move", "units": fern, "x": sx, "y": sy})
            self.bau_t["sammel"] = t

    def moenche(self):
        s, p, t = self.s, self.plan, self.zeit()
        m = [u for u in s["units"] if u["kind"] == "monk"]
        if not m or t - self.bau_t.get("moench", -99) < 3:
            return
        self.bau_t["moench"] = t
        frei = [u for u in m if u["state"] in ("idle", "guarding") and not u["relic"] and t - self.auftrag.get(u["id"], (0, 0, -99))[2] > 8]
        kloster = self.meine("monastery", True)
        belegt = {a[1] for i, a in self.auftrag.items() if a[0] == "reliquie" and t - a[2] < 150}
        for u in frei:
            nahe = [e for e in s["enemies"] if not e["building"] and math.dist((e["x"], e["y"]), (u["x"], u["y"])) < 11]
            rel = [tuple(r) for r in s["relics"] if tuple(r) not in belegt]
            if nahe and p.get("bekehren", True):
                z = min(nahe, key=lambda e: math.dist((e["x"], e["y"]), (u["x"], u["y"])))
                self.befehl({"action": "attack", "unit": u["id"], "x": z["x"], "y": z["y"]})
                self.auftrag[u["id"]] = ("bekehren", (z["x"], z["y"]), t, z["kind"])
                log("verlauf.log", f"[{t/60:5.1f}] Mönch {u['id']} bekehrt {z['kind']} bei ({z['x']},{z['y']})")
            elif rel and kloster and p.get("reliquien", True):
                z = min(rel, key=lambda r: math.dist(r, (u["x"], u["y"])))
                self.befehl({"action": "move", "unit": u["id"], "x": z[0], "y": z[1]})
                self.auftrag[u["id"]] = ("reliquie", z, t, "gold")
                belegt.add(z)
                log("verlauf.log", f"[{t/60:5.1f}] Mönch {u['id']} holt Reliquie {z}")
            elif self.greift_an:
                so = self.soldaten()
                if so:
                    self.befehl({"action": "move", "unit": u["id"], "x": so[0]["x"], "y": so[0]["y"]})
                    self.auftrag[u["id"]] = ("folgen", (so[0]["x"], so[0]["y"]), t, "")

    def erkunde(self):
        p = self.plan
        ziele = p.get("erkunden")
        if ziele is None:
            ziele = self.ring()
        if not ziele or self.greift_an:
            return
        u = next((u for u in self.s["units"] if u["id"] == self.kundschafter), None)
        if u is None:
            kand = [u for u in self.s["units"] if u["kind"] == "scout"] or [u for u in self.soldaten() if u["type"] == "Militia"][:1]
            if not kand:
                return
            u = kand[0]
            self.kundschafter = u["id"]
        if not self.ecken:
            self.ecken = [tuple(z) for z in ziele]
        z = self.ecken[0]
        t = self.zeit()
        if math.dist((u["x"], u["y"]), z) < 4 or t - self.bau_t.get("eck", t) > 60:
            self.ecken.append(self.ecken.pop(0)); self.bau_t["eck"] = t; z = self.ecken[0]
        if (u["state"] == "idle" or self.bau_t.get("gehwer") != u["id"]) and t - self.bau_t.get("geh", -9) > 2:
            self.bau_t["gehwer"] = u["id"]
            self.bau_t["geh"] = t
            self.bau_t.setdefault("eck", t)
            self.befehl({"action": "move", "unit": u["id"], "x": z[0], "y": z[1]})

    # --- Beobachten ---
    def beobachte(self):
        s = self.s
        t = self.zeit()
        for u in s["units"]:
            sp = self.spur[u["id"]]
            sp.append((t, u["x"], u["y"], u["state"], u["hp"]))
            if len(sp) >= 12:
                alt = sp[0]
                gleich = all(a[1] == u["x"] and a[2] == u["y"] for a in sp)
                if gleich and all(a[3] == "moving" for a in sp) and t - alt[0] > 8:
                    self.auffaellig(f"steht{u['id']}", f"{u['type']} {u['id']} ist seit {t-alt[0]:.0f} s „moving“ auf derselben Kachel ({u['x']},{u['y']}), sammelt {u['gathering']} ({u['gatheringX']},{u['gatheringY']}), Baustelle {u['buildingId']}", 60)
                wege = [(a[1], a[2]) for a in sp]
                if u["kind"] != "villager" and len(set(wege)) in (2, 3) and len(wege) >= 30:
                    wechsel = sum(1 for a, b in zip(wege, wege[1:]) if a != b)
                    if wechsel > 14:
                        self.auffaellig(f"zitter{u['id']}", f"{u['type']} {u['id']} pendelt zwischen {sorted(set(wege))}, Zustand {u['state']}", 60)
            if len(sp) >= 2 and sp[-2][4] > u["hp"]:
                um = [(c, (x, y)) for y in range(max(0, u["y"] - 6), min(len(self.karte), u["y"] + 7)) for x in range(max(0, u["x"] - 6), min(len(self.karte[0]), u["x"] + 7)) if (c := self.karte[y][x]) in "re"] if self.karte else []
                fe = [(e["kind"], e["x"], e["y"], e["attacking"]) for e in s["enemies"] if math.dist((e["x"], e["y"]), (u["x"], u["y"])) < 10]
                log("treffer.log", f"[{t/60:5.2f}] {u['type']} {u['id']} ({u['x']},{u['y']}) {sp[-2][4]}->{u['hp']} {u['state']} {u['gathering']} {u['gatheringX']},{u['gatheringY']} | Tiere {um} | Feinde {fe[:5]}")
            if u["hp"] > u["maxHp"] or u["hp"] <= 0:
                self.auffaellig(f"hp{u['id']}", f"{u['type']} {u['id']}: {u['hp']}/{u['maxHp']} LP")
            x, y = u["x"], u["y"]
            if self.karte and 0 <= y < len(self.karte) and 0 <= x < len(self.karte[0]) and self.karte[y][x] in "~" and u["type"] not in ("TransportShip", "WarShip", "FishingBoat") and s["season"] != "winter":
                self.auffaellig(f"nass{u['id']}", f"{u['type']} {u['id']} steht im Wasser ({x},{y})")
        for r, v in s["resources"].items():
            if v < 0:
                self.auffaellig("neg" + r, f"{r} ist negativ: {v}")
        if t > 10 and (s["fps"] < 40 or s["updateMs"] > 12):
            self.auffaellig("fps", f"langsam: {s['fps']:.0f} Bilder/s, Rechnen {s['updateMs']:.1f} ms, Zeichnen {s['drawMs']:.1f} ms, Einheiten {len(s['units'])}", 60)
        if s["popCount"] != len(s["units"]):
            plaetze = sum(2 if u["type"] in ("Ram", "Catapult") else 3 if u["type"] == "Trebuchet" else 1 for u in s["units"])
            if plaetze != s["popCount"]:
                self.auffaellig("bev", f"Bevölkerung {s['popCount']}, aber {plaetze} Plätze an Einheiten")
        ids = {u["id"]: u for u in s["units"]}
        for i, u in self.alt.items():
            if i not in ids:
                log("verlauf.log", f"[{t/60:5.1f}] verloren: {u['type']} bei ({u['x']},{u['y']}) mit zuletzt {u['hp']} LP, Zustand {u['state']}")
        self.alt = ids
        b = {x["id"]: x for x in s["buildings"]}
        for i, x in getattr(self, "altb", {}).items():
            if i not in b:
                log("verlauf.log", f"[{t/60:5.1f}] Gebäude verloren: {x['type']} ({x['x']},{x['y']})")
            elif not x["complete"] and b[i]["complete"]:
                log("verlauf.log", f"[{t/60:5.1f}] fertig: {x['type']} ({x['x']},{x['y']})")
        self.altb = b

    def kamera(self):
        if not self.plan.get("kamera", True):
            return
        if self.kamera_flotte():
            return
        t = time.time()
        s = self.s
        kampf = [e for e in s["enemies"] if not e["building"] and (e["attacking"] or e["armed"])]
        sold = [u for u in self.soldaten() if u["state"] == "attacking"]
        if sold and kampf:
            pause, ziel = 5, (sold[0]["x"], sold[0]["y"])
        elif kampf:
            pause, ziel = 6, (kampf[0]["x"], kampf[0]["y"])
        elif self.greift_an and self.soldaten():
            so = self.soldaten(); pause, ziel = 6, (so[len(so) // 2]["x"], so[len(so) // 2]["y"])
        else:
            # durchs Dorf wandern: Baustellen, dann Arbeiter
            stellen = [(b["x"] + 1, b["y"] + 1) for b in s["buildings"] if not b["complete"]] + [self.mitte()] + [(u["x"], u["y"]) for u in self.leute()[::4]]
            pause, ziel = 14, stellen[int(t / 14) % len(stellen)]
        if t - self.kamera_t > pause:
            self.kamera_t = t
            self.befehl({"action": "camera", "x": int(ziel[0]), "y": int(ziel[1])}, leise=True)

    def leistung(self):
        # alle 5 s Wanduhr eine Messzeile: Tempo soll/ist, Bilder/s, Rechen- und Zeichenzeit, liegt das Fenster vorn?
        s, w = self.s, time.perf_counter()
        a = self.lst
        if a and w - a[0] < 5:
            return
        pid = ctypes.c_ulong(); h = ctypes.windll.user32.GetForegroundWindow()
        ctypes.windll.user32.GetWindowThreadProcessId(h, ctypes.byref(pid))
        vorn = pid.value == int(open(os.path.join(HIER, "pid.txt"), encoding="utf-8-sig").read())
        if a and s["tempo"] == a[2]:
            ist = (s["gameSeconds"] - a[1]) / (w - a[0])
            neu = not os.path.exists(os.path.join(HIER, "leistung.csv"))
            if neu: log("leistung.csv", "min;tempo;ist;fps;update_ms;draw_ms;vorn;einheiten_eigene;bev_eigene;feinde_sichtbar")
            log("leistung.csv", f"{s['gameSeconds']/60:.2f};{s['tempo']};{ist:.2f};{s['fps']:.1f};{s['updateMs']:.2f};{s['drawMs']:.2f};{int(vorn and a[3])};{len(s['units'])};{s['popCount']};{len(s['enemies'])};{s['season']};{s['cameraX']},{s['cameraY']}")
        self.lst = (w, s["gameSeconds"], s["tempo"], vorn)

    def runde(self):
        with open(PLAN, encoding="utf-8") as f:
            self.plan = json.load(f)
        code, s = frage("/state?owner=0")
        if code != 200:
            log("auffaellig.log", f"/state -> {code}")
            return True
        self.s = s
        if s["winner"] is not None or s.get("gameOver"):
            log("verlauf.log", f"[{self.zeit()/60:5.1f}] ENDE: Sieger {s['winner']}")
            return False
        if not s["running"]:
            return True
        self.lade_karte()
        self.phase()
        if s["tempo"] != self.plan.get("tempo", 1):
            self.befehl({"action": "tempo", "factor": self.plan.get("tempo", 1)})
        self.leistung()
        self.beobachte()
        self.erkunde()
        self.flotte()
        self.ausbildung()
        self.bauten()
        self.verteile()
        self.kampf()
        self.moenche()
        self.kamera()
        t = self.zeit()
        if t - self.bau_t.get("stand", -99) > 30:
            self.bau_t["stand"] = t
            for o in range(1, s.get("players", 2)):
                c, g = frage(f"/state?owner={o}")
                if c == 200 and not g.get("defeated"):
                    z = collections.Counter(u["type"] for u in g["units"]); unt = sum(u["state"] == "idle" and u["kind"] == "villager" for u in g["units"])
                    log("gegner.log", f"[{t/60:5.1f}] {'Spieler ' + str(o) + ' ' if s.get('players', 2) > 2 else ''}{g['age']}{'->'+g['ageTarget'] if g['ageTarget'] else ''} Bev {g['popCount']}/{g['popCap']} {g['resources']} {dict(z)} untätige Dorfbewohner {unt} Gebäude {dict(collections.Counter(b['type'] for b in g['buildings']))} Techs {g['techs']} Reliquien {g['relicsHeld']}")
            r = s["resources"]
            so = collections.Counter(u["type"] for u in self.soldaten())
            fe = collections.Counter(e["kind"] for e in s["enemies"] if not e["building"])
            log("verlauf.log", f"[{t/60:5.1f}] {s['age']}{'->'+s['ageTarget'] if s['ageTarget'] else ''} {s['season']} Bev {s['popCount']}/{s['popCap']} Dorf {len(self.leute())} {dict(self.zahl)} "
                               f"Mönche {sum(u['kind'] == 'monk' for u in s['units'])} Reliquien {s['relicsHeld']} N{r['food']} H{r['wood']} G{r['gold']} S{r['stone']} Soldaten {dict(so)} Feinde {dict(fe)} fps {s['fps']:.0f} upd {s['updateMs']:.1f} draw {s['drawMs']:.1f}")
        return True

