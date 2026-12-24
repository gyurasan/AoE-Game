using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using BuildingType = AoE.Core.Entities.BuildingType;
using UnitState = AoE.Core.Entities.UnitState;

static partial class Pruefungen
{
    // Sichtkontakt (Nutzer 2026-11-01: "läuft ein Gegnerischer Soldat zu einem eigenen Soldate,
    // muss er angegriffen werden. Aktuell scheinen meine Soldaten nichts zu machen und der
    // Gegnerisch Soldat läuft einfach vorbei"): ein untätiger Soldat greift jeden feindlichen
    // Soldaten an, der ihm in die Sichtweite kommt - im Anmarsch und im Vorbeigehen, nicht erst,
    // wenn der zuschlägt. Weiter draußen bleibt er stehen, Dorfbewohner greifen nicht von selbst
    // an, ein vorbeigehender feindlicher Dorfbewohner bleibt unbehelligt, einem schnellen Späher
    // läuft er nur nach, solange er ihn sieht - und auf der Gegenseite gilt dasselbe.
    // Jeder Teil spielt in einer eigenen Welt; passt die Karte nicht (kein offener Platz, kein
    // Weg vorbei), wird neu gewürfelt statt rot gemeldet.
    internal static void Sichtkontakt(int karte, List<string> verstoesse)
    {
        string wer = $"Karte {karte}, Sichtkontakt";
        int vorher = verstoesse.Count;
        Welt w = null;
        int T = 0;
        Vector2 mitte = Vector2.Zero, weg = Vector2.UnitX;

        bool Frei(int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
            && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
        Unit Neu(UnitType typ, int besitzer, Vector2 kachel)
        {
            var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
            (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
            return u;
        }
        IEnumerable<Vector2> FreieKacheln() => Enumerable.Range(0, w.Map.Width)
            .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
            .Where(c => Frei((int)c.X, (int)c.Y));
        // Die freie Kachel, die dem Wunschpunkt (Weltpixel) am nächsten liegt
        Vector2 Naechste(Vector2 wunsch) => FreieKacheln()
            .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(c), wunsch)).First();
        float Kacheln(Unit a, Unit b) => Vector2.Distance(a.Position, b.Position) / T;
        float Weg(Vector2 von, Vector2 nach) => w.Map.FindPath(von, nach).Count;

        // Frische Welt; gespielt wird weit weg von beiden Stadtzentren (Freiraum), damit
        // weder K6 noch die Sicht der Startdörfer mitmischen. weg zeigt von Stadtzentrum 0
        // über den Platz hinaus.
        bool Aufbau()
        {
            w = new Welt();
            w.Set("cameraZoom", 1f);
            w.Set("cameraPosition", Vector2.Zero);
            T = w.Map.TileSize;
            if (Freiraum(w, 12f) is not { } platz)
                return false;
            mitte = platz;
            var tc0 = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
            weg = Vector2.Normalize(mitte - new Vector2((tc0.X + tc0.Width / 2f) * T, (tc0.Y + tc0.Height / 2f) * T));
            return true;
        }
        // Eine freie Kachel höchstens 10 Kacheln vom Platz, um die herum 2 Kacheln weit alles frei
        // ist und von der aus ein Weg 6 Kacheln weit hinausführt (keine abgeschlossene Lichtung) -
        // dort findet jeder Angreifer einen Standpunkt und jeder Läufer einen Weg vorbei
        Vector2? Offen() => FreieKacheln()
            .Where(c => Vector2.Distance(w.Map.GridToWorld(c), mitte) <= 10f * T)
            .Where(c => Enumerable.Range(-2, 5).All(dx => Enumerable.Range(-2, 5)
                .All(dy => w.Map.GetTile((int)c.X + dx, (int)c.Y + dy) is { ResourceType: null } t
                    && w.Map.IsWalkable((int)c.X + dx, (int)c.Y + dy) && string.IsNullOrEmpty(t.Building))))
            .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(c), mitte))
            .Take(10)
            .Where(c => FreieKacheln()
                .Where(f => Vector2.Distance(f, c) is >= 6f and <= 7f)
                .Take(8)
                .Any(f => Weg(w.Map.GridToWorld(c), w.Map.GridToWorld(f)) > 0))
            .Select(c => (Vector2?)c)
            .FirstOrDefault();
        // Eine freie Kachel etwa abstand Kacheln vom Punkt, von der aus ein kurzer Weg zu ihm
        // führt (Manhattan, die Wegsuche geht nur in vier Richtungen) - oder null
        Vector2? Erreichbar(Vector2 punkt, float abstand) => FreieKacheln()
            .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), punkt) / T - abstand))
            .Take(40)
            .Where(c => Weg(w.Map.GridToWorld(c), punkt) is > 0 and var n && n <= abstand * 2f + 2f)
            .Select(c => (Vector2?)c)
            .FirstOrDefault();
        // Ein Laufweg am posten vorbei: 7 Kacheln vor ihm bis 7 Kacheln hinter ihm, seitlich
        // versetzt. Von den vier Richtungen und beiden Seiten der erste, der ihm am nächsten
        // zwischen 1,5 und 3 Kacheln kommt und nicht ausufert (Hindernisse) - sonst null.
        (Vector2 Start, Vector2 Ziel)? Vorbei(Unit posten)
        {
            foreach (var (dx, dy, s) in new[] { (1f, 0f, 1f), (0f, 1f, 1f), (-1f, 0f, 1f), (0f, -1f, 1f),
                                                (1f, 0f, -1f), (0f, 1f, -1f), (-1f, 0f, -1f), (0f, -1f, -1f) })
            {
                var richtung = new Vector2(dx, dy);
                var seite = new Vector2(-dy, dx) * 2f * s * T;
                var start = Naechste(posten.Position - richtung * 7f * T + seite);
                var ziel = Naechste(posten.Position + richtung * 7f * T + seite);
                var pfad = w.Map.FindPath(w.Map.GridToWorld(start), w.Map.GridToWorld(ziel));
                if (pfad.Count == 0 || pfad.Count > 26)
                    continue;
                float naechst = pfad.Min(p => Vector2.Distance(p, posten.Position)) / T;
                if (naechst >= 1.5f && naechst <= 3f)
                    return (start, ziel);
            }
            return null;
        }
        // Laufbefehl ohne Angriff, wie ihn die KI gibt: bricht Angriffe ab, merkt sich das Ziel
        void Laufe(Unit u, Vector2 kachel)
        {
            u.UnitTarget = null;
            u.AttackTarget = null;
            u.TargetPosition = w.Map.GridToWorld(kachel);
            u.Path = w.Map.FindPath(u.Position, u.TargetPosition);
            u.State = UnitState.Moving;
        }
        // Wie LaufeBis, rechnet aber auch die Sicht von Spieler 1 (wie das Spiel) - sonst hält der
        // Gegner unerkundete Bäume für begehbar, schneidet Ecken ab und verhakt sich
        float Lauf(Func<bool> bedingung, float sekunden) => w.LaufeBis(() =>
        {
            w.Map.UpdateFogOfWarForPlayer(1, w.Map.Units);
            return bedingung();
        }, sekunden);
        // Ein Teil in bis zu acht frischen Welten: false aus dem Ablauf heißt "Karte passt nicht",
        // den Grund nennt Passt
        var gruende = new List<string>();
        bool Passt(string grund)
        {
            gruende.Add(grund);
            return false;
        }
        void Teil(string name, Func<bool> ablauf)
        {
            gruende.Clear();
            for (int versuch = 0; versuch < 8; versuch++)
                if ((Aufbau() || Passt("kein Freiraum")) && ablauf())
                    return;
            verstoesse.Add($"{wer}: Testaufbau - {name}: in acht Welten kein passender Platz ({string.Join(", ", gruende)})");
        }

        // 1. Anmarsch: ein Feind läuft aus 9 Kacheln auf den untätigen Soldaten zu
        float abstand = -1f;
        Teil("Anmarsch", () =>
        {
            if (Offen() is not { } platz)
                return Passt("kein offener Platz");
            var wache = Neu(UnitType.Militia, 0, platz);
            if (Erreichbar(wache.Position, 9) is not { } von)
                return Passt("kein Anmarschweg");
            var feind = Neu(UnitType.Militia, 1, von);
            float sicht = wache.Core.Stats.VisionRange;
            w.Call("AttackUnit", new List<Unit> { feind }, wache);
            if (feind.UnitTarget != wache)
                return Passt("Angriff ohne Weg");
            bool schonGeschlagen = false;
            Lauf(() =>
            {
                if (wache.UnitTarget == feind && abstand < 0f)
                {
                    abstand = Kacheln(wache, feind);
                    schonGeschlagen = feind.State == UnitState.Attacking || wache.Health < wache.MaxHealth;
                }
                return abstand >= 0f || wache.Health < wache.MaxHealth;
            }, 40f);
            if (abstand < 0f)
                verstoesse.Add($"{wer}: ein Feind läuft aus 9 Kacheln auf den untätigen Soldaten zu - der hat kein Ziel ({wache.State}, Feind {feind.State}, {Kacheln(wache, feind):0.0} Kacheln)");
            else if (schonGeschlagen)
                verstoesse.Add($"{wer}: der untätige Soldat greift den anrückenden Feind erst an, als der schon zuschlägt - erwartet, sobald er ihn sieht ({sicht} Kacheln)");
            else if (abstand > sicht + 0.75f)
                verstoesse.Add($"{wer}: der untätige Soldat greift den Feind schon aus {abstand:0.0} Kacheln an - erst in der eigenen Sichtweite ({sicht} Kacheln)");
            Lauf(() => feind.Health < feind.MaxHealth, 15f);
            if (feind.Health >= feind.MaxHealth)
                verstoesse.Add($"{wer}: der anrückende Feind wird nicht getroffen ({feind.Health}/{feind.MaxHealth} LP)");
            return true;
        });

        // 2. Vorbeilaufen: ein Feind geht auf einem Laufbefehl 2 Kacheln neben dem Soldaten vorbei.
        // Ein Soldat 14 Kacheln weiter bleibt stehen, ein Dorfbewohner daneben greift nicht an.
        Teil("Vorbeilaufen", () =>
        {
            if (Offen() is not { } platz)
                return Passt("kein offener Platz");
            var posten = Neu(UnitType.Militia, 0, platz);
            if (Vorbei(posten) is not { } lauf)
                return Passt("kein Weg vorbei");
            var fern = Neu(UnitType.Militia, 0, FreieKacheln()
                .Where(c => Vector2.Distance(w.Map.GridToWorld(c), posten.Position) >= 14f * T)
                .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(c), posten.Position)).First());
            var bauer = Neu(UnitType.Villager, 0, Naechste(posten.Position + new Vector2(T, 0)));
            bauer.Job = null;
            bauer.Path.Clear();
            bauer.State = UnitState.Idle;
            var gast = Neu(UnitType.Militia, 1, lauf.Start);
            Laufe(gast, lauf.Ziel);
            bool imVorbeigehen = false;
            float naechst = float.MaxValue;
            float zeit = Lauf(() =>
            {
                naechst = Math.Min(naechst, Kacheln(posten, gast));
                if (posten.UnitTarget == gast)
                    imVorbeigehen = gast.UnitTarget == null && gast.State == UnitState.Moving;
                return posten.UnitTarget == gast;
            }, 25f);
            if (posten.UnitTarget != gast)
                verstoesse.Add($"{wer}: ein Feind läuft 2 Kacheln neben dem untätigen Soldaten vorbei - der greift nicht an ({posten.State}, nach {zeit:0.0} s, Feind {gast.State}, am nächsten {naechst:0.0} Kacheln)");
            else if (!imVorbeigehen)
                verstoesse.Add($"{wer}: der Soldat greift den vorbeigehenden Feind erst an, als der schon kämpft ({gast.State}) - erwartet im Vorbeigehen");
            if (bauer.UnitTarget != null)
                verstoesse.Add($"{wer}: ein untätiger Dorfbewohner greift den vorbeigehenden Feind von selbst an - nur Soldaten sollen es");
            float treffer = Lauf(() => gast.Health < gast.MaxHealth, 30f);
            if (gast.Health >= gast.MaxHealth)
                verstoesse.Add($"{wer}: der vorbeigehende Feind wird nach {treffer:0} s nicht getroffen ({gast.Health}/{gast.MaxHealth} LP; Soldat {posten.State}, Ziel {posten.UnitTarget?.Name ?? "keins"}, {Kacheln(posten, gast):0.0} Kacheln; Feind {gast.State})");
            if (fern.UnitTarget != null)
                verstoesse.Add($"{wer}: ein Soldat 14 Kacheln vom Laufweg greift den Feind an - nur, wer ihn in der eigenen Sichtweite hat");
            return true;
        });

        // 3. Ein feindlicher Dorfbewohner, der nur vorbeigeht, bleibt unbehelligt
        Teil("Dorfbewohner vorbei", () =>
        {
            if (Offen() is not { } platz)
                return Passt("kein offener Platz");
            var posten = Neu(UnitType.Militia, 0, platz);
            if (Vorbei(posten) is not { } lauf)
                return Passt("kein Weg vorbei");
            var wanderer = Neu(UnitType.Villager, 1, lauf.Start);
            wanderer.Job = null;
            Laufe(wanderer, lauf.Ziel);
            float naechst = float.MaxValue;
            Lauf(() =>
            {
                naechst = Math.Min(naechst, Kacheln(posten, wanderer));
                return posten.UnitTarget != null || wanderer.State != UnitState.Moving;
            }, 25f);
            if (naechst > posten.Core.Stats.VisionRange)
                return Passt("nie in Sicht");
            if (posten.UnitTarget == wanderer)
                verstoesse.Add($"{wer}: der Soldat greift einen feindlichen Dorfbewohner an, der nur vorbeigeht - nur Soldaten lösen den Sichtkontakt aus");
            return true;
        });

        // Fluchtpunkt 16 bis 24 Kacheln weit, möglichst in Richtung weg: dort sieht der Späher
        // (Sichtweite 7) den Soldaten nicht mehr und kehrt nicht von selbst zurück
        Vector2? Fluchtpunkt(Unit jaeger, Unit spaeher) => FreieKacheln()
            .Where(c => Vector2.Distance(w.Map.GridToWorld(c), jaeger.Position) / T is >= 16f and <= 24f)
            .OrderByDescending(c => Vector2.Dot(Vector2.Normalize(w.Map.GridToWorld(c) - jaeger.Position), weg))
            .Take(30)
            .Where(c => Weg(spaeher.Position, w.Map.GridToWorld(c)) > 0)
            .Select(c => (Vector2?)c)
            .FirstOrDefault();

        // 4. Verfolgung: ein Späher (schneller als die Miliz) kommt in Sicht und flieht dann.
        // Der Soldat läuft ihm nach, gibt aber auf, sobald er ihn nicht mehr sieht.
        float aufgabe = 0f;
        Teil("Verfolgung", () =>
        {
            if (Offen() is not { } platz)
                return Passt("kein offener Platz");
            var jaeger = Neu(UnitType.Militia, 0, platz);
            var start = jaeger.Position;
            var spaeher = Neu(UnitType.Scout, 1, Naechste(jaeger.Position + weg * 3f * T));
            if (Fluchtpunkt(jaeger, spaeher) is not { } ziel)
                return Passt("kein Fluchtweg");
            Lauf(() => jaeger.UnitTarget == spaeher, 2f);
            if (jaeger.UnitTarget != spaeher)
            {
                verstoesse.Add($"{wer}: ein feindlicher Späher steht {Kacheln(jaeger, spaeher):0.0} Kacheln vor dem untätigen Soldaten - der greift nicht an ({jaeger.State})");
                return true;
            }
            Laufe(spaeher, ziel);
            aufgabe = Lauf(() => jaeger.UnitTarget == null, 12f);
            if (jaeger.UnitTarget != null)
                verstoesse.Add($"{wer}: der Soldat verfolgt den geflohenen Späher nach {aufgabe:0} s noch ({Kacheln(jaeger, spaeher):0.0} Kacheln zwischen beiden) - außer Sicht soll er aufgeben");
            else
            {
                Lauf(() => false, 3f);
                if (jaeger.UnitTarget != null || jaeger.State != UnitState.Idle)
                    verstoesse.Add($"{wer}: nach dem Aufgeben nimmt der Soldat die Verfolgung wieder auf ({jaeger.State}, Späher {Kacheln(jaeger, spaeher):0.0} Kacheln entfernt)");
                float gelaufen = Vector2.Distance(start, jaeger.Position) / T;
                if (gelaufen > 10f)
                    verstoesse.Add($"{wer}: der Soldat ist dem Späher {gelaufen:0} Kacheln weit nachgelaufen, bevor er aufgab");
            }
            return true;
        });

        // 4b. Befohlene Verfolgung (Bugliste 2026-12-19, 10: „Vier Milizen liefen einem Fliehenden quer über die
        // Karte nach, ohne ihn zu sehen; das verrät auch, wo er ist“): auf Befehl läuft der Soldat dem Späher nach,
        // solange er ihn sieht, dann nur noch bis zur Stelle, an der er ihn zuletzt sah, und gibt dort auf.
        float befohlen = 0f, befohlenWeit = 0f;
        Teil("Befohlene Verfolgung", () =>
        {
            if (Offen() is not { } platz)
                return Passt("kein offener Platz");
            var jaeger = Neu(UnitType.Militia, 0, platz);
            var start = jaeger.Position;
            var spaeher = Neu(UnitType.Scout, 1, Naechste(jaeger.Position + weg * 3f * T));
            if (Fluchtpunkt(jaeger, spaeher) is not { } ziel)
                return Passt("kein Fluchtweg");
            float fluchtWeit = Vector2.Distance(start, w.Map.GridToWorld(ziel)) / T;
            w.Call("AttackUnit", new List<Unit> { jaeger }, spaeher);
            if (jaeger.UnitTarget != spaeher || jaeger.AutoTarget)
            {
                verstoesse.Add($"{wer}: der Angriffsbefehl auf den Späher kommt nicht an (Ziel {jaeger.UnitTarget?.Name ?? "keins"}, selbst gewählt {jaeger.AutoTarget})");
                return true;
            }
            Laufe(spaeher, ziel);
            // Wo Spieler 0 den Späher zuletzt sah - dort soll der Soldat aufgeben
            Vector2? zuletzt = null;
            bool Sichtbar()
            {
                var g = w.Map.WorldToGrid(spaeher.Position);
                return w.Map.IsTileVisible((int)g.X, (int)g.Y, 0);
            }
            befohlen = Lauf(() =>
            {
                if (Sichtbar())
                    zuletzt = spaeher.Position;
                return jaeger.UnitTarget == null;
            }, 30f);
            befohlenWeit = Vector2.Distance(start, jaeger.Position) / T;
            float vonSichtstelle = zuletzt is { } z ? Vector2.Distance(jaeger.Position, z) / T : float.MaxValue;
            if (jaeger.UnitTarget != null)
                verstoesse.Add($"{wer}: auf Befehl verfolgt der Soldat den Späher nach {befohlen:0} s noch ({befohlenWeit:0.0} Kacheln gelaufen, {Kacheln(jaeger, spaeher):0.0} Kacheln hinter ihm, Fluchtpunkt {fluchtWeit:0} Kacheln) - außer Sicht soll er an der letzten Sichtstelle aufgeben");
            else if (spaeher.Health <= 0 || Sichtbar())
                verstoesse.Add($"{wer}: die befohlene Verfolgung endet, weil der Soldat den Späher {(spaeher.Health <= 0 ? "erschlagen hat" : "wieder sieht")} ({befohlenWeit:0.0} Kacheln gelaufen, nach {befohlen:0} s) - der schnellere Späher soll entkommen und der Soldat an der letzten Sichtstelle aufgeben");
            else if (befohlenWeit < 2f)
                verstoesse.Add($"{wer}: auf Befehl gibt der Soldat den Späher nach {befohlenWeit:0.0} Kacheln auf - solange er ihn sieht, soll er ihm nachlaufen");
            else if (vonSichtstelle > 2f)
                verstoesse.Add($"{wer}: auf Befehl gibt der Soldat {vonSichtstelle:0.0} Kacheln von der Stelle auf, an der er den Späher zuletzt sah ({befohlenWeit:0.0} Kacheln gelaufen, Fluchtpunkt {fluchtWeit:0} Kacheln) - er soll genau dort aufgeben");
            else
            {
                Lauf(() => false, 3f);
                if (jaeger.UnitTarget != null || jaeger.State != UnitState.Idle)
                    verstoesse.Add($"{wer}: nach dem Aufgeben nimmt der Soldat die befohlene Verfolgung wieder auf ({jaeger.State})");
            }
            return true;
        });

        // 5. Gegenseite: ein untätiger Soldat des Gegners greift einen vorbeigehenden eigenen an
        // (dafür rechnet Lauf auch die Sicht von Spieler 1)
        Teil("Gegenseite", () =>
        {
            if (Offen() is not { } platz)
                return Passt("kein offener Platz");
            var wache = Neu(UnitType.Militia, 1, platz);
            if (Vorbei(wache) is not { } lauf)
                return Passt("kein Weg vorbei");
            var eigener = Neu(UnitType.Militia, 0, lauf.Start);
            Laufe(eigener, lauf.Ziel);
            float naechst = float.MaxValue;
            Lauf(() =>
            {
                naechst = Math.Min(naechst, Kacheln(wache, eigener));
                return wache.UnitTarget == eigener;
            }, 25f);
            if (wache.UnitTarget != eigener)
                verstoesse.Add($"{wer}: ein eigener Soldat läuft am untätigen Soldaten des Gegners vorbei - der greift nicht an ({wache.State}; am nächsten {naechst:0.0} Kacheln, Läufer {eigener.State})");
            return true;
        });

        // 6. Dicht daneben: der Feind steht 40 px rechts vom Soldaten, der am linken Rand seiner
        // Kachel steht. Nahkampf reicht 32 px, der Standpunkt (16 px vor dem Feind) liegt in der
        // EIGENEN Kachel - FindPath liefert dort einen leeren Weg, früher blieb der Soldat untätig
        // stehen. Ohne Sicht von Spieler 1, damit der Feind nicht selbst herankommt.
        Teil("Dicht daneben", () =>
        {
            w.SichtSpieler1 = false;
            if (Offen() is not { } platz)
                return Passt("kein offener Platz");
            var soldat = Neu(UnitType.Militia, 0, platz);
            var feind = Neu(UnitType.Militia, 1, platz + new Vector2(1, 0));
            soldat.Position = new Vector2(platz.X * T + 1, platz.Y * T + T / 2f);
            feind.Position = soldat.Position + new Vector2(40, 0);
            float dauer = w.LaufeBis(() => feind.Health < feind.MaxHealth, 5f);
            if (feind.Health >= feind.MaxHealth)
                verstoesse.Add($"{wer}: ein Feind steht 40 px neben dem untätigen Soldaten (Standpunkt in dessen eigener Kachel) - nach {dauer:0} s kein Treffer ({soldat.State}, Ziel {soldat.UnitTarget?.Name ?? "keins"}, {Vector2.Distance(soldat.Position, feind.Position):0} px)");
            return true;
        });

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: anrückender Feind aus {abstand:0.0} Kacheln angegriffen, vorbeigehender im Vorbeigehen; ferner Soldat, Dorfbewohner und vorbeigehender feindlicher Dorfbewohner bleiben unberührt; Späher-Verfolgung nach {aufgabe:0.0} s aufgegeben, auf Befehl nach {befohlen:0.0} s und {befohlenWeit:0.0} Kacheln an der letzten Sichtstelle; Gegenseite ebenso; dicht daneben getroffen");
    }
}
