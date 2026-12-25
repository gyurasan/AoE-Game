"""Die Flotte des Skript-Spielers (docs/KI-Partie.md): auf der Wikinger-Karte baut er einen Hafen und Schiffe, besiedelt
Nachbarinseln und landet mit den Soldaten beim Gegner (Nutzer 2026-12-23). Spieler erbt von Flotte.

Gesteuert über plan["flotte"]: "an" ist true, false oder "auto" (nur, wenn lauf/land.txt "wiking" nennt). Einheiten, die die
Flotte führt - Siedler und Landungstrupp -, fasst die übrige Steuerung nicht an (leute() und soldaten() lassen sie aus).
"""
import collections
import math
import os
import traceback

SCHIFFE = {"TransportShip", "WarShip", "FishingBoat"}
LAND = set(".wgsfaerOX#")      # Zeichen in /map, auf denen man steht oder baut
ERZ = "gsw"
PLAETZE = 5                    # so viele Einheiten trägt ein Transportschiff
SEITE = 2                      # Kacheln je Seite: Lager, Haus und Turm sind alle 2x2 (BuildingRules.SizeOf)
KOSTEN = {"TransportShip": {"wood": 125}, "WarShip": {"wood": 90, "gold": 30}, "FishingBoat": {"wood": 75}}
VORGABE = {"an": "auto", "transporter": 4, "kriegsschiffe": 3, "fischerboote": 2, "inseln": 2, "siedler": 4, "landung": 28}


def abstand(a, b):
    return math.dist((a["x"], a["y"]), (b["x"], b["y"]))


