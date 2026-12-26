// Spielablauf: stellt Abläufe aus RTSGameplayScreen ohne Grafik nach und prüft sie.
//
//   dotnet run --project tools/spielablauf -- bauen weiterbauen linksklick farm schafe wild herde bewegen minimap zoom leiste zeitalter turm menue animation fenster werkzeug feld fahne gehen karten pfad wind gang blick dunkel
//
// Dazu neubauten (Gebäude der zweiten Tastenreihe), tuer (Abliefern vor der Tür) und
// auswahl (Gebäude auswählen), angriff (Gebäude angreifen), soldaten
// (Ausbildung in Kaserne, Schießstand und Stall), faellen (Bäume fallen beim Holzschlagen in
// Stufen), werkstatt (Belagerungswerkstatt: Rammbock und
// Katapult ab der Ritterzeit; den Tribok ab der Imperialzeit baut nur die Burg), burg und universitaet (F17,
// BurgUni.cs: Langbogenschütze, Wehrpflicht, Baukunst, Tretkran, Chemie, Belagerungsingenieure), kloster (F16: Mönch im
// Kloster, heilt verwundete eigene Einheiten von selbst und auf Linksklick, folgt ihnen, nie Geräte,
// Gegner oder sich selbst, Laufbefehl beendet es, Laden behält es, kämpft nicht), bekehren (F16: ein Mönch
// bekehrt feindliche Einheiten von selbst und auf Befehl, Erholung, Besitzerwechsel, Forschungsstand), reliquien
// (F16: holen, ins Kloster bringen, Gold, verlieren; Forschungen Glaube, Heilkunde, Heiligkeit), kloster_spielstand
// (F16: Bekehrung, Erholung und Reliquien überstehen Speichern und Laden, auch an Bord; alte Stände), kloster_ki
// (F16: der Computergegner holt Reliquien, seine Mönche begleiten die Armee, heilen und bekehren), kloster_bild
// (F16: Reliquien im Nebel, Hervorhebung, Infozeile, Segensbilder), niederlage_nachschub, bekehren_weg,
// traeger_weg, reliquie_fall und flucht_bekehrt (Fehler aus dem Code-Review zu F16, KlosterFehler.cs und
// NiederlageNachschub.cs), konter (F2: Taste W bildet
// in Kaserne, Schießstand und Stall Speerkämpfer, Plänkler und Ritter aus, vorher gesperrt, Bilder und
// Symbole, Konter im Kampf, Laden), konterki (F2: die KI-Brücke bildet Ritter, Plänkler, Speere aus, die
// eingebaute KI kontert gesehene Reiter mit Speerkämpfern), milizlinie (F14: Taste E in der Kaserne macht aus
// der Miliz Krieger, Schwertkämpfer, Langschwertkämpfer - Werte, Name, Bild, Laden), schuetzenlinie (F14: E und R
// im Schießstand machen Armbrustschützen und Elite-Plänkler), einheitenlinien (F14: R in der Kaserne Pikenier und
// Hellebardier, im Stall E Leichte Kavallerie und R Kavalier und Paladin, E im Schießstand nach dem Armbrustschützen
// der Schwere Armbrustschütze - Kosten, Werte, Name, Bild, Symbol, Laden), kiforschung (der Computergegner
// forscht: was er kann, Auftrag, Wirkung, zehn Minuten eingebaute KI), standplatz (Angriff, obwohl der Platz neben
// dem Gegner versperrt ist), kampfbefehl (Fliehende sterben wirklich, wiederholter Befehl bricht den Schlag nicht ab),
// leistung (Rechenzeit je Schritt mit voller Bevölkerung, im Alltag und in der Schlacht), api
// (HTTP-Schnittstelle: Stand, Karte, alle Befehle mit Rückmeldung, Stillstand, Sieger), apischiffe (Wiking-Karte über die Schnittstelle: Schiffe, einsteigen, übersetzen, absetzen), endbild
// (Sieg- und Niederlagebild: im Content, fensterfüllend, richtiger Sieger, Klick erst nach dem Einblenden), hafen (Wiking-Karte: Hafen am
// Ufer, Transport- und Kriegsschiff, Einsteigen, Übersetzen, Untergang, Fährdienst der KI), fischerboot (Ausbildung
// am Hafen, Fang am Schwarm, Abgabe am Hafen, nächster Schwarm, Laden, KI-Fischerei), lautstaerke (Lautstärken
// wirken sofort im laufenden Spiel, auch unter Pause → Einstellungen), warteschlange (Ausbildung abbrechen: Klick
// aufs Feld der Warteschlange, Shift+Klick fünf, Rechtsklick auf die Ausbildungstaste),
// land (Landarten: Karte 1 Ägypten — Wüste, Oasen (Wasser bei den Palmen, grün am
// Ufer); Karte 2 Wiking —
// überwiegend Wasser, Inseln ganz von Wasser umgeben, nur per Schiff erreichbar; Karte 3 Europa als Referenz),
// forschung (Forschungen und ihre Wirkung), markt (F8: am eigenen Markt Nahrung, Holz und Stein
// gegen Gold kaufen und verkaufen, Kurse in der Leiste und im Spielstand, KI handelt),
// strassen (Wege: Trampelpfade werden beim Zeitaufstieg zu Feldwegen und besser, laufen 20 % schneller),
// gebaeudewege (ab der Feudalzeit führt von jedem fertigen Gebäude ein Weg bis ans Stadtzentrum),
// nebelboden (Gras und Pfade im Nebel bleiben, wie man sie zuletzt gesehen hat),
// festerboden (Gras ändert sich nie, nur Pfade, Wege und Gebäude legen sich darüber; ein Pfad bleibt),
// bauphasen, einsturz und pfeile (Animationen A1-A3: Bauphasen, Einsturz-Liste, Pfeile landen beim Treffer),
// schuss (Bogenschuss: das Schussbild „los“ kommt genau beim Abschuss, der Pfeil startet am Bogen),
// leistenzierde (Borte und Wappen der oberen Leiste je Landart, der Hinweis weicht dem Wappen aus),
// haufenglanz (Blitze und Splitter der Stein- und Goldhaufen),
// feuer (A5: Schmiedefeuer, Funken und Kaminrauch nach Vertrag, je Haus und Schmiede genau ein Kamin),
// wegkarte (was der Wege-Shader als Weg zeichnet, schräge Lücken aufgefüllt),
// feldbauern (je Feldkachel arbeitet ein Bauer, Überzählige warten mit Meldung),
// zielen (Gegner an der ganzen Figur anklicken), verteidigung (Soldaten verteidigen das
// Stadtzentrum), sichtkontakt (untätige Soldaten greifen feindliche Soldaten in ihrer
// Sichtweite an, auch im Anmarsch und im Vorbeigehen) und kampfbild (Schlagbilder und Blick
// gegen Einheiten). Eine gemischte
// Auswahl filtert typauswahl: in der Leiste steht in einer eigenen Reihe eine Taste je
// Einheitenart mit Kürzel 1-9, 0; Klick oder entsprechende Zifferntaste macht nur
// diese Art für den nächsten Befehl aktiv (gelb), danach ist wieder die ganze Auswahl aktiv; mit Umschalt
// kommt die Art aus der Auswahl heraus. mauerzug zieht Mauern mit gedrückter Maustaste. Update: updatehilfen prüft
// die Bausteine (Zip der laufenden Variante, Entpacken, Ersetzen an Ort und Stelle samt
// Rücksicherung, Aufräumen), updatedienst den UpdateService (Prüfung gegen das
// GitHub-Release, Download, Ersetzen der laufenden Installation, Neustart), update dazu
// den Eintrag „Update“ im Hauptmenü und die Versionszeile. Die Geräusche
// (tools/klang) prüfen klangbrett (Drossel des SoundBoard), arbeitsklang (Werkzeugschläge im
// Takt, Hörweite und Lage), kampfklang (Hieb, Klinge, Bogen, Tod, Einsturz) und zoomklang
// (ganz nah volle Lautstärke, ganz fern 5 %, je Mausrad-Rastung gleich viel). hover (C17) prüft
// die Mauszeiger-Hervorhebung: HoverUnder trifft dieselbe Stelle wie der Linksklick - Figur,
// Gegner (nur mit Auswahl), Gebäude, Reparatur, Baum (nur mit Dorfbewohner), Raubtier, und
// HandleRtsInput pflegt das Feld _hover. tasche (Bugliste 2026-12-20, Tasche.cs): ein am
// Stadtzentrum zugebautes Eck nimmt keine neuen Einheiten mehr auf, SpawnCell wählt eine Kachel mit
// Weg hinaus. zweites_zentrum (ZweitesZentrum.cs): ab der Ritterzeit ein weiteres Stadtzentrum bauen.
// abriss (Abriss.cs): Baustellen und eigene Gebäude lassen sich mit Entf oder der
// Rücktaste abreißen - Verbautes kommt halb zurück, Unverbautes und Ausbildung ganz, nie das
// Stadtzentrum, nie ein fremdes Gebäude. aussenposten (Plan Inselerweiterung, Aussenposten.cs): ohne
// Gold, Stein oder Holz auf der Heiminsel baut die KI auf der Wiking-Karte ein Lager auf einer anderen
// Insel und holt den Rohstoff von dort; Gegenproben mit allem daheim und auf Europa. Bären und
// Wölfe prüft raubtiere (Raubtiere.cs: zuschlagen, nicht verfolgen, Gegenwehr, Jagd, Abstand),
// ihre Lauf- und Angriffsphasen raubtieranim (RaubtierAnimation.cs). F1 prüft beschuss:
// Wachturm und Stadtzentrum schießen auf nächste sichtbare Feinde im Takt, außerhalb der
// Reichweite und an unbewaffneten Gebäuden bleibt der Gegner unverletzt. belagerung (F15): Katapult
// und Tribok werfen Steine aus Becher und Schlinge, die beim Treffer landen, Wurf- und Stoßbild
// laufen im Takt, die Trefferfläche ist so groß wie das Bild. flucht (B1, Nutzer 2026-11-08):
// ein von einer feindlichen Einheit getroffener Dorfbewohner flieht statt sich zu wehren,
// merkt sich seine Arbeit und kehrt nach dem Angriff von selbst zu ihr zurück; ein neuer
// Befehl beendet die Flucht. schiffsklick (B2, Nutzer 2026-11-08): Linksklick auf das eigene
// Transportschiff mit ausgewählten Landeinheiten = sie steigen ein, ohne Auswahl = das Schiff
// wird ausgewählt. formation (B3, Nutzer 2026-11-08): zwei oder mehr Soldaten bewegen sich bei
// einem Laufbefehl in Formation um den angeklickten Punkt (die MITTE der Aufstellung) und im
// Gleichschritt; ein einzelner Soldat zielt exakt auf den Punkt. angriffsort (AM1, Nutzer
// 2026-11-27, Angriffsort.cs): jeder Treffer gegen Spieler 0 meldet seinen Ort (Kacheln, beim
// Getroffenen) für den roten Kreis auf der Minikarte - Schuss, Schlag aufs Gebäude (Gebäudemitte),
// Turmpfeil und Wolfsbiss; ein Treffer gegen Spieler 1 legt keinen Ort an.
// jahreszeit (JZ3, Nutzer 2026-12-13, Jahreszeiten.cs): bei Winterbeginn erfriert die Ernte, im
// Winter wächst nichts, keine neue Farm (Taste, Setzen, KI-Weg), Beeren tragen nicht; im Frühling
// wächst das Feld wieder; Spielstand aus dem Winter ohne zweiten Frost; Ägypten ohne Winterregeln.
//
// Jede genannte Gruppe läuft auf drei frisch erzeugten Karten; mit saat=N sind es immer dieselben. Die Spielschleife
// läuft Bild für Bild (60 je Sekunde) mit denselben Methoden, die Update() im Spiel
// aufruft. Private Felder und Methoden erreicht das Programm per Reflection;
// heißt eine davon anders, bricht es mit klarer Meldung ab. Exit-Code 1, sobald
// ein Ablauf nicht stimmt - damit taugt das Programm als Abnahme für den
// Ollama-Harness.
//
// Entstanden am 2026-10-01: ein Screenshot zeigte Baustellen, die bei 5 % standen.
// Erst diese Nachstellung klärte, dass die Bauarbeiter abgezogen worden waren -
// per Linksklick, der in diesem Spiel ein Befehl ist.
using System.Reflection;
using AgeOfEvolutions.Core.Data;
using static Pruefungen;