class Flotte:
    # --- Zustand ---
    @property
    def fl(self):
        if "_fl" not in self.__dict__:
            self._fl = {"siedlungen": [], "sturm": set(), "fahrten": {}, "besucht": set(), "takt": {}, "nr": {}, "inseln": [], "spart": False}
        return self._fl

    def fl_plan(self, feld):
        return (self.plan.get("flotte") or {}).get(feld, VORGABE[feld])

    def flotte_aktiv(self):
        an = self.fl_plan("an")
        if an != "auto":
            return bool(an)
        if "_land" not in self.__dict__:
            try:
                with open(os.path.join(self.LAUF, "land.txt"), encoding="utf-8-sig") as f:
                    self._land = f.read().strip().lower()
            except OSError:
                self._land = ""
        return self._land == "wiking"

    def flotte_fuehrt(self, u):
        """Gehört die Einheit den Siedlern oder dem Landungstrupp?"""
        return u["id"] in self.fl["sturm"] or any(u["id"] in s["leute"] for s in self.fl["siedlungen"])

    def melde(self, text):
        self.log("verlauf.log", f"[{self.zeit()/60:5.1f}] FLOTTE {text}")

    def faellig(self, was, pause):
        """Höchstens alle pause Spielsekunden einmal wahr."""
        t = self.zeit()
        if t - self.fl["takt"].get(was, -999) < pause:
            return False
        self.fl["takt"][was] = t
        return True

    def schicke(self, ids, x, y, art="move"):
        return self.befehl({"action": art, "units": list(ids), "x": int(x), "y": int(y)}, leise=True) if ids else []

    # --- Inseln ---
    def zaehle_inseln(self):
        """Teilt das bekannte Land in zusammenhängende Inseln: nr[(x, y)] = Nummer, inseln[Nummer] = Kacheln."""
        k, nr, inseln = self.karte, {}, []
        h, b = len(k), len(k[0])
        for y in range(h):
            for x in range(b):
                if k[y][x] not in LAND or (x, y) in nr:
                    continue
                offen, kacheln = [(x, y)], []
                nr[(x, y)] = len(inseln)
                while offen:
                    a, c = offen.pop()
                    kacheln.append((a, c))
                    for n in ((a + 1, c), (a - 1, c), (a, c + 1), (a, c - 1)):
                        if 0 <= n[0] < b and 0 <= n[1] < h and n not in nr and k[n[1]][n[0]] in LAND:
                            nr[n] = len(inseln)
                            offen.append(n)
                inseln.append(kacheln)
        self.fl["nr"], self.fl["inseln"] = nr, inseln

    def insel_bei(self, x, y, weit=2):
        """Nummer der Insel auf oder dicht neben der Kachel, sonst None."""
        nr = self.fl["nr"]
        for r in range(weit + 1):
            for dx in range(-r, r + 1):
                for dy in range(-r, r + 1):
                    if (int(x) + dx, int(y) + dy) in nr:
                        return nr[(int(x) + dx, int(y) + dy)]
        return None

    def heimat(self):
        return self.insel_bei(*self.mitte(), 3)

    def zu_fuss(self, x, y):
        """Liegt die Kachel auf der eigenen Insel? Ohne Flotte immer wahr."""
        if not self.flotte_aktiv() or not self.fl["nr"]:
            return True
        return self.fl["nr"].get((x, y)) == self.heimat()

    # --- Ablauf ---
    def flotte(self):
        """Ein Durchgang, höchstens alle 1,5 Spielsekunden. Fehler landen in spieler-fehler.log, die Partie läuft weiter."""
        if not self.flotte_aktiv():
            return
        if not self.faellig("runde", 1.5):
            if self.fl["spart"]:   # auch dazwischen, sonst gibt das Dorf das Holz gleich wieder aus
                self.s["resources"]["wood"] = 0
            return
        self.fl["spart"] = False
        try:
            if not self.fl["nr"] or self.faellig("inseln", 10):
                self.zaehle_inseln()
            self.lebt = {u["id"]: u for u in self.s["units"] + self.s["ships"]}
            self.fl["sturm"] &= set(self.lebt)
            for s in self.fl["siedlungen"]:
                s["leute"] &= set(self.lebt)
            hafen = self.hafen()
            self.kriegsschiffe()
            if hafen:
                self.schiffe_bauen(hafen)
                self.fischen(hafen)
            self.transporte(hafen)
            self.zuordnen()
            for s in self.fl["siedlungen"]:
                self.siedeln(s)
            self.landungstrupp()
            if self.fl["spart"]:
                self.s["resources"]["wood"] = 0
        except Exception:
            self.log("spieler-fehler.log", traceback.format_exc())

    def flotte_von(self, typ):
        return [u for u in self.s["ships"] if u["type"] == typ]

    def hafen(self):
        """Der erste fertige Hafen; gibt es keinen, wird einer gebaut und bis dahin Holz dafür aufgehoben."""
        haefen = self.meine("Dock")
        if not haefen:
            r = self.s["resources"]
            if r["wood"] >= 150:
                (mx, my), (zx, zy) = self.mitte(), self.gegnerort()
                if self.baue("Dock", mx + (12 if zx > mx else -12), my + (8 if zy > my else -8), {"wood": 150}, radius=30, helfer=4):
                    self.melde("baut Hafen")
            elif len(self.leute()) >= 12:
                self.fl["spart"] = True
        return next((h for h in haefen if h["complete"]), None)

    def schiffe_bauen(self, hafen):
        """Erst von jeder Art eines (Fischerboote gleich alle), dann die volle Zahl; nie mehr als zwei in der Schlange."""
        if len(hafen["training"]) >= 2:
            return
        zahl = collections.Counter(hafen["training"]) + collections.Counter(u["type"] for u in self.s["ships"])
        tr, kr = self.fl_plan("transporter"), self.fl_plan("kriegsschiffe")
        for typ, soll in (("TransportShip", min(1, tr)), ("WarShip", min(1, kr)), ("FishingBoat", self.fl_plan("fischerboote")),
                          ("TransportShip", tr), ("WarShip", kr)):
            if zahl[typ] >= soll:
                continue
            if self.kann(KOSTEN[typ]):
                a = self.befehl({"action": "trainsoldier", "type": typ, "count": 1}, leise=True)
                if a and a[0]["ok"]:
                    self.melde(f"bildet {typ} aus")
                    for gut, menge in KOSTEN[typ].items():   # im selben Durchgang nicht noch einmal ausgeben
                        self.s["resources"][gut] -= menge
            return

    def fischen(self, hafen):
        fisch = list(self.felder("i"))
        for u in self.flotte_von("FishingBoat"):
            if u["state"] == "idle" and fisch:
                z = min(fisch, key=lambda c: math.dist(c, (hafen["x"], hafen["y"])) + 0.3 * math.dist(c, (u["x"], u["y"])))
                self.schicke([u["id"]], *z, art="gather")

    def kriegsschiffe(self):
        """Feinde in Reichweite beschießen, zuerst Schiffe. Sonst erkundet das erste die Karte, die übrigen begleiten die Landung."""
        punkte = [(x, y) for x in range(8, self.s["width"], 16) for y in range(6, self.s["height"], 14)]
        offen = sorted((p for p in punkte if p not in self.fl["besucht"]), key=lambda p: math.dist(p, self.mitte()))
        for i, u in enumerate(self.flotte_von("WarShip")):
            nah = [e for e in self.s["enemies"] if abstand(e, u) < 9]
            if nah and u["state"] != "attacking":
                e = min(nah, key=lambda e: (e["kind"] not in ("transportship", "warship"), e["building"], abstand(e, u)))
                self.schicke([u["id"]], e["x"], e["y"], "attack")
            elif not nah and u["state"] == "idle":
                if i == 0 and offen:
                    self.fl["besucht"].add(offen[0])
                    self.schicke([u["id"]], *offen[0])
                elif self.fl["sturm"]:
                    self.schicke([u["id"]], *self.gegnerort())

    # --- Transporte ---
    def landeplatz(self):
        """Begehbare Kachel auf der Insel des Gegners, dem Stadtzentrum am nächsten; unbekannt: sein Ort selbst."""
        g = tuple(map(int, self.gegnerort()))
        i = self.fl["nr"].get(g)
        frei = [c for c in self.fl["inseln"][i] if self.karte[c[1]][c[0]] == "."] if i is not None else []
        return min(frei, key=lambda c: math.dist(c, g)) if frei else g

    def neue_insel(self):
        """Ziel der nächsten Siedler: nahe Insel mit Erz, am liebsten Gold, ohne fremde Gebäude und noch nicht besiedelt."""
        tabu = {self.heimat(), self.fl["nr"].get(tuple(map(int, self.gegnerort())))}
        tabu |= {self.fl["nr"].get(s["ziel"]) for s in self.fl["siedlungen"]}
        kand = []
        for i, kacheln in enumerate(self.fl["inseln"]):
            if i in tabu or len(kacheln) < 35 or any(self.karte[y][x] == "X" for x, y in kacheln):
                continue
            erz = [c for c in kacheln if self.karte[c[1]][c[0]] in ERZ]
            gold = [c for c in erz if self.karte[c[1]][c[0]] == "g"]
            if len(erz) >= 4:
                c = min(gold or erz, key=lambda c: math.dist(c, self.mitte()))
                if any(math.dist(c, s["ziel"]) < 16 for s in self.fl["siedlungen"]):
                    continue   # wohl dieselbe Insel, nur vom Nebel geteilt
                kand.append((math.dist(c, self.mitte()) - (15 if gold else 0), c))
        return min(kand)[1] if kand else None

    def beladen(self, schiff, art, ids, ziel):
        self.fl["fahrten"][schiff["id"]] = {"art": art, "phase": "laden", "ids": ids, "ziel": ziel, "t": self.zeit(), "nach": self.zeit()}
        self.schicke(ids, schiff["x"], schiff["y"])

    def freigeben(self, ids):
        """Diese Einheiten gehören wieder zur übrigen Steuerung."""
        self.fl["sturm"] -= set(ids)
        for s in self.fl["siedlungen"]:
            s["leute"] -= set(ids)

    def transporte(self, hafen):
        fahrten, t = self.fl["fahrten"], self.zeit()
        for i in [i for i in fahrten if i not in self.lebt]:
            self.freigeben([u for u in fahrten[i]["ids"] if u in self.lebt and not self.lebt[u]["aboard"]])
            del fahrten[i]
        for u in self.flotte_von("TransportShip"):
            f = fahrten.get(u["id"])
            if f is None:
                if u["state"] == "idle":
                    self.neue_fahrt(u)
                continue
            ids = [i for i in f["ids"] if i in self.lebt]
            drin = [i for i in ids if self.lebt[i]["aboard"]]
            if not ids:
                del fahrten[u["id"]]
            elif t - f["t"] > 150:
                self.melde(f"Fahrt {f['art']} aufgegeben ({f['phase']}, {len(drin)} an Bord)")
                self.freigeben(i for i in ids if i not in drin)
                del fahrten[u["id"]]
            elif f["phase"] == "laden":
                if len(drin) == len(ids) or drin and t - f["t"] > 45:
                    self.freigeben(i for i in ids if i not in drin)
                    f.update(ids=drin, phase="fahrt", t=t, nach=t)
                    self.schicke([u["id"]], *f["ziel"])
                    self.melde(f"{f['art']}: Schiff legt ab mit {len(drin)} an Bord nach {f['ziel']}")
                elif t - f["nach"] > 8:
                    f["nach"] = t
                    self.schicke([i for i in ids if i not in drin and self.lebt[i]["state"] == "idle"], u["x"], u["y"])
            elif not drin:
                v = self.lebt[ids[0]]
                self.melde(f"{f['art']}: {len(ids)} an Land bei ({v['x']},{v['y']})")
                del fahrten[u["id"]]
                if hafen:
                    self.schicke([u["id"]], hafen["x"] + 1, hafen["y"] + 1)
            elif u["state"] == "idle" and t - f["nach"] > 6:
                f["nach"] = t
                self.schicke([u["id"]], *(self.landeplatz() if f["art"] == "Landung" else f["ziel"]))

    def neue_fahrt(self, schiff):
        """Ein freies Transportschiff: Reste absetzen, sonst Siedler für eine neue Insel, sonst Soldaten zum Gegner."""
        t, heim = self.zeit(), self.heimat()
        an_bord = [i for i in schiff["passengers"] if i in self.lebt]
        if an_bord:
            siedlung = next((s for s in self.fl["siedlungen"] if set(an_bord) & s["leute"]), None)
            ziel = siedlung["ziel"] if siedlung else self.landeplatz()
            self.fl["fahrten"][schiff["id"]] = {"art": "Siedler" if siedlung else "Landung", "phase": "fahrt", "ids": an_bord, "ziel": ziel, "t": t, "nach": t}
            self.schicke([schiff["id"]], *ziel)
            return
        if heim is None:
            return
        faehrt = any(f["art"] == "Siedler" for f in self.fl["fahrten"].values())
        steht = all(s["gebaut"] for s in self.fl["siedlungen"])   # die vorige Insel hat schon ein Lager
        if self.s["age"] != "dark" and not faehrt and steht and len(self.fl["siedlungen"]) < self.fl_plan("inseln"):
            ziel = self.neue_insel()
            wer = sorted((v for v in self.leute() if not v["buildingId"] and not v["aboard"] and v["id"] != self.kundschafter
                          and self.insel_bei(v["x"], v["y"]) == heim), key=lambda v: abstand(v, schiff))[:min(self.fl_plan("siedler"), PLAETZE)]
            if ziel and len(wer) == min(self.fl_plan("siedler"), PLAETZE) and len(self.leute()) >= 16:
                ids = [v["id"] for v in wer]
                self.fl["siedlungen"].append({"ziel": ziel, "leute": set(ids), "gebaut": set(), "zu": set(), "suche": {}})
                self.beladen(schiff, "Siedler", ids, ziel)
                self.melde(f"Siedler steigen ein, Ziel Insel bei {ziel}")
                return
        sold = [v for v in self.soldaten() if v["id"] != self.kundschafter and self.insel_bei(v["x"], v["y"]) == heim]
        flott = [x for x in self.flotte_von("TransportShip") if x["state"] == "idle"]
        beginn = len(sold) >= self.fl_plan("landung") and len(flott) >= min(self.fl_plan("transporter"), 4)
        welle = t - self.fl["takt"].get("welle", -999) < 60 and len(sold) >= 3
        nachschub = len(self.fl["sturm"]) >= 12 and len(sold) >= PLAETZE
        if not (beginn or welle or nachschub):
            return
        if beginn and not welle:
            self.fl["takt"]["welle"] = t
            self.melde(f"Landung beim Gegner beginnt: {len(sold)} Soldaten bereit")
        sold.sort(key=lambda v: (v["type"] != "Ram", abstand(v, schiff)))
        ids = [v["id"] for v in sold[:PLAETZE]]
        self.fl["sturm"] |= set(ids)
        self.beladen(schiff, "Landung", ids, self.landeplatz())

    # --- An Land ---
    def zuordnen(self):
        """Wer auf einer fremden Insel steht, gehört dorthin: Soldaten zum Landungstrupp, Dorfbewohner zur Siedlung."""
        heim, feind = self.heimat(), self.fl["nr"].get(tuple(map(int, self.gegnerort())))
        for v in self.s["units"]:
            if v["aboard"] or v["type"] in SCHIFFE or v["type"] == "Monk":
                continue
            i = self.insel_bei(v["x"], v["y"])
            if i is None or i == heim or heim is None:
                continue
            if v["type"] != "Villager":
                if i == feind:
                    self.fl["sturm"].add(v["id"])
            elif not self.flotte_fuehrt(v):
                s = next((s for s in self.fl["siedlungen"] if self.fl["nr"].get(s["ziel"]) == i), None)
                if s:
                    s["leute"].add(v["id"])

    def siedeln(self, s):
        """Siedler an Land: Bergbau- und Holzlager, Haus und Turm bauen, sonst sammeln, Gold zuerst."""
        insel = self.fl["nr"].get(s["ziel"])
        da = [self.lebt[i] for i in s["leute"] if not self.lebt[i]["aboard"] and self.insel_bei(self.lebt[i]["x"], self.lebt[i]["y"]) == insel]
        if not da or insel is None:
            return
        kacheln = self.fl["inseln"][insel]
        holz = [q for q in kacheln if self.karte[q[1]][q[0]] == "w"]
        for typ, kosten, orte in (("MiningCamp", {"wood": 100}, [s["ziel"]]), ("LumberCamp", {"wood": 100}, holz), ("House", {"wood": 25}, [s["ziel"]]),
                                  ("Tower", {"wood": 50, "stone": 125}, [s["ziel"]])):
            if typ in s["gebaut"]:
                continue
            if not orte:
                s["gebaut"].add(typ)
                continue
            if not self.kann(kosten):
                if typ.endswith("Camp"):   # die Lager gehen vor
                    self.fl["spart"] = True
                break
            if self.faellig("siedlungsbau", 6):
                self.siedlung_bauen(s, typ, kosten, min(orte, key=lambda q: math.dist(q, s["ziel"])), da)
            break
        quellen = [c for c in kacheln if self.karte[c[1]][c[0]] in ERZ]
        for u in da:
            if u["state"] == "idle" and quellen:
                e = min(quellen, key=lambda c: (self.karte[c[1]][c[0]] != "g", math.dist(c, (u["x"], u["y"]))))
                quellen.remove(e)
                self.schicke([u["id"]], *e, art="gather")

    def siedlung_bauen(self, s, typ, kosten, ort, da):
        """Sucht den Platz selbst: /place kennt nur die Insel des Stadtzentrums. Abgelehnte Plätze kommen nicht wieder dran."""
        n, insel = SEITE, self.fl["nr"][s["ziel"]]
        frei = {c for c in self.fl["inseln"][insel] if self.karte[c[1]][c[0]] == "."}
        platz = sorted((c for c in frei if math.dist(c, ort) <= 10 and (typ, c) not in s["zu"]
                        and all((c[0] + i, c[1] + j) in frei for i in range(n) for j in range(n))
                        and sum((c[0] + i, c[1] + j) in frei for i in range(-1, n + 1) for j in range(-1, n + 1)) >= n * n + 4),
                       key=lambda c: math.dist((c[0] + n / 2, c[1] + n / 2), ort))
        for x, y in platz[:5]:
            r = self.befehl({"action": "build", "type": typ, "x": x, "y": y, "builders": [u["id"] for u in da[:2]]}, leise=True)
            if r and r[0]["ok"]:
                s["gebaut"].add(typ)
                for gut, menge in kosten.items():
                    self.s["resources"][gut] -= menge
                self.melde(f"Siedler bauen {typ} bei ({x},{y})")
                return
            s["zu"].add((typ, (x, y)))
        # Kurz nach der Landung liegt viel im Nebel: eine Weile weitersuchen, dann ohne dieses Gebäude weiter
        if self.zeit() - s["suche"].setdefault(typ, self.zeit()) > 90:
            s["gebaut"].add(typ)
            self.melde(f"kein Platz für {typ} bei {ort}")

    def landungstrupp(self):
        """Gelandete Soldaten: erst Bewaffnete in der Nähe, zu zwölft ohne Gegenwehr aufs Stadtzentrum, sonst das Nächste."""
        heim = self.heimat()
        da = [u for u in (self.lebt[i] for i in self.fl["sturm"]) if not u["aboard"] and self.insel_bei(u["x"], u["y"]) != heim]
        frei = [u for u in da if u["state"] != "attacking"]
        if not frei or not self.faellig("sturm", 3):
            return
        ids = [u["id"] for u in frei]
        weg = {id(e): min(abstand(e, u) for u in frei) for e in self.s["enemies"]}
        nah = [e for e in self.s["enemies"] if weg[id(e)] < 14]
        if len(da) >= 12 and not any(e["armed"] and not e["building"] and weg[id(e)] < 8 for e in nah):
            self.schicke(ids, *self.gegnerort(), art="attack")
        elif nah:
            e = min(nah, key=lambda e: weg[id(e)] + ((6 if e["townCenter"] else 20) if e["building"] else 0 if e["armed"] else 4))
            self.schicke(ids, e["x"], e["y"], "attack")
        else:
            self.schicke(ids, *self.landeplatz())

    def kamera_flotte(self):
        """Zeigt Landung, fahrende Transporter oder das Kriegsschiff. Rückgabe: hat die Flotte die Kamera?"""
        if not self.flotte_aktiv() or not hasattr(self, "lebt"):
            return False
        if self.zeit() - self.fl["takt"].get("kamera", -999) < 3:
            return True
        lebt = {u["id"]: u for u in self.s["units"] + self.s["ships"]}
        ziel = [lebt[i] for i in self.fl["sturm"] if i in lebt and not lebt[i]["aboard"] and lebt[i]["state"] == "attacking"] \
            or [lebt[i] for i in self.fl["fahrten"] if i in lebt]
        if not ziel:
            return False
        self.fl["takt"]["kamera"] = self.zeit()
        self.befehl({"action": "camera", "x": int(ziel[0]["x"]), "y": int(ziel[0]["y"])}, leise=True)
        return True