const int KARTEN = 3;
var gruppen = new HashSet<string>(args.Where(a => !a.StartsWith("-") && !a.StartsWith("saat=") && !a.StartsWith("dt=")).Select(a => a.ToLowerInvariant()));
// saat=N: feste Karten (Karte k aus der Saat N + k) - ein Lauf ist wiederholbar, und zwei Stände lassen sich auf
// denselben Karten vergleichen. Ohne saat sind es jedes Mal neue Zufallskarten.
// --seed=N ist dasselbe (Schreibweise aus dem Netzwerkspiel-Branch).
int? saat = args.Select(a => a.TrimStart('-')).Where(a => a.StartsWith("saat=") || a.StartsWith("seed="))
    .Select(a => (int?)int.Parse(a["saat=".Length..])).FirstOrDefault();
// dt=0.05: die Spielschleife (Welt.LaufeBis) im Takt des Servers statt mit 60 Bildern je Sekunde
if (args.Select(a => a.TrimStart('-')).FirstOrDefault(a => a.StartsWith("dt=")) is { } schritt)
    Welt.Dt = float.Parse(schritt[3..], System.Globalization.CultureInfo.InvariantCulture);
if (gruppen.Count == 0)
    gruppen = new HashSet<string> { "bauen" };
var verstoesse = new List<string>();

for (int karte = 1; karte <= KARTEN; karte++)
{
    TileMap.TestSeed = saat + karte;
    if (gruppen.Contains("bauen"))
    {
        float eins = 0, vier = 0;
        Pruefe($"Karte {karte}, Haus mit 1", () => eins = Haus(karte, 1, verstoesse));
        Pruefe($"Karte {karte}, Haus mit 4", () => vier = Haus(karte, 4, verstoesse));
        if (eins > 0 && vier > 0 && !(vier < eins && vier > eins / 4f))
            verstoesse.Add($"Karte {karte}: 4 Bauarbeiter brauchen {vier:0.0} s, einer {eins:0.0} s - erwartet schneller, aber nicht viermal so schnell");
        Pruefe($"Karte {karte}, Holzfällerlager", () => Lager(karte, verstoesse));
    }
    if (gruppen.Contains("weiterbauen"))
        Pruefe($"Karte {karte}, Weiterbauen", () => Weiterbauen(karte, verstoesse));
    if (gruppen.Contains("standort"))
        Pruefe($"Karte {karte}, Arbeitsstandpunkt", () => Standort(karte, verstoesse));
    if (gruppen.Contains("linksklick"))
        Pruefe($"Karte {karte}, Linksklick", () => Linksklick(karte, verstoesse));
    if (gruppen.Contains("farm"))
    {
        Pruefe($"Karte {karte}, Farm", () => FarmAnlegen(karte, verstoesse));
        Pruefe($"Karte {karte}, Farm-Ernte", () => FarmErnte(karte, verstoesse));
    }
    if (gruppen.Contains("feldbauern"))
        Pruefe($"Karte {karte}, Feldbauern", () => Feldbauern(karte, verstoesse));
    if (gruppen.Contains("schafe"))
    {
        Pruefe($"Karte {karte}, Schaf-Reservierung", () => SchafReservierung(karte, verstoesse));
        Pruefe($"Karte {karte}, Schaf-Wanderung", () => SchafWanderung(karte, verstoesse));
    }
    if (gruppen.Contains("wild"))
    {
        Pruefe($"Karte {karte}, Reh-Reservierung", () => RehReservierung(karte, verstoesse));
        Pruefe($"Karte {karte}, Reh-Wanderung", () => RehWanderung(karte, verstoesse));
    }
    if (gruppen.Contains("fahne") && karte == 1)
        Pruefe("Fahne und Windrad", () => FahneUndWindrad(verstoesse));
    if (gruppen.Contains("herde"))
    {
        Pruefe($"Karte {karte}, Herde zieht", () => HerdeZieht(karte, verstoesse));
        Pruefe($"Karte {karte}, Tierschritt", () => TierSchritt(karte, verstoesse));
        if (karte == 1)
            Pruefe("Gangbild", () => Gangbild(verstoesse));
        Pruefe($"Karte {karte}, Schlachten", () => Schlachten(karte, verstoesse));
    }
    if (gruppen.Contains("bewegen"))
    {
        Pruefe($"Karte {karte}, nicht durch Gebäude", () => NichtDurchGebaeude(karte, verstoesse));
        Pruefe($"Karte {karte}, nicht durch Wasser", () => NichtDurchWasser(karte, verstoesse));
        Pruefe($"Karte {karte}, verteilen", () => Verteilen(karte, verstoesse));
    }
    // Lage und Umrechnung der Minimap hängen nicht von der Karte ab, der Zoom auch nicht
    if (gruppen.Contains("minimap") && karte == 1)
        Pruefe("Minimap", () => Minimap(verstoesse));
    if (gruppen.Contains("zoom") && karte == 1)
        Pruefe("Zoom", () => Zoom(verstoesse));
    if (gruppen.Contains("leiste"))
        Pruefe($"Karte {karte}, Leiste", () => Leiste(karte, verstoesse));
    // Auswahl-Filter: eine gemischte Auswahl zeigt in der Leiste eine Taste je Einheitenart
    if (gruppen.Contains("typauswahl"))
        Pruefe($"Karte {karte}, Auswahl-Filter", () => TypAuswahl(karte, verstoesse));
    // Mauern ziehen: drücken, ziehen, loslassen baut eine Mauer ohne Lücke
    if (gruppen.Contains("mauerzug"))
        Pruefe($"Karte {karte}, Mauer ziehen", () => Mauerzug(karte, verstoesse));
    // Der Aufstieg dauert über acht Spielminuten - eine Karte genügt
    if (gruppen.Contains("zeitalter") && karte == 1)
        Pruefe("Zeitalter", () => Zeitalter(verstoesse));
    // Wege (C12): Trampelpfade werden beim Zeitaufstieg zu Wegen, laufen 20 % schneller
    if (gruppen.Contains("strassen"))
        Pruefe($"Karte {karte}, Straße", () => Strassen(karte, verstoesse));
    // Boden im Nebel (G14): der Boden zeigt den zuletzt gesehenen Stand, nicht was unsichtbar geschieht
    if (gruppen.Contains("bauphasen"))
        Pruefe($"Karte {karte}, Bauphasen", () => Bauphasen(karte, verstoesse));
    if (gruppen.Contains("einsturz"))
        Pruefe($"Karte {karte}, Einsturz", () => Einsturz(karte, verstoesse));
    if (gruppen.Contains("pfeile"))
        Pruefe($"Karte {karte}, Pfeile", () => Pfeile(karte, verstoesse));
    // Belagerungswaffen im Bild (F15): Steine statt Pfeile, Wurf- und Stoßbild im Takt, Trefferfläche
    if (gruppen.Contains("belagerung"))
        Pruefe($"Karte {karte}, Belagerung", () => Belagerung(karte, verstoesse));
    // Belagerungsregeln (F15): Rammbock-Deckel, Mindestreichweite, Fläche, Tribok-Aufbau, Reparatur
    if (gruppen.Contains("belagerung"))
        Pruefe($"Karte {karte}, Belagerung Regeln", () => BelagerungRegeln(karte, verstoesse));
    // Feuer und Rauch (A5) hängen nur an der Zeit, nicht an der Karte
    if (gruppen.Contains("feuer") && karte == 1)
        Pruefe("Feuer und Rauch", () => FeuerUndRauch(verstoesse));
    // Zierde der oberen Leiste, Glanz der Stein- und Goldhaufen: reine Rechnung, keine Karte nötig
    if (gruppen.Contains("leistenzierde") && karte == 1)
        Pruefe("Leistenzierde", () => Leistenzierde(verstoesse));
    if (gruppen.Contains("haufenglanz") && karte == 1)
        Pruefe("Haufenglanz", () => HaufenGlanz(verstoesse));
    // Schlagschatten (C7): reine Rechnung, keine Karte nötig
    if (gruppen.Contains("schatten") && karte == 1)
        Pruefe("Schlagschatten", () => Schatten(verstoesse));
    if (gruppen.Contains("festerboden"))
        Pruefe($"Karte {karte}, Fester Boden", () => FesterBoden(karte, verstoesse));
    if (gruppen.Contains("nebelboden"))
        Pruefe($"Karte {karte}, Boden im Nebel", () => NebelBoden(karte, verstoesse));
    // Wegkarte (C16): was der Wege-Shader als Weg zeichnet, schräge Lücken aufgefüllt
    if (gruppen.Contains("wegkarte"))
        Pruefe($"Karte {karte}, Wegkarte", () => Wegkarte(karte, verstoesse));
    // Wege von Gebäuden (C16): ab der Feudalzeit führt von jedem fertigen Gebäude ein Weg zum Wegenetz
    if (gruppen.Contains("gebaeudewege"))
        Pruefe($"Karte {karte}, Gebäudewege", () => GebaeudeWege(karte, verstoesse));
    if (gruppen.Contains("reparatur"))
        Pruefe($"Karte {karte}, Reparatur", () => Reparatur(karte, verstoesse));
    if (gruppen.Contains("turm"))
        Pruefe($"Karte {karte}, Wachturm", () => Turm(karte, verstoesse));
    // F1: Wachturm, Stadtzentrum und Burg schießen auf sichtbare Feinde
    if (gruppen.Contains("beschuss"))
        Pruefe($"Karte {karte}, Gebaeudeschuss", () => Beschuss(karte, verstoesse));
    if (gruppen.Contains("neubauten"))
        Pruefe($"Karte {karte}, Neubauten", () => Neubauten(karte, verstoesse));
    if (gruppen.Contains("tuer"))
        Pruefe($"Karte {karte}, Türen", () => Tueren(karte, verstoesse));
    if (gruppen.Contains("auswahl"))
        Pruefe($"Karte {karte}, Gebäudeauswahl", () => Auswahl(karte, verstoesse));
    if (gruppen.Contains("angriff"))
        Pruefe($"Karte {karte}, Angriff", () => Angriff(karte, verstoesse));
    if (gruppen.Contains("soldaten"))
        Pruefe($"Karte {karte}, Soldaten", () => Soldaten(karte, verstoesse));
    // Fällstufen: Holzfäller schlagen eine Waldkachel ab, ein Baum nach dem anderen fällt
    if (gruppen.Contains("faellen"))
        Pruefe($"Karte {karte}, Fällen", () => Faellen(karte, verstoesse));
    // Belagerungswerkstatt (F15): Rammbock und Katapult - der Tribok kommt aus der Burg (F17)
    if (gruppen.Contains("werkstatt"))
        Pruefe($"Karte {karte}, Werkstatt", () => Werkstatt(karte, verstoesse));
    // Burg und Universität (F17): Langbogenschütze, Wehrpflicht, Baukunst, Tretkran, Chemie, Ingenieure
    if (gruppen.Contains("burg"))
        Pruefe($"Karte {karte}, Burg", () => BurgUni.Burg(karte, verstoesse));
    if (gruppen.Contains("universitaet"))
        Pruefe($"Karte {karte}, Universität", () => BurgUni.Universitaet(karte, verstoesse));
    // Kloster (F16, 2026-12-17): Mönch ausbilden, heilt von selbst und auf Klick, folgt, nichts Falsches, Laden
    if (gruppen.Contains("kloster"))
        Pruefe($"Karte {karte}, Kloster", () => Kloster.Pruefen(karte, verstoesse));
    // Bekehren und Reliquien (F16, KL2)
    if (gruppen.Contains("bekehren"))
        Pruefe($"Karte {karte}, Bekehren", () => Bekehren.Pruefen(karte, verstoesse));
    if (gruppen.Contains("reliquien"))
        Pruefe($"Karte {karte}, Reliquien", () => Reliquien.Pruefen(karte, verstoesse));
    if (gruppen.Contains("kloster_spielstand"))
        Pruefe($"Karte {karte}, Klosterspielstand", () => KlosterSpielstand.Pruefen(karte, verstoesse));
    if (gruppen.Contains("kloster_ki"))
        Pruefe($"Karte {karte}, Kloster-KI", () => KlosterKi.Pruefen(karte, verstoesse));
    if (gruppen.Contains("kloster_bild"))
        Pruefe($"Karte {karte}, Klosterbild", () => KlosterBild.Pruefen(karte, verstoesse));
    // Konter-Einheiten (F2, 2026-12-17): Speerkämpfer, Plänkler, Ritter mit W, gesperrt vorher, Bilder, Kämpfe, Laden
    if (gruppen.Contains("konter"))
        Pruefe($"Karte {karte}, Konter", () => Konter.Pruefen(karte, verstoesse));
    // Konter-KI (F2, 2026-12-17): die Brücke bildet Ritter, Plänkler, Speere aus; die KI kontert gesehene Reiter
    if (gruppen.Contains("konterki"))
        Pruefe($"Karte {karte}, Konter-KI", () => KonterKi.Pruefen(karte, verstoesse));
    // Miliz-Linie (F14, 2026-12-18): Krieger, Schwertkämpfer, Langschwertkämpfer mit E in der Kaserne
    if (gruppen.Contains("milizlinie"))
        Pruefe($"Karte {karte}, Milizlinie", () => Milizlinie.Pruefen(karte, verstoesse));
    if (gruppen.Contains("schuetzenlinie"))
        Pruefe($"Karte {karte}, Schuetzenlinie", () => Schuetzenlinie.Pruefen(karte, verstoesse));
    if (gruppen.Contains("einheitenlinien"))
        Pruefe($"Karte {karte}, Einheitenlinien", () => Einheitenlinien.Pruefen(karte, verstoesse));
    // KI-Forschung (2026-12-18): was Spieler 2 erforschen kann, Auftrag, Wirkung; die eingebaute KI forscht von selbst
    if (gruppen.Contains("kiforschung"))
        Pruefe($"Karte {karte}, KI-Forschung", () => KiForschung.Pruefen(karte, verstoesse));
    // HTTP-Schnittstelle (2026-12-18): ein Client spielt owner 0 gegen die laufende Spielschleife
    if (gruppen.Contains("api"))
    {
        Pruefe($"Karte {karte}, API", () => Api.Pruefen(karte, verstoesse));
        Pruefe($"Karte {karte}, API Bauplatz", () => Api.Bauplatz(karte, verstoesse));
    }
    if (gruppen.Contains("apischiffe"))
        Pruefe($"Karte {karte}, API Schiffe", () => Api.Schiffe(karte, verstoesse));
    // Standplatz versperrt, Gegner erreichbar (2026-12-18): der Soldat greift trotzdem an
    if (gruppen.Contains("standplatz"))
        Pruefe($"Karte {karte}, Standplatz", () => Standplatz.Pruefen(karte, verstoesse));
    // Fliehende sterben wirklich, wiederholter Angriffsbefehl bricht den Schlag nicht ab (2026-12-18)
    if (gruppen.Contains("kampfbefehl"))
        Pruefe($"Karte {karte}, Kampfbefehl", () => Kampfbefehl.Pruefen(karte, verstoesse));
    // Rechenzeit mit voller Bevölkerung auf beiden Seiten (2026-12-18); VOLL_POP, VOLL_DATEI siehe Leistung.cs
    if (gruppen.Contains("leistung"))
        Pruefe($"Karte {karte}, Leistung", () => Leistung.Pruefen(karte, verstoesse));
    // Hafen und Schiffe auf der Wiking-Karte (eigene Karte, einmal)
    if (gruppen.Contains("hafen") && karte == 1)
        Pruefe("Hafen", () => Hafen(verstoesse));
    // Fischerboote (2026-12-16): Ausbildung am Hafen, Fang, Abgabe, nächster Schwarm, Laden, KI
    if (gruppen.Contains("fischerboot") && karte == 1)
        Pruefe("Fischerboot", () => Fischerboote.Pruefen(verstoesse));
    // Dorfbewohner steigen ins Transportschiff ein: Auswahl + Klick aufs Schiff,
    // auch aus dem Inselinneren, verstreut, Schiff in freiem Wasser, Klick am Schiffsrand
    if (gruppen.Contains("anlegen") && karte == 1)
        Pruefe("Anlegen", () => Anlegen(verstoesse));
    // B1: der getroffene Dorfbewohner flieht statt zu wehren, kehrt nach dem Angriff
    // von selbst zu seiner Arbeit zurück, ein neuer Befehl beendet die Flucht
    if (gruppen.Contains("flucht"))
        Pruefe($"Karte {karte}, Flucht", () => Flucht(karte, verstoesse));
    // AM1: jeder Treffer gegen Spieler 0 meldet seinen Ort für den Kreis auf der Minikarte -
    // beim Getroffenen (Schuss, Gebäudeschlag, Turm, Wolf), ein Treffer gegen Spieler 1 nicht
    if (gruppen.Contains("angriffsort"))
        Pruefe($"Karte {karte}, Angriffsort", () => Angriffsort.Pruefen(karte, verstoesse));
    // B2: Linksklick aufs eigene Transportschiff mit ausgewählten Landeinheiten =
    // Einsteigen, ohne Auswahl = das Schiff wird ausgewählt
    if (gruppen.Contains("schiffsklick") && karte == 1)
        Pruefe("Schiffsklick", () => Schiffsklick(verstoesse));
    // B3: zwei oder mehr Soldaten marschieren in Formation um den Punkt (Mitte der
    // Aufstellung) und im Gleichschritt, ein einzelner Soldat läuft exakt auf den Punkt
    if (gruppen.Contains("formation"))
        Pruefe($"Karte {karte}, Formation", () => FormationMarsch(karte, verstoesse));
    // Warteschlange abbrechen: Klick aufs Feld, Shift+Klick fünf, Rechtsklick auf die Ausbildungstaste
    if (gruppen.Contains("warteschlange"))
        Pruefe($"Karte {karte}, Warteschlange", () => Warteschlange(karte, verstoesse));
    if (gruppen.Contains("forschung"))
        Pruefe($"Karte {karte}, Forschung", () => Forschung(karte, verstoesse));
    // Markt (F8): Tasten und Kürzel, Kurse, Meldungen, Spielstand, KI über die Brücke
    if (gruppen.Contains("markt"))
        Pruefe($"Karte {karte}, Markt", () => Markt(karte, verstoesse));
    if (gruppen.Contains("schlag") && karte == 1)
        Pruefe("Schlag", () => Schlag(verstoesse));
    // Bogenschuss (2026-11-27): Schussbilder im Takt des Abschusses, Pfeil am Bogen
    if (gruppen.Contains("schuss"))
        Pruefe($"Karte {karte}, Schuss", () => Schuss(karte, verstoesse));
    if (gruppen.Contains("fenster") && karte == 1)
        Pruefe("Fenster", () => Fenster(verstoesse));
    if (gruppen.Contains("werkzeug") && karte == 1)
        Pruefe("Werkzeug", () => Werkzeug(verstoesse));
    // Arbeitsbewegung (AR1): Arbeit je Auftrag und Bild je Takt hängen nicht von der Karte ab
    if (gruppen.Contains("arbeitsbild") && karte == 1)
        Pruefe("Arbeitsbild", () => Arbeitsbild(verstoesse));
    if (gruppen.Contains("feld") && karte == 1)
        Pruefe("Feld", () => Feld(verstoesse));
    if (gruppen.Contains("animation") && karte == 1)
        Pruefe("Animation", () => Animation(verstoesse));
    if (gruppen.Contains("gehen") && karte == 1)
        Pruefe("Gehen", () => Gehen(verstoesse));
    if (gruppen.Contains("dunkel"))
        Pruefe($"Karte {karte}, Dunkel", () => Dunkel(karte, verstoesse));
    if (gruppen.Contains("blick") && karte == 1)
        Pruefe("Blick", () => Blick(verstoesse));
    if (gruppen.Contains("gang") && karte == 1)
        Pruefe("Gang", () => Gang(verstoesse));
    // Sieg- und Niederlagebild am Spielende (2026-12-18)
    if (gruppen.Contains("endbild") && karte == 1)
        Pruefe("Endbild", () => Endbild.Pruefen(verstoesse));
    // Das Hauptmenü braucht keine Karte
    if (gruppen.Contains("menue") && karte == 1)
        Pruefe("Hauptmenü", () => Hauptmenue(verstoesse));
    // Update: die Bausteine, der Dienst allein, und das Hauptmenü mit Eintrag „Update“ und Versionszeile
    if (gruppen.Contains("updatehilfen") && karte == 1)
        Pruefe("Updatehilfen", () => UpdateHilfen(verstoesse));
    if (gruppen.Contains("updatedienst") && karte == 1)
        Pruefe("Updatedienst", () => UpdateMenue(verstoesse, false));
    if (gruppen.Contains("update") && karte == 1)
        Pruefe("Update", () => UpdateMenue(verstoesse, true));
    if (gruppen.Contains("karten") && karte == 1)
        Pruefe("Kartengrößen", () => Kartengroessen(verstoesse));
    if (gruppen.Contains("pfad"))
        Pruefe($"Karte {karte}, Trampelpfad", () => Pfad(karte, verstoesse));
    // Der Wind hängt nicht von der Karte ab
    if (gruppen.Contains("wind") && karte == 1)
        Pruefe("Wind", () => WindProbe(verstoesse));
    if (gruppen.Contains("zielen"))
        Pruefe($"Karte {karte}, Zielen", () => Zielen(karte, verstoesse));
    if (gruppen.Contains("verteidigung"))
        Pruefe($"Karte {karte}, Verteidigung", () => Verteidigung(karte, verstoesse));
    // Das Kampfbild hängt nicht von der Karte ab
    if (gruppen.Contains("kampfbild") && karte == 1)
        Pruefe("Kampfbild", () => Kampfbild(verstoesse));
    if (gruppen.Contains("autoantwort"))
        Pruefe($"Karte {karte}, Auto-Antwort", () => AutoAntwort(karte, verstoesse));
    if (gruppen.Contains("sichtkontakt"))
        Pruefe($"Karte {karte}, Sichtkontakt", () => Sichtkontakt(karte, verstoesse));
    if (gruppen.Contains("zielwechsel"))
        Pruefe($"Karte {karte}, Zielwechsel", () => Zielwechsel(karte, verstoesse));
    // Die Drossel und die reinen Rechnungen hängen nicht von der Karte ab
    // Lautstärke (2026-12-16): Änderungen in den Einstellungen wirken sofort im laufenden Spiel
    if (gruppen.Contains("lautstaerke") && karte == 1)
        Pruefe("Lautstärke", () => Lautstaerke.Pruefen(verstoesse));
    if (gruppen.Contains("klangbrett") && karte == 1)
        Pruefe("Klangbrett", () => Klangbrett(verstoesse));
    if (gruppen.Contains("zoomklang") && karte == 1)
        Pruefe("Zoomklang", () => Zoomklang(verstoesse));
    if (gruppen.Contains("arbeitsklang"))
        Pruefe($"Karte {karte}, Arbeitsklang", () => Arbeitsklang(karte, verstoesse));
    if (gruppen.Contains("kampfklang"))
        Pruefe($"Karte {karte}, Kampfklang", () => Kampfklang(karte, verstoesse));
    // Niederlage: ohne Dorfbewohner UND ohne Stadtzentrum ist die Seite
    // verloren — pro Karte, weil jeder Ablauf eine eigene Welt braucht.
    if (gruppen.Contains("niederlage"))
        Pruefe($"Karte {karte}, Niederlage", () => Niederlage(karte, verstoesse));
    // Bugliste und Code-Review zu F16 (2026-12-20): Nachschub zählt, Mönche finden ihren Weg
    if (gruppen.Contains("niederlage_nachschub"))
        Pruefe($"Karte {karte}, Nachschub", () => NiederlageNachschub.Pruefen(karte, verstoesse));
    if (gruppen.Contains("bekehren_weg"))
        Pruefe($"Karte {karte}, Bekehrungsweg", () => KlosterFehler.BekehrenWeg(karte, verstoesse));
    if (gruppen.Contains("traeger_weg"))
        Pruefe($"Karte {karte}, Trägerweg", () => KlosterFehler.TraegerWeg(karte, verstoesse));
    if (gruppen.Contains("reliquie_fall"))
        Pruefe($"Karte {karte}, Reliquienfall", () => KlosterFehler.ReliquieFall(karte, verstoesse));
    if (gruppen.Contains("flucht_bekehrt"))
        Pruefe($"Karte {karte}, Flucht vor Bekehrten", () => KlosterFehler.FluchtBekehrt(karte, verstoesse));
    // Spielstand (SV3): speichern, laden, weiterspielen - pro Karte eine eigene Welt
    if (gruppen.Contains("speichern"))
        Pruefe($"Karte {karte}, Spielstand", () => Speichern(karte, verstoesse));
    // Türweg (T16): die Straße läuft unter dem Gebäude bis an die Tür
    if (gruppen.Contains("tuerweg"))
        Pruefe($"Karte {karte}, Türweg", () => Tuerweg(karte, verstoesse));
    // Raubtiere (RT): Bären und Wölfe greifen an, wer zu nahe kommt, und meiden Gebäude
    if (gruppen.Contains("raubtiere"))
        Pruefe($"Karte {karte}, Raubtiere", () => Raubtiere.Pruefen(karte, verstoesse));
    // Raubtiere in Bewegung (RT): acht Lauf- und acht Angriffsphasen, der Biss trifft mit dem Schlag
    if (gruppen.Contains("raubtieranim"))
        Pruefe($"Karte {karte}, Raubtiere in Bewegung", () => RaubtierAnimation.Pruefen(karte, verstoesse));
    // Jagd (F11): Rehe fliehen und wollen erlegt sein, Wildschweine wehren sich und
    // folgen ihren Angreifern, Aas verdirbt
    if (gruppen.Contains("jagd"))
        Pruefe($"Karte {karte}, Jagd", () => Jagd.Pruefen(karte, verstoesse));
    // Jahreszeiten (JZ3): Frost, keine Farm und keine Beeren im Winter, Frühling, Spielstand, Ägypten
    if (gruppen.Contains("jahreszeit"))
        Pruefe($"Karte {karte}, Jahreszeit", () => Jahreszeiten.Pruefen(karte, verstoesse));
    // Flucht vor Raubtieren (Nutzer 2026-11-13): gebissene Dorfbewohner fliehen und arbeiten
    // außerhalb der Bissweite weiter; Jäger, Soldaten und Wildschwein-Locker fliehen nicht
    if (gruppen.Contains("raubflucht"))
        Pruefe($"Karte {karte}, Raubflucht", () => Raubflucht.Pruefen(karte, verstoesse));
    // Landart (Nutzer 2026-11-07): Karte 1 Ägypten, Karte 2 Wiking, Karte 3 Europa
    if (gruppen.Contains("land"))
        Pruefe($"Karte {karte}, Landart", () => Landart(karte, verstoesse));
    // Mauszeiger-Hervorhebung (C17): was der Linksklick unter dem Zeiger täte, wird leicht heller gezeichnet
    if (gruppen.Contains("hover"))
        Pruefe($"Karte {karte}, Hover", () => Hover.Pruefen(karte, verstoesse));
    // Bugliste 2026-12-20: neue Einheiten nicht in eine zugebaute Tasche; Gebäude und Baustellen abreißen
    if (gruppen.Contains("tasche"))
        Pruefe($"Karte {karte}, Tasche", () => Tasche.Pruefen(karte, verstoesse));
    // Plan Inselerweiterung: die KI holt auf der Wiking-Karte Rohstoffe von anderen Inseln
    if (gruppen.Contains("aussenposten"))
        Pruefe($"Karte {karte}, Außenposten", () => Aussenposten.Pruefen(karte, verstoesse));
    if (gruppen.Contains("sammelorte"))    // Partie 2026-12-25: Dorfbewohner der KI untätig auf Wiking
        Pruefe($"Karte {karte}, Sammelorte", () => Sammelorte.Pruefen(karte, verstoesse));
    if (gruppen.Contains("holzwechsel"))   // Nutzer 2026-12-22: Holzfäller hören einfach auf
        Pruefe($"Karte {karte}, Holzwechsel", () => Holzwechsel.Pruefen(karte, verstoesse));
    if (gruppen.Contains("zweites_zentrum"))
        Pruefe($"Karte {karte}, zweites Stadtzentrum", () => ZweitesZentrum.Pruefen(karte, verstoesse));
    if (gruppen.Contains("abriss"))
        Pruefe($"Karte {karte}, Abriss", () => Abriss.Pruefen(karte, verstoesse));
}

if (verstoesse.Count > 0)
{
    Console.WriteLine($"\nNICHT ERFÜLLT ({verstoesse.Count}):");
    foreach (var v in verstoesse)
        Console.WriteLine("  - " + v);
    return 1;
}
Console.WriteLine($"\nAlle Abläufe stimmen ({string.Join(", ", gruppen)}; {KARTEN} Karten).");
return 0;

// ---------------------------------------------------------------------------

// Ein Ablauf, der abbricht - etwa weil eine Methode im Bildschirm fehlt -, ist ein
// Verstoß wie jeder andere; die übrigen Abläufe laufen weiter.
void Pruefe(string wer, Action ablauf)
{
    try
    {
        ablauf();
    }
    catch (Exception e)
    {
        var grund = e is TargetInvocationException { InnerException: not null } ti ? ti.InnerException : e;
        verstoesse.Add($"{wer}: abgebrochen - {grund.GetType().Name}: {grund.Message}{(grund.StackTrace is null ? "" : "\n" + grund.StackTrace)}");
    }
}
