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
// feuer (A5: Schmiedefeuer, Funken und Kaminrauch nach Vertrag, je Haus und Schmiede genau ein Kamin),
// wegkarte (was der Wege-Shader als Weg zeichnet, schräge Lücken aufgefüllt),
// feldbauern (je Feldkachel arbeitet ein Bauer, Überzählige warten mit Meldung),
// zielen (Gegner an der ganzen Figur anklicken), verteidigung (Soldaten verteidigen das
// Stadtzentrum), sichtkontakt (untätige Soldaten greifen feindliche Soldaten in ihrer
// Sichtweite an, auch im Anmarsch und im Vorbeigehen) und kampfbild (Schlagbilder und Blick
// gegen Einheiten). Eine gemischte
// Auswahl filtert typauswahl: in der Leiste steht in einer eigenen Reihe eine Taste je
// Einheitenart mit Kürzel 1-9, 0; Klick oder entsprechende Zifferntaste wählt in der
// Auswahl nur diese Art. Update: updatehilfen prüft
// die Bausteine (Zip der laufenden Variante, Entpacken, Ersetzen an Ort und Stelle samt
// Rücksicherung, Aufräumen), updatedienst den UpdateService (Prüfung gegen das
// GitHub-Release, Download, Ersetzen der laufenden Installation, Neustart), update dazu
// den Eintrag „Update“ im Hauptmenü und die Versionszeile. Die Geräusche
// (tools/klang) prüfen klangbrett (Drossel des SoundBoard), arbeitsklang (Werkzeugschläge im
// Takt, Hörweite und Lage), kampfklang (Hieb, Klinge, Bogen, Tod, Einsturz) und zoomklang
// (ganz nah volle Lautstärke, ganz fern 5 %, je Mausrad-Rastung gleich viel). hover (C17) prüft
// die Mauszeiger-Hervorhebung: HoverUnder trifft dieselbe Stelle wie der Linksklick - Figur,
// Gegner (nur mit Auswahl), Gebäude, Reparatur, Baum (nur mit Dorfbewohner), Raubtier, und
// HandleRtsInput pflegt das Feld _hover. Bären und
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
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using AgeOfEvolutions.Core.Audio;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using AgeOfEvolutions.Core.Settings;
using AgeOfEvolutions.Core.Update;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using BuildingType = AoE.Core.Entities.BuildingType;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using CoreVillager = AoE.Core.Entities.Villager;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using Age = AoE.Core.Economy.Age;
using AgeProgress = AoE.Core.Economy.AgeProgress;
using CorePosition = AoE.Core.Entities.Position;
using GatherJob = AoE.Core.Economy.GatherJob;
using Tech = AoE.Core.Economy.Tech;
using TechRules = AoE.Core.Economy.TechRules;

const int KARTEN = 3;
var gruppen = new HashSet<string>(args.Where(a => !a.StartsWith("-") && !a.StartsWith("saat=")).Select(a => a.ToLowerInvariant()));
// saat=N: feste Karten (Karte k aus der Saat N + k) - ein Lauf ist wiederholbar, und zwei Stände lassen sich auf
// denselben Karten vergleichen. Ohne saat sind es jedes Mal neue Zufallskarten.
int? saat = args.Where(a => a.StartsWith("saat=")).Select(a => (int?)int.Parse(a["saat=".Length..])).FirstOrDefault();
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

// Ein Haus mit n Bauarbeitern: wird fertig, die Grenze steigt um 5, danach sind
// die Erbauer untätig. Rückgabe: Bauzeit in Sekunden, 0 bei Verstoß.
static float Haus(int karte, int n, List<string> verstoesse)
{
    var w = new Welt();
    var arbeiter = w.Dorfbewohner().Take(n).ToList();
    w.Waehle(arbeiter);
    var platz = w.Bauplatz(BuildingType.House, arbeiter[0], 3);
    int grenze = w.P1.PopulationLimit;
    w.Call("PlaceBuilding", BuildingType.House, platz);
    var haus = w.Map.Buildings.Last();

    float t = w.LaufeBis(() => haus.IsComplete, 60f);
    string wer = $"Karte {karte}, Haus mit {n}";
    if (!haus.IsComplete)
    {
        verstoesse.Add($"{wer}: nach 60 s nicht fertig ({haus.Construction.Progress * 100:0} %)");
        return 0;
    }
    w.LaufeBis(() => false, 0.5f);
    if (w.P1.PopulationLimit != grenze + 5)
        verstoesse.Add($"{wer}: Grenze {w.P1.PopulationLimit} statt {grenze + 5}");
    if (arbeiter.Any(u => u.State != UnitState.Idle || u.BuildSite != null))
        verstoesse.Add($"{wer}: Erbauer danach nicht untätig ({string.Join(", ", arbeiter.Select(u => u.State))})");
    Console.WriteLine($"  ok  {wer}: fertig nach {t:0.0} s");
    return t;
}

// Ein Holzfällerlager am Wald: wird fertig, danach sammeln alle Erbauer Holz.
static void Lager(int karte, List<string> verstoesse)
{
    var w = new Welt();
    var arbeiter = w.Dorfbewohner().ToList();
    w.Waehle(arbeiter);
    var platz = w.Bauplatz(BuildingType.LumberCamp, arbeiter[0], 3, waldImUmkreis: 5);
    w.Call("PlaceBuilding", BuildingType.LumberCamp, platz);
    var lager = w.Map.Buildings.Last();

    w.LaufeBis(() => lager.IsComplete, 60f);
    w.LaufeBis(() => false, 0.5f);
    string wer = $"Karte {karte}, Holzfällerlager";
    if (!lager.IsComplete)
        verstoesse.Add($"{wer}: nach 60 s nicht fertig");
    else if (arbeiter.Any(u => u.Job?.Resource != Resource.Wood))
        verstoesse.Add($"{wer}: nicht alle Erbauer sammeln danach Holz ({string.Join(", ", arbeiter.Select(u => u.Job?.Resource.ToString() ?? u.State.ToString()))})");
    else
        Console.WriteLine($"  ok  {wer}: fertig, alle {arbeiter.Count} sammeln Holz");
}

// Arbeitsstandpunkt (2026-11-07): wer arbeitet, steht bei dem, woran er arbeitet —
// Baum, Beeren und Stein höchstens eine halbe Kachel von der Kachelmitte entfernt
// (früher volle eine), am Gebäude höchstens eine viertel Kachel von der Wand (früher
// halbe). Der Punkt bleibt auf einer begehbaren Kachel: Wald, Steinbruch, Goldberg
// und Beerenbusch sind begehbar, Wasser und Gebäude nicht — dort bleibt der alte
// Abstand (Kachelmitte der Nachbar- bzw. Ringkachel), damit der Auftrag erreichbar bleibt.
static void Standort(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Arbeitsstandpunkt";
    int vorher = verstoesse.Count;
    float ts = 32f;   // Welt-Karte (TileMap-Konstruktor)

    void Quelle(string fall, Resource rohstoff, FoodSource? art)
    {
        var w = new Welt();
        var dorf = w.Dorfbewohner().First();
        // Eine Quelle in der Nähe des Dorfbewohners (höchstens 10 Kacheln),
        // sonst ist der Hinlauf länger als der Ablauf läuft.
        var startZelle = w.Map.WorldToGrid(dorf.Position);
        Tile k = null;
        for (int x = 0; x < w.Map.Width && k == null; x++)
            for (int y = 0; y < w.Map.Height && k == null; y++)
            {
                var t = w.Map.GetTile(x, y);
                if (t is { } t2 && t2.ResourceAmount > 0
                    && t2.ResourceType == rohstoff
                    && (art == null || t2.Food == art)
                    && Math.Abs(x - startZelle.X) + Math.Abs(y - startZelle.Y) <= 10)
                    k = t;
            }
        if (k == null)
        {
            Console.WriteLine($"  --  {wer}: keine {fall} in 10 Kacheln - Fall übersprungen");
            return;
        }

        // Der Dorfbewohner startet 3 Kacheln entfernt, wie ein Klick den Auftrag
        // gibt, und läuft an — die Arbeit beginnt, sobald er ankommt.
        var start = w.FreieKachel(dorf, 3);
        dorf.Position = start * ts + new Vector2(ts / 2, ts / 2);
        dorf.Job = new GatherJob(0, rohstoff, new CorePosition((int)k.X, (int)k.Y));
        w.Call("FollowJob", dorf);
        w.LaufeBis(() => dorf.State == UnitState.Gathering, 20f);
        if (dorf.State != UnitState.Gathering)
        {
            verstoesse.Add($"{wer}: {fall} - beginnt in 20 s nicht mit der Arbeit ({dorf.State}, {dorf.Job?.Phase})");
            return;
        }

        var mitte = new Vector2(k.X * ts + ts / 2, k.Y * ts + ts / 2);
        float dist = Vector2.Distance(dorf.Position, mitte) / ts;
        // Seitliche Standzelle: halbe Kachel (0.50), diagonale: 0.25 * Wurzel 2 ~ 0.71.
        // Der Test kann die Diagonale nicht verlässlich erkennen (der Standpunkt liegt
        // auf dem Kachelrand), daher ein gemeinsames Fenster:
        if (dist > 0.78f)
            verstoesse.Add($"{wer}: {fall} - steht {dist:0.00} Kacheln entfernt (Target {dorf.TargetPosition}, Pos {dorf.Position}, Mitte {mitte}) - soll bei höchstens einer halben Kachel ankommen");
        else if (dist < 0.40f)
            verstoesse.Add($"{wer}: {fall} - steht nur {dist:0.00} Kacheln entfernt - soll etwa eine halbe Kachel Abstand halten");
        else
            Console.WriteLine($"  ok  {wer}: {fall} - arbeitet in {dist:0.00} Kacheln Abstand an der {fall} (halbe Kachel seitlich, ~0.71 diagonal)");
    }

    Quelle("Beere", Resource.Food, FoodSource.Berries);
    Quelle("Baum", Resource.Wood, null);
    Quelle("Stein", Resource.Stone, null);

    // Am Gebäude: eine viertel Kachel von der Wand, nicht die frühere halbe.
    {
        var w = new Welt();
        var arbeiter = w.Dorfbewohner().First();
        w.Waehle(new List<Unit> { arbeiter });
        var platz = w.Bauplatz(BuildingType.House, arbeiter, 3);
        w.Call("PlaceBuilding", BuildingType.House, platz);
        var haus = w.Map.Buildings.Last();
        w.LaufeBis(() => arbeiter.State == UnitState.Building, 20f);
        if (arbeiter.State != UnitState.Building)
        {
            verstoesse.Add($"{wer}: Haus - arbeitet in 20 s noch nicht ({arbeiter.State}, Baustelle {haus?.IsComplete})");
            return;
        }
        // Abstand zum Grundflächen-Rechteck, in Kacheln (Eckstandzelle: 0.25 * Wurzel 2)
        float px = arbeiter.Position.X / ts, py = arbeiter.Position.Y / ts;
        float dx = MathF.Max(MathF.Max(haus.X - px, 0f), px - (haus.X + haus.Width));
        float dy = MathF.Max(MathF.Max(haus.Y - py, 0f), py - (haus.Y + haus.Height));
        float dist = MathF.Sqrt(dx * dx + dy * dy);
        if (dist > 0.41f)
            verstoesse.Add($"{wer}: Haus - steht {dist:0.00} Kacheln von der Wand entfernt - soll bei höchstens einer viertel Kachel ankommen");
        else if (dist < 0.15f)
            verstoesse.Add($"{wer}: Haus - steht nur {dist:0.00} Kacheln von der Wand entfernt - soll etwa eine viertel Kachel Abstand halten");
        else
            Console.WriteLine($"  ok  {wer}: Haus - arbeitet in {dist:0.00} Kacheln Abstand an der Wand");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: alle Abstände stimmen");
}

// C5d: Haus A angefangen, dann wird derselbe Dorfbewohner an Haus B gesetzt. Ist B
// fertig, baut er A von selbst zu Ende.
static void Weiterbauen(int karte, List<string> verstoesse)
{
    var w = new Welt();
    var v = w.Dorfbewohner().First();
    w.Waehle(new List<Unit> { v });
    var platzA = w.Bauplatz(BuildingType.House, v, 3);
    w.Call("PlaceBuilding", BuildingType.House, platzA);
    var a = w.Map.Buildings.Last();
    w.LaufeBis(() => a.Construction.Progress > 0.3f, 30f);

    var platzB = w.Bauplatz(BuildingType.House, v, 5, nahAn: platzA, hoechstens: 7);
    w.Call("PlaceBuilding", BuildingType.House, platzB);
    var b = w.Map.Buildings.Last();
    string wer = $"Karte {karte}, Weiterbauen";
    if (v.BuildSite != b)
    {
        verstoesse.Add($"{wer}: der Dorfbewohner wechselt nicht zur neuen Baustelle");
        return;
    }
    float stand = a.Construction.Progress;
    w.LaufeBis(() => b.IsComplete, 60f);
    if (!b.IsComplete)
    {
        verstoesse.Add($"{wer}: Haus B nach 60 s nicht fertig");
        return;
    }
    float t = w.LaufeBis(() => a.IsComplete, 60f);
    if (!a.IsComplete)
        verstoesse.Add($"{wer}: liegengebliebenes Haus A bleibt bei {a.Construction.Progress * 100:0} % stehen ({v.State})");
    else
        Console.WriteLine($"  ok  {wer}: A lag bei {stand * 100:0} %, nach B {t:0.0} s später fertig");
}

// C8b: ein Linksklick auf den eigenen Bauarbeiter wählt ihn aus und lässt ihn
// weiterbauen; ein Linksklick auf freie Fläche bleibt ein Laufbefehl.
static void Linksklick(int karte, List<string> verstoesse)
{
    var w = new Welt();
    var dorf = w.Dorfbewohner().ToList();
    var v = dorf[0];
    w.Waehle(new List<Unit> { v });
    var platz = w.Bauplatz(BuildingType.House, v, 3);
    w.Call("PlaceBuilding", BuildingType.House, platz);
    var haus = w.Map.Buildings.Last();
    w.LaufeBis(() => v.State == UnitState.Building, 20f);
    w.LaufeBis(() => false, 2f);

    // Zuerst einen anderen wählen, dann links auf die Figur des Bauarbeiters klicken
    w.Waehle(new List<Unit> { dorf[1] });
    float stand = haus.Construction.Progress;
    w.Linksklick(v.Position - new Vector2(0, 12));
    w.LaufeBis(() => false, 3f);
    string wer = $"Karte {karte}, Linksklick";
    var auswahl = w.Auswahl();
    if (v.BuildSite != haus || v.State != UnitState.Building || haus.Construction.Progress <= stand)
        verstoesse.Add($"{wer}: Klick auf den Bauarbeiter hat ihn vom Bau abgezogen ({v.State})");
    else if (auswahl.Count != 1 || auswahl[0] != v)
        verstoesse.Add($"{wer}: Klick auf den Bauarbeiter wählt ihn nicht aus");
    else
        Console.WriteLine($"  ok  {wer}: auf die Figur wählt aus, er baut weiter");

    // Ein Klick ins Freie ist weiter ein Befehl
    var frei = w.FreieKachel(v, 4);
    w.Linksklick(w.Map.GridToWorld(frei));
    w.LaufeBis(() => false, 0.2f);
    if (v.BuildSite != null || v.State != UnitState.Moving)
        verstoesse.Add($"{wer}: Klick auf freie Fläche ist kein Laufbefehl mehr ({v.State}, Baustelle {(v.BuildSite != null ? "noch gesetzt" : "leer")})");
    else
        Console.WriteLine($"  ok  {wer}: ins Freie bleibt ein Laufbefehl");
}

// C5f: Farm anlegen (3×3-Feld). Jede Kachel ist 175 Nahrung, begehbar,
// abbaubar von Dorfbewohnern und wächst nach. Kein Gebäude — kein Vision-,
// kein Wegsuche-, kein Drop-Off-Eintrag. Kosten laut Spezifikation (60 Holz).
static void FarmAnlegen(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, Farm";

    // 1) Pflügen an einem freien Punkt: 9 Kacheln, jede 175 Nahrung, alle begehbar.
    int vollesFeld = 0;
    w.Map.PlantCrop(30, 30, 3);
    for (int x = 30; x < 33; x++)
        for (int y = 30; y < 33; y++)
        {
            var kachel = w.Map.GetTile(x, y);
            if (kachel != null && kachel.Farm
                && kachel.ResourceType == Resource.Food && kachel.ResourceAmount == 175
                && w.Map.IsWalkable(x, y) && kachel.Food == FoodSource.Farm)
                vollesFeld++;
        }
    if (vollesFeld != 9)
    {
        verstoesse.Add($"{wer}: Anlegen - nur {vollesFeld}/9 Kacheln mit 175 Nahrung, begehbar oder Farm-Graphik");
        return;
    }
    Console.WriteLine($"  ok  {wer}: 9 Feldkacheln × 175 Nahrung, alle begehbar");

    // 2) Feld ist nicht bebaubar: ein Haus (2×2) passt nicht mehr auf Feldkacheln.
    if (w.Map.CanPlaceBuilding(31, 31, 2))
        verstoesse.Add($"{wer}: ein Haus würde auf dem Feld erlaubt werden");
    else
        Console.WriteLine($"  ok  {wer}: keine andere Baugenehmigung auf dem Feld");

    // 3) Eine Kachel wird geerntet (Vorrat 0) - Farm-Status bleibt bestehen.
    var t31 = w.Map.GetTile(31, 31);
    int vor = t31.ResourceAmount;
    t31.ResourceType = null;
    t31.ResourceAmount = 0;
    if (!(vor == 175 && t31.Farm))
    {
        verstoesse.Add($"{wer}: Ernte - Kachel war nicht voll oder Farm-Flag weg");
        return;
    }
    Console.WriteLine($"  ok  {wer}: Kachel geerntet (Vorrat 175 → 0), bleibt Feld");

    // 4) Nachwachst: RegrowCrop zählt herunter, nach ~100 s ist die Kachel wieder 175.
    float nachwachst = w.LaufeBis(() => t31.ResourceType == Resource.Food && t31.ResourceAmount == 175, 130f);
    if (!(t31.ResourceType == Resource.Food && t31.ResourceAmount == 175))
        verstoesse.Add($"{wer}: Nachwachst - nach {nachwachst:0} s nicht wieder 175 (Type={t31.ResourceType}, Amount={t31.ResourceAmount})");
    else
        Console.WriteLine($"  ok  {wer}: Nachwachst - nach {nachwachst:0} s wieder 175 Nahrung");

    // 5) Die benachbarten 8 Kacheln sind nach wie vor voll (je 175) und unangetastet.
    int unangetastet = 0;
    for (int x = 30; x < 33; x++)
        for (int y = 30; y < 33; y++)
            if ((x != 31 || y != 31) && w.Map.GetTile(x, y).ResourceAmount == 175)
                unangetastet++;
    if (unangetastet != 8)
        verstoesse.Add($"{wer}: Nachbar-Check - nur {unangetastet}/8 Kacheln noch 175");
    else
        Console.WriteLine($"  ok  {wer}: Nachbar-Check - 8 Kacheln unangetastet");
}

// E2E: Farm anlegen, Dorfbewohner befehligt die Mitte zu ernten. Läuft der
// übliche Kreislauf, sammelt er 175 Nahrung und liefert sie an das
// Stadtzentrum (die nächstgelegene Abgabestelle) — Nahrung steigt, die
// Kachel wird leer und wächst nach.
static void FarmErnte(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, Farm-Ernte";
    var tc = w.Map.Buildings.FirstOrDefault(b => b.Core.BuildingType == BuildingType.TownCenter && b.OwnerId == 0);
    if (tc == null)
    {
        verstoesse.Add($"{wer}: kein Stadttz. gefunden");
        return;
    }
    // Bauplatz: 3×3 in Laufweite des TC, ohne auf bestehende Gebäude zu
    // stoßen. Die angeklickte Mittelkachel muss erkundet sein - die Start-
    // plätze sind zufällig (SZ1), und ein Klick in den Nebel ist nur ein
    // Laufbefehl, keine Ernte.
    Vector2? platz = null;
    for (int r = 2; r <= 8 && platz == null; r++)
    {
        for (int dx = -r; dx <= r && platz == null; dx++)
            for (int dy = -r; dy <= r && dy <= r; dy++)
            {
                var c = new Vector2(tc.X + dx, tc.Y + dy);
                if (w.Map.CanPlaceBuilding((int)c.X, (int)c.Y, 3)
                    && w.Map.IsTileExplored((int)c.X + 1, (int)c.Y + 1, 0))
                {
                    platz = c; break;
                }
            }
    }
    if (platz == null)
    {
        verstoesse.Add($"{wer}: kein Platz für eine 3×3-Farm in Laufweite");
        return;
    }
    int tx = (int)platz.Value.X, ty = (int)platz.Value.Y;
    w.Map.PlantCrop(tx, ty, 3);

    var v = w.Dorfbewohner().First();
    w.Waehle(new List<Unit> { v });
    int nahrungVor = w.P1.Resources[Resource.Food];
    var center = new Vector2(tx + 1, ty + 1);
    var kachel = w.Map.GetTile((int)center.X, (int)center.Y);
    int vor = kachel?.ResourceAmount ?? 0;
    if (vor != 175)
    {
        verstoesse.Add($"{wer}: Farm-Kachel war nicht voll (vor={vor})");
        return;
    }

    // Befehligt den Dorfbewohner, auf die Mitte zu gehen — er erkennt als
    // Ressource "Food" die Ernte und setzt den üblichen Kreislauf los.
    w.Call("IssueCommand", center);
    float t = w.LaufeBis(() => w.P1.Resources[Resource.Food] > nahrungVor, 120f);
    int nach = w.P1.Resources[Resource.Food];
    if (nach <= nahrungVor)
        verstoesse.Add($"{wer}: nach {t:0} s Nahrung {nahrungVor} → {nach} (erwartete > {nahrungVor})");
    else
        Console.WriteLine($"  ok  {wer}: +{nach - nahrungVor} Nahrung nach {t:0} s, Kachel vor={vor} nach={kachel.ResourceAmount}");
}

// Feldbauern (Nutzer 2026-11-01: "Felder können aktuell von fast unbegrenzter Anzahl an
// dorfbewohner bearbeitet werden. Eigentlich sollte nur so viele Dorfbewohner wie Anzahl
// Kacheln das Feld darstellen bearbeitet werden können"): je Feldkachel arbeitet ein Bauer.
// Zwölf auf ein 3×3-Feld geschickt: neun bekommen je eine eigene Kachel, drei keinen Auftrag
// und eine Meldung; beim Ernten teilen sich nie zwei eine Kachel; wer seine Kachel abgeerntet
// hat, geht auf eine freie; ein neues Feld mit zehn Erbauern und eine fertige Mühle neben
// einem Feld verteilen ebenso; die Quellensuche (auch die der KI) überspringt belegte Kacheln.
static void Feldbauern(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Feldbauern";
    int vorher = verstoesse.Count;
    Welt w = null;
    List<Unit> dorf = null;

    void Aufbau()
    {
        w = new Welt();
        dorf = w.Dorfbewohner().ToList();
        foreach (var d in dorf)
        {
            d.Job = null;
            d.BuildSite = null;
            d.Path.Clear();
            d.State = UnitState.Idle;
        }
    }
    // So viele untätige Dorfbewohner, aufgefüllt mit neuen beim Dorf
    List<Unit> Bauern(int anzahl)
    {
        while (dorf.Count < anzahl)
        {
            var c = w.FreieKachel(dorf[0], 3);
            var u = w.Map.AddUnit(UnitType.Villager, (int)c.X, (int)c.Y, 0);
            w.P1.AddUnit(u);
            dorf.Add(u);
        }
        return dorf.Take(anzahl).ToList();
    }
    bool ImFeld(Unit u, Vector2 feld) => u.Job is { } j && j.Phase != AoE.Core.Economy.GatherPhase.Done
        && j.Source.X >= feld.X && j.Source.X < feld.X + 3 && j.Source.Y >= feld.Y && j.Source.Y < feld.Y + 3;
    int Kacheln(IEnumerable<Unit> bauern) => bauern.Select(u => (u.Job.Source.X, u.Job.Source.Y)).Distinct().Count();
    // Eine Feldkachel mit zwei laufenden Nahrungsaufträgen, oder null
    string Doppelt() => w.Map.Units
        .Where(u => u.Job is { } j && j.Phase != AoE.Core.Economy.GatherPhase.Done && j.Resource == Resource.Food
                    && w.Map.GetTile(j.Source.X, j.Source.Y) is { Farm: true })
        .GroupBy(u => (u.Job.Source.X, u.Job.Source.Y))
        .Where(g => g.Count() > 1)
        .Select(g => $"({g.Key.X},{g.Key.Y}) mit {g.Count()}")
        .FirstOrDefault();
    string Meldung() => w.Get("hudMessage") as string ?? "";

    // Ohne Nebel - im erkundeten Startgebiet ist kaum Platz für 3×3-Felder
    TileMap.TestNoFog = true;
    try
    {
    // 1. Zwölf Dorfbewohner werden auf die Mitte eines 3×3-Felds geschickt
    Aufbau();
    var feld = w.Bauplatz(BuildingType.Farm, dorf[0], 5);
    w.Map.PlantCrop((int)feld.X, (int)feld.Y, 3);
    var mitte = feld + new Vector2(1, 1);
    var zwoelf = Bauern(12);
    w.Set("hudMessage", null);
    w.Waehle(zwoelf);
    w.Call("IssueCommand", mitte);
    var imFeld = zwoelf.Where(u => ImFeld(u, feld)).ToList();
    var ohne = zwoelf.Where(u => !ImFeld(u, feld)).ToList();
    if (imFeld.Count != 9 || Kacheln(imFeld) != 9)
        verstoesse.Add($"{wer}: zwölf Dorfbewohner aufs 3×3-Feld geschickt - {imFeld.Count} bearbeiten es, auf {(imFeld.Count > 0 ? Kacheln(imFeld) : 0)} Kacheln; erwartet neun auf neun Kacheln");
    if (ohne.Any(u => u.Job != null))
        verstoesse.Add($"{wer}: die überzähligen Dorfbewohner haben trotzdem einen Sammelauftrag ({ohne.Count(u => u.Job != null)} von {ohne.Count})");
    if (!Meldung().Contains("voll"))
        verstoesse.Add($"{wer}: für die überzähligen Dorfbewohner keine Meldung (Leiste: '{Meldung()}')");
    if (!imFeld.Any(u => u.Job.Source.X == (int)mitte.X && u.Job.Source.Y == (int)mitte.Y))
        verstoesse.Add($"{wer}: die angeklickte Kachel bearbeitet keiner");

    // Die Quellensuche (Kachel leer, Mühle fertig, KI) findet auf dem vollen Feld nichts
    var gw = (TileMapGatherWorld)w.Get("gatherWorld");
    if (gw.FindNearestSource(new AoE.Core.Entities.Position((int)mitte.X, (int)mitte.Y), Resource.Food, 1) is { } quelle
        && w.Map.GetTile(quelle.X, quelle.Y) is { Farm: true })
        verstoesse.Add($"{wer}: die Quellensuche liefert auf dem vollen Feld die belegte Kachel ({quelle.X},{quelle.Y})");

    // Wer seine Kachel bearbeitet und noch einmal draufgeschickt wird, behält sie
    if (imFeld.Count > 0)
    {
        var einer = imFeld[0];
        var seine = einer.Job.Source;
        w.Waehle(new List<Unit> { einer });
        w.Call("IssueCommand", new Vector2(seine.X, seine.Y));
        if (einer.Job == null || einer.Job.Source.X != seine.X || einer.Job.Source.Y != seine.Y)
            verstoesse.Add($"{wer}: ein Bauer, noch einmal auf seine eigene Kachel geschickt, verliert sie ({(einer.Job == null ? "kein Auftrag" : $"jetzt ({einer.Job.Source.X},{einer.Job.Source.Y})")})");
    }

    // 60 s Ernte: nie zwei auf einer Kachel, und die Nahrung kommt an
    int nahrungVor = w.P1.Resources[Resource.Food];
    string doppelt = null;
    w.LaufeBis(() =>
    {
        doppelt ??= Doppelt();
        return false;
    }, 60f);
    if (doppelt != null)
        verstoesse.Add($"{wer}: beim Ernten arbeiten zwei auf derselben Feldkachel: {doppelt}");
    if (w.P1.Resources[Resource.Food] <= nahrungVor)
        verstoesse.Add($"{wer}: nach 60 s Ernte keine Nahrung abgeliefert ({nahrungVor} → {w.P1.Resources[Resource.Food]})");

    // 2. Wer seine Kachel abgeerntet hat, nimmt eine freie desselben Felds - keine belegte
    Aufbau();
    var feld2 = w.Bauplatz(BuildingType.Farm, dorf[0], 5);
    w.Map.PlantCrop((int)feld2.X, (int)feld2.Y, 3);
    var drei = Bauern(3);
    w.Waehle(drei);
    w.Call("IssueCommand", feld2 + new Vector2(1, 1));
    var a = drei[0];
    w.LaufeBis(() => a.State == UnitState.Gathering, 40f);
    if (a.State != UnitState.Gathering || !ImFeld(a, feld2))
        verstoesse.Add($"{wer}: Testaufbau - der Bauer erntet nicht ({a.State})");
    else
    {
        var alt = a.Job.Source;
        w.Map.GetTile(alt.X, alt.Y).ResourceAmount = 1;    // gleich abgeerntet
        doppelt = null;
        w.LaufeBis(() =>
        {
            doppelt ??= Doppelt();
            return a.Job == null || a.Job.Source.X != alt.X || a.Job.Source.Y != alt.Y;
        }, 15f);
        var andere = drei.Skip(1).Where(u => u.Job != null).Select(u => (u.Job.Source.X, u.Job.Source.Y)).ToList();
        if (a.Job == null || (a.Job.Source.X == alt.X && a.Job.Source.Y == alt.Y))
            verstoesse.Add($"{wer}: Kachel abgeerntet - der Bauer zieht nicht weiter ({a.State})");
        else if (!ImFeld(a, feld2))
            verstoesse.Add($"{wer}: Kachel abgeerntet - der Bauer verlässt das Feld, obwohl dort Kacheln frei sind (jetzt ({a.Job.Source.X},{a.Job.Source.Y}))");
        else if (andere.Contains((a.Job.Source.X, a.Job.Source.Y)))
            verstoesse.Add($"{wer}: Kachel abgeerntet - der Bauer geht auf die Kachel eines anderen ({a.Job.Source.X},{a.Job.Source.Y})");
        if (doppelt != null)
            verstoesse.Add($"{wer}: nach dem Abernten arbeiten zwei auf derselben Feldkachel: {doppelt}");
    }

    // 3. Ein neues Feld, angelegt mit zehn Erbauern: neun Kacheln, neun Bauern
    Aufbau();
    var zehn = Bauern(10);
    var feld3 = w.Bauplatz(BuildingType.Farm, dorf[0], 5);
    w.Set("hudMessage", null);
    if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Farm, feld3, zehn))
        verstoesse.Add($"{wer}: Testaufbau - das Feld bei ({feld3.X},{feld3.Y}) lässt sich nicht anlegen");
    else
    {
        var neun = zehn.Where(u => ImFeld(u, feld3)).ToList();
        if (neun.Count != 9 || Kacheln(neun) != 9)
            verstoesse.Add($"{wer}: neues Feld mit zehn Erbauern - {neun.Count} bearbeiten es, auf {(neun.Count > 0 ? Kacheln(neun) : 0)} Kacheln; erwartet neun auf neun");
        if (zehn.Count(u => u.Job != null) != 9)
            verstoesse.Add($"{wer}: neues Feld mit zehn Erbauern - {zehn.Count(u => u.Job != null)} haben einen Sammelauftrag, erwartet neun");
        if (!Meldung().Contains("voll"))
            verstoesse.Add($"{wer}: neues Feld mit zehn Erbauern - keine Meldung für den zehnten (Leiste: '{Meldung()}')");
    }

    // 4. Eine Mühle neben einem Feld wird fertig: ihre vier Erbauer ernten je eine eigene Kachel
    Aufbau();
    var vier = Bauern(4);
    var feld4 = w.Bauplatz(BuildingType.Farm, dorf[0], 5);
    w.Map.PlantCrop((int)feld4.X, (int)feld4.Y, 3);
    var muehlePlatz = w.Bauplatz(BuildingType.Mill, dorf[0], 5, nahAn: feld4 + new Vector2(1, 1), hoechstens: 3.5f);
    if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Mill, muehlePlatz, vier))
        verstoesse.Add($"{wer}: Testaufbau - die Mühle bei ({muehlePlatz.X},{muehlePlatz.Y}) lässt sich nicht setzen");
    else
    {
        var muehle = w.Map.Buildings.Last(b => b.Core.BuildingType == BuildingType.Mill);
        w.Call("FinishConstruction", muehle);
        var aufFeld = vier.Where(u => u.Job is { } j && w.Map.GetTile(j.Source.X, j.Source.Y) is { Farm: true }).ToList();
        if (aufFeld.Count == 0)
            Console.WriteLine($"  --  {wer}: nächste Nahrung der Mühle ist kein Feld (Beeren oder Tiere näher) - Fall übersprungen");
        else if (Kacheln(aufFeld) != aufFeld.Count)
            verstoesse.Add($"{wer}: Mühle fertig - {aufFeld.Count} Erbauer ernten auf nur {Kacheln(aufFeld)} Feldkacheln; erwartet je eine eigene");
    }

    }
    finally
    {
        TileMap.TestNoFog = false;
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: zwölf aufs Feld - neun auf neun Kacheln, drei ohne Auftrag mit Meldung; eigene Kachel bleibt; 60 s nie zwei auf einer Kachel; abgeerntet - freie Kachel desselben Felds; neues Feld mit zehn - neun Bauern; Mühle verteilt; Quellensuche überspringt Belegtes");
}

// Eines der Schafe auf der Karte: Dorfbewohner befehligt es zu ernten. Während
// er läuft und sammelt, ist das Schaf reserviert, die Wanderung lässt es in
// Ruhe. Läuft die Karte trotzdem weiter (andere Schafe), wird die Reservierung
// aufheben und das Schaf bleibt wo es steht, bis er fertig ist.
static void SchafReservierung(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, Schaf-Reservierung";
    // Ein Schaf auf der Karte finden
    int schafX = -1, schafY = -1;
    for (int tx = 0; tx < w.Map.Width && schafX < 0; tx++)
        for (int ty = 0; ty < w.Map.Height && schafX < 0; ty++)
            if (w.Map.GetTile(tx, ty)?.Food == FoodSource.Sheep)
                { schafX = tx; schafY = ty; }
    if (schafX < 0)
    {
        verstoesse.Add($"{wer}: kein Schaf auf der Karte gefunden");
        return;
    }
    var v = w.Dorfbewohner().First();
    int vor = w.Map.GetTile(schafX, schafY)!.ResourceAmount;
    // Sammelauftrag anlegen, als hätte der Dörfler das Schaf bereits erreicht
    var job = new AoE.Core.Economy.GatherJob(0, Resource.Food,
        new AoE.Core.Entities.Position(schafX, schafY));
    v.State = AoE.Core.Entities.UnitState.Gathering;
    v.Job = job;
    // 2 s laufen lassen: das Schaf muss reserviert sein und stehen bleiben
    // (andere frei laufende Schafe dürfen wandern, dieses nicht)
    w.LaufeBis(() => false, 2f);
    bool reserviert = w.Map.IsClaimed(schafX, schafY);
    bool schafAmPlatz = w.Map.GetTile(schafX, schafY)?.Food == FoodSource.Sheep;
    // Der Dörfler sammelt weiterhin an derselben Kachel
    if (!reserviert)
    {
        verstoesse.Add($"{wer}: Schaf nicht reserviert, während der Dörfler es erntet (Phase={v.Job?.Phase})");
        return;
    }
    if (!schafAmPlatz)
    {
        verstoesse.Add($"{wer}: reserviertes Schaf ist zwischenzeitlich gewandert");
        return;
    }
    Console.WriteLine($"  ok  {wer}: während der Ernte reserviert (vor={vor}, Schaf am Platz)");
}

// Die freierlaufenden Schafe wandern: im Zeitraum von 60 s muss mindestens
// eines die Kachel wechseln. Reservierte Schafe (ein Dörfler erntet sie gerade)
// bleiben an Ort und Stelle.
static void SchafWanderung(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, Schaf-Wanderung";
    // Schafe vor der Wanderung aufnehmen
    var schafe = new HashSet<(int x, int y)>();
    for (int x = 0; x < w.Map.Width; x++)
        for (int y = 0; y < w.Map.Height; y++)
            if (w.Map.GetTile(x, y)?.Food == FoodSource.Sheep)
                schafe.Add((x, y));
    if (schafe.Count == 0)
    {
        verstoesse.Add($"{wer}: keine Schafe auf der Karte");
        return;
    }
    int vor = schafe.Count;
    // 60 s laufen lassen (mit Reservierungssynchronisation, ohne aktive Ernter)
    w.LaufeBis(() => false, 60f);
    var nach = new HashSet<(int x, int y)>();
    for (int x = 0; x < w.Map.Width; x++)
        for (int y = 0; y < w.Map.Height; y++)
            if (w.Map.GetTile(x, y)?.Food == FoodSource.Sheep)
                nach.Add((x, y));
    // Mindestens eines muss gewandert sein — sonst war die Wanderung leer
    if (schafe.SetEquals(nach))
        verstoesse.Add($"{wer}: nach 60 s kein Schaf gewandert (alle {vor} an ihrem Startplatz)");
    else
        Console.WriteLine($"  ok  {wer}: {schafe.Count} → {nach.Count} Schafe auf der Karte, mindestens eines gewandert");
}

// F11: Ein Reh lässt sich lebend nicht ernten. Ein Sammelauftrag auf ein lebendes
// Reh (etwa aus einem alten Spielstand) verfällt - das Reh bleibt frei und flieht
// weiter. Erst das Aas wird wie previously reserviert und bleibt am Platz.
static void RehReservierung(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, Reh-Reservierung";
    int rehX = -1, rehY = -1;
    for (int tx = 0; tx < w.Map.Width && rehX < 0; tx++)
        for (int ty = 0; ty < w.Map.Height && rehX < 0; ty++)
            if (w.Map.GetTile(tx, ty)?.Food == FoodSource.Deer)
                { rehX = tx; rehY = ty; }
    if (rehX < 0)
    {
        verstoesse.Add($"{wer}: kein Reh auf der Karte gefunden");
        return;
    }
    var v = w.Dorfbewohner().First();
    v.Job = new AoE.Core.Economy.GatherJob(0, Resource.Food,
        new AoE.Core.Entities.Position(rehX, rehY));
    v.State = AoE.Core.Entities.UnitState.Gathering;
    w.LaufeBis(() => false, 2f);
    if (v.Job != null)
        verstoesse.Add($"{wer}: Sammelauftrag auf das lebende Reh wurde nicht verworfen (Phase={v.Job.Phase})");
    if (w.Map.IsClaimed(rehX, rehY))
        verstoesse.Add($"{wer}: lebendes Reh ist reserviert, obwohl es erst erlegt werden muss");
    // Erst Angriffe erlegen es - hier direkt über die Karte, der Jagdklick selbst
    // läuft in der Gruppe jagd. Das Reh ist in der Zwischenzeit weitergewandert:
    // der Sammelplatz ist seine jetzige Kachel. Danach ist das Aas erntbar und
    // bleibt reserviert liegen.
    rehX = -1;
    for (int tx = 0; tx < w.Map.Width && rehX < 0; tx++)
        for (int ty = 0; ty < w.Map.Height && rehX < 0; ty++)
            if (w.Map.GetTile(tx, ty)?.Food == FoodSource.Deer
                && w.Map.GetTile(tx, ty)!.Animal is not { Slaughtered: true })
                { rehX = tx; rehY = ty; }
    if (rehX < 0)
    {
        verstoesse.Add($"{wer}: nach dem verfallenen Auftrag ist kein Reh mehr auf der Karte");
        return;
    }
    if (!w.Map.DamageAnimal(rehX, rehY, 9999))
    {
        verstoesse.Add($"{wer}: DamageAnimal erlegt das Reh nicht");
        return;
    }
    int vor = w.Map.GetTile(rehX, rehY)!.ResourceAmount;
    v.Job = new AoE.Core.Economy.GatherJob(0, Resource.Food,
        new AoE.Core.Entities.Position(rehX, rehY));
    v.State = AoE.Core.Entities.UnitState.Gathering;
    w.LaufeBis(() => false, 2f);
    if (!w.Map.IsClaimed(rehX, rehY))
        verstoesse.Add($"{wer}: Aas nicht reserviert, während der Dörfler es sammelt (Phase={v.Job?.Phase})");
    if (w.Map.GetTile(rehX, rehY)?.Food != FoodSource.Deer)
        verstoesse.Add($"{wer}: reserviertes Aas ist gewandert");
    if (w.Map.GetTile(rehX, rehY)!.Animal is not { Slaughtered: true })
        verstoesse.Add($"{wer}: Aas nicht mehr als Fleisch markiert");
    if (vor <= 0)
        verstoesse.Add($"{wer}: erlegtes Reh trägt keine Nahrung");
    else if (!verstoesse.Any(s => s.StartsWith(wer)))
        Console.WriteLine($"  ok  {wer}: lebendes Reh verschont den Auftrag, Aas reserviert (vor={vor})");
}

// Wie SchafWanderung, aber für die Rehe.
static void RehWanderung(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, Reh-Wanderung";
    var rehe = new HashSet<(int x, int y)>();
    for (int x = 0; x < w.Map.Width; x++)
        for (int y = 0; y < w.Map.Height; y++)
            if (w.Map.GetTile(x, y)?.Food == FoodSource.Deer)
                rehe.Add((x, y));
    if (rehe.Count == 0)
    {
        verstoesse.Add($"{wer}: keine Rehe auf der Karte");
        return;
    }
    int vor = rehe.Count;
    w.LaufeBis(() => false, 60f);
    var nach = new HashSet<(int x, int y)>();
    for (int x = 0; x < w.Map.Width; x++)
        for (int y = 0; y < w.Map.Height; y++)
            if (w.Map.GetTile(x, y)?.Food == FoodSource.Deer)
                nach.Add((x, y));
    if (rehe.SetEquals(nach))
        verstoesse.Add($"{wer}: nach 60 s kein Reh gewandert (alle {vor} an ihrem Startplatz)");
    else
        Console.WriteLine($"  ok  {wer}: {rehe.Count} → {nach.Count} Rehe auf der Karte, mindestens eines gewandert");
}

// Herde (C7t): jedes freie Tier wandert in seinem eigenen Takt - in 60 s zieht
// mindestens die Hälfte der Schafe und der Rehe weiter, nicht immer dasselbe.
// Dabei bleibt jedes Tier dasselbe Objekt mit demselben Aussehen, und keines
// geht verloren oder verdoppelt sich.
static void HerdeZieht(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, Herde zieht";
    int vorher = verstoesse.Count;
    Dictionary<WildAnimal, (int x, int y, int look)> Bestand(FoodSource art)
    {
        var bestand = new Dictionary<WildAnimal, (int x, int y, int look)>();
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
            {
                var t = w.Map.GetTile(x, y)!;
                if (t.Food != art) continue;
                if (t.Animal == null)
                    verstoesse.Add($"{wer}: {art} auf ({x}, {y}) hat kein WildAnimal");
                else if (!bestand.TryAdd(t.Animal, (x, y, t.Animal.Look)))
                    verstoesse.Add($"{wer}: dasselbe Tier steht auf zwei Kacheln");
            }
        return bestand;
    }
    var schafe = Bestand(FoodSource.Sheep);
    var rehe = Bestand(FoodSource.Deer);
    var kaninchen = Bestand(FoodSource.Rabbit);
    var wildschweine = Bestand(FoodSource.Boar);
    w.LaufeBis(() => false, 60f);
    foreach (var (art, quelle, vor) in new[] { ("Schafe", FoodSource.Sheep, schafe), ("Rehe", FoodSource.Deer, rehe),
                                               ("Kaninchen", FoodSource.Rabbit, kaninchen), ("Wildschweine", FoodSource.Boar, wildschweine) })
    {
        if (vor.Count == 0)
        {
            verstoesse.Add($"{wer}: keine {art} auf der Karte");
            continue;
        }
        var nach = Bestand(quelle);
        if (nach.Count != vor.Count || nach.Keys.Any(k => !vor.ContainsKey(k)))
            verstoesse.Add($"{wer}: {art}: {vor.Count} vorher, {nach.Count} nachher - Tiere verloren oder neu entstanden");
        int gezogen = vor.Count(kv => nach.TryGetValue(kv.Key, out var n) && (n.x, n.y) != (kv.Value.x, kv.Value.y));
        if (gezogen * 2 < vor.Count)
            verstoesse.Add($"{wer}: {art}: nur {gezogen} von {vor.Count} in 60 s weitergezogen - nicht jedes Tier hat seinen Takt");
        if (vor.Any(kv => nach.TryGetValue(kv.Key, out var n) && n.look != kv.Value.look))
            verstoesse.Add($"{wer}: {art}: ein Tier hat beim Wandern sein Aussehen gewechselt");
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {gezogen} von {vor.Count} {art} weitergezogen, jedes bleibt dasselbe Tier");
    }
}

// Tierschritt (C7t): ein Schritt dauert TileMap.WILD_STEP_SECONDS. Direkt danach
// zeigt das Tier zurück auf die Nachbarkachel, von der es kam, und blickt in
// Schrittrichtung; nach der halben Schrittdauer ist es halb angekommen, und
// solange es läuft, beginnt es keinen neuen Schritt.
static void TierSchritt(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, Tierschritt";
    int vorher = verstoesse.Count;
    const float schritt = TileMap.WILD_STEP_SECONDS;
    (Tile Kachel, WildAnimal Tier)? Frisch()
    {
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
            {
                var t = w.Map.GetTile(x, y)!;
                if (t.Animal != null && t.Food.IsWild() && t.Animal.Glide > schritt - 0.02f)
                    return (t, t.Animal);
            }
        return null;
    }
    w.LaufeBis(() => Frisch() != null, 10f);
    var frisch = Frisch();
    if (frisch == null)
    {
        verstoesse.Add($"{wer}: in 10 s hat kein Tier einen Schritt begonnen");
        return;
    }
    var (kachel, tier) = frisch.Value;
    int vonX = tier.FromX, vonY = tier.FromY;
    int radius = Math.Max(MapSettings.Default.SheepWanderRadius, MapSettings.Default.DeerWanderRadius);
    if ((vonX, vonY) == (0, 0) || Math.Abs(vonX) > radius || Math.Abs(vonY) > radius)
        verstoesse.Add($"{wer}: das Tier auf ({kachel.X}, {kachel.Y}) kam angeblich von ({vonX}, {vonY}) - kein Nachbar im Wanderradius");
    var alt = w.Map.GetTile(kachel.X + vonX, kachel.Y + vonY);
    if (alt == null || alt.Animal == tier)
        verstoesse.Add($"{wer}: die alte Kachel ({kachel.X + vonX}, {kachel.Y + vonY}) fehlt oder trägt das Tier noch");
    if (vonX != 0 && tier.FacingLeft != (vonX > 0))
        verstoesse.Add($"{wer}: Schritt um ({-vonX}, {-vonY}), aber das Tier blickt nach {(tier.FacingLeft ? "links" : "rechts")}");

    w.LaufeBis(() => false, schritt / 2f);
    if (kachel.Animal != tier)
        verstoesse.Add($"{wer}: das Tier hat mitten im Schritt einen neuen begonnen");
    else if (Math.Abs(tier.Glide - schritt / 2f) > 0.05f)
        verstoesse.Add($"{wer}: nach der halben Schrittdauer läuft der Schritt noch {tier.Glide:0.00} s statt {schritt / 2f:0.00} s");
    w.LaufeBis(() => false, schritt / 2f + 0.05f);
    if (kachel.Animal == tier && tier.Glide > 0f)
        verstoesse.Add($"{wer}: nach {schritt:0.0} s ist der Schritt nicht zu Ende (noch {tier.Glide:0.00} s)");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Schritt um ({-vonX}, {-vonY}) in {schritt:0.0} s, das Tier blickt in Laufrichtung");
}

// Gehen (C7v, H2): ein Dorfbewohner, der zwölf Kacheln weit geschickt wird, fährt an
// statt mit vollem Tempo loszuspringen, tritt nie auf eine Kachel, die er nicht
// betreten darf, kommt an und geht dabei nicht weiter als der Weg der Wegsuche -
// über freies Land gerade statt im Zickzack der Kachelmitten. Die Laufbilder folgen
// der Strecke: acht Gehphasen je Doppelschritt (C4m), jede ein Viertel einer Schrittlänge.
static void Gehen(List<string> verstoesse)
{
    const string wer = "Gehen";
    int vorher = verstoesse.Count;

    // Laufbilder nach Strecke
    var w = new Welt();
    int Phase(float gelaufen) => (int)w.Call("VillagerWalkPhase", gelaufen);
    float schritt = Gait.VILLAGER_STRIDE;
    var folge = new List<int>();
    for (float s = 0f; s < 4f * schritt; s += schritt / 40f)
    {
        int p = Phase(s);
        if (folge.Count == 0 || folge[^1] != p) folge.Add(p);
    }
    var sollFolge = Enumerable.Range(0, 8).Concat(Enumerable.Range(0, 8)).Append(0).ToList();
    if (!folge.SequenceEqual(sollFolge))
        verstoesse.Add($"{wer}: Laufbilder über zwei Doppelschritte {string.Join(",", folge)} statt {string.Join(",", sollFolge)}");
    // Die Füße rutschen nicht: die Schrittlänge ist die der Gehphasen aus tools/bilder/gang.py
    if (MathF.Abs(schritt - 5.06f) > 0.01f)
        verstoesse.Add($"{wer}: Schrittlänge {schritt} Welteinheiten statt 5,06 wie in den Gehphasen");

    // Ein Gang über zwölf Kacheln
    var v = w.Dorfbewohner().First();
    var ziel = w.FreieKachel(v, 12);
    var start = v.Position;
    var weg = w.Map.FindPath(start, w.Map.GridToWorld(ziel));
    float wegLaenge = 0f;
    var vorigerPunkt = start;
    foreach (var punkt in weg)
    {
        wegLaenge += Vector2.Distance(vorigerPunkt, punkt);
        vorigerPunkt = punkt;
    }
    w.Waehle(new List<Unit> { v });
    w.Linksklick(w.Map.GridToWorld(ziel));
    float voll = v.MovementSpeed * 40f / 60f;   // volle Strecke je Bild
    float erstes = -1f, gelaufen = 0f;
    var zuletzt = v.Position;
    string fehltritt = null;
    float dauer = w.LaufeBis(() =>
    {
        float d = Vector2.Distance(zuletzt, v.Position);
        if (erstes < 0f && d > 0f) erstes = d;
        gelaufen += d;
        zuletzt = v.Position;
        var c = w.Map.WorldToGrid(v.Position);
        if (fehltritt == null && !w.Map.IsWalkable((int)c.X, (int)c.Y))
            fehltritt = $"({(int)c.X},{(int)c.Y}) {w.Map.GetTile((int)c.X, (int)c.Y)?.Type}";
        return v.State == UnitState.Idle;
    }, 60);
    if (v.State != UnitState.Idle)
        verstoesse.Add($"{wer}: nach {dauer:0} s noch nicht angekommen");
    if (fehltritt != null)
        verstoesse.Add($"{wer}: tritt unterwegs auf die Kachel {fehltritt}");
    if (erstes < 0f || erstes > 0.4f * voll)
        verstoesse.Add($"{wer}: im ersten Bild {erstes:0.00} Welteinheiten, volles Tempo wären {voll:0.00} - er fährt nicht an");
    if (weg.Count > 0 && gelaufen > wegLaenge + 2f)
        verstoesse.Add($"{wer}: {gelaufen:0} Welteinheiten gegangen, der Weg der Wegsuche ist nur {wegLaenge:0} lang");
    if (Vector2.Distance(v.Position, w.Map.GridToWorld(ziel)) > 16f)
        verstoesse.Add($"{wer}: steht {Vector2.Distance(v.Position, w.Map.GridToWorld(ziel)):0} Welteinheiten neben dem Ziel");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Laufbilder nach Strecke, fährt an, {gelaufen:0} statt {wegLaenge:0} Welteinheiten, nur begehbare Kacheln, {dauer:0.0} s");
}

// Gang (H1): die Rechnungen fürs Gehen (Gait) und die gerade Strecke über freies Land
// (TileMap.IsSegmentWalkable), jede gegen ihren Vertrag.
static void Gang(List<string> verstoesse)
{
    const string wer = "Gang";
    int vorher = verstoesse.Count;
    void Soll(bool ok, string was)
    {
        if (!ok) verstoesse.Add($"{wer}: {was}");
    }

    // WalkFrame: Viertel eines Doppelschritts, walked = 0 mitten im Bild 0
    foreach (var (s, bild) in new[] { (0f, 0), (2.4f, 0), (2.6f, 1), (7.4f, 1), (7.6f, 2), (12.4f, 2), (12.6f, 3),
                                      (17.4f, 3), (17.6f, 0), (20f, 0), (-2.4f, 0), (-2.6f, 3), (1000f, 0), (1005f, 1), (1010f, 2) })
        Soll(Gait.WalkFrame(s, 10f) == bild, $"WalkFrame({s}, 10) = {Gait.WalkFrame(s, 10f)} statt {bild}");
    for (float s = -50f; s < 50f; s += 0.37f)
    {
        int b = Gait.WalkFrame(s, 10f);
        if (b < 0 || b > 3) { Soll(false, $"WalkFrame({s:0.00}, 10) = {b} liegt nicht zwischen 0 und 3"); break; }
    }
    // Acht Gehphasen (C4m): jedes Bild ein Achtel des Doppelschritts, walked = 0 mitten in Bild 0
    foreach (var (s, bild) in new[] { (0f, 0), (1.2f, 0), (1.3f, 1), (3.7f, 1), (3.8f, 2), (18.7f, 7), (18.8f, 0),
                                      (-1.2f, 0), (-1.3f, 7), (1001f, 0), (1003.7f, 1), (1010f, 4) })
        Soll(Gait.WalkFrame(s, 10f, 8) == bild, $"WalkFrame({s}, 10, 8) = {Gait.WalkFrame(s, 10f, 8)} statt {bild}");
    for (float s = -50f; s < 50f; s += 0.37f)
    {
        int b = Gait.WalkFrame(s, 10f, 8);
        if (b < 0 || b > 7) { Soll(false, $"WalkFrame({s:0.00}, 10, 8) = {b} liegt nicht zwischen 0 und 7"); break; }
    }
    Soll(Gait.WALK_FRAMES == 8, $"WALK_FRAMES = {Gait.WALK_FRAMES} statt 8");

    // Bob: sin²(π walked / stride)
    for (float s = -20f; s < 40f; s += 0.53f)
    {
        float soll = MathF.Pow(MathF.Sin(MathF.PI * s / 10f), 2f);
        if (MathF.Abs(Gait.Bob(s, 10f) - soll) > 0.0005f) { Soll(false, $"Bob({s:0.00}, 10) = {Gait.Bob(s, 10f):0.000} statt {soll:0.000}"); break; }
    }

    // Approach: exponentiell, nie über das Ziel
    float a = Gait.Approach(0f, 1f, Gait.ACCELERATION_TIME);
    Soll(MathF.Abs(a - (1f - MathF.Exp(-1f))) < 0.001f, $"Approach(0, 1, ACCELERATION_TIME) = {a:0.000} statt {1f - MathF.Exp(-1f):0.000}");
    Soll(Gait.Approach(0.9f, 1f, 100f) <= 1f, "Approach schießt über das Ziel hinaus");
    float ab = Gait.Approach(0.5f, 0.2f, 0.1f);
    Soll(ab < 0.5f && ab >= 0.2f, $"Approach(0.5, 0.2, 0.1) = {ab:0.000} - bremst nicht richtig");
    Soll(Gait.Approach(0.3f, 1f, 0f) == 0.3f && Gait.Approach(0.3f, 1f, -1f) == 0.3f, "Approach ändert das Tempo ohne verstrichene Zeit");

    // ArrivalSpeed
    foreach (var (rest, soll) in new[] { (20f, 1f), (10f, 1f), (5f, 0.7f), (0f, 0.4f), (-3f, 0.4f) })
        Soll(MathF.Abs(Gait.ArrivalSpeed(rest) - soll) < 0.001f, $"ArrivalSpeed({rest}) = {Gait.ArrivalSpeed(rest):0.000} statt {soll}");

    // Lean
    foreach (var (tempo, soll) in new[] { (0f, 0f), (1f, Gait.LEAN), (2f, Gait.LEAN), (-1f, 0f), (0.5f, Gait.LEAN / 2f) })
        Soll(MathF.Abs(Gait.Lean(tempo) - soll) < 0.0001f, $"Lean({tempo}) = {Gait.Lean(tempo):0.0000} statt {soll:0.0000}");

    // Ease und EaseSpeed
    foreach (var (p, e, v) in new[] { (0f, 0f, 0f), (1f, 1f, 0f), (0.5f, 0.5f, 1f), (0.25f, 0.15625f, 0.75f), (-1f, 0f, 0f), (2f, 1f, 0f) })
    {
        Soll(MathF.Abs(Gait.Ease(p) - e) < 0.0001f, $"Ease({p}) = {Gait.Ease(p):0.0000} statt {e}");
        Soll(MathF.Abs(Gait.EaseSpeed(p) - v) < 0.0001f, $"EaseSpeed({p}) = {Gait.EaseSpeed(p):0.0000} statt {v}");
    }
    float vorige = -1f;
    for (float p = 0f; p <= 1f; p += 0.01f)
    {
        float e = Gait.Ease(p);
        if (e < vorige) { Soll(false, $"Ease fällt bei {p:0.00}"); break; }
        vorige = e;
    }

    // IsSegmentWalkable auf echten Karten
    for (int karte = 1; karte <= 3; karte++)
    {
        var w = new Welt();
        var m = w.Map;
        Vector2 Mitte(int x, int y) => m.GridToWorld(new Vector2(x, y));
        bool Frei(int x, int y) => m.IsWalkable(x, y);
        // eine Reihe aus sieben freien Kacheln, auch darüber und darunter frei
        bool gerade = false, ueberWasser = false, quer = false;
        for (int y = 2; y < m.Height - 2 && !gerade; y++)
            for (int x = 1; x < m.Width - 8 && !gerade; x++)
                if (Enumerable.Range(x, 7).All(i => Frei(i, y) && Frei(i, y - 1) && Frei(i, y + 1)))
                {
                    gerade = true;
                    Soll(m.IsSegmentWalkable(Mitte(x, y), Mitte(x + 6, y), 6f),
                         $"Karte {karte}: die freie Reihe ({x},{y}) bis ({x + 6},{y}) gilt nicht als begehbar");
                    Soll(m.IsSegmentWalkable(Mitte(x, y), Mitte(x, y), 6f), $"Karte {karte}: ein Punkt auf freier Kachel gilt nicht als begehbar");
                }
        // zwei freie Kacheln mit einer gesperrten dazwischen
        for (int y = 1; y < m.Height - 1 && !ueberWasser; y++)
            for (int x = 1; x < m.Width - 3 && !ueberWasser; x++)
                if (Frei(x, y) && !Frei(x + 1, y) && Frei(x + 2, y))
                {
                    ueberWasser = true;
                    Soll(!m.IsSegmentWalkable(Mitte(x, y), Mitte(x + 2, y), 0f),
                         $"Karte {karte}: die Strecke ({x},{y}) bis ({x + 2},{y}) über die gesperrte Kachel ({x + 1},{y}) gilt als begehbar");
                    Soll(!m.IsSegmentWalkable(Mitte(x, y), Mitte(x + 1, y), 0f),
                         $"Karte {karte}: eine Strecke, die auf der gesperrten Kachel ({x + 1},{y}) endet, gilt als begehbar");
                }
        // eine freie Reihe direkt über einer gesperrten Kachel: mit Abstand nicht, ohne schon
        for (int y = 1; y < m.Height - 2 && !quer; y++)
            for (int x = 1; x < m.Width - 4 && !quer; x++)
                if (Enumerable.Range(x, 3).All(i => Frei(i, y) && Frei(i, y - 1)) && !Frei(x + 1, y + 1))
                {
                    quer = true;
                    Soll(m.IsSegmentWalkable(Mitte(x, y), Mitte(x + 2, y), 0f),
                         $"Karte {karte}: die freie Reihe ({x},{y}) bis ({x + 2},{y}) gilt ohne Abstand nicht als begehbar");
                    Soll(!m.IsSegmentWalkable(Mitte(x, y), Mitte(x + 2, y), 20f),
                         $"Karte {karte}: mit 20 Welteinheiten Abstand streift die Reihe ({x},{y}) die gesperrte Kachel ({x + 1},{y + 1}) - gilt aber als begehbar");
                }
        Soll(gerade && ueberWasser && quer, $"Karte {karte}: keine passende Stelle gefunden (gerade {gerade}, gesperrt {ueberWasser}, Abstand {quer})");
        Soll(!m.IsSegmentWalkable(new Vector2(-5f, 40f), new Vector2(40f, 40f), 0f), "eine Strecke, die links außerhalb der Karte beginnt, gilt als begehbar");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Laufbilder, Wippen, Anfahren, Abbremsen, Vorlage und weicher Tierschritt nach Vertrag; gerade Strecken auf drei Karten");
}

// Blick (J1, J2): die Figuren zeigen sich nur von der Seite. Sie blicken zur Seite,
// in die sie gehen - fast senkrecht zur Seite ihres Ziels -, und bei der Arbeit zu
// dem, woran sie arbeiten. Dafür stellen sich Dorfbewohner neben Quelle und Baustelle
// bevorzugt seitlich statt darüber oder darunter, und Schafe und Wild machen kaum
// rein senkrechte Schritte. Entstanden am 2026-10-05: der Nutzer sah Figuren, die nicht
// in Laufrichtung blickten; eine Messung fand Dorfbewohner, die genau über ihrem Baum
// standen und mit der Axt zur Seite ins Leere schlugen.
static void Blick(List<string> verstoesse)
{
    const string wer = "Blick";
    int vorher = verstoesse.Count;
    void Soll(bool ok, string was)
    {
        if (!ok) verstoesse.Add($"{wer}: {was}");
    }

    // Die Regel selbst
    Soll(Gait.FacingLeft(new Vector2(-1f, 0.2f), Vector2.Zero, false), "nach links gehend blickt sie nicht nach links");
    Soll(!Gait.FacingLeft(new Vector2(1f, -0.5f), new Vector2(-50f, 0f), true), "nach rechts gehend blickt sie zum Ziel statt in Laufrichtung");
    Soll(Gait.FacingLeft(new Vector2(0.1f, 1f), new Vector2(-40f, 200f), false), "fast senkrecht gehend blickt sie nicht zur Seite ihres Ziels (links)");
    Soll(!Gait.FacingLeft(new Vector2(-0.1f, -1f), new Vector2(40f, -200f), true), "fast senkrecht gehend blickt sie nicht zur Seite ihres Ziels (rechts)");
    Soll(Gait.FacingLeft(new Vector2(0f, 1f), new Vector2(5f, 100f), true) && !Gait.FacingLeft(new Vector2(0f, 1f), new Vector2(5f, 100f), false),
         "liegt das Ziel genau darunter, ändert sich die Blickrichtung");
    Soll(Gait.FacingLeft(Vector2.Zero, new Vector2(-20f, 0f), false), "im Stand blickt sie nicht zu ihrer Arbeit links");
    Soll(Gait.FacingLeft(Vector2.Zero, Vector2.Zero, true) && !Gait.FacingLeft(Vector2.Zero, Vector2.Zero, false),
         "ohne Bewegung und Ziel ändert sich die Blickrichtung");

    bool Links(Welt w, Unit u)
    {
        var m = ((System.Collections.IDictionary)w.Get("_unitMotion"))[u]!;
        return (bool)m.GetType().GetField("FacingLeft")!.GetValue(m)!;
    }

    // Gehen in alle Richtungen
    {
        var w = new Welt();
        var v = w.Dorfbewohner().First();
        w.Waehle(new List<Unit> { v });
        int seitlich = 0, seitlichFalsch = 0, senkrecht = 0, senkrechtRichtig = 0;
        var rng = new Random(11);
        for (int lauf = 0; lauf < 16; lauf++)
        {
            var hier = w.Map.WorldToGrid(v.Position);
            float winkel = lauf * MathF.Tau / 16f + (float)rng.NextDouble() * 0.3f;
            var wunsch = hier + new Vector2(MathF.Cos(winkel), MathF.Sin(winkel)) * (5 + rng.Next(6));
            var ziel = Enumerable.Range(0, w.Map.Width).SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
                .Where(c => w.Map.IsWalkable((int)c.X, (int)c.Y) && w.Map.GetTile((int)c.X, (int)c.Y).ResourceType == null)
                .OrderBy(c => Vector2.Distance(c, wunsch)).First();
            var endpunkt = w.Map.GridToWorld(ziel);
            w.Linksklick(endpunkt);
            var zuletzt = v.Position;
            w.LaufeBis(() =>
            {
                w.Call("UpdateUnitMotion", 1f / 60f);
                var d = v.Position - zuletzt;
                zuletzt = v.Position;
                if (d.Length() < 0.01f) return v.State == UnitState.Idle;
                bool links = Links(w, v);
                if (MathF.Abs(d.X) > 0.3f * d.Length())
                {
                    seitlich++;
                    if ((d.X < 0) != links) seitlichFalsch++;
                }
                else if (MathF.Abs(endpunkt.X - v.Position.X) > 8f)
                {
                    senkrecht++;
                    if ((endpunkt.X < v.Position.X) == links) senkrechtRichtig++;
                }
                return v.State == UnitState.Idle;
            }, 60);
        }
        Soll(seitlich > 100 && seitlichFalsch == 0, $"seitwärts gehend {seitlichFalsch} von {seitlich} Bildern mit falscher Blickrichtung");
        Soll(senkrecht == 0 || senkrechtRichtig >= 0.95f * senkrecht,
             $"fast senkrecht gehend blickt er nur in {senkrechtRichtig} von {senkrecht} Bildern zur Seite seines Ziels");
        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: Gehen - seitwärts {seitlich} Bilder richtig, fast senkrecht {senkrechtRichtig} von {senkrecht} zur Seite des Ziels");
    }

    // Arbeit an Holz, Stein und Gold: seitlich neben der Quelle, Blick zu ihr
    int arbeiten = 0, darueber = 0;
    for (int karte = 1; karte <= 3; karte++)
    {
        foreach (var res in new[] { Resource.Wood, Resource.Stone, Resource.Gold })
        {
            var w = new Welt();
            var v = w.Dorfbewohner().First();
            var start = w.Map.WorldToGrid(v.Position);
            var quellen = Enumerable.Range(0, w.Map.Width).SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => (x, y)))
                .Where(p => w.Map.GetTile(p.x, p.y) is { } t && t.ResourceType == res && t.ResourceAmount > 0)
                .OrderBy(p => Vector2.Distance(new Vector2(p.x, p.y), start)).ToList();
            if (quellen.Count == 0) continue;
            var q = quellen[0];
            // Direkt als Auftrag: ein Klick sammelt nur an schon erkundeten Kacheln
            v.Job = new GatherJob(0, res, new CorePosition(q.x, q.y));
            w.Call("FollowJob", v);
            w.LaufeBis(() => { w.Call("UpdateUnitMotion", 1f / 60f); return v.Job?.Phase == AoE.Core.Economy.GatherPhase.Gathering; }, 60);
            if (v.Job?.Phase != AoE.Core.Economy.GatherPhase.Gathering) continue;
            for (int i = 0; i < 30; i++) w.Call("UpdateUnitMotion", 1f / 60f);
            var quelle = v.Job.Source;
            bool seiteFrei = w.Map.IsWalkable(quelle.X - 1, quelle.Y) || w.Map.IsWalkable(quelle.X + 1, quelle.Y)
                             || Enumerable.Range(-1, 3).Any(dy => w.Map.IsWalkable(quelle.X - 1, quelle.Y + dy) || w.Map.IsWalkable(quelle.X + 1, quelle.Y + dy));
            arbeiten++;
            // Seitliche Position: maßgeblich ist der waagrechte Weltpixelabstand zur
            // Kachelmitte der Quelle, nicht die Kachel, die WorldToGrid meldet.
            if (MathF.Abs(v.Position.X - (quelle.X * 32 + 16)) < 8f)
            {
                darueber++;
                Soll(!seiteFrei, $"{res}: steht genau über/unter der Quelle ({quelle.X},{quelle.Y}), obwohl daneben Platz ist");
            }
            else
            {
                float qx = quelle.X * 32 + 16;
                Soll((qx < v.Position.X) == Links(w, v), $"{res}: arbeitet an ({quelle.X},{quelle.Y}) und blickt von ihr weg");
            }
        }
    }
    Soll(arbeiten >= 6, $"nur {arbeiten} Sammelaufträge kamen zustande");

    // Am Bau: Blick zur Baustelle
    {
        var w = new Welt();
        var v = w.Dorfbewohner().First();
        var platz = w.Bauplatz(BuildingType.House, v, 6);
        w.Waehle(new List<Unit> { v });
        w.Call("PlaceBuilding", BuildingType.House, platz);
        w.LaufeBis(() => { w.Call("UpdateUnitMotion", 1f / 60f); return v.State == UnitState.Building; }, 60);
        for (int i = 0; i < 30; i++) w.Call("UpdateUnitMotion", 1f / 60f);
        if (v.State == UnitState.Building && v.BuildSite is { } site)
        {
            float mitte = (site.X + site.Width / 2f) * 32f;
            if (MathF.Abs(mitte - v.Position.X) > 8f)
                Soll((mitte < v.Position.X) == Links(w, v), "baut und blickt von der Baustelle weg");
            Soll(WorldToGridX(w, v) < site.X || WorldToGridX(w, v) >= site.X + site.Width,
                 "steht über oder unter der Baustelle, obwohl ihre Seiten frei sind");
        }
        else
            Soll(false, "der Bauauftrag kam nicht zustande");
    }

    // Schafe und Wild: kaum rein senkrechte Schritte, Blick in Schrittrichtung
    {
        var w = new Welt();
        int schritte = 0, senkrecht = 0, falsch = 0;
        var lage = new Dictionary<WildAnimal, (int x, int y)>();
        w.LaufeBis(() =>
        {
            for (int x = 0; x < w.Map.Width; x++)
                for (int y = 0; y < w.Map.Height; y++)
                {
                    var tile = w.Map.GetTile(x, y);
                    var tier = tile?.Animal;
                    if (tier == null || tier.Slaughtered) continue;
                    if (lage.TryGetValue(tier, out var alt) && alt != (x, y))
                    {
                        schritte++;
                        int dx = x - alt.x;
                        if (dx == 0) senkrecht++;
                        else if ((dx < 0) != tier.FacingLeft) falsch++;
                    }
                    lage[tier] = (x, y);
                }
            return false;
        }, 90);
        Soll(schritte >= 30, $"in 90 s nur {schritte} Tierschritte");
        Soll(falsch == 0, $"{falsch} von {schritte} Tierschritten mit falscher Blickrichtung");
        Soll(senkrecht <= 0.1f * schritte, $"{senkrecht} von {schritte} Tierschritten rein senkrecht - dabei zeigt das Tier die Seite");
        if (falsch == 0)
            Console.WriteLine($"  ok  {wer}: Tiere - {schritte} Schritte, {senkrecht} rein senkrecht, alle in Blickrichtung");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Arbeit ({arbeiten} Aufträge, {darueber} genau über/unter der Quelle, wo seitlich kein Platz war), Bau - Blick zur Arbeit");
}

static int WorldToGridX(Welt w, Unit u) => (int)w.Map.WorldToGrid(u.Position).X;

// Dunkel (K): ein Klick ins Schwarze wirkt immer, egal was darunter liegt - sonst
// verriete er, dass dort Wasser, Wald oder ein fremdes Gebäude ist. Der Weg wird nur mit
// dem geplant, was der Spieler weiß (TileMap.FindPathKnown): nie gesehene Kacheln gelten
// als begehbar, der Weg ist so lang wie auf dieser Karte nötig, kein Bogen um Unbekanntes.
// Stößt die Einheit unterwegs auf ein Hindernis, plant sie neu - betreten wird es nie,
// und sie hält so nah am Ziel, wie es wirklich geht. Entstanden am 2026-10-05: der
// Nutzer klickte ins Schwarze, und manchmal geschah nichts.
static void Dunkel(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Dunkel";
    int vorher = verstoesse.Count;
    void Soll(bool ok, string was)
    {
        if (!ok) verstoesse.Add($"{wer}: {was}");
    }

    var w = new Welt();
    var m = w.Map;
    bool Bekannt(int x, int y) => !m.IsTileExplored(x, y, 0) || m.IsWalkable(x, y);
    var richtungen = new[] { (0, -1), (1, 0), (0, 1), (-1, 0) };
    Dictionary<(int, int), int> Abstaende((int x, int y) von, Func<int, int, bool> frei)
    {
        var d = new Dictionary<(int, int), int> { [von] = 0 };
        var q = new Queue<(int x, int y)>();
        q.Enqueue(von);
        while (q.Count > 0)
        {
            var c = q.Dequeue();
            foreach (var (dx, dy) in richtungen)
            {
                var n = (c.x + dx, c.y + dy);
                if (n.Item1 < 0 || n.Item2 < 0 || n.Item1 >= m.Width || n.Item2 >= m.Height) continue;
                if (d.ContainsKey(n) || !frei(n.Item1, n.Item2)) continue;
                d[n] = d[c] + 1;
                q.Enqueue(n);
            }
        }
        return d;
    }
    float Naechster(Dictionary<(int, int), int> erreichbar, (int x, int y) ziel)
        => erreichbar.Keys.Min(k => MathF.Sqrt((k.Item1 - ziel.x) * (k.Item1 - ziel.x) + (k.Item2 - ziel.y) * (k.Item2 - ziel.y)));
    (int x, int y) Kachel(Vector2 welt) => ((int)m.WorldToGrid(welt).X, (int)m.WorldToGrid(welt).Y);

    var v = w.Dorfbewohner().First();
    var s = Kachel(v.Position);
    var alle = Enumerable.Range(0, m.Width).SelectMany(x => Enumerable.Range(0, m.Height).Select(y => (x, y))).ToList();
    float Weite((int x, int y) k) => MathF.Sqrt((k.x - s.x) * (k.x - s.x) + (k.y - s.y) * (k.y - s.y));
    (int x, int y) verborgen = alle.Where(k => !m.IsTileExplored(k.x, k.y, 0) && !m.IsWalkable(k.x, k.y) && Weite(k) >= 8 && Weite(k) <= 60)
                        .OrderBy(Weite).FirstOrDefault((-1, -1));
    (int x, int y) gesehen = alle.Where(k => m.IsTileExplored(k.x, k.y, 0) && !m.IsWalkable(k.x, k.y) && Weite(k) >= 2)
                      .OrderBy(Weite).FirstOrDefault((-1, -1));
    Soll(verborgen.x >= 0, "keine verborgene gesperrte Kachel in 8 bis 60 Kacheln gefunden");
    Soll(gesehen.x >= 0, "keine gesehene gesperrte Kachel gefunden");
    if (verborgen.x < 0 || gesehen.x < 0) return;

    // Planung ins Schwarze: geradewegs, so kurz wie auf der Karte des Spielers
    var bekanntAb = Abstaende(s, Bekannt);
    var ziel = m.GridToWorld(new Vector2(verborgen.x, verborgen.y));
    var weg = m.FindPathKnown(0, v.Position, ziel);
    Soll(weg.Count > 0 && weg[^1] == ziel, $"ins Schwarze auf ({verborgen.x},{verborgen.y}) {m.GetTile(verborgen.x, verborgen.y).Type}: kein Weg bis genau zum Klick");
    Soll(weg.All(p => Bekannt(Kachel(p).x, Kachel(p).y)), "der Weg führt über eine Kachel, die der Spieler als gesperrt kennt");
    Soll(bekanntAb.TryGetValue(verborgen, out int soll) && weg.Count == soll,
         $"der Weg ins Schwarze hat {weg.Count} Schritte, auf der Karte des Spielers sind es {(bekanntAb.TryGetValue(verborgen, out var b) ? b : -1)} - er nutzt Wissen, das der Spieler nicht hat");

    // Planung zu einer gesehenen Sperre: so nah wie auf der Karte des Spielers möglich
    var zuGesehen = m.FindPathKnown(0, v.Position, m.GridToWorld(new Vector2(gesehen.x, gesehen.y)));
    float bestes = Naechster(bekanntAb, gesehen);
    (int x, int y) ende = zuGesehen.Count > 0 ? Kachel(zuGesehen[^1]) : s;
    float erreicht = MathF.Sqrt((ende.x - gesehen.x) * (ende.x - gesehen.x) + (ende.y - gesehen.y) * (ende.y - gesehen.y));
    Soll(MathF.Abs(erreicht - bestes) < 0.01f,
         $"zur gesehenen Sperre ({gesehen.x},{gesehen.y}) endet der Weg {erreicht:0.0} Kacheln entfernt, möglich wären {bestes:0.0}");

    // Verhalten: Klick ins Schwarze auf die verborgene Sperre
    var echtAb = Abstaende(s, (x, y) => m.IsWalkable(x, y));
    float moeglich = Naechster(echtAb, verborgen);
    w.Waehle(new List<Unit> { v });
    w.Linksklick(ziel);
    var start = v.Position;
    w.LaufeBis(() => false, 1f);
    Soll(Vector2.Distance(start, v.Position) >= 10f,
         $"nach dem Klick ins Schwarze auf ({verborgen.x},{verborgen.y}) {m.GetTile(verborgen.x, verborgen.y).Type} hat er sich in 1 s nur {Vector2.Distance(start, v.Position):0.0} Welteinheiten bewegt");
    string fehltritt = null;
    w.LaufeBis(() =>
    {
        var c = Kachel(v.Position);
        if (fehltritt == null && !m.IsWalkable(c.x, c.y))
            fehltritt = $"({c.x},{c.y}) {m.GetTile(c.x, c.y)?.Type}";
        return v.State == UnitState.Idle;
    }, 120);
    Soll(v.State == UnitState.Idle, "nach 120 s noch unterwegs");
    Soll(fehltritt == null, $"betritt unterwegs die gesperrte Kachel {fehltritt}");
    var halt = Kachel(v.Position);
    float abstand = MathF.Sqrt((halt.x - verborgen.x) * (halt.x - verborgen.x) + (halt.y - verborgen.y) * (halt.y - verborgen.y));
    Soll(abstand <= moeglich + 1.5f, $"hält {abstand:0.0} Kacheln vom Ziel, möglich wären {moeglich:0.0}");

    // Verhalten: Klick auf das verborgene Stadtzentrum des Gegners
    var w2 = new Welt();
    var v2 = w2.Dorfbewohner().First();
    var feind = w2.Map.Buildings.First(g => g.OwnerId != 0);
    Soll(!w2.Map.IsTileExplored(feind.X, feind.Y, 0), "das gegnerische Stadtzentrum ist schon erkundet - der Ablauf prüft dann nichts");
    w2.Waehle(new List<Unit> { v2 });
    var start2 = v2.Position;
    w2.Linksklick(w2.Map.GridToWorld(new Vector2(feind.X + 1, feind.Y + 1)));
    w2.LaufeBis(() => false, 1f);
    Soll(Vector2.Distance(start2, v2.Position) >= 10f,
         $"nach dem Klick auf das verborgene gegnerische Stadtzentrum hat er sich in 1 s nur {Vector2.Distance(start2, v2.Position):0.0} Welteinheiten bewegt");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: ins Schwarze auf {m.GetTile(verborgen.x, verborgen.y).Type} geplant wie mit dem Wissen des Spielers ({weg.Count} Schritte), gelaufen ohne Fehltritt, hält {abstand:0.0} Kacheln vom Ziel (möglich {moeglich:0.0}); verborgenes Stadtzentrum: läuft los");
}

// Fahne und Windrad (C6a): das Fahnentuch steht am Mast fest und schlägt zum freien
// Ende hin aus, höchstens eine Ausschlagbreite, und es bewegt sich mit der Zeit;
// das Windrad dreht sich gleichmäßig mit MILL_SAIL_SPEED.
static void FahneUndWindrad(List<string> verstoesse)
{
    const string wer = "Fahne und Windrad";
    int vorher = verstoesse.Count;
    var w = new Welt();
    float Welle(float frei, float zeit) => (float)w.Call("FlagWave", frei, zeit);
    float Winkel(float zeit) => (float)w.Call("MillSailAngle", zeit);
    float amMast = 0f, amEnde = 0f, mitte = 0f;
    for (float t = 0f; t < 3f; t += 0.02f)
    {
        amMast = Math.Max(amMast, Math.Abs(Welle(0f, t)));
        amEnde = Math.Max(amEnde, Math.Abs(Welle(1f, t)));
        mitte = Math.Max(mitte, Math.Abs(Welle(0.5f, t)));
    }
    if (amMast > 0.001f)
        verstoesse.Add($"{wer}: das Tuch bewegt sich am Mast ({amMast:0.000})");
    if (amEnde < 0.95f || amEnde > 1.001f)
        verstoesse.Add($"{wer}: das freie Ende schlägt bis {amEnde:0.00} aus statt bis 1");
    if (!(mitte > amMast && mitte < amEnde))
        verstoesse.Add($"{wer}: zur Tuchmitte hin wächst der Ausschlag nicht ({amMast:0.00} < {mitte:0.00} < {amEnde:0.00})");
    if (Math.Abs(Welle(1f, 0f) - Welle(1f, 0.1f)) < 0.05f)
        verstoesse.Add($"{wer}: die Fahne steht still ({Welle(1f, 0f):0.00} -> {Welle(1f, 0.1f):0.00} in 0,1 s)");
    float speed = (float)typeof(RTSGameplayScreen).GetField("MILL_SAIL_SPEED", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
    float a0 = Winkel(1f), a1 = Winkel(2f);
    float schritt = (a1 - a0 + MathHelper.TwoPi) % MathHelper.TwoPi;
    if (speed <= 0f || Math.Abs(schritt - speed % MathHelper.TwoPi) > 0.001f)
        verstoesse.Add($"{wer}: das Windrad dreht sich in 1 s um {schritt:0.000} statt {speed:0.000}");
    for (float t = 0f; t < 60f; t += 0.7f)
        if (Winkel(t) < 0f || Winkel(t) >= MathHelper.TwoPi)
        {
            verstoesse.Add($"{wer}: Drehwinkel {Winkel(t):0.00} außerhalb 0 bis 2π");
            break;
        }
    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Tuch am Mast fest, am Ende bis {amEnde:0.00} Ausschlag, Windrad {speed:0.0} rad/s");
}

// Schlachten (C7s): sobald ein Dorfbewohner an einem Schaf bzw. Reh sammelt, ist
// es geschlachtet - es bleibt liegen, auch wenn er abgezogen wird, und wandert
// nie mehr weiter. Ein Tier, an dem noch niemand sammelt, ist nicht geschlachtet.
static void Schlachten(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Schlachten";
    int vorher = verstoesse.Count;
    foreach (var (art, name) in new[] { (FoodSource.Sheep, "Schaf"), (FoodSource.Deer, "Reh"),
                                        (FoodSource.Rabbit, "Kaninchen"), (FoodSource.Boar, "Wildschwein") })
    {
        var w = new Welt();
        Tile kachel = null;
        for (int x = 0; x < w.Map.Width && kachel == null; x++)
            for (int y = 0; y < w.Map.Height && kachel == null; y++)
                if (w.Map.GetTile(x, y) is { Animal: not null } t && t.Food == art)
                    kachel = t;
        if (kachel == null)
        {
            Console.WriteLine($"  --  {wer}: kein {name} auf dieser Karte, übersprungen");
            continue;
        }
        var tier = kachel.Animal;
        if (tier.Slaughtered)
            verstoesse.Add($"{wer}: ein {name}, an dem niemand sammelt, ist schon geschlachtet");
        var v = w.Dorfbewohner().First();
        v.Position = w.Map.GridToWorld(new Vector2(kachel.X, kachel.Y));
        v.Job = new GatherJob(0, Resource.Food, new CorePosition(kachel.X, kachel.Y));
        w.Call("FollowJob", v);
        if (art.MustBeKilled())
        {
            // F11: lebende Rehe und Wildschweine erntet niemand - der Auftrag verfällt,
            // oder das fliehende Tier trägt die Quelle selbst davon. Geschlachtet wird
            // hier keines, das erledigen erst Angriffe (jagd).
            w.LaufeBis(() => v.Job == null || w.Map.GetTile(kachel.X, kachel.Y).Animal != tier, 20f);
            if (v.Job != null && w.Map.GetTile(kachel.X, kachel.Y).Animal == tier)
                verstoesse.Add($"{wer}: ein Sammelauftrag aufs lebende {name} verfällt nicht (Phase {v.Job.Phase})");
            if (tier.Slaughtered)
                verstoesse.Add($"{wer}: das lebende {name} wurde geschlachtet, obwohl niemand es erlegt hat");
            continue;
        }
        w.LaufeBis(() => v.Job?.Phase == AoE.Core.Economy.GatherPhase.Gathering, 20f);
        w.LaufeBis(() => false, 0.5f);
        if (v.Job?.Phase != AoE.Core.Economy.GatherPhase.Gathering && !tier.Slaughtered)
        {
            verstoesse.Add($"{wer}: Voraussetzung fehlt - der Dorfbewohner sammelt nicht am {name} (Phase {v.Job?.Phase})");
            continue;
        }
        if (!tier.Slaughtered)
        {
            verstoesse.Add($"{wer}: der Dorfbewohner sammelt am {name}, es ist aber nicht geschlachtet");
            continue;
        }
        // Dorfbewohner abziehen: das Fleisch bleibt liegen
        v.Job = null;
        v.State = UnitState.Idle;
        w.LaufeBis(() => false, 30f);
        if (kachel.Animal != tier || kachel.Food != art)
            verstoesse.Add($"{wer}: das geschlachtete {name} ist weitergewandert, nachdem der Dorfbewohner abgezogen wurde");
        else if (!tier.Slaughtered || tier.Glide > 0f)
            verstoesse.Add($"{wer}: das {name} läuft nach dem Abziehen wieder (geschlachtet={tier.Slaughtered}, Schritt {tier.Glide:0.00} s)");
    }
    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: geschlachtet, sobald gesammelt wird; das Fleisch bleibt liegen, auch ohne Dorfbewohner");
}

// Gangbild (C7w): solange ein Tier unterwegs ist, wechseln die Laufbilder in der
// Folge Schritt, Stand, Gegenschritt, Stand - WALK_CYCLES_PER_STEP Durchgänge je
// Kachelschritt -, ein stehendes Tier zeigt sein Standbild.
static void Gangbild(List<string> verstoesse)
{
    const string wer = "Gangbild";
    int vorher = verstoesse.Count;
    var w = new Welt();
    int Phase(float glide) => (int)w.Call("WalkPhase", glide);
    if (Phase(0f) != -1)
        verstoesse.Add($"{wer}: ein stehendes Tier zeigt das Laufbild {Phase(0f)} statt seines Standbilds");
    var folge = new List<int>();
    for (float g = TileMap.WILD_STEP_SECONDS; g > 0f; g -= 1f / 60f)
    {
        int p = Phase(g);
        if (folge.Count == 0 || folge[^1] != p) folge.Add(p);
    }
    int zyklen = (int)typeof(RTSGameplayScreen).GetField("WALK_CYCLES_PER_STEP", BindingFlags.NonPublic | BindingFlags.Static)!.GetValue(null)!;
    var soll = Enumerable.Range(0, 4 * zyklen).Select(i => i % 4).ToList();
    if (zyklen < 1 || !folge.SequenceEqual(soll))
        verstoesse.Add($"{wer}: Laufbilder im Schritt {string.Join(",", folge)} statt {string.Join(",", soll)}");
    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: {zyklen} Durchgänge Schritt, Stand, Gegenschritt, Stand je Kachelschritt, im Stand das Standbild");
}

// Ein Dorfbewohner läuft zu einem Ziel, das hinter einem 4×4-Gebäude liegt.
// Der Weg darf keine der Kacheln des Gebäudes kreuzen.
static void NichtDurchGebaeude(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, nicht durch Gebäude";
    var tc = w.Map.Buildings.FirstOrDefault(b => b.Core.BuildingType == BuildingType.TownCenter && b.OwnerId == 0);
    if (tc == null)
    {
        verstoesse.Add($"{wer}: kein Stadtzentrum gefunden");
        return;
    }
    var v = w.Dorfbewohner().First();
    // Start: eine freie Kachel in der Nähe, die nicht das TC selbst ist
    int sx = tc.X + tc.Width + 2, sy = tc.Y + 2;
    if (!w.Map.IsWalkable(sx, sy) || w.Map.GetTile(sx, sy)?.Building != null)
    {
        // Fallback: eine freie Kachel im 8er-Umkreis
        bool frei = false;
        for (int r = 1; r <= 8 && !frei; r++)
            for (int dx = -r; dx <= r && !frei; dx++)
                for (int dy = -r; dy <= r && !frei; dy++)
                {
                    int fx = tc.X + tc.Width + dx + 1, fy = tc.Y + dy + 1;
                    if (w.Map.IsWalkable(fx, fy) && w.Map.GetTile(fx, fy)?.Building == null)
                    {
                        sx = fx; sy = fy; frei = true;
                    }
                }
        if (!frei)
        {
            verstoesse.Add($"{wer}: keine freie Startkachel neben dem Stadtzentrum");
            return;
        }
    }
    // GridToWorld(X, Y) liegt in der Mitte der Kachel (X, Y) — keine +0.5 daz,
    // das wäre eine ganze Kachel weiter.
    v.Position = w.Map.GridToWorld(new Vector2(sx, sy));
    // Ziel: 2 Kacheln hinter dem TC (von Start aus gesehen)
    int tx = tc.X - 2, ty = tc.Y + 2;
    if (w.Map.GetTile(tx, ty) == null)
    {
        verstoesse.Add($"{wer}: Zielkachel außer Karte");
        return;
    }
    // Pfad berechnen
    var weg = w.Map.FindPath(v.Position, w.Map.GridToWorld(new Vector2(tx, ty)));
    if (weg.Count == 0)
    {
        verstoesse.Add($"{wer}: kein Pfad (unreichbar) - das ist erlaubt, aber nicht der Fall hier");
        return;
    }
    // Jede Kachel auf dem Pfad muss auf freier Kachel liegen oder zumindest
    // auf Wiese/Wald/Mine sein — nie das TC (oder jedes andere 4×4-Gebäude)
    var gebaeudeKacheln = new HashSet<(int, int)>();
    var tcKacheln = new HashSet<(int, int)>();
    for (int by = 0; by < w.Map.Height; by++)
        for (int bx = 0; bx < w.Map.Width; bx++)
        {
            if (w.Map.GetTile(bx, by)?.Building != null)
                tcKacheln.Add((bx, by));
        }
    foreach (var punkt in weg)
    {
        var g = w.Map.WorldToGrid(punkt);
        if (tcKacheln.Contains(((int)g.X, (int)g.Y)))
        {
            verstoesse.Add($"{wer}: Pfad kreuzt eine Kachel des Stadtzentrums ({(int)g.X},{(int)g.Y})");
            return;
        }
    }
    Console.WriteLine($"  ok  {wer}: {weg.Count} Wegpunkte, keiner kreuzt das TC");
}

// Mehrere selektierte Einheiten bekommen einen Laufbefehl auf denselben
// Punkt — dann verteilen sie sich im Umkreis, statt auf einen Pixel zu
// haufen (Nutzer 2026-10-11: „sie verteilen sich nicht ein wenig um den
// angegebenen Punkt herum … man sieht nur den vordersten"). Ein einzelner
// läuft weiterhin exakt auf den Punkt.
static void Verteilen(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, verteilen";
    int vorher = verstoesse.Count;
    var v = w.Dorfbewohner().Take(3).ToList();
    if (v.Count < 3)
    {
        verstoesse.Add($"{wer}: Testaufbau - nur {v.Count} Dorfbewohner");
        return;
    }
    // Start: die erste Dorfbewohner-Kachel ist frei und bekannt; die anderen
    // drei in den beiden Nachbarkacheln rechts (falls frei), sonst auf der
    // Startkachel. (Analog: NichtDurchGebaeude.)
    var startKachel = w.Map.WorldToGrid(v[0].Position);
    // Drei Startkacheln: 0 = Start, 1 = rechts, 2 = oben (falls frei).
    var p1 = startKachel + new Vector2(1, 0);
    var p2 = startKachel + new Vector2(0, 1);
    // Falls die Neben-Kacheln nicht frei sind, alle drei auf dem Start.
    bool p1frei = w.Map.IsWalkable((int)p1.X, (int)p1.Y) && w.Map.GetTile((int)p1.X, (int)p1.Y)?.Building == null;
    bool p2frei = w.Map.IsWalkable((int)p2.X, (int)p2.Y) && w.Map.GetTile((int)p2.X, (int)p2.Y)?.Building == null;
    v[0].Position = w.Map.GridToWorld(startKachel);
    (v[1].Position, v[2].Position) = (
        p1frei ? w.Map.GridToWorld(p1) : w.Map.GridToWorld(startKachel),
        p2frei ? w.Map.GridToWorld(p2) : w.Map.GridToWorld(startKachel));

    // Ziel: eine freie Kachel ~5 Kacheln vom Start, erreichbar für alle drei.
    Vector2? ziel = null;
    var kandidaten = Enumerable.Range(0, 40).SelectMany(x => Enumerable.Range(0, 40).Select(y => new Vector2(x, y)))
        .Where(c => c.Y >= 1 && c.Y <= w.Map.Height - 2 && c.X >= 1 && c.X <= w.Map.Width - 2
                    && w.Map.IsWalkable((int)c.X, (int)c.Y) && w.Map.GetTile((int)c.X, (int)c.Y).ResourceType == null
                    && string.IsNullOrEmpty(w.Map.GetTile((int)c.X, (int)c.Y).Building))
        .OrderBy(c => Math.Abs(Vector2.Distance(c, startKachel) - 5f))
        .ToList();
    foreach (var c in kandidaten)
    {
        if (v.All(u => w.Map.FindPath(u.Position, w.Map.GridToWorld(c)).Count > 0))
        { ziel = c; break; }
    }
    if (ziel == null)
    {
        verstoesse.Add($"{wer}: Testaufbau - keine erreichbare Zielkachel gefunden");
        return;
    }
    var zielWelt = w.Map.GridToWorld(ziel.Value);

    w.Waehle(v);
    w.Linksklick(zielWelt);

    float dauer = w.LaufeBis(() => v.All(u => u.State == UnitState.Idle), 30f);
    if (v.Any(u => u.State != UnitState.Idle))
    {
        verstoesse.Add($"{wer}: nach {dauer:0} s sind {v.Count(u => u.State == UnitState.Idle)}/3 noch nicht angekommen ({string.Join(",", v.Select(u => u.State))})");
        return;
    }

    // Exaktheiten-Checks:
    // 1) Der erste in der Liste (index 0) läuft auf den exakten Punkt.
    float d0 = Vector2.Distance(v[0].Position, zielWelt);
    if (d0 > 12f)
        verstoesse.Add($"{wer}: v[0] ist {d0:0} px vom angeklickten Punkt entfernt (sollte exakt dorthin laufen)");

    float minAbstand = float.MaxValue;
    for (int i = 0; i < 3; i++)
        for (int j = i + 1; j < 3; j++)
            minAbstand = Math.Min(minAbstand, Vector2.Distance(v[i].Position, v[j].Position));
    if (minAbstand < 8f)
        verstoesse.Add($"{wer}: minimale Zweier-Distanz {minAbstand:0} px — die Einheiten liegen sich im Weg, verteilen sich nicht");

    float d1 = Vector2.Distance(v[1].Position, zielWelt);
    float d2 = Vector2.Distance(v[2].Position, zielWelt);
    if (d1 < 1f)
        verstoesse.Add($"{wer}: v[1] steht exakt auf dem angeklickten Punkt ({d1:0}px) — sollte um den Punkt verteilt sein");
    if (d2 < 1f)
        verstoesse.Add($"{wer}: v[2] steht exakt auf dem angeklickten Punkt ({d2:0}px) — sollte um den Punkt verteilt sein");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: v[0] {d0:0}px, v[1] {d1:0}px, v[2] {d2:0}px; Min-Zweier {minAbstand:0}px");
}

// Ein Dörfler läuft zu einer Kachel, die hinter einem See liegt — der Pfad
// darf keine Wasserkachel kreuzen.
static void NichtDurchWasser(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, nicht durch Wasser";
    var v = w.Dorfbewohner().First();
    // Ein See finden, der an zwei gegenüberliegenden Seiten Land hat —
    // dann gibt es garantiert einen Umlaufweg, und der muss um den See
    // rum (und keinesfalls hinein).
    int wx = -1, wy = -1;
    for (int x = 2; x < w.Map.Width - 2 && wx < 0; x++)
        for (int y = 2; y < w.Map.Height - 2 && wx < 0; y++)
        {
            var t = w.Map.GetTile(x, y);
            if (t?.Type != TileType.Water) continue;
            bool n = w.Map.IsWalkable(x, y - 1) && w.Map.GetTile(x, y - 1)?.Building == null;
            bool s = w.Map.IsWalkable(x, y + 1) && w.Map.GetTile(x, y + 1)?.Building == null;
            if (n && s) { wx = x; wy = y; }
        }
    if (wx < 0)
    {
        verstoesse.Add($"{wer}: kein See mit Land auf zwei Seiten gefunden");
        return;
    }
    // Start: eine freie Kachel direkt nördlich des Sees.
    int sx = wx, sy = wy - 1;
    if (!w.Map.IsWalkable(sx, sy))
    {
        bool frei = false;
        for (int r = 1; r <= 6 && !frei; r++)
            for (int dx = -r; dx <= r && !frei; dx++)
            {
                int fx = wx + dx, fy = wy - r;
                if (fx >= 0 && fy >= 0 && fx < w.Map.Width && fy < w.Map.Height
                    && w.Map.IsWalkable(fx, fy) && w.Map.GetTile(fx, fy)?.Building == null)
                {
                    sx = fx; sy = fy; frei = true;
                }
            }
        if (!frei)
        {
            verstoesse.Add($"{wer}: keine freie Kachel nördlich des Sees");
            return;
        }
    }
    // GridToWorld(X, Y) liegt in der Mitte der Kachel (X, Y) — keine +0.5,
    // das wäre eine ganze Kachel weiter und die Prüfgeometrie würde verrutschen.
    v.Position = w.Map.GridToWorld(new Vector2(sx, sy));
    // Ziel: direkt südlich des Sees, ebenfalls frei.
    int tx = wx, ty = wy + 1;
    if (!w.Map.IsWalkable(tx, ty))
    {
        bool frei = false;
        for (int r = 1; r <= 6 && !frei; r++)
            for (int dx = -r; dx <= r && !frei; dx++)
            {
                int fx = wx + dx, fy = wy + r;
                if (fx >= 0 && fy >= 0 && fx < w.Map.Width && fy < w.Map.Height
                    && w.Map.IsWalkable(fx, fy) && w.Map.GetTile(fx, fy)?.Building == null)
                {
                    tx = fx; ty = fy; frei = true;
                }
            }
        if (!frei)
        {
            verstoesse.Add($"{wer}: keine freie Kachel südlich des Sees");
            return;
        }
    }
    var weg = w.Map.FindPath(v.Position, w.Map.GridToWorld(new Vector2(tx, ty)));
    var wasser = new HashSet<(int, int)>();
    for (int y = 0; y < w.Map.Height; y++)
        for (int x = 0; x < w.Map.Width; x++)
            if (w.Map.GetTile(x, y)?.Type == TileType.Water)
                wasser.Add((x, y));

    // 1) Direktes Ziel im Wasser: A* darf keinen Weg hinfinden — Wasser ist
    //    für die Wegsuche gesperrt.
    var zumWasser = w.Map.FindPath(v.Position, w.Map.GridToWorld(new Vector2(wx, wy)));
    if (zumWasser.Count != 0)
    {
        verstoesse.Add($"{wer}: A* findet {zumWasser.Count} Wegpunkte direkt in den See ({wx},{wy}) — Wasser müsste gesperrt sein");
        return;
    }

    // 2) Umlaufweg von Nord- zu Südufer: darf es geben, aber nur über Land.
    //    Gibt es ihn nicht, ist das erlaubt — der See trennt zwei Land-
    //    massen (Karten 1/2 haben breite Seen).
    if (weg.Count > 0)
    {
        for (int i = 0; i < weg.Count; i++)
        {
            var g = w.Map.WorldToGrid(weg[i]);
            if (wasser.Contains(((int)g.X, (int)g.Y)))
            {
                verstoesse.Add($"{wer}: Umlaufweg kreuzt Wasserkachel ({(int)g.X},{(int)g.Y}) an Wegpunkt {i}");
                return;
            }
        }
        Console.WriteLine($"  ok  {wer}: Umlaufweg {weg.Count} Punkte, keiner im Wasser; kein Weg direkt ins Wasser");
    }
    else
    {
        Console.WriteLine($"  ok  {wer}: See trennt beide Ufer voneinander — kein Weg, auch keiner durch Wasser");
    }
}

// Wind (G9): Böen ziehen von links über das Land, dieselben wie über den Weizen
// (WheatWind in Weizen.fx), und die Bäume wiegen sich darin - jeder für sich, im
// Mittel mit dem Wind geneigt. SwayStrips schneidet ein Baumbild in Streifen, die
// lückenlos aneinanderschließen: der Fuß steht, die Spitze schwingt aus.
static void WindProbe(List<string> verstoesse)
{
    const string wer = "Wind";
    int vorher = verstoesse.Count;

    // Gust rechnet genau wie gust in WheatWind
    static float Welle(Vector2 p, float t, Vector2 d, float lambda)
        => MathF.Pow(MathF.Max(MathF.Sin((Vector2.Dot(p, Vector2.Normalize(d)) - 1.2f * t) * MathF.Tau / lambda), 0f), 3f);
    float groessteAbweichung = 0f;
    for (float x = -3f; x <= 30f; x += 1.7f)
        for (float y = -2f; y <= 20f; y += 2.3f)
            for (float t = 0f; t <= 40f; t += 3.1f)
            {
                var p = new Vector2(x, y);
                float soll = MathF.Max(Welle(p, t, new Vector2(1f, 0.2f), 4f), Welle(p, t, new Vector2(1f, 0.5f), 6f))
                             * (0.7f + 0.3f * MathF.Sin(0.4f * t));
                float ist = Wind.Gust(p, t);
                if (ist < 0f || ist > 1f)
                {
                    verstoesse.Add($"{wer}: Gust({x:0.0}, {y:0.0}, t={t:0.0}) = {ist:0.000} liegt nicht zwischen 0 und 1");
                    return;
                }
                groessteAbweichung = MathF.Max(groessteAbweichung, MathF.Abs(ist - soll));
            }
    if (groessteAbweichung > 0.001f)
        verstoesse.Add($"{wer}: Gust weicht bis {groessteAbweichung:0.0000} von der Rechnung in WheatWind ab - Weizen und Bäume liefen nicht in denselben Böen");

    // TreeSway: in den Grenzen, stetig, im Mittel mit dem Wind, jeder Baum anders
    var baum = new Vector2(12.3f, 7.8f);
    float summe = 0f, kleinste = float.MaxValue, groesste = float.MinValue;
    int bilder = 0;
    for (float t = 0f; t < 120f; t += 1f / 60f, bilder++)
    {
        float s = Wind.TreeSway(baum, t, 4711);
        if (MathF.Abs(s) > 0.05f)
        {
            verstoesse.Add($"{wer}: TreeSway {s:0.000} bei t={t:0.00} - höchstens 0,05 erlaubt");
            break;
        }
        float naechstes = Wind.TreeSway(baum, t + 1f / 60f, 4711);
        if (MathF.Abs(naechstes - s) > 0.004f)
        {
            verstoesse.Add($"{wer}: TreeSway springt bei t={t:0.00} von {s:0.000} auf {naechstes:0.000} in einem Bild");
            break;
        }
        summe += s;
        kleinste = MathF.Min(kleinste, s);
        groesste = MathF.Max(groesste, s);
    }
    if (summe / bilder <= 0.002f)
        verstoesse.Add($"{wer}: im Mittel neigt sich der Baum nicht mit dem Wind nach rechts ({summe / bilder:0.0000})");
    if (groesste - kleinste < 0.015f)
        verstoesse.Add($"{wer}: der Baum schwingt kaum ({kleinste:0.000} bis {groesste:0.000})");
    if (Wind.TreeSway(baum, 33.3f, 4711) != Wind.TreeSway(baum, 33.3f, 4711))
        verstoesse.Add($"{wer}: TreeSway liefert bei gleichen Eingaben verschiedene Werte");
    int verschieden = 0;
    for (float t = 0f; t < 10f; t += 0.5f)
        if (MathF.Abs(Wind.TreeSway(baum, t, 4711) - Wind.TreeSway(baum, t, 90210)) > 0.002f)
            verschieden++;
    if (verschieden < 5)
        verstoesse.Add($"{wer}: zwei Bäume an derselben Stelle schwingen gleich - look ändert nichts");

    // SwayStrips: lückenlos, Fuß fest, Spitze ausgelenkt
    var ziel = new Rectangle(100, 200, 60, 120);
    var streifen = Wind.SwayStrips(ziel, 64, 128, 0.04f).ToList();
    if (streifen.Count != Wind.TREE_STRIPS)
        verstoesse.Add($"{wer}: {streifen.Count} Streifen statt {Wind.TREE_STRIPS}");
    else
    {
        int oben = 0;
        float hoch = ziel.Height / 128f;
        foreach (var (quelle, lage, mass) in streifen)
        {
            if (quelle.X != 0 || quelle.Width != 64 || quelle.Y != oben)
            {
                verstoesse.Add($"{wer}: Streifen {quelle} schließt nicht an (erwartet X 0, Breite 64, Y {oben})");
                break;
            }
            if (MathF.Abs(lage.Y - (ziel.Y + oben * hoch)) > 0.01f)
            {
                verstoesse.Add($"{wer}: Streifen ab Bildzeile {oben} liegt bei y {lage.Y:0.00} statt {ziel.Y + oben * hoch:0.00}");
                break;
            }
            if (MathF.Abs(mass.X - 60f / 64f) > 0.001f || MathF.Abs(mass.Y - hoch) > 0.001f)
            {
                verstoesse.Add($"{wer}: Streifen ab Bildzeile {oben} mit Maßstab {mass} statt ({60f / 64f:0.000}, {hoch:0.000})");
                break;
            }
            float mitte = 1f - (oben + quelle.Height / 2f) / 128f;   // Höhe über dem Fuß
            float soll = ziel.X + 0.04f * ziel.Height * MathF.Pow(mitte, 1.5f);
            if (MathF.Abs(lage.X - soll) > 0.05f)
            {
                verstoesse.Add($"{wer}: Streifen ab Bildzeile {oben} bei x {lage.X:0.00} statt {soll:0.00} - die Biegung folgt nicht h^1,5");
                break;
            }
            oben += quelle.Height;
        }
        if (oben != 128)
            verstoesse.Add($"{wer}: die Streifen decken {oben} von 128 Bildzeilen");
    }
    if (Wind.SwayStrips(ziel, 64, 128, 0f).Any(s => MathF.Abs(s.Position.X - ziel.X) > 0.001f))
        verstoesse.Add($"{wer}: ohne Wind sind die Streifen verschoben");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Böen wie über dem Weizen, Bäume neigen sich im Mittel mit dem Wind ({kleinste:0.000} bis {groesste:0.000}), Streifen lückenlos");
}

// Niederlage: ein Spieler ohne LEBCNDEN Dorfbewohner UND ohne Stadtzentrum
// (fertig oder im Bau) hat das Spiel verloren. Der Ablauf tötet alle
// Dorfbewohner von P1 (TC steht noch → kein Spielende), dann das TC (→
// Spielende), prüft, dass es nur einmal ausgelöst wird, und dass P2 damit
// gewinnt (P2 hat ja noch Leute und Gebäude).
static void Niederlage(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, Niederlage";
    int vorher = verstoesse.Count;

    int Regel() => NiederlageNachschub.Verlierer(w, (IEnumerable<Unit>)w.Get("units"), w.P1.Ages.Current);

    // VOLL: Dorfbewohner + TC stehen → niemand verloren.
    if (Regel() != -1)
        verstoesse.Add($"{wer}: voller Start (Dorfbewohner + TC) gilt schon als Niederlage");

    // Alle Dorfbewohner getötet, TC steht noch → es geht weiter.
    foreach (var v in w.Dorfbewohner().ToList())
        w.Call("DestroyUnit", v);
    if (w.Dorfbewohner().Any())
        verstoesse.Add($"{wer}: es verbleibt ein Dorfbewohner nach DestroyUnit");
    if (Regel() != -1)
        verstoesse.Add($"{wer}: ohne Dorfbewohner, aber mit stehendem TC gilt das Spiel als verloren");

    // Neue Regel (Dead-End): 0 Dorf + 0 Soldat + Nahrung unter den Dorfkosten
    // (25) und kein Markt => verloren, selbst wenn das TC noch steht — denn
    // dann ist nichts mehr herzustellen. Mit Nahrung >= 25 geht es weiter.
    int foodVorher = w.P1.Resources[Resource.Food];
    w.P1.Resources.Remove(Resource.Food, foodVorher);   // Nahrung -> 0
    if (Regel() != 0)
        verstoesse.Add($"{wer}: 0 Dorf, 0 Soldat, Nahrung 0, TC stehend, kein Markt -> gilt nicht als Dead-End-Verlust");
    w.P1.Resources.Add(Resource.Food, foodVorher);      // wiederherstellen
    if (Regel() != -1)
        verstoesse.Add($"{wer}: 0 Dorf, 0 Soldat, aber Nahrung genug für ein neues Dorf -> gilt fälschlich als verloren");

    // Jetzt kommt das TC weg.
    var tc = w.Map.Buildings.FirstOrDefault(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter)
        ?? throw new InvalidOperationException("kein Stadtzentrum von P1 gefunden");
    w.Call("DestroyBuilding", tc);
    if (Regel() != 0)
        verstoesse.Add($"{wer}: ohne Dorfbewohner UND ohne TC gilt das Spiel immer noch nicht als verloren");

    // CheckDefeat() soll die End-Anzeige exakt ein einziges Mal auslösen:
    // der erste Aufruf setzt _gameOverShown=true und schreibt die HUD-Meldung,
    // jeder weitere Aufruf muss mit 'if (_gameOverShown) return;' abbrechen.
    w.Call("CheckDefeat");
    string meldung = (string)w.Get("hudMessage") ?? "";
    if (meldung == "")
        verstoesse.Add($"{wer}: CheckDefeat hat keine End-Meldung gesetzt");
    bool guard = (bool)Screen_of(w).GetType().GetField("_gameOverShown",
        BindingFlags.NonPublic | BindingFlags.Instance)
        .GetValue(Screen_of(w));
    if (!guard)
        verstoesse.Add($"{wer}: _gameOverShown wurde nicht gesetzt — GameOverScreen würde doppelt gebaut");
    w.Call("CheckDefeat");
    // Zweite Aufrufe müssen überspringen: der Guard ist der einzige Nachweis,
    // denn ShowHudMessage überschreibt die Meldung sonst noch einmal (und
    // ScreenManager.AddScreen würde denselben Screen doppelt schieben).

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Leute+TC => weiter; nur TC weg => noch weiter; beides weg => verloren (Meldung: \"{meldung}\")");
}

// Der RTSGameplayScreen hinter einer Welt — für Guard-Prüfungen im Niederlage-Ablauf.
static object Screen_of(Welt w)
    => w.GetType().GetField("_screen", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(w);

// Trampelpfade (G5): wer eine Kachel betritt, tritt sie aus (TileMap.Trample). Ein
// Dorfbewohner läuft zwölfmal zwischen zwei Kacheln hin und her; der Ablauf zählt
// selbst, wie oft er welche Kachel betritt. Jede Kachel ist danach so ausgetreten,
// wie es ihren Schritten entspricht, abzüglich dessen, was in der Zeit nachwuchs -
// und keine, die er nicht betreten hat. Ohne Verkehr vergehen Tritte, aus denen
// noch kein Pfad wurde, gleichmäßig, in WEAR_REGROW_SECONDS ganz; ein Pfad bleibt (G15).
static void Pfad(int karte, List<string> verstoesse)
{
    var w = new Welt();
    string wer = $"Karte {karte}, Trampelpfad";
    int vorher = verstoesse.Count;
    var v = w.Dorfbewohner().First();
    var start = w.Map.WorldToGrid(v.Position);
    var ziel = w.FreieKachel(v, 10);
    w.Waehle(new List<Unit> { v });
    var schritte = new Dictionary<(int, int), int>();
    var zuletzt = ((int)start.X, (int)start.Y);
    float dauer = 0f;
    for (int lauf = 0; lauf < 12; lauf++)
    {
        w.Linksklick(w.Map.GridToWorld(lauf % 2 == 0 ? ziel : start));
        dauer += w.LaufeBis(() =>
        {
            var c = w.Map.WorldToGrid(v.Position);
            var kachel = ((int)c.X, (int)c.Y);
            if (kachel != zuletzt)
            {
                schritte[kachel] = schritte.GetValueOrDefault(kachel) + 1;
                zuletzt = kachel;
            }
            return v.State == UnitState.Idle;
        }, 60);
    }

    var abgenutzt = new List<Tile>();
    for (int x = 0; x < w.Map.Width; x++)
        for (int y = 0; y < w.Map.Height; y++)
            if (w.Map.GetTile(x, y).Wear > 0f)
                abgenutzt.Add(w.Map.GetTile(x, y));
    float nachgewachsen = dauer / TileMap.WEAR_REGROW_SECONDS;
    foreach (var (kachel, n) in schritte)
    {
        var t = w.Map.GetTile(kachel.Item1, kachel.Item2);
        float soll = MathF.Min(1f, n * TileMap.WEAR_PER_STEP);
        if (t.Wear > soll + 0.001f || t.Wear < soll - nachgewachsen - 0.001f)
        {
            verstoesse.Add($"{wer}: ({t.X},{t.Y}) {n}-mal betreten, Abnutzung {t.Wear:0.000} statt {soll - nachgewachsen:0.000} bis {soll:0.000}");
            break;
        }
    }
    foreach (var t in abgenutzt.Where(t => !schritte.ContainsKey((t.X, t.Y))).Take(3))
        verstoesse.Add($"{wer}: Kachel ({t.X},{t.Y}) ist ausgetreten ({t.Wear:0.00}), obwohl niemand sie betreten hat");
    int oft = schritte.Count(s => s.Value >= 10);
    if (oft == 0)
        verstoesse.Add($"{wer}: keine Kachel zehnmal betreten - der Dorfbewohner lief nicht hin und her");
    int pfad = abgenutzt.Count(t => t.Wear >= 0.4f);

    var stand = abgenutzt.ToDictionary(t => t, t => t.Wear);
    var pfade = abgenutzt.Where(t => t.IsPath).ToList();
    w.Map.RegrowGrass(TileMap.WEAR_REGROW_SECONDS / 2f);
    foreach (var (t, wear) in stand)
    {
        float erwartet = pfade.Contains(t) ? wear : MathF.Max(0f, wear - 0.5f);
        if (MathF.Abs(t.Wear - erwartet) > 0.001f)
        {
            verstoesse.Add($"{wer}: nach halber Nachwachszeit {t.Wear:0.000} statt {erwartet:0.000} auf ({t.X},{t.Y})"
                           + (pfade.Contains(t) ? " - ein Pfad bleibt (G15)" : ""));
            break;
        }
    }
    w.Map.RegrowGrass(TileMap.WEAR_REGROW_SECONDS);
    if (abgenutzt.Any(t => !pfade.Contains(t) && t.Wear > 0f))
        verstoesse.Add($"{wer}: nach voller Nachwachszeit noch Tritte ohne Pfad übrig");
    if (pfade.Count == 0)
        verstoesse.Add($"{wer}: kein Pfad entstanden, obwohl {oft} Kacheln zehnmal betreten wurden");
    else if (pfade.Any(t => t.Wear != stand[t] || !t.IsPath))
        verstoesse.Add($"{wer}: ein Pfad wuchs wieder zu");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: {abgenutzt.Count} Kacheln ausgetreten, {pfad} davon als Pfad, nur auf dem Weg; "
                          + $"Tritte ohne Pfad wachsen zu, {pfade.Count} Pfadkacheln bleiben");
}

// Minimap rechts in der unteren Leiste, in derselben Ansicht wie die Spielkarte
// (Draufsicht, Norden oben), mit ganzen Pixeln je Kachel und so groß, wie die
// Leiste es zulässt; ein Klick in die Minimap stellt die Kamera mittig über den
// angeklickten Punkt.
// Entstanden am 2026-10-03: die Minimap saß links, ragte unten aus dem Fenster
// und war von weißen Rechtecken verdeckt. Danach war sie kurz eine 2:1-Raute wie
// in AoE II - der Nutzer will sie aber in der Form der Spielkarte (C6d).
static void Minimap(List<string> verstoesse)
{
    const int leiste = 200;       // HUD_BOTTOM_HEIGHT
    const float zoom = 4f;        // Ausschnitt kleiner als die Karte, sonst zentriert ClampCamera
    var w = new Welt();
    int vorher = verstoesse.Count;
    int mapW = w.Map.Width, mapH = w.Map.Height;
    foreach (var (bw, bh) in new[] { (1280, 768), (2406, 1353), (4812, 2707) })
    {
        string wer = $"Minimap {bw}x{bh}";
        w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
        var r = (Rectangle)w.Call("MinimapRect");
        if (r.Left < bw / 2 || r.Right > bw || bw - r.Right > 40)
            verstoesse.Add($"{wer}: Feld {r} sitzt nicht rechts in der Leiste");
        // Unten bündig in der Leiste, nach oben über sie hinaus (C11: 80 % größer als die
        // frühere 192-px-Minimap, die in die Leiste passen musste); das Feld dahinter
        // zählt für Klicks zur Leiste, links daneben gilt ein Klick weiter der Karte
        if (r.Bottom > bh || r.Bottom < bh - 12 || r.Top < 40)
            verstoesse.Add($"{wer}: Feld {r} sitzt nicht unten bündig in der Leiste (ab y = {bh - leiste})");
        if (r.Width != r.Height || r.Width < 192 * 1.7f)
            verstoesse.Add($"{wer}: Minimap {r.Width}x{r.Height} px - erwartet quadratisch und gut 80 % größer als die frühere (192 px)");
        var feld = (Rectangle)w.Call("MinimapPanel");
        if (!feld.Contains(r) || feld.Right != bw || feld.Bottom < bh)
            verstoesse.Add($"{wer}: das Feld {feld} hinter der Minimap {r} reicht nicht bis zum Fensterrand");
        if (!(bool)w.Call("IsOverHud", new Point(r.Center.X, r.Top + 2)))
            verstoesse.Add($"{wer}: ein Klick auf den oberen Teil der Minimap gilt der Karte statt der Leiste");
        if ((bool)w.Call("IsOverHud", new Point(feld.Left - 20, r.Top + 2)))
            verstoesse.Add($"{wer}: links neben der Minimap gilt ein Klick nicht mehr der Karte");

        // Draufsicht wie die Spielkarte: Kartenecken auf den Feldecken, Norden oben
        foreach (var (ecke, soll) in new[]
                 {
                     (new Vector2(0, 0), new Vector2(r.Left, r.Top)),
                     (new Vector2(mapW, 0), new Vector2(r.Right, r.Top)),
                     (new Vector2(mapW, mapH), new Vector2(r.Right, r.Bottom)),
                     (new Vector2(0, mapH), new Vector2(r.Left, r.Bottom)),
                 })
        {
            var ist = (Vector2)w.Call("MinimapPoint", ecke.X, ecke.Y, r);
            if (Vector2.Distance(ist, soll) > 1f)
                verstoesse.Add($"{wer}: Kartenecke {ecke} liegt bei {ist}, in Draufsicht gehört sie nach {soll}");
        }

        // Klick in die Minimap: die angeklickte Kachel steht danach in der Bildmitte
        w.Set("cameraZoom", zoom);
        w.Set("_minimapRect", r);
        foreach (var ziel in new[] { new Vector2(32, 32), new Vector2(24, 40), new Vector2(40, 24) })
        {
            var klick = (Vector2)w.Call("MinimapPoint", ziel.X, ziel.Y, r);
            w.Call("CenterCameraOnMinimapPoint", new Point((int)MathF.Round(klick.X), (int)MathF.Round(klick.Y)));
            var kamera = (Vector2)w.Get("cameraPosition");
            var mitte = (new Vector2(bw, bh) / (2f * zoom) - kamera) / w.Map.TileSize;
            if (Vector2.Distance(mitte, ziel) > 1f)
                verstoesse.Add($"{wer}: Klick auf Kachel {ziel} zentriert Kachel {mitte}");
        }
        w.Set("cameraZoom", 1f);
    }
    if (verstoesse.Count == vorher)
        Console.WriteLine("  ok  Minimap: rechts in der Leiste, Draufsicht wie die Spielkarte, Klick zentriert");
}

// Zoomgrenzen relativ zur Fensterhöhe: ganz hineingezoomt zeigt jedes Fenster ab
// 1080 px Höhe gleich viele Kacheln übereinander, ganz herausgezoomt die ganze
// Karte; kleinere Fenster behalten MAX_ZOOM 2. Der Weltpunkt unter dem
// Mauszeiger bleibt beim Zoomen stehen.
// Entstanden am 2026-10-03: in der DX-Fassung (2707 px hoch) kam man nur halb so
// nah heran wie in DesktopGL (1353 px).
static void Zoom(List<string> verstoesse)
{
    var w = new Welt();
    int vorher = verstoesse.Count;
    float ts = w.Map.TileSize;
    var nah = new Dictionary<int, float>();   // Fensterhöhe -> Kacheln übereinander, ganz nah
    foreach (var (bw, bh) in new[] { (1280, 768), (2406, 1353), (4812, 2707) })
    {
        string wer = $"Zoom {bw}x{bh}";
        w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", new Vector2(-600, -600));
        var zeiger = new Vector2(bw * 0.3f, bh * 0.4f);
        var vorZoom = (Vector2)w.Call("ScreenToWorld", zeiger);
        for (int i = 0; i < 60; i++)
            w.Call("ZoomAt", zeiger, 1.12f);
        float zoomNah = (float)w.Get("cameraZoom");
        var nachZoom = (Vector2)w.Call("ScreenToWorld", zeiger);
        if (Vector2.Distance(vorZoom, nachZoom) > 0.5f)
            verstoesse.Add($"{wer}: Weltpunkt unter dem Zeiger wanderte von {vorZoom} nach {nachZoom}");
        nah[bh] = bh / (ts * zoomNah);

        for (int i = 0; i < 120; i++)
            w.Call("ZoomAt", zeiger, 1f / 1.12f);
        float zoomFern = (float)w.Get("cameraZoom");
        float fern = bh / (ts * zoomFern);
        if (bh >= 1080 && fern < w.Map.Height)
            verstoesse.Add($"{wer}: ganz herausgezoomt nur {fern:0} von {w.Map.Height} Kacheln übereinander");
        Console.WriteLine($"      {wer}: Zoom {zoomFern:0.00} bis {zoomNah:0.00}, ganz nah {nah[bh]:0.0} Kacheln übereinander");
    }
    float klein = 768 / (ts * 4f);
    if (Math.Abs(nah[768] - klein) > 0.1f)
        verstoesse.Add($"Zoom 1280x768: ganz nah {nah[768]:0.0} Kacheln übereinander, erwartet {klein:0.0} (MAX_ZOOM 4)");
    if (Math.Abs(nah[2707] - nah[1353]) > 0.5f)
        verstoesse.Add($"Zoom: ganz nah {nah[2707]:0.0} Kacheln übereinander bei 2707 px Höhe, {nah[1353]:0.0} bei 1353 px - "
                       + "die hohe Auflösung kommt nicht gleich nah heran");
    if (verstoesse.Count == vorher)
        Console.WriteLine("  ok  Zoom: Grenzen wachsen mit der Fensterhöhe, Zeigerpunkt bleibt stehen");
}

// Befehlstasten und Minimap in der unteren Leiste, bedient mit nachgestellten
// Mausklicks durch HandleRtsInput: ohne ausgewählten Dorfbewohner nur Q, A und „.",
// mit Dorfbewohner auch die Bautasten; Q bildet aus, H schaltet den Setzmodus
// ein, ein Klick in die Minimap rückt die Kamera.
// Entstanden am 2026-10-03: kein Klick in die Leiste kam an - das Loslassen
// wurde nur ausgewertet, wenn auf der Karte ein Ziehen begonnen hatte.
static void Leiste(int karte, List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = $"Karte {karte}, Leiste";
    var w = new Welt();
    int vorher = verstoesse.Count;
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
    w.P1.Resources.Add(Resource.Food, 100);

    w.Waehle(new List<Unit>());
    w.Call("LayoutButtons");
    var ohne = w.Tasten().Select(t => t.Label).ToList();
    if (!ohne.SequenceEqual(new[] { "." }))
        verstoesse.Add($"{wer}: ohne Auswahl Tasten [{string.Join(" ", ohne)}], erwartet nur .");

    // Q, W und A gehören dem ausgewählten Stadtzentrum (B1; W ist der Webstuhl, P2)
    w.Call("SelectBuilding", w.Map.Buildings.First(b => b.OwnerId == 0 && b.Type == "Stadtzentrum"));
    w.Call("LayoutButtons");
    var mitTc = w.Tasten().Select(t => t.Label).ToList();
    if (!mitTc.SequenceEqual(new[] { "Q", "W", "A", "." }))
        verstoesse.Add($"{wer}: mit Stadtzentrum Tasten [{string.Join(" ", mitTc)}], erwartet Q, W, A und .");
    int nahrung = w.P1.Resources[Resource.Food];
    w.Klick(w.Tasten().First(t => t.Label == "Q").Rect.Center);
    if (w.P1.Resources[Resource.Food] != nahrung - 25)
        verstoesse.Add($"{wer}: Klick auf Q - Nahrung {nahrung} -> {w.P1.Resources[Resource.Food]}, erwartet 25 weniger");

    w.Waehle(new List<Unit> { w.Dorfbewohner().First() });
    w.Call("LayoutButtons");
    var mit = w.Tasten().Select(t => t.Label).ToList();
    foreach (var soll in new[] { "H", "M", "F", "B", "G", "." })
        if (!mit.Contains(soll))
            verstoesse.Add($"{wer}: mit Dorfbewohner fehlt die Taste {soll} (da: {string.Join(" ", mit)})");
    if (mit.Contains("Q") || mit.Contains("A"))
        verstoesse.Add($"{wer}: mit Dorfbewohner auch Q oder A (da: {string.Join(" ", mit)}) - die gehören dem Stadtzentrum");
    if (mit.Contains("H"))
    {
        w.Klick(w.Tasten().First(t => t.Label == "H").Rect.Center);
        if (!Equals(w.Get("placing"), BuildingType.House))
            verstoesse.Add($"{wer}: Klick auf H - Setzmodus {w.Get("placing") ?? "aus"}, erwartet House");
        w.Set("placing", null);
    }

    // Minimap: Klick in die Mitte stellt die Kartenmitte in die Bildmitte. Senkrecht
    // prüfbar - waagrecht ist die Karte bei Zoom 1 schmaler als das Fenster und zentriert.
    var r = (Rectangle)w.Call("MinimapRect");
    w.Set("_minimapRect", r);            // setzt sonst DrawMinimap
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    w.Klick(r.Center);
    var kamera = (Vector2)w.Get("cameraPosition");
    float mitteY = (bh / 2f - kamera.Y) / w.Map.TileSize;
    if (Math.Abs(mitteY - w.Map.Height / 2f) > 1f)
        verstoesse.Add($"{wer}: Klick in die Minimap-Mitte - Bildmitte auf Kachelreihe {mitteY:0.0}, erwartet {w.Map.Height / 2f}");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: ohne Auswahl nur ., mit Stadtzentrum Q A ., mit Dorfbewohner die Bautasten; Q, H und Minimap per Klick");
}

// Auswahl-Filter (Nutzer 2026-10-18: „Wähle ich verschiedene Leute aus, z. B. Soldaten,
// Dorfbewohner und Bogenschützen, kann ich keine Gruppe selectieren“): mischt die Auswahl
// zwei oder mehr Einheitenarten, liegt unter den Befehlstasten in der Leiste eine eigene
// Reihe mit einer Taste je Art. Ein Klick oder die Zifferntaste oben links auf der Taste
// wählt aus der aktuellen Auswahl nur diese Art; die übrigen Einheiten bleiben auf der
// Karte, nur ihre Auswahl hebt sich auf. Ist die Auswahl genau eine Art, gibt es die Reihe nicht.
static void TypAuswahl(int karte, List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = $"Karte {karte}, Auswahl-Filter";
    var w = new Welt();
    int vorher = verstoesse.Count;
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));

    // Gemischte Auswahl: zwei Dorfbewohner, eine Miliz, ein Bogenschütze —
    // plus ein zweiter, nicht ausgewählter Bogenschütze als Kontrolle
    var dorf = w.Dorfbewohner().Take(2).ToList();
    var miliz = NeueEinheit(w, UnitType.Militia, 0, w.FreieKachel(dorf[0], 5));
    var bogen = NeueEinheit(w, UnitType.Archer, 0, w.FreieKachel(dorf[0], 7));
    var bogenZweit = NeueEinheit(w, UnitType.Archer, 0, w.FreieKachel(dorf[0], 9));

    w.Waehle(new List<Unit> { dorf[0], dorf[1], miliz, bogen });
    w.Call("LayoutButtons");
    var filterTasten = w.TastenDetails()
        .Where(t => t.Name is "Dorfbewohner" or "Miliz" or "Bogenschütze")
        .OrderBy(t => t.Rect.X).ToList();
    if (!filterTasten.Select(t => t.Hotkey).SequenceEqual(new[] { "1", "2", "3" }))
        verstoesse.Add($"{wer}: Filter-Tasten zeigen Kürzel [{string.Join(" ", filterTasten.Select(t => t.Hotkey ?? "-"))}], erwartet [1 2 3]");
    foreach (var name in new[] { "Dorfbewohner", "Miliz", "Bogenschütze" })
    {
        var taste = w.TastenDetails().FirstOrDefault(t => t.Name == name);
        if (taste.Name == null)
            verstoesse.Add($"{wer}: mit gemischter Auswahl keine Taste {name} (da: {string.Join(" ", w.TastenDetails().Select(t => t.Name))})");
    }

    // Ein Tastendruck wählt denselben Bogen aus wie der Klick auf die Filter-Taste.
    // Ein Held gedrückt, einer losgelassen: HandleRtsInput sieht denselben
    // Wechsel, den das echte Spiel beim Tastendruck bekommt.
    void Taste(Keys k)
    {
        var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
        var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released, ButtonState.Released);
        w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
        w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
    }
    w.Waehle(new List<Unit> { dorf[0], dorf[1], miliz, bogen });
    w.Call("LayoutButtons");
    Taste(Keys.D3);
    if (w.Auswahl().Count != 1 || !ReferenceEquals(w.Auswahl()[0], bogen))
        verstoesse.Add($"{wer}: Taste 3 wählt nicht genau den Bogenschützen (Auswahl {w.Auswahl().Count} Einheiten)");
    w.Waehle(new List<Unit> { dorf[0], dorf[1], miliz, bogen });
    w.Call("LayoutButtons");

    // Der Klick auf eine Art filtert die Auswahl auf genau diese Art - die
    // anderen verlieren nur die Auswahl, der unbetroffene Bogen bleibt unmarkiert
    w.Klick(w.TastenDetails().First(t => t.Name == "Bogenschütze").Rect.Center);
    w.Call("LayoutButtons");
    var ausschnitt = w.Auswahl();
    if (ausschnitt.Count != 1 || !ReferenceEquals(ausschnitt[0], bogen))
        verstoesse.Add($"{wer}: Klick auf Bogenschütze - Auswahl {ausschnitt.Count} Einheiten, erwartet genau der gewählte Bogen");
    if (w.Auswahl()[0].IsSelected != true || miliz.IsSelected != false
        || dorf[0].IsSelected != false || dorf[1].IsSelected != false || bogenZweit.IsSelected)
        verstoesse.Add($"{wer}: nach dem Filtern IstSelected unsynchron (Bogen {w.Auswahl()[0].IsSelected}, Miliz {miliz.IsSelected}, Dorf {dorf[0].IsSelected}, fremder Bogen {bogenZweit.IsSelected})");
    if (w.TastenDetails().Any(t => t.Name is "Bogenschütze" or "Miliz" or "Dorfbewohner"))
        verstoesse.Add($"{wer}: nach dem Filtern noch Filter-Tasten - die Auswahl ist eine Art");

    // Eine Auswahl einer einzigen Art - auch mehrere davon - zeigt keine Reihe
    w.Waehle(new List<Unit> { dorf[0], dorf[1] });
    w.Call("LayoutButtons");
    if (w.TastenDetails().Any(t => t.Name == "Dorfbewohner"))
        verstoesse.Add($"{wer}: bei zwei Dorfbewohnern eine Filter-Taste - eine einzige Art zeigt keine Reihe");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Kürzel 1-3 sichtbar, Taste 3 und Klick filtern auf die Art, eine Art zeigt keine Reihe");
}

// Zeitalter (C4): die Taste „A" in der Leiste startet im Stadtzentrum den
// Aufstieg und bezahlt sofort; solange er läuft, bildet das Stadtzentrum nicht
// aus, danach wieder. Nach 130 s gilt die Feudalzeit; ab der Imperialzeit gibt es
// die Taste nicht mehr.
static void Zeitalter(List<string> verstoesse)
{
    const string wer = "Zeitalter";
    var w = new Welt();
    int vorher = verstoesse.Count;
    w.Set("screenBounds", new Rectangle(0, 0, 2406, 1353));
    w.Call("UpdateAges", 0f);   // bricht mit klarer Meldung ab, wenn es sie nicht gibt
    var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
        ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
    w.P1.Resources.Add(Resource.Food, 600);      // 800: Aufstieg (500) und ein Dorfbewohner

    w.Waehle(new List<Unit>());
    w.Call("SelectBuilding", w.Map.Buildings.First(b => b.OwnerId == 0 && b.Type == "Stadtzentrum"));
    w.Call("LayoutButtons");
    var a = w.Tasten().FirstOrDefault(t => t.Label == "A");
    if (a.Label == null)
    {
        verstoesse.Add($"{wer}: keine Taste A in der Leiste");
        return;
    }
    int nahrung = w.P1.Resources[Resource.Food];
    w.Klick(a.Rect.Center);
    if (ages.Target != Age.Feudal)
        verstoesse.Add($"{wer}: Klick auf A - kein Aufstieg in die Feudalzeit (Ziel {ages.Target?.ToString() ?? "keins"})");
    if (w.P1.Resources[Resource.Food] != nahrung - 500)
        verstoesse.Add($"{wer}: Nahrung {nahrung} -> {w.P1.Resources[Resource.Food]}, erwartet 500 weniger");

    // Während des Aufstiegs wartet die Ausbildung
    int dorf = w.Dorfbewohner().Count();
    w.Call("TrainVillager");
    w.LaufeBis(() => false, 60f);
    if (w.Dorfbewohner().Count() != dorf)
        verstoesse.Add($"{wer}: das Stadtzentrum bildet während des Aufstiegs aus");
    if (ages.Current != Age.Dark)
        verstoesse.Add($"{wer}: nach 60 s schon {ages.Current} - der Aufstieg dauert 130 s");

    w.LaufeBis(() => ages.Current == Age.Feudal, 80f);
    if (ages.Current != Age.Feudal)
        verstoesse.Add($"{wer}: nach 140 s nicht in der Feudalzeit ({ages.Progress:P0})");
    w.LaufeBis(() => w.Dorfbewohner().Count() > dorf, 30f);
    if (w.Dorfbewohner().Count() <= dorf)
        verstoesse.Add($"{wer}: nach dem Aufstieg bildet das Stadtzentrum nicht weiter aus");

    // Weiter bis zur Imperialzeit - danach gibt es die Taste A nicht mehr
    w.P1.Resources.Add(Resource.Food, 2000);
    w.P1.Resources.Add(Resource.Gold, 1000);
    foreach (var (ziel, sekunden) in new[] { (Age.Castle, 160f), (Age.Imperial, 190f) })
    {
        w.Call("AdvanceAge");
        w.LaufeBis(() => ages.Current == ziel, sekunden + 1f);
        if (ages.Current != ziel)
            verstoesse.Add($"{wer}: nach {sekunden} s nicht in {ziel} (jetzt {ages.Current})");
    }
    w.Call("LayoutButtons");
    if (w.Tasten().Any(t => t.Label == "A"))
        verstoesse.Add($"{wer}: Taste A auch nach der Imperialzeit");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: A bezahlt und forscht, Ausbildung wartet, Feudal- bis Imperialzeit, danach keine Taste A");
}

// Wachturm (C4c), das erste Gebäude der Feudalzeit: in der Dunklen Zeit weder
// Taste T noch Setzmodus, danach beides. Er kostet 50 Holz und 125 Stein und
// sieht fertig gebaut eine Kachel, die weder ein Dorfbewohner (3 Kacheln) noch
// ein anderes Gebäude (Stadtzentrum 5, Haus und Lager 3) sehen kann - halb gebaut
// noch nicht: eine Baustelle deckt keinen Nebel auf (C7b).
static void Turm(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Wachturm";
    var w = new Welt();
    int vorher = verstoesse.Count;
    w.Set("screenBounds", new Rectangle(0, 0, 2406, 1353));
    var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
        ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
    var arbeiter = w.Dorfbewohner().Take(2).ToList();
    w.Waehle(arbeiter);

    w.Call("LayoutButtons");
    if (w.Tasten().Any(t => t.Label == "T"))
        verstoesse.Add($"{wer}: Taste T schon in der Dunklen Zeit");
    w.Call("TogglePlacing", BuildingType.Tower);
    if (w.Get("placing") != null)
        verstoesse.Add($"{wer}: Setzmodus {w.Get("placing")} schon in der Dunklen Zeit");
    w.Set("placing", null);

    w.P1.Resources.Add(Resource.Food, 300);
    ages.TryStart(w.P1.Resources);
    ages.Update(130f);
    w.Call("LayoutButtons");
    if (!w.Tasten().Any(t => t.Label == "T"))
        verstoesse.Add($"{wer}: keine Taste T in der Feudalzeit (da: {string.Join(" ", w.Tasten().Select(t => t.Label))})");
    w.Call("TogglePlacing", BuildingType.Tower);
    if (!Equals(w.Get("placing"), BuildingType.Tower))
        verstoesse.Add($"{wer}: kein Setzmodus Wachturm in der Feudalzeit");
    w.Set("placing", null);

    int holz = w.P1.Resources[Resource.Wood], stein = w.P1.Resources[Resource.Stone];
    var platz = w.Bauplatz(BuildingType.Tower, arbeiter[0], 5);
    w.Call("PlaceBuilding", BuildingType.Tower, platz);
    var turm = w.Map.Buildings.Last();
    if (turm.Core.BuildingType != BuildingType.Tower)
    {
        verstoesse.Add($"{wer}: kein Wachturm gesetzt (zuletzt {turm.Core.BuildingType})");
        return;
    }
    if (w.P1.Resources[Resource.Wood] != holz - 50 || w.P1.Resources[Resource.Stone] != stein - 125)
        verstoesse.Add($"{wer}: Holz {holz} -> {w.P1.Resources[Resource.Wood]}, Stein {stein} -> "
                       + $"{w.P1.Resources[Resource.Stone]} - erwartet 50 Holz und 125 Stein");
    // Prüfkachel 7 bis 9 Kacheln von der Turmmitte, außer Sicht von allem anderen
    var mitte = new Vector2(turm.Core.Position.X, turm.Core.Position.Y);
    Vector2? Pruefkachel()
    {
        var andere = w.Map.Buildings.Where(b => b != turm && b.OwnerId == 0)
            .Select(b => (Ort: new Vector2(b.Core.Position.X, b.Core.Position.Y), Weit: b.Core.Stats.VisionRange + 1.5f)).ToList();
        var einheiten = w.Dorfbewohner().Select(u => w.Map.WorldToGrid(u.Position)).ToList();
        return Enumerable.Range(0, w.Map.Width).SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
            .Where(c => Vector2.Distance(c, mitte) is >= 7f and <= 9f
                        && einheiten.All(e => Vector2.Distance(c, e) > 5f)
                        && andere.All(b => Vector2.Distance(c, b.Ort) > b.Weit))
            .Cast<Vector2?>().FirstOrDefault();
    }

    // Halb gebaut sieht der Turm noch nichts
    w.LaufeBis(() => turm.Construction.Progress >= 0.5f, 90f);
    w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
    var halb = Pruefkachel();
    if (halb != null && w.Map.IsTileVisible((int)halb.Value.X, (int)halb.Value.Y, 0))
        verstoesse.Add($"{wer}: Baustelle bei {turm.Construction.Progress * 100:0} % deckt schon Kachel {halb.Value} "
                       + $"({Vector2.Distance(halb.Value, mitte):0.0} vom Turm) auf - Sicht erst fertig gebaut");

    float bauzeit = w.LaufeBis(() => turm.IsComplete, 90f);
    if (!turm.IsComplete)
    {
        verstoesse.Add($"{wer}: nach 90 s nicht fertig ({turm.Construction.Progress * 100:0} %)");
        return;
    }

    w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
    var probe = Pruefkachel();
    if (probe == null)
        Console.WriteLine($"      {wer}: keine Prüfkachel außer Sicht der übrigen - Sichttest übersprungen");
    else if (!w.Map.IsTileVisible((int)probe.Value.X, (int)probe.Value.Y, 0))
        verstoesse.Add($"{wer}: Kachel {probe.Value} ({Vector2.Distance(probe.Value, mitte):0.0} vom Turm) nicht in Sicht");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: erst ab der Feudalzeit, 50 Holz + 125 Stein, halb gebaut ohne Sicht"
                          + $"{(halb == null ? " (ungeprüft)" : "")}, fertig nach {bauzeit:0} s, sieht "
                          + $"{(probe == null ? "-" : Vector2.Distance(probe.Value, mitte).ToString("0.0"))} Kacheln weit");
}

// Wege (C12): Trampelpfade, die in der Dunklen Zeit betreten wurden,
// rücken mit jedem Aufstieg eine Stufe hinauf — Feudal 1, Ritter 2, Imperial 3.
// Auf der neuen Stufe (1 und höher) läuft der Läufer rund 20 % schneller als
// auf der Wiese, und neue Tritte werden ab der Feudalzeit sofort auf der
// erreichten Stufe geboren.
static void Strassen(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Wege";
    var w = new Welt();
    int vorher = verstoesse.Count;
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);

    var arbeiter = w.Dorfbewohner().ToList();
    if (arbeiter.Count < 1)
    {
        verstoesse.Add($"{wer}: kein Dorfbewohner auf der Karte");
        return;
    }
    var laeufer = arbeiter[0];

    // Drei parallele 11er-Reihen mit freier Startkachel davor und freiem
    // Zielkachel am Ende: die Pfad-Reihe (wird betreten), eine Kontrollreihe
    // (bleibt in der Prüfung unbeteiligt) und eine Neue Reihe (wird erst ab
    // der Feudalzeit betreten).
    int sx = -1, sy = -1;
    string dbg = null;
    for (int y = 0; sy < 0 && y + 5 < w.Map.Height; y++)
        for (int x = 2; x + 10 < w.Map.Width; x++)
        {
            bool d = ReiheFrei(w.Map, x, y, 11) && ReiheFrei(w.Map, x, y + 2, 11) && ReiheFrei(w.Map, x, y + 4, 11);
            if (d)
            {
                for (int ry = 0; d && ry < 3; ry++)
                {
                    int yy = ry * 2;
                    var t = w.Map.GetTile(x - 2, y + yy);
                    d = t != null
                        && w.Map.IsWalkable(x - 2, y + yy)
                        && string.IsNullOrEmpty(t.Building)
                        && t.ResourceType == null
                        && t.Food == FoodSource.None
                        && t.Wear <= 0f;
                    if (!d && dbg == null)
                        dbg = $"({x},{y}) Start({x - 2},{y + yy}): t={(t == null ? "null" : t.Type + " Walk=" + t.Walkable + " B='" + t.Building + "' Res=" + t.ResourceType + " Food=" + t.Food + " Wear=" + t.Wear + " IsW=" + w.Map.IsWalkable(x - 2, y + yy))}";
                }
            }
            if (d)
            {
                sx = x; sy = y;
                break;
            }
        }
    if (sx < 0)
    {
        verstoesse.Add($"{wer}: keine drei parallelen freien 11er-Reihen mit freier Startkachel auf der Karte | {dbg}");
        return;
    }
    int pfadY = sy, refY = sy + 2, neuY = sy + 4;

    // Nebel: die Teststrecken werden für den Spieler bekannt.
    var maske = new char[w.Map.Width * w.Map.Height];
    for (int fx = Math.Max(0, sx - 2); fx < sx + 11 && fx < w.Map.Width; fx++)
        foreach (int ry in new[] { pfadY, refY, neuY })
            maske[ry * w.Map.Width + fx] = '1';
    w.Map.RestoreExplored(0, new string(maske));

    void startRang(int y)
    {
        w.Waehle(new List<Unit> { laeufer });
        if (laeufer.Path == null)
            laeufer.Path = new List<Vector2>();
        else
            laeufer.Path.Clear();
        laeufer.Position = w.Map.GridToWorld(new Vector2(sx - 2, y));
        laeufer.State = UnitState.Idle;
        w.LaufeBis(() => false, 0.2f);   // Zustand setzen lassen
    }

    // Der Läufer läuft von der Startkachel aus die ganze Reihe entlang
    // (Start zwei Kacheln davor, Ziel eine Kachel jenseits des Reihe-Endes,
    // damit jede Kachel der Reihe betreten wird) und liefert die dafür
    // benötigte Zeit in Sekunden.
    float lauf(int y)
    {
        startRang(y);
        var ziel = w.Map.GridToWorld(new Vector2(sx + 10, y));
        w.Linksklick(ziel);
        return w.LaufeBis(() => Vector2.Distance(laeufer.Position, ziel) <= 0.75f * w.Map.TileSize, 60f);
    }

    bool ankam(int y)
        => Vector2.Distance(laeufer.Position, w.Map.GridToWorld(new Vector2(sx + 10, y))) <= 0.75f * w.Map.TileSize;

    // 1) Dunkle Zeit: betretene Reihe und Wiese sind gleich schnell —
    //    ohne Weg-Stufe gibt es keinen Bonus.
    float tWiese = lauf(refY);
    if (!ankam(refY))
    {
        verstoesse.Add($"{wer}: der Läufer kam auf der Kontrollreihe gar nicht an");
        return;
    }
    float tPfadDunkel = lauf(pfadY);
    if (!ankam(pfadY))
    {
        verstoesse.Add($"{wer}: der Läufer kam auf der Pfadreihe gar nicht an");
        return;
    }
    if (Math.Abs(tPfadDunkel - tWiese) > 0.10f * tWiese)
        verstoesse.Add($"{wer}: Dunkle Zeit — betretene Reihe {tPfadDunkel:0.00} s gegen {tWiese:0.00} s Wiese, erwartet gleich schnell");
    // Ein echter Trampelpfad entsteht erst durch viele Gänge (C16: ROAD_WEAR_MIN, sechs Tritte;
    // dazwischen wächst das Gras nach, also ein paar mehr) - die Pfadreihe so oft gehen, bis sie
    // die Schwelle erreicht, höchstens zwölfmal; die Kontrollreihe bleibt bei einem Gang
    var pfadkachel = w.Map.GetTile(sx + 5, pfadY);
    float schwelle = AgeOfEvolutions.Core.Data.TileMap.ROAD_WEAR_MIN - 0.001f;
    int gaenge = 1;
    while (gaenge < 12 && Enumerable.Range(sx, 10).Any(x => w.Map.GetTile(x, pfadY).Wear < schwelle))
    {
        lauf(pfadY);
        gaenge++;
    }
    if (pfadkachel.Wear < schwelle)
        verstoesse.Add($"{wer}: nach {gaenge} Gängen ist die Reihe kein Trampelpfad (Wear {pfadkachel.Wear:0.00})");
    if (pfadkachel.RoadLevel != 0)
        verstoesse.Add($"{wer}: Dunkle Zeit — der Pfad hat Stufe {pfadkachel.RoadLevel}, erwartet 0");

    // 2) Aufstieg auf die Feudalzeit: die Trampelpfade werden zu Feldwegen.
    //    Der Aufstieg läuft über den Bildschirm (UpdateAges meldet das neue
    //    Zeitalter und hebt die Pfade auf die neue Stufe).
    foreach (var r in new[] { Resource.Wood, Resource.Stone, Resource.Gold, Resource.Food })
        w.P1.Resources.Add(r, 20000);
    var ages = w.P1.Ages;
    ages.TryStart(w.P1.Resources);
    w.Call("UpdateAges", 2000f);
    if (ages.Current != Age.Feudal)
    {
        verstoesse.Add($"{wer}: Aufstieg auf die Feudalzeit im Test gescheitert (jetzt {ages.Current})");
        return;
    }
    for (int x = sx; x < sx + 10; x++)
        if (w.Map.GetTile(x, pfadY).RoadLevel != 1)
        {
            verstoesse.Add($"{wer}: nach dem Aufstieg ist Kachel ({x},{pfadY}) Stufe {w.Map.GetTile(x, pfadY).RoadLevel}, erwartet 1");
            return;
        }
    // Ein einzelner Gang macht keinen Weg (C16): die Kontrollreihe bleibt Wiese
    if (w.Map.GetTile(sx + 5, refY).RoadLevel != 0)
        verstoesse.Add($"{wer}: die nur einmal begangene Kontrollreihe wurde beim Aufstieg Weg (Stufe {w.Map.GetTile(sx + 5, refY).RoadLevel})");
    // Die unbetretene Reihe bleibt Wiese - nur ein Weg vom Stadtzentrum zum Wegenetz (C16)
    // darf sie beim Aufstieg kreuzen, also höchstens ein, zwei Kacheln
    int neuWege = Enumerable.Range(sx, 11).Count(x => w.Map.GetTile(x, neuY).RoadLevel != 0);
    if (neuWege > 2)
        verstoesse.Add($"{wer}: unbetretene Reihe hat nach dem Aufstieg {neuWege} Wegkacheln, erwartet höchstens 2");

    // 3) Auf dem Feldweg läuft der Läufer rund 20 % schneller als auf der Wiese.
    float tFeldweg = lauf(pfadY);
    if (tFeldweg >= 0.92f * tWiese)
        verstoesse.Add($"{wer}: Feudalzeit — Feldweg {tFeldweg:0.00} s gegen {tWiese:0.00} s Wiese, erwartet rund 20 % schneller");
    if (tFeldweg <= 0.70f * tWiese)
        verstoesse.Add($"{wer}: Feudalzeit — Feldweg {tFeldweg:0.00} s ist unverhältnismäßig schnell (Wiese {tWiese:0.00} s)");

    // 4) Neue Tritte in der Feudalzeit: ein Gang macht noch keinen Weg und keinen Bonus; nach
    //    sechs Gängen ist die Reihe Weg (Stufe 1), und der siebte Gang ist rund 20 % schneller.
    float tNeuErst = lauf(neuY);
    var neuekachel = w.Map.GetTile(sx + 5, neuY);
    if (neuekachel.RoadLevel != 0)
        verstoesse.Add($"{wer}: nach einem Gang in der Feudalzeit ist die neue Reihe schon Weg (Stufe {neuekachel.RoadLevel})");
    if (Math.Abs(tNeuErst - tWiese) > 0.10f * tWiese)
        verstoesse.Add($"{wer}: erster Gang über die neue Reihe {tNeuErst:0.00} s gegen {tWiese:0.00} s Wiese, erwartet gleich schnell");
    int neuGaenge = 1;
    while (neuGaenge < 12 && Enumerable.Range(sx, 10).Any(x => w.Map.GetTile(x, neuY).RoadLevel < 1))
    {
        lauf(neuY);
        neuGaenge++;
    }
    if (neuekachel.RoadLevel != 1)
        verstoesse.Add($"{wer}: nach {neuGaenge} Gängen in der Feudalzeit ist die neue Reihe Stufe {neuekachel.RoadLevel}, erwartet 1");
    float tNeu = lauf(neuY);
    if (tNeu >= 0.92f * tWiese)
        verstoesse.Add($"{wer}: neuer Weg {tNeu:0.00} s — nicht rund 20 % schneller als die Wiese ({tWiese:0.00} s)");
    if (tNeu <= 0.70f * tWiese)
        verstoesse.Add($"{wer}: neuer Weg {tNeu:0.00} s — unverhältnismäßig schnell (Wiese {tWiese:0.00} s)");

    // 5) Jede weitere Zeit hebt die Stufen an: Ritterzeit 2, Imperialzeit 3.
    foreach (var stufe in new (Age Zeitalter, int Stufe)[]
    {
        (Age.Castle, 2), (Age.Imperial, 3),
    })
    {
        foreach (var r in new[] { Resource.Wood, Resource.Stone, Resource.Gold, Resource.Food })
            w.P1.Resources.Add(r, 20000);
        ages.TryStart(w.P1.Resources);
        w.Call("UpdateAges", 2000f);
        if (ages.Current != stufe.Zeitalter)
        {
            verstoesse.Add($"{wer}: Aufstieg auf {stufe.Zeitalter} im Test gescheitert (jetzt {ages.Current})");
            return;
        }
        for (int x = sx; x < sx + 10; x++)
            if (w.Map.GetTile(x, pfadY).RoadLevel != stufe.Stufe)
            {
                verstoesse.Add($"{wer}: {stufe.Zeitalter} — Kachel ({x},{pfadY}) ist Stufe {w.Map.GetTile(x, pfadY).RoadLevel}, erwartet {stufe.Stufe}");
                return;
            }
        if (w.Map.GetTile(sx + 5, neuY).RoadLevel != stufe.Stufe)
            verstoesse.Add($"{wer}: {stufe.Zeitalter} — neue Reihe ist Stufe {w.Map.GetTile(sx + 5, neuY).RoadLevel}, erwartet {stufe.Stufe}");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Dunkle Zeit {tWiese:0.0} / {tPfadDunkel:0.0} s gleich schnell, "
                          + $"Pfad nach {gaenge} Gängen, Feldweg {tFeldweg:0.0} s (~20 % schneller), ein Gang kein Weg "
                          + $"({tNeuErst:0.0} s), nach {neuGaenge} Gängen Weg ({tNeu:0.0} s), Stufen 1 → 2 → 3 gestiegen");
}

// Boden im Nebel (G14). Der Nutzer (2026-10-16): „Sichtbares gelende verändert den gras typ
// obwohl man niemanden dort sieht. Das sollte nicht sein. Auch wenn tiere durchlaufen die man
// nicht sieht sollte sich das Gras nicht ändern.“ Das Lebendbild des Bodenshaders (und die
// Büschel des hohen Grases) zeigt im Nebel den zuletzt gesehenen Stand: ein Trampelpfad, ein
// Weg oder ein Tier dort ändert nichts, bis wieder jemand hinsieht - dann sofort.
static void NebelBoden(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Boden im Nebel";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
    w.Call("UpdateGroundMemory", true);
    var daten = (Color[])w.Get("_groundLiveData");
    if (daten == null || daten.Length != w.Map.Width * w.Map.Height)
    {
        verstoesse.Add($"{wer}: UpdateGroundMemory legt kein Lebendbild in Kartengröße an");
        return;
    }
    float hoch(int x, int y) => (float)w.Call("TallGrassAt", x, y);
    float gesehen(int x, int y) => (float)w.Call("SeenTallGrassAt", x, y);

    // Zwei Wiesenkacheln mit hohem Gras im Nebel (A, B) und eine in Sicht (C)
    (int X, int Y)? suche(bool sichtbar, (int X, int Y)? ausser = null)
    {
        for (int x = 2; x < w.Map.Width - 2; x++)
            for (int y = 2; y < w.Map.Height - 2; y++)
            {
                var t = w.Map.GetTile(x, y);
                if (t.Type == TileType.Grassland && string.IsNullOrEmpty(t.Building) && t.Food == FoodSource.None
                    && t.ResourceType == null && t.Wear <= 0f && t.RoadLevel == 0 && hoch(x, y) > 0.3f
                    && w.Map.IsTileVisible(x, y, 0) == sichtbar && (x, y) != ausser
                    && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y)))
                    return (x, y);
            }
        return null;
    }
    if (suche(false) is not { } a || suche(false, a) is not { } b || suche(true) is not { } c)
    {
        Console.WriteLine($"      {wer}: keine passenden Kacheln mit hohem Gras - übersprungen");
        return;
    }
    int idx((int X, int Y) k) => k.Y * w.Map.Width + k.X;
    var aVorher = daten[idx(a)];
    float aHochVorher = gesehen(a.X, a.Y);
    if (Math.Abs(aHochVorher - aVorher.A / 255f) > 0.001f || aHochVorher <= 0.3f)
        verstoesse.Add($"{wer}: SeenTallGrassAt {aHochVorher:0.00} passt nicht zum Lebendbild ({aVorher.A / 255f:0.00})");

    // Im Nebel geschieht etwas: ein unsichtbarer Gegner tritt einen Pfad aus, ein Tier zieht
    // durch, ein Weg entsteht - und in Sicht wird ebenfalls getreten
    for (int i = 0; i < 25; i++)
    {
        w.Map.Trample(a.X, a.Y);
        w.Map.Trample(b.X, b.Y);
        w.Map.Trample(c.X, c.Y);
    }
    w.Map.GetTile(a.X, a.Y).Food = FoodSource.Sheep;
    w.Map.GetTile(b.X, b.Y).RoadLevel = 1;
    w.Call("UpdateGroundMemory", false);
    daten = (Color[])w.Get("_groundLiveData");
    if (daten[idx(a)] != aVorher)
        verstoesse.Add($"{wer}: im Nebel änderte sich der Boden bei {a} (Pfad und Tier): {aVorher} -> {daten[idx(a)]}");
    if (Math.Abs(gesehen(a.X, a.Y) - aHochVorher) > 0.001f)
        verstoesse.Add($"{wer}: im Nebel wichen die Grasbüschel bei {a} dem unsichtbaren Tier ({aHochVorher:0.00} -> {gesehen(a.X, a.Y):0.00})");
    if (daten[idx(b)].R > 10)
        verstoesse.Add($"{wer}: im Nebel erschien bei {b} ein Trampelpfad (rot {daten[idx(b)].R})");
    // Die Wegkarte (C16) merkt sich ebenfalls nur das Gesehene
    var wegkarte = (Color[])w.Get("_roadMapData");
    if (wegkarte == null || wegkarte[idx(b)].R > 10)
        verstoesse.Add($"{wer}: im Nebel erschien bei {b} ein Weg in der Wegkarte");
    if (daten[idx(c)].R < 200)
        verstoesse.Add($"{wer}: in Sicht wurde der Trampelpfad bei {c} nicht nachgezogen (rot {daten[idx(c)].R})");

    // Jemand sieht hin: dann gilt sofort der Ist-Zustand
    var spaeher = w.Dorfbewohner().First();
    spaeher.Position = w.Map.GridToWorld(new Vector2(a.X + 1, a.Y));
    w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
    if (!w.Map.IsTileVisible(a.X, a.Y, 0))
    {
        verstoesse.Add($"{wer}: der Dorfbewohner neben {a} sieht die Kachel nicht - Prüfung unmöglich");
        return;
    }
    w.Call("UpdateGroundMemory", false);
    daten = (Color[])w.Get("_groundLiveData");
    if (daten[idx(a)].R < 200 || daten[idx(a)].A > 5 || gesehen(a.X, a.Y) > 0.02f)
        verstoesse.Add($"{wer}: in Sicht zeigt {a} den Pfad und das Tier nicht (rot {daten[idx(a)].R}, Gras {daten[idx(a)].A})");

    // Ein Komplettabgleich (Spielbeginn, Spielstand laden) nimmt auch den Nebel mit
    if (!w.Map.IsTileVisible(b.X, b.Y, 0))
    {
        w.Call("UpdateGroundMemory", true);
        daten = (Color[])w.Get("_groundLiveData");
        wegkarte = (Color[])w.Get("_roadMapData");
        if (wegkarte[idx(b)].R < 250)
            verstoesse.Add($"{wer}: UpdateGroundMemory(true) übernimmt den Weg im Nebel bei {b} nicht in die Wegkarte");
        // Unter einem Weg nur niedergetretenes Gras (rot höchstens 0,35), keine nackte Erde (C16)
        if (daten[idx(b)].R > 92 || daten[idx(b)].R < 80)
            verstoesse.Add($"{wer}: unter dem Weg bei {b} steht rot {daten[idx(b)].R} im Lebendbild, erwartet 0,35 (~89)");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Pfad, Tier und Weg im Nebel unsichtbar ({a}, {b}), in Sicht sofort ({c}), "
                          + "beim Hinsehen nachgezogen, Komplettabgleich nimmt den Nebel mit");
}

// Animationen (A1-A3). Der Nutzer (2026-10-17): „ich würde noch gerne mehr Animationen im Game
// haben. Zum Beispiel wenn ein Gebäude zerstört wird soll das animiert werden. Wenn ein Geäude
// erstellt wird sollten ebenfalls 3-4 Darstellung sich im Bau befindliches Gebäude Dargestellt
// werden. Zudem soll man die Pfeile der Bogenschützen sehen.“ Ohne Grafik prüfbar ist die Logik:
// die Bauphasen, die Einsturz-Liste und wann ein Pfeil fliegt; wie es aussieht, zeigen Fotos.
static object Feldwert(object obj, string name)
    => obj.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance).GetValue(obj);

// Bauphasen (A1): vier Phasen zu je einem Viertel des Baufortschritts
static void Bauphasen(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Bauphasen";
    int vorher = verstoesse.Count;
    var phase = typeof(RTSGameplayScreen).GetMethod("ConstructionStage", BindingFlags.NonPublic | BindingFlags.Static);
    foreach (var (p, soll) in new[] { (0f, 0), (0.1f, 0), (0.249f, 0), (0.25f, 1), (0.49f, 1), (0.5f, 2), (0.74f, 2), (0.75f, 3), (0.99f, 3), (1f, 3) })
    {
        int ist = (int)phase.Invoke(null, new object[] { p });
        if (ist != soll)
            verstoesse.Add($"{wer}: Fortschritt {p:0.000} ergibt Phase {ist}, erwartet {soll}");
    }
    // Ohne geladene Bilder (kein Grafikgerät) gibt es kein Gebäudebild - dann der gezeichnete Bauplatz
    var w = new Welt();
    var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
    if (w.Call("BuildingSpriteOf", tc) != null)
        verstoesse.Add($"{wer}: BuildingSpriteOf liefert ohne geladene Bilder ein Bild");
    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: 0 bis 24 % abgesteckt, ab 25 % Fundament, ab 50 % Rohbau, ab 75 % fast fertig");
}

// Einsturz (A2): ein zerstörtes Gebäude verschwindet aus der Spiellogik sofort, die Animation
// merkt sich Lage und Größe und altert mit der Spielschleife, bis die Trümmer vergangen sind
static void Einsturz(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Einsturz";
    int vorher = verstoesse.Count;
    var w = new Welt();
    var liste = (System.Collections.IList)w.Get("_collapses");
    var platz = w.FreieKachel(w.Dorfbewohner().First(), 6);
    var haus = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 1, 2);
    w.Call("DestroyBuilding", haus);
    if (w.Map.Buildings.Contains(haus))
        verstoesse.Add($"{wer}: das zerstörte Haus steht noch auf der Karte");
    if (liste.Count != 1)
    {
        verstoesse.Add($"{wer}: nach DestroyBuilding {liste.Count} Einstürze, erwartet einer");
        return;
    }
    var c = liste[0];
    var lage = ((int)Feldwert(c, "X"), (int)Feldwert(c, "Y"), (int)Feldwert(c, "Width"), (int)Feldwert(c, "Height"));
    if (lage != (haus.X, haus.Y, haus.Width, haus.Height) || (float)Feldwert(c, "Age") != 0f)
        verstoesse.Add($"{wer}: Einsturz bei {lage}, Alter {Feldwert(c, "Age")}, erwartet ({haus.X}, {haus.Y}, {haus.Width}, {haus.Height}) und 0");
    // Die Spielschleife lässt ihn altern
    w.LaufeBis(() => false, 2f);
    float alter = (float)Feldwert(c, "Age");
    if (Math.Abs(alter - 2f) > 0.05f)
        verstoesse.Add($"{wer}: nach 2 s Spielschleife ist der Einsturz {alter:0.00} s alt");
    // Trümmer bleiben RUBBLE_SECONDS, dann ist er fort
    float trummer = (float)typeof(RTSGameplayScreen).GetField("RUBBLE_SECONDS", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null);
    w.Call("UpdateEffects", trummer - 2f - 0.5f);
    if (liste.Count != 1)
        verstoesse.Add($"{wer}: die Trümmer verschwanden vor {trummer} s");
    w.Call("UpdateEffects", 1f);
    if (liste.Count != 0)
        verstoesse.Add($"{wer}: nach {trummer} s liegen die Trümmer noch");
    // Eine Mauer stürzt genauso ein, zwei Gebäude zugleich je für sich
    var a = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 1, 2);
    var b2 = w.Map.AddBuilding((int)platz.X + 3, (int)platz.Y, "Palisadenmauer", 1, 1);
    w.Call("DestroyBuilding", a);
    w.Call("UpdateEffects", 1f);
    w.Call("DestroyBuilding", b2);
    if (liste.Count != 2 || (float)Feldwert(liste[0], "Age") != 1f || (float)Feldwert(liste[1], "Age") != 0f)
        verstoesse.Add($"{wer}: zwei Einstürze nacheinander: {liste.Count} in der Liste, Alter falsch");
    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Haus sofort fort, Einsturz an seiner Stelle, altert mit der Spielschleife, Trümmer {trummer} s");
}

// Schlagschatten (C7): HalfAlpha, BakeShadowMask und ShadowDest rechnen ohne Grafik. Die
// Maske wird gegen eine zweite Umsetzung desselben Vertrags verglichen (MaskeNachVertrag),
// dazu die Eigenschaften, die man im Bild sieht: der Schatten hängt am Fuß, fällt nach
// rechts vorn (Vorbild errors/Schatten.jpg), und wo sich Teile decken,
// wird es nicht dunkler. Wo die Schatten
// gezeichnet werden, prüft checks/c7_schatten.py.
static void Schatten(List<string> verstoesse)
{
    const string wer = "Schlagschatten";
    int vorher = verstoesse.Count;
    MethodInfo Statisch(string name) => typeof(RTSGameplayScreen).GetMethod(name,
        BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException($"statische Methode RTSGameplayScreen.{name} nicht gefunden - umbenannt?");
    float Wert(string name) => Convert.ToSingle(typeof(RTSGameplayScreen).GetField(name,
        BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)
        ?? throw new InvalidOperationException($"Konstante RTSGameplayScreen.{name} nicht gefunden"));
    var halb = Statisch("HalfAlpha");
    var backen = Statisch("BakeShadowMask");
    var ziel = Statisch("ShadowDest");
    float skew = Wert("SHADOW_SKEW"), flat = Wert("SHADOW_FLATTEN"), depth = Wert("SHADOW_DEPTH");
    int soft = (int)Wert("SHADOW_SOFT");

    byte[] Halb(Color[] p, int w, int h, bool flip, int hidden)
        => (byte[])halb.Invoke(null, new object[] { p, w, h, flip, hidden })!;
    (byte[] Maske, int Breite, int Hoehe) Backen(byte[] a, int w, int h, bool contour)
    {
        var args = new object[] { a, w, h, contour, 0, 0 };
        var m = (byte[])backen.Invoke(null, args)!;
        return (m, (int)args[4], (int)args[5]);
    }

    // Zweite Umsetzung des Vertrags von BakeShadowMask
    (byte[] Maske, int Breite, int Hoehe) MaskeNachVertrag(byte[] a, int w, int h, bool contour)
    {
        int sw = w + (int)MathF.Ceiling(h * skew), sh = h + (int)MathF.Ceiling(h * flat + w * depth / 2f) + 2 * soft;
        var hart = new bool[sw * sh];
        bool Deckt(int x, int y) => a[y * w + x] >= 128;
        int Boden(int x)
        {
            for (int y = h - 1; y >= 0; y--)
                if (Deckt(x, y))
                    return y;
            return -1;
        }
        if (contour)
        {
            // Bodenlinie: vom tiefsten Punkt nach außen höchstens ein Punkt Anstieg je Spalte
            var g = new int[w];
            for (int x = 0; x < w; x++)
                g[x] = Boden(x);
            int tiefste = g.Max(), fuss = Array.IndexOf(g, tiefste);
            for (int x = fuss + 1, vor = fuss; x < w && tiefste >= 0; x++)
            {
                if (g[x] < 0)
                    continue;
                g[x] = Math.Max(g[x], g[vor] - (x - vor));
                vor = x;
            }
            for (int x = fuss - 1, vor = fuss; x >= 0 && tiefste >= 0; x--)
            {
                if (g[x] < 0)
                    continue;
                g[x] = Math.Max(g[x], g[vor] - (vor - x));
                vor = x;
            }
            bool Zaehlt(int x, int y) => y <= g[x] && Deckt(x, y);
            (int X, int Y) Fall(int x, int y)
            {
                int b = g[x], hh = b - y;
                return (x + (int)(hh * skew), b + (int)(hh * flat));
            }
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    if (!Zaehlt(x, y))
                        continue;
                    var (ax, ay) = Fall(x, y);
                    hart[ay * sw + ax] = true;
                    if (x + 1 >= w || !Zaehlt(x + 1, y))
                        continue;
                    var (bx, by) = Fall(x + 1, y);
                    int steps = Math.Max(Math.Abs(bx - ax), Math.Abs(by - ay));
                    for (int k = 1; k < steps; k++)
                        hart[(ay + (by - ay) * k / steps) * sw + ax + (bx - ax) * k / steps] = true;
                }
            }
        }
        else
        {
            int tief = -1;
            for (int x = 0; x < w; x++)
                tief = Math.Max(tief, Boden(x));
            for (int y = 0; y <= tief; y++)
            {
                int l = -1, r = -1;
                for (int x = 0; x < w; x++)
                {
                    if (!Deckt(x, y))
                        continue;
                    if (l < 0)
                        l = x;
                    r = x;
                }
                if (l < 0)
                    continue;
                int hh = tief - y;
                float cx = (l + r + 1) / 2f + hh * skew, cy = tief + 0.5f + hh * flat;
                float rx = (r - l + 1) / 2f, ry = Math.Max(0.5f, rx * depth);
                for (int py = 0; py < sh; py++)
                {
                    float dy = (py + 0.5f - cy) / ry;
                    if (dy * dy > 1f)
                        continue;
                    float half = rx * MathF.Sqrt(1f - dy * dy);
                    int x0 = Math.Max(0, (int)MathF.Ceiling(cx - half - 0.5f));
                    int x1 = Math.Min(sw - 1, (int)MathF.Floor(cx + half - 0.5f));
                    for (int px = x0; px <= x1; px++)
                        hart[py * sw + px] = true;
                }
            }
        }
        int n = 2 * soft + 1;
        var zeile = new int[sw * sh];
        for (int y = 0; y < sh; y++)
            for (int x = 0; x < sw; x++)
            {
                int s = 0;
                for (int k = -soft; k <= soft; k++)
                    if (x + k >= 0 && x + k < sw && hart[y * sw + x + k])
                        s += 255;
                zeile[y * sw + x] = s / n;
            }
        var m = new byte[sw * sh];
        for (int y = 0; y < sh; y++)
            for (int x = 0; x < sw; x++)
            {
                int s = 0;
                for (int k = -soft; k <= soft; k++)
                    if (y + k >= 0 && y + k < sh)
                        s += zeile[(y + k) * sw + x];
                m[y * sw + x] = (byte)(s / n);
            }
        return (m, sw, sh);
    }

    // Formen: ein Pfahl, ein Baum (Stamm und Krone), eine Mauer mit schräger Unterkante,
    // ein leeres Bild und Zufallsflecken
    byte[] Bild(int w, int h, Func<int, int, bool> deckt)
    {
        var a = new byte[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                a[y * w + x] = deckt(x, y) ? (byte)255 : (byte)0;
        return a;
    }
    var formen = new List<(string Name, byte[] A, int W, int H)>
    {
        ("Pfahl", Bild(6, 30, (x, y) => x == 2), 6, 30),
        ("Baum", Bild(24, 40, (x, y) => (x >= 11 && x <= 12 && y >= 18) || ((x - 12) * (x - 12) + (y - 10) * (y - 10) <= 81)), 24, 40),
        ("Mauer", Bild(20, 24, (x, y) => y >= 4 && y <= 14 + x / 3), 20, 24),
        ("Dach", Bild(24, 24, (x, y) => (x <= 9 && y >= 6 && y <= 20) || (x <= 15 && y >= 3 && y <= 6) || (x >= 18 && x <= 19 && y >= 1 && y <= 12)), 24, 24),
        ("leer", new byte[8 * 8], 8, 8),
        ("breite Krone", Bild(40, 50, (x, y) => (x >= 19 && x <= 20 && y >= 25) || ((x - 20) * (x - 20) + (y - 12) * (y - 12) <= 324)), 40, 50),
    };
    // Die Grenze: Deckkraft 128 deckt, 127 nicht
    byte[] Pfahl(byte deckkraft) => Bild(6, 30, (x, y) => x == 2).Select(v => v > 0 ? deckkraft : (byte)0).ToArray();
    formen.Add(("Pfahl mit A 128", Pfahl(128), 6, 30));
    formen.Add(("Pfahl mit A 127", Pfahl(127), 6, 30));
    var zufall = new Random(7);
    for (int i = 0; i < 4; i++)
    {
        int w = 10 + zufall.Next(20), h = 10 + zufall.Next(20);
        var a = new byte[w * h];
        for (int k = 0; k < a.Length; k++)
            a[k] = (byte)zufall.Next(256);
        formen.Add(($"Zufall {i}", a, w, h));
    }
    foreach (var (name, a, w, h) in formen)
    {
        foreach (bool contour in new[] { true, false })
        {
            string art = contour ? "Kontur" : "Körper";
            var (ist, iw, ih) = Backen(a, w, h, contour);
            var (soll, sw, sh) = MaskeNachVertrag(a, w, h, contour);
            if (iw != sw || ih != sh || ist.Length != soll.Length)
            {
                verstoesse.Add($"{wer}: {name} ({art}) Maske {iw} x {ih}, {ist.Length} Punkte - erwartet {sw} x {sh}, {soll.Length}");
                continue;
            }
            int abweichend = 0, erste = -1;
            for (int k = 0; k < ist.Length; k++)
            {
                if (ist[k] == soll[k])
                    continue;
                abweichend++;
                if (erste < 0)
                    erste = k;
            }
            if (abweichend > 0)
                verstoesse.Add($"{wer}: {name} ({art}) {abweichend} Maskenpunkte weichen ab, erster bei x {erste % sw}, y {erste / sw}: {ist[erste]} statt {soll[erste]}");
        }
    }

    // Was man sieht: der Pfahlschatten hängt am Fuß und endet rechts vorn (Vorbild errors/Schatten.jpg)
    foreach (bool contour in new[] { true, false })
    {
        var (m, sw, sh) = Backen(Bild(6, 30, (x, y) => x == 2), 6, 30, contour);
        string art = contour ? "Kontur" : "Körper";
        if (m[29 * sw + 2] == 0)
            verstoesse.Add($"{wer}: Pfahl ({art}) ohne Schatten an seinem Fuß (x 2, y 29) - der Schatten muss am Objekt hängen");
        int spitzeX = 2 + (int)(29 * skew), spitzeY = 29 + (int)(29 * flat);
        if (spitzeY >= sh || m[spitzeY * sw + spitzeX] == 0)
            verstoesse.Add($"{wer}: Pfahl ({art}): die Spitze wirft keinen Schatten bei x {spitzeX}, y {spitzeY} (rechts vorn)");
        if (m[29 * sw + 0] != 0 || m[27 * sw + 2] != 0 || m[0 * sw + 2] != 0)
            verstoesse.Add($"{wer}: Pfahl ({art}): Schatten links vom Fuß oder über ihm - er fällt nur nach rechts vorn");
    }
    // Ein Dachüberstand steht auf der Wand, nicht auf dem Boden: sein Schatten fällt von dort
    // nach rechts vorn, kein Keil nach oben (Nutzer 2026-10-22, errors/rot markierter fehler.png)
    {
        var dach = Bild(24, 24, (x, y) => (x <= 9 && y >= 6 && y <= 20) || (x <= 15 && y >= 3 && y <= 6));
        var (m, sw, sh) = Backen(dach, 24, 24, true);
        int oben = 0;
        for (int y = 0; y <= 9; y++)
            for (int x = 10; x < sw; x++)
                if (m[y * sw + x] > 0)
                    oben++;
        if (oben > 0)
            verstoesse.Add($"{wer}: Dachüberstand wirft {oben} Schattenpunkte nach oben (x ab 10, y bis 9) - er steht auf der Wand, nicht auf dem Boden");
    }
    // Kein Kronenschatten wird unten abgeschnitten: die Maske reicht unter jede Ellipse samt
    // weichem Rand (Nutzer 2026-10-22, errors/Schatten ist hier scharf abgeschnitten.png)
    foreach (var (name, a, w, h) in formen)
    {
        var (_, _, ih) = Backen(a, w, h, false);
        int tief = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (a[y * w + x] >= 128)
                    tief = Math.Max(tief, y);
        float unten = 0f;
        for (int y = 0; y <= tief; y++)
        {
            int l = -1, r = -1;
            for (int x = 0; x < w; x++)
            {
                if (a[y * w + x] < 128)
                    continue;
                if (l < 0)
                    l = x;
                r = x;
            }
            if (l >= 0)
                unten = Math.Max(unten, tief + 0.5f + (tief - y) * flat + Math.Max(0.5f, (r - l + 1) / 2f * depth));
        }
        if (tief >= 0 && ih < (int)MathF.Ceiling(unten) + soft)
            verstoesse.Add($"{wer}: {name} (Körper) - die Maske ist {ih} hoch, der Schatten reicht bis {unten:0.0} und wird unten abgeschnitten");
    }
    foreach (var (deckkraft, schatten) in new[] { ((byte)128, true), ((byte)127, false) })
    {
        var (m, _, _) = Backen(Pfahl(deckkraft), 6, 30, false);
        if (m.Any(v => v != 0) != schatten)
            verstoesse.Add($"{wer}: ein Pfahl mit Deckkraft {deckkraft} wirft {(schatten ? "keinen" : "einen")} Schatten - ab 128 deckt ein Punkt");
    }
    // Überlappung macht nicht dunkler: auch ein dicker Block bleibt bei 255
    {
        var (m, _, _) = Backen(Bild(16, 16, (x, y) => true), 16, 16, true);
        if (m.Max() != 255)
            verstoesse.Add($"{wer}: voller Block erreicht {m.Max()} - der Kernschatten muss genau 255 sein");
    }

    // HalfAlpha: größtes A je 2 x 2, ungerade Ränder, Spiegelung, verdeckte Oberkante
    {
        var p = new Color[3 * 3];
        for (int k = 0; k < p.Length; k++)
            p[k] = new Color(0, 0, 0, k * 20);   // A = 0, 20, ... 160
        var a = Halb(p, 3, 3, false, 0);
        var soll = new byte[] { 80, 100, 140, 160 };
        if (!a.SequenceEqual(soll))
            verstoesse.Add($"{wer}: HalfAlpha 3 x 3 ergibt [{string.Join(", ", a)}], erwartet [{string.Join(", ", soll)}]");
        var gespiegelt = Halb(p, 3, 3, true, 0);
        var sollG = new byte[] { 100, 60, 160, 120 };
        if (!gespiegelt.SequenceEqual(sollG))
            verstoesse.Add($"{wer}: HalfAlpha gespiegelt ergibt [{string.Join(", ", gespiegelt)}], erwartet [{string.Join(", ", sollG)}]");
        var verdeckt = Halb(p, 3, 3, false, 2);
        var sollV = new byte[] { 0, 0, 140, 160 };
        if (!verdeckt.SequenceEqual(sollV))
            verstoesse.Add($"{wer}: HalfAlpha mit 2 verdeckten Zeilen ergibt [{string.Join(", ", verdeckt)}], erwartet [{string.Join(", ", sollV)}]");
        // Ungerade verdeckte Oberkante: jede Zeile zählt einzeln, nicht der ganze 2 x 2-Block
        var hoch = new Color[2 * 4];
        for (int k = 0; k < hoch.Length; k++)
            hoch[k] = new Color(0, 0, 0, (k + 1) * 10);   // Zeilen [10, 20], [30, 40], [50, 60], [70, 80]
        foreach (var (verdeckteZeilen, sollU) in new[] { (1, new byte[] { 40, 80 }), (3, new byte[] { 0, 80 }) })
        {
            var ungerade = Halb(hoch, 2, 4, false, verdeckteZeilen);
            if (!ungerade.SequenceEqual(sollU))
                verstoesse.Add($"{wer}: HalfAlpha 2 x 4 mit {verdeckteZeilen} verdeckten Zeilen ergibt [{string.Join(", ", ungerade)}], erwartet [{string.Join(", ", sollU)}] - jede Zeile zählt einzeln");
        }
    }

    // ShadowDest: linke obere Ecke wie das Bild, im Maßstab des Bilds
    {
        var d = (Rectangle)ziel.Invoke(null, new object[] { new Rectangle(100, 50, 64, 80), 256, 320, 200, 160 })!;
        if (d != new Rectangle(100, 50, 100, 80))
            verstoesse.Add($"{wer}: ShadowDest ergibt {d}, erwartet {{X:100 Y:50 Width:100 Height:80}}");
    }

    // Wind (SwayShadowBands): die Bänder liegen auf den Streifen des Baums, decken die
    // ganze Schattenmaske ab, und jede Bänderverschiebung ist die seines Baumstreifens
    {
        var baender = Statisch("SwayShadowBands");
        (int Py0, int Py1, float Hoehenteil)[] Ist(byte[] a, int w, int h, int texH, int s)
            => ((int Py0, int Py1, float Hoehenteil)[])baender.Invoke(null, new object[] { a, w, h, texH, s })!;

        // Zweite Umsetzung des Vertrags von SwayShadowBands
        (int Py0, int Py1, float Hoehenteil)[] Soll(byte[] a, int w, int h, int texH, int s)
        {
            int shadowH = h + (int)MathF.Ceiling(h * flat + w * depth / 2f) + 2 * soft;
            bool deckt(int y)
            {
                for (int x = 0; x < w; x++)
                    if (a[y * w + x] >= 128)
                        return true;
                return false;
            }
            int tief = -1;
            for (int y = h - 1; y >= 0; y--)
            {
                if (deckt(y))
                {
                    tief = y;
                    break;
                }
            }
            int shStrip = texH / s;
            var r = new (int Py0, int Py1, float Hoehenteil)[s];
            for (int i = 0; i < s; i++)
            {
                int oben = i * shStrip, hoehe = i == s - 1 ? texH - oben : shStrip;
                float hh = 1f - (oben + hoehe / 2f) / texH;
                double lo = double.MaxValue, hi = double.MinValue;
                for (int y = oben / 2; y < Math.Min(h, (oben + hoehe + 1) / 2) && y <= tief; y++)
                {
                    if (!deckt(y))
                        continue;
                    double l = -1, rr = -1;
                    for (int x = 0; x < w; x++)
                    {
                        if (a[y * w + x] < 128)
                            continue;
                        if (l < 0) l = x;
                        rr = x;
                    }
                    double cy = tief + 0.5 + (tief - y) * flat;
                    double ry = Math.Max(0.5, (rr - l + 1) / 2.0 * depth);
                    lo = Math.Min(lo, cy - ry);
                    hi = Math.Max(hi, cy + ry);
                }
                if (lo > hi)
                {
                    r[i] = (0, 0, hh);
                    continue;
                }
                r[i] = (Math.Max(0, (int)lo - soft), Math.Min(shadowH, (int)Math.Ceiling(hi) + soft), hh);
            }
            return r;
        }

        foreach (var (name, a, w, h) in formen)
        {
            int texH = 2 * h - 1;   // dann ist (texH + 1) / 2 = h
            foreach (int s in new[] { 4, Wind.TREE_STRIPS })
            {
                var ist = Ist(a, w, h, texH, s);
                var soll = Soll(a, w, h, texH, s);
                if (ist.Length != s)
                {
                    verstoesse.Add($"{wer} ({name}, {s} Streifen): {ist.Length} Bänder, erwartet {s} - je Streifen eines");
                    continue;
                }
                for (int i = 0; i < s; i++)
                {
                    if (ist[i].Py0 != soll[i].Py0 || ist[i].Py1 != soll[i].Py1 ||
                        MathF.Abs(ist[i].Hoehenteil - soll[i].Hoehenteil) > 1e-5f)
                        verstoesse.Add($"{wer} ({name}, {s} Streifen): Band {i} = ({ist[i].Py0}, {ist[i].Py1}, {ist[i].Hoehenteil:0.###}), Vertrag sagt ({soll[i].Py0}, {soll[i].Py1}, {soll[i].Hoehenteil:0.###})");
                    if (ist[i].Py0 < 0 || ist[i].Py1 > h + (int)MathF.Ceiling(h * flat + w * depth / 2f) + 2 * soft || ist[i].Py0 > ist[i].Py1)
                        verstoesse.Add($"{wer} ({name}, {s} Streifen): Band {i} = ({ist[i].Py0}, {ist[i].Py1}) - muss im Schattenbild liegen und nicht leer sein");
                    if (i > 0 && ist[i].Hoehenteil >= ist[i - 1].Hoehenteil)
                        verstoesse.Add($"{wer} ({name}, {s} Streifen): Hoehenteil sinkt nicht ({ist[i - 1].Hoehenteil:0.###} → {ist[i].Hoehenteil:0.###}) - oben muss höher sein als unten");
                }
                if (name == "leer")
                {
                    foreach (var b in ist)
                        if (b.Py0 != b.Py1)
                            verstoesse.Add($"{wer} (leer, {s} Streifen): {b}-Band ist nicht leer - ohne deckende Zeile darf es keinen Schatten geben");
                }
            }
        }

        // Die Bänder decken die ganze Schattenmaske ab (auch den weichen Rand).
        {
            var (name, a, w, h) = formen.First(f => f.Name == "breite Krone");
            int texH = 2 * h - 1;
            int s = Wind.TREE_STRIPS;
            var (maske, _, mh) = Backen(a, w, h, false);
            var ist = Ist(a, w, h, texH, s);
            for (int py = 0; py < mh; py++)
            {
                bool inMaske = false;
                for (int px = 0; px < 1000 && !inMaske; px++)
                    if (px < maske.Length / mh && maske[py * maske.Length / mh + px] > 0)
                        inMaske = true;
                if (!inMaske)
                    continue;
                bool gedeckt = ist.Any(b => b.Py0 <= py && py <= b.Py1);
                if (!gedeckt)
                    verstoesse.Add($"{wer} ({name}): Maske-Zeile {py} liegt in keinem Band - die Bänder decken die Maske nicht ab");
            }
        }

    // Jede Bänderverschiebung ist die des Baumstreifens: Wind.SwayStrips zieht das Bild um
        // sway * Höhe * h^1,5 je Streifen, der Schatten zieht sein Band um genau dasselbe.
        {
            var (name, a, w, h) = formen.First(f => f.Name == "breite Krone");
            int texW = 2 * w - 1, texH = 2 * h - 1;
            var target = new Rectangle(100, 50, 48, texH);
            float sway = 0.03f;
            var ist = Ist(a, w, h, texH, Wind.TREE_STRIPS);
            var streifen = Wind.SwayStrips(target, texW, texH, sway, Wind.TREE_STRIPS).ToList();
            for (int i = 0; i < Wind.TREE_STRIPS; i++)
            {
                if (ist[i].Py0 >= ist[i].Py1)
                    continue;
                float baumVerschiebung = streifen[i].Position.X - target.X;
                float schattenVerschiebung = sway * target.Height * MathF.Pow(ist[i].Hoehenteil, 1.5f);
                if (MathF.Abs(baumVerschiebung - schattenVerschiebung) > 0.01f)
                    verstoesse.Add($"{wer} ({name}): Band {i} rückt um {schattenVerschiebung:0.###}, der Baumstreifen um {baumVerschiebung:0.###} - der Schatten muss mit dem Baum wiegen");
            }
        }
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Maske nach Vertrag ({formen.Count} Formen, Kontur und Körper), hängt am Fuß, fällt nach rechts vorn, HalfAlpha, ShadowDest, Bänder wiegen mit dem Baum");
}

// Feuer und Rauch (A5): Rauchwolken, Flackern, Flammenzungen und Funken rechnen genau nach ihrem
// Vertrag, laufen stetig (kein Sprung, wenn eine Wolke oder ein Funke neu beginnt), und jedes Haus
// und jede Schmiede hat genau einen Kamin (Nutzer 2026-10-20), jede Schmiede eine Feuerstelle
static void FeuerUndRauch(List<string> verstoesse)
{
    const string wer = "Feuer und Rauch";
    int vorher = verstoesse.Count;
    var typ = typeof(RTSGameplayScreen);
    const BindingFlags S = BindingFlags.NonPublic | BindingFlags.Static;
    MethodInfo M(string n) => typ.GetMethod(n, S) ?? throw new InvalidOperationException($"RTSGameplayScreen.{n} nicht gefunden - umbenannt?");
    object K(string n) => typ.GetField(n, S)?.GetValue(null) ?? throw new InvalidOperationException($"RTSGameplayScreen.{n} nicht gefunden - umbenannt?");
    var hash = M("Hash");
    int H(int a, int b, int k) => (int)hash.Invoke(null, new object[] { a, b, k })!;
    object[] Tupel(MethodInfo m, params object[] a)
    {
        var t = (System.Runtime.CompilerServices.ITuple)m.Invoke(null, a)!;
        return Enumerable.Range(0, t.Length).Select(i => t[i]!).ToArray();
    }
    int puffs = (int)K("SMOKE_PUFFS"), zungen = (int)K("FLAME_TONGUES"), funken = (int)K("SPARKS");
    float rauchZeit = (float)K("SMOKE_SECONDS"), steigen = (float)K("SMOKE_RISE"), funkenZeit = (float)K("SPARK_SECONDS");

    // 1. Je Haus und Schmiede genau ein Kamin, das Bild dazu gibt es; jede Schmiede eine Feuerstelle
    var kamine = (System.Collections.IDictionary)K("ChimneyTops");
    var feuerstellen = (System.Collections.IDictionary)K("ForgeFires");
    foreach (var alter in new[] { "dunkel", "feudal", "ritter", "imperial" })
        foreach (var art in new[] { "haus", "schmiede" })
        {
            if (art == "schmiede" && alter == "dunkel")
                continue;   // die Schmiede gibt es erst ab der Feudalzeit
            string bild = $"Gebaeude/{alter}/{art}";
            if (!kamine.Contains(bild) || kamine[bild] is not Vector2)
                verstoesse.Add($"{wer}: {bild} hat nicht genau einen Kamin in ChimneyTops");
            if (!File.Exists($"AgeOfEvolutions/AgeOfEvolutions.Core/Content/{bild}_blau.png"))
                verstoesse.Add($"{wer}: zum Kamin von {bild} fehlt das Bild");
            if (art == "schmiede" && !feuerstellen.Contains(bild))
                verstoesse.Add($"{wer}: {bild} hat keine Feuerstelle in ForgeFires");
        }

    // 2. Rauchwolken genau nach Vertrag
    var wolke = M("SmokePuff");
    foreach (var (t, k, g) in new[] { (0f, 0, 0f), (3.7f, 4, 0.5f), (123.45f, 9, 1f), (17.2f, 2, 0.2f), (4.99f, 0, 0f), (9.3f, 7, 0.8f) })
    {
        float tt = t + k * rauchZeit / puffs;
        int zyklus = (int)MathF.Floor(tt / rauchZeit);
        float alt = tt / rauchZeit - zyklus;
        float r = (H(zyklus, k, 500) % 1000) / 1000f;
        var soll = new Vector2((24f + 80f * g) * alt * alt + MathF.Sin(tt * 1.3f + k * 2.1f) * 8f * alt, -steigen * alt * (1f - 0.3f * g));
        float sollR = (12f + 56f * alt) * (0.85f + 0.3f * r);
        float sollA = 0.55f * Math.Clamp(alt / 0.1f, 0f, 1f) * (1 - alt);
        var ist = Tupel(wolke, t, k, g);
        if (Vector2.Distance((Vector2)ist[0], soll) > 0.01f || Math.Abs((float)ist[1] - sollR) > 0.01f
            || Math.Abs((float)ist[2] - sollA) > 0.001f || Math.Abs((float)ist[3] - alt) > 0.001f)
            verstoesse.Add($"{wer}: SmokePuff({t}, {k}, {g}) = ({ist[0]}, {ist[1]:0.00}, {ist[2]:0.000}, {ist[3]:0.000}), " +
                           $"erwartet ({soll}, {sollR:0.00}, {sollA:0.000}, {alt:0.000})");
    }
    // ... stetig: von Bild zu Bild kein Sprung, auch nicht, wenn eine Wolke neu am Kamin beginnt
    float sprungA = 0f, sprungO = 0f;
    for (int k = 0; k < puffs; k++)
        for (float t = 0f; t < 2f * rauchZeit; t += 1f / 60f)
        {
            var a = Tupel(wolke, t, k, 0.4f);
            var b = Tupel(wolke, t + 1f / 60f, k, 0.4f);
            sprungA = Math.Max(sprungA, Math.Abs((float)a[2] - (float)b[2]));
            if ((float)a[2] > 0.02f && (float)b[2] > 0.02f)
                sprungO = Math.Max(sprungO, Vector2.Distance((Vector2)a[0], (Vector2)b[0]));
        }
    if (sprungA > 0.05f || sprungO > 3f)
        verstoesse.Add($"{wer}: Rauch springt von Bild zu Bild (Deckkraft um {sprungA:0.000}, Lage um {sprungO:0.0} px)");
    // ... die Wolken eines Kamins stehen gestaffelt, Wind treibt sie nach rechts
    var alterJeWolke = Enumerable.Range(0, puffs).Select(k => (float)Tupel(wolke, 7.3f, k, 0f)[3]).OrderBy(a => a).ToList();
    if (alterJeWolke.Zip(alterJeWolke.Skip(1), (a, b) => b - a).Any(d => d < 0.5f / puffs))
        verstoesse.Add($"{wer}: die Rauchwolken steigen nicht gestaffelt auf ({string.Join(", ", alterJeWolke.Select(a => a.ToString("0.00")))})");

    // 3. Flackern genau nach Vertrag, zwischen 0 und 1, und es flackert wirklich
    var flackern = M("FireFlicker");
    float tief = 1f, hoch = 0f;
    for (float t = 0f; t < 10f; t += 0.013f)
    {
        float f = (float)flackern.Invoke(null, new object[] { t })!;
        float soll = Math.Clamp(0.5f + 0.22f * MathF.Sin(t * 11.3f) + 0.16f * MathF.Sin(t * 17.9f + 1.3f) + 0.12f * MathF.Sin(t * 29.1f + 0.7f), 0f, 1f);
        if (Math.Abs(f - soll) > 0.001f)
        {
            verstoesse.Add($"{wer}: FireFlicker({t:0.000}) = {f:0.000}, erwartet {soll:0.000}");
            break;
        }
        tief = Math.Min(tief, f);
        hoch = Math.Max(hoch, f);
    }
    if (tief > 0.2f || hoch < 0.8f)
        verstoesse.Add($"{wer}: das Feuer flackert nur zwischen {tief:0.00} und {hoch:0.00}");

    // 4. Flammenzungen genau nach Vertrag: links nach links, rechts nach rechts, die mittlere am höchsten
    var zunge = M("FlameTongue");
    foreach (float t in new[] { 0f, 0.37f, 5.5f, 41.2f })
        for (int j = 0; j < zungen; j++)
        {
            float s = j / (float)(zungen - 1) - 0.5f;
            float flick = 0.5f + 0.5f * MathF.Sin(t * (8.3f + j * 2.7f) + j * 1.3f);
            var soll = (X: s * 0.75f + MathF.Sin(t * 6.1f + j * 1.9f) * 0.05f, H: (1f - 0.9f * MathF.Abs(s)) * (0.6f + 0.4f * flick),
                        N: s * 0.25f + MathF.Sin(t * 4.7f + j * 2.3f) * 0.12f);
            var ist = Tupel(zunge, t, j);
            if (Math.Abs((float)ist[0] - soll.X) > 0.001f || Math.Abs((float)ist[1] - soll.H) > 0.001f || Math.Abs((float)ist[2] - soll.N) > 0.001f)
                verstoesse.Add($"{wer}: FlameTongue({t}, {j}) = ({ist[0]:0.000}, {ist[1]:0.000}, {ist[2]:0.000}), erwartet ({soll.X:0.000}, {soll.H:0.000}, {soll.N:0.000})");
        }

    // 5. Funken genau nach Vertrag, steigen auf und glimmen nur unterwegs
    var funke = M("Spark");
    foreach (var (t, k) in new[] { (0f, 0), (0.55f, 3), (12.34f, 5), (99.9f, 1) })
    {
        float tt = t + k * 0.37f;
        int zyklus = (int)MathF.Floor(tt / funkenZeit);
        float f = tt / funkenZeit - zyklus;
        int h = H(zyklus, k, 600);
        float r1 = (h % 1000) / 1000f, r2 = ((h >> 10) % 1000) / 1000f;
        var soll = new Vector2((r1 - 0.5f) * 0.6f + MathF.Sin(f * 9f + k) * 0.08f, -f * (0.9f + 0.7f * r2));
        float sollG = (1 - f) * Math.Clamp(f / 0.1f, 0f, 1f);
        var ist = Tupel(funke, t, k);
        if (Vector2.Distance((Vector2)ist[0], soll) > 0.001f || Math.Abs((float)ist[1] - sollG) > 0.001f)
            verstoesse.Add($"{wer}: Spark({t}, {k}) = ({ist[0]}, {ist[1]:0.000}), erwartet ({soll}, {sollG:0.000})");
    }
    float funkenSprung = 0f;
    for (int k = 0; k < funken; k++)
        for (float t = 0f; t < 3f * funkenZeit; t += 1f / 60f)
            funkenSprung = Math.Max(funkenSprung, Math.Abs((float)Tupel(funke, t, k)[1] - (float)Tupel(funke, t + 1f / 60f, k)[1]));
    if (funkenSprung > 0.2f)
        verstoesse.Add($"{wer}: ein Funke blitzt auf statt aufzuglimmen (Glut springt um {funkenSprung:0.00})");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: je Haus und Schmiede ein Kamin, Rauch stetig und gestaffelt, Flackern {tief:0.00} bis {hoch:0.00}, Zungen und Funken nach Vertrag");
}

// Belagerungswaffen im Bild (F15, Nutzer 2026-11-08: „die Belagerungs Waffen werden noch nicht
// Dargestellt im game“): Katapult und Tribok werfen Steine (Arrow.Stone 1 und 2) aus Becher und
// Schlinge, die genau beim Treffer landen; das Wurfbild (SiegeAttackFrame) springt beim Loslassen
// von 3 auf 4, der Rammbock zeigt beim Treffer Bild 5; die Trefferfläche ist so groß wie das Bild.
//
// VERTRAG: typ = typeof(RTSGameplayScreen); statische Methoden per typ.GetMethod(name,
// BindingFlags.NonPublic | BindingFlags.Static) und .Invoke(null, ...), Instanzmethoden per w.Call.
// wer = $"Karte {karte}, Belagerung"; vorher = verstoesse.Count.
// 1. Werte: StoneOf(UnitType) gibt Ram 0, Catapult 1, Trebuchet 2, Archer 0. IsSiegeType(UnitType)
//    ist true für Ram, Catapult, Trebuchet und false für Archer und Villager. StoneFlight(float)
//    gibt für 0f 0.45f, für 200f 1.0f, für 1000f 1.3f (Toleranz 0.001). Jede Abweichung ein Verstoß
//    mit Methode, Eingabe, Ist und Soll.
// 2. Trefferfläche: w = new Welt(); platz = w.FreieKachel(w.Dorfbewohner().First(), 4). Für
//    (UnitType.Ram, 44f), (UnitType.Catapult, 44f), (UnitType.Trebuchet, 72f): u = NeueEinheit(w,
//    typ, 0, platz); r = (Rectangle)UnitWorldRect.Invoke(null, new object[] { u }). Verstoß, wenn
//    |r.Width - breite| > 1 oder |r.Bottom - u.Position.Y| > 1 oder |r.Center.X - u.Position.X| > 1
//    oder r.Height < 30. Dazu ein Archer an platz: Verstoß, wenn sein r.Width >= 30.
// 3. Katapult auf ein Haus: w = new Welt(); pfeile = (System.Collections.IList)w.Get("_arrows");
//    platz = w.FreieKachel(w.Dorfbewohner().First(), 6); haus = w.Map.AddBuilding((int)platz.X,
//    (int)platz.Y, "Haus", 1, 2); kat = NeueEinheit(w, UnitType.Catapult, 0, new Vector2(platz.X - 4,
//    platz.Y + 1)) - links vom Haus; ist dort kein Platz (platz.X - abstand < 1, das Haus steht am
//    linken Kartenrand), rechts davon: new Vector2(platz.X + 1 + abstand, platz.Y + 1) (abstand 4
//    beim Katapult, 6 beim Tribok, 1 beim Rammbock); w.Call("AttackBuilding", new List<Unit> { kat }, haus); mitte = new Vector2(
//    (haus.X + 1f) * 32f, (haus.Y + 1f) * 32f - 32f * 0.4f). w.LaufeBis(..., 40f), Abbruch bei 3
//    Treffern; je Aufruf (Zähler tick, int voriges = -1):
//    - bild = (int)w.Call("SiegeAttackFrame", kat); ist (bool)w.Call("IsStriking", kat), kommt bild
//      in das HashSet<int> gesehen;
//    - jeder neue Eintrag a in pfeile (HashSet<object> bekannt): (int)Feldwert(a, "Stone") muss 1
//      sein; von = (Vector2)Feldwert(a, "From") mit von.Y <= kat.Position.Y - 30 und
//      |von.X - kat.Position.X| <= 30; (Vector2)Feldwert(a, "To") höchstens 1 px von mitte; bild == 4
//      und voriges == 3. Jede verletzte Bedingung ein Verstoß, je Bedingung höchstens einer;
//    - jeder bekannte Eintrag, der nicht mehr in pfeile steht: tick in landungen (und aus der
//      Beobachtung nehmen); sinkt haus.Health gegenüber dem vorigen Aufruf: tick in treffer;
//    - am Ende des Aufrufs voriges = bild.
//    Danach: weniger als 2 Treffer → Verstoß „Testaufbau“; jeder Treffer braucht eine Landung mit
//    |Landung - Treffer| <= 1, sonst ein Verstoß; fehlt in gesehen eines der Bilder 0 bis 7: ein
//    Verstoß mit den fehlenden.
// 4. Tribok auf ein Haus: wie 3, eigene Welt, UnitType.Trebuchet an new Vector2(platz.X - 6,
//    platz.Y + 1), Abbruch beim ersten Treffer (er reißt das Haus mit einem Wurf ein). Jeder Stein
//    mit Stone == 2 und von.Y <= tri.Position.Y - 40, sonst ein Verstoß. Kein Stein → Verstoß;
//    kein Treffer → „Testaufbau“ (EIN Treffer genügt). Jeder Treffer braucht eine Landung wie in 3.
//    Wurfbild 4/3 und die Bilder 0 bis 7 prüft der Tribok NICHT.
// 5. Rammbock auf ein Haus: wie 3, eigene Welt, UnitType.Ram an new Vector2(platz.X - 1, platz.Y + 1),
//    Abbruch bei 3 Treffern. Je Aufruf bild = SiegeAttackFrame(ram), bei IsStriking in gesehen;
//    sinkt haus.Health in diesem Aufruf, muss bild 5 sein (sonst ein Verstoß, höchstens einer);
//    pfeile.Count muss immer 0 sein (sonst ein Verstoß). Weniger als 2 Treffer → „Testaufbau“;
//    fehlt in gesehen eines der Bilder 0 bis 7: ein Verstoß. Der Rammbock wirft nichts - die
//    Prüfung „jeder Treffer braucht eine Landung“ aus 3 gilt für ihn NICHT.
// 6. Ist verstoesse.Count == vorher: Console.WriteLine($"  ok  {wer}: ...") mit Zahl der Steine und
//    Treffer je Gerät.
static void Belagerung(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Belagerung";
    var vorher = verstoesse.Count;
    var typ = typeof(RTSGameplayScreen);
    var bf = BindingFlags.NonPublic | BindingFlags.Static;
    var stoneOf = typ.GetMethod("StoneOf", bf);
    var isSiege = typ.GetMethod("IsSiegeType", bf);
    var stoneFlight = typ.GetMethod("StoneFlight", bf);
    var unitWorldRect = typ.GetMethod("UnitWorldRect", bf);

    // 1. Werte
    var steinSoll = new (UnitType t, int s)[]
    {
        (UnitType.Ram, 0), (UnitType.Catapult, 1), (UnitType.Trebuchet, 2), (UnitType.Archer, 0)
    };
    foreach (var (t, s) in steinSoll)
    {
        var ist = (int)stoneOf.Invoke(null, new object[] { t });
        if (ist != s)
            verstoesse.Add($"{wer}: StoneOf({t}) = {ist}, soll {s}");
    }
    var siegeSoll = new (UnitType t, bool s)[]
    {
        (UnitType.Ram, true), (UnitType.Catapult, true), (UnitType.Trebuchet, true),
        (UnitType.Archer, false), (UnitType.Villager, false)
    };
    foreach (var (t, s) in siegeSoll)
    {
        var ist = (bool)isSiege.Invoke(null, new object[] { t });
        if (ist != s)
            verstoesse.Add($"{wer}: IsSiegeType({t}) = {ist}, soll {s}");
    }
    var flightSoll = new (float e, float s)[] { (0f, 0.45f), (200f, 1.0f), (1000f, 1.3f) };
    foreach (var (e, s) in flightSoll)
    {
        var ist = (float)stoneFlight.Invoke(null, new object[] { e });
        if (Math.Abs(ist - s) > 0.001f)
            verstoesse.Add($"{wer}: StoneFlight({e}) = {ist}, soll {s}");
    }

    // 2. Trefferfläche
    {
        var w = new Welt();
        var platz = w.FreieKachel(w.Dorfbewohner().First(), 4);
        var flaechen = new (UnitType t, float breite)[]
        {
            (UnitType.Ram, 44f), (UnitType.Catapult, 44f), (UnitType.Trebuchet, 72f)
        };
        foreach (var (t, breite) in flaechen)
        {
            var u = NeueEinheit(w, t, 0, platz);
            var r = (Rectangle)unitWorldRect.Invoke(null, new object[] { u });
            if (Math.Abs(r.Width - breite) > 1)
                verstoesse.Add($"{wer}: Trefferfläche {t}: Breite {r.Width}, soll {breite}");
            if (Math.Abs(r.Bottom - u.Position.Y) > 1)
                verstoesse.Add($"{wer}: Trefferfläche {t}: Bottom {r.Bottom}, soll {u.Position.Y}");
            if (Math.Abs(r.Center.X - u.Position.X) > 1)
                verstoesse.Add($"{wer}: Trefferfläche {t}: Center.X {r.Center.X}, soll {u.Position.X}");
            if (r.Height < 30)
                verstoesse.Add($"{wer}: Trefferfläche {t}: Höhe {r.Height} < 30");
        }
        var archer = NeueEinheit(w, UnitType.Archer, 0, platz);
        var ra = (Rectangle)unitWorldRect.Invoke(null, new object[] { archer });
        if (ra.Width >= 30)
            verstoesse.Add($"{wer}: Trefferfläche Archer: Breite {ra.Width} >= 30");
    }

    // 3-5. Geräte auf ein Haus
    (int Steine, int Treffer) AufsHaus(UnitType geraet, float abstand, int stein, float hoehe, int bisTreffer)
    {
        var w = new Welt();
        var pfeile = (System.Collections.IList)w.Get("_arrows");
        var platz = w.FreieKachel(w.Dorfbewohner().First(), 6);
        var haus = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 1, 2);
        var xGer = platz.X - abstand < 1f ? platz.X + 1 + abstand : platz.X - abstand;
        var u = NeueEinheit(w, geraet, 0, new Vector2(xGer, platz.Y + 1));
        w.Call("AttackBuilding", new List<Unit> { u }, haus);
        var mitte = new Vector2((haus.X + 1f) * 32f, (haus.Y + 1f) * 32f - 32f * 0.4f);
        var gesehen = new HashSet<int>();
        var bekannt = new HashSet<object>();
        var unterwegs = new List<object>();
        var landungen = new List<int>();
        var treffer = new List<int>();
        var steine = 0;
        var steinFehler = false;
        var loslassFehler = false;
        var ramFehler = false;
        var pfeileFehler = false;
        var tick = 0;
        var voriges = -1;
        var lp = haus.Health;
        w.LaufeBis(() =>
        {
            tick++;
            var bild = (int)w.Call("SiegeAttackFrame", u);
            if ((bool)w.Call("IsStriking", u))
                gesehen.Add(bild);
            foreach (var a in pfeile.Cast<object>().Where(bekannt.Add))
            {
                unterwegs.Add(a);
                steine++;
                if (stein > 0)
                {
                    var s = (int)Feldwert(a, "Stone");
                    if (s != stein)
                    {
                        if (!steinFehler)
                        {
                            steinFehler = true;
                            verstoesse.Add($"{wer}: {geraet}: Stein {s}, soll {stein}");
                        }
                    }
                    var von = (Vector2)Feldwert(a, "From");
                    if (von.Y > u.Position.Y - hoehe || Math.Abs(von.X - u.Position.X) > 30)
                    {
                        if (!steinFehler)
                        {
                            steinFehler = true;
                            verstoesse.Add($"{wer}: {geraet}: Start {von}, soll Y <= {u.Position.Y - hoehe} und |X-Diff| <= 30");
                        }
                    }
                    var zu = (Vector2)Feldwert(a, "To");
                    if (Math.Abs(zu.X - mitte.X) > 1f || Math.Abs(zu.Y - mitte.Y) > 1f)
                    {
                        if (!steinFehler)
                        {
                            steinFehler = true;
                            verstoesse.Add($"{wer}: {geraet}: Ziel {zu}, soll {mitte}");
                        }
                    }
                    if (geraet == UnitType.Catapult && (bild != 4 || voriges != 3))
                    {
                        if (!loslassFehler)
                        {
                            loslassFehler = true;
                            verstoesse.Add($"{wer}: Katapult: Bild {bild} (voriges {voriges}) beim Loslassen, soll 4 nach 3");
                        }
                    }
                }
            }
            foreach (var a in unterwegs.ToList())
            {
                if (!pfeile.Contains(a))
                {
                    unterwegs.Remove(a);
                    landungen.Add(tick);
                }
            }
            if (haus.Health < lp)
            {
                treffer.Add(tick);
                if (stein == 0 && bild != 5)
                {
                    if (!ramFehler)
                    {
                        ramFehler = true;
                        verstoesse.Add($"{wer}: Rammbock: Bild {bild} beim Treffer, soll 5");
                    }
                }
                lp = haus.Health;
            }
            if (stein == 0 && pfeile.Count != 0)
            {
                if (!pfeileFehler)
                {
                    pfeileFehler = true;
                    verstoesse.Add($"{wer}: Rammbock: {pfeile.Count} Steine, soll 0");
                }
            }
            voriges = bild;
            return treffer.Count >= bisTreffer;
        }, 40f);
        var minTreffer = geraet == UnitType.Trebuchet ? 1 : 2;
        if (treffer.Count < minTreffer)
            verstoesse.Add($"{wer}: {geraet}: Testaufbau, nur {treffer.Count} Treffer");
        if (stein > 0)
        {
            foreach (var t in treffer)
            {
                if (!landungen.Any(l => Math.Abs(l - t) <= 1))
                {
                    verstoesse.Add($"{wer}: {geraet}: Treffer bei Tick {t} ohne Landung (Landungen: {string.Join(", ", landungen)})");
                    break;
                }
            }
        }
        if (geraet == UnitType.Catapult || geraet == UnitType.Ram)
        {
            var fehlend = new List<int>();
            for (var i = 0; i <= 7; i++)
                if (!gesehen.Contains(i))
                    fehlend.Add(i);
            if (fehlend.Count > 0)
                verstoesse.Add($"{wer}: {geraet}: fehlende Bilder {string.Join(", ", fehlend)}");
        }
        return (steine, treffer.Count);
    }

    var kat = AufsHaus(UnitType.Catapult, 4f, 1, 30f, 3);
    var tri = AufsHaus(UnitType.Trebuchet, 6f, 2, 40f, 1);
    var ram = AufsHaus(UnitType.Ram, 1f, 0, 0f, 3);
    if (tri.Steine == 0)
        verstoesse.Add($"{wer}: Tribok: kein Stein geworfen");
    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Katapult {kat.Steine} Steine / {kat.Treffer} Treffer, Tribok {tri.Steine} Steine / {tri.Treffer} Treffer, Rammbock {ram.Steine} Steine / {ram.Treffer} Treffer");
}

// F15-Belagerungsregeln: Rammbock-Deckel gegen Einheiten, Mindestreichweite und
// Flächenschaden des Katapults, Tribok-Aufbau und Zielwahl „nur Gebäude",
// und die Reparatur eines Geräts durch Dorfbewohner
static void BelagerungRegeln(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Belagerung Regeln";
    var vorher = verstoesse.Count;

    // 1) Rammbock gegen eine Einheit: ein Schlag deckelt auf 1, er schlägt aber zu
    {
        var w = new Welt();
        var platz = w.FreieKachel(w.Dorfbewohner().First(), 6);
        var ram = NeueEinheit(w, UnitType.Ram, 0, platz);
        var ziel = NeueEinheit(w, UnitType.Militia, 1, new Vector2(platz.X + 1, platz.Y));
        w.Call("AttackUnit", new List<Unit> { ram }, ziel);
        var lp = ziel.Health;
        w.LaufeBis(() => false, 4f);   // vier Sekunden: zwei Schläge zu je 1
        int verlust = lp - ziel.Health;
        if (verlust > 2)
            verstoesse.Add($"{wer}: Rammbock gegen Einheit {verlust} Schaden in 4 s, soll <= 2");
        if (verlust < 1)
            verstoesse.Add($"{wer}: Rammbock gegen Einheit ohne jeden Schaden, soll 1 je Schlag");
    }

    // 2) Katapult: steht ein Ziel zu nah, wirft es nicht; der erste Wurf kommt
    //    erst aus mindestens 2,5 Kacheln, und die Fläche trifft den Nachbarn
    {
        var w = new Welt();
        var platz = w.FreieKachel(w.Dorfbewohner().First(), 8);
        var kat = NeueEinheit(w, UnitType.Catapult, 0, platz);
        var ziel = NeueEinheit(w, UnitType.Villager, 1, new Vector2(platz.X + 1, platz.Y));
        var nebe = NeueEinheit(w, UnitType.Villager, 1, new Vector2(platz.X + 1, platz.Y + 1));
        w.Call("AttackUnit", new List<Unit> { kat }, ziel);
        var lp = ziel.Health;
        var lpn = nebe.Health;   // schon vor dem ersten Wurf merken — die Fläche kommt mit ihm
        w.LaufeBis(() => false, 1.2f);
        if (ziel.Health < lp)
            verstoesse.Add($"{wer}: Katapult warf aus 1 Kachel, soll erst ab 3");
        var geschossen = false;
        var abwurfAbstand = 0f;
        w.LaufeBis(() =>
        {
            if (!geschossen && ziel.Health < lp)
            {
                geschossen = true;
                abwurfAbstand = Vector2.Distance(kat.Position, ziel.Position) / 32f;
            }
            return geschossen && nebe.Health < lpn;
        }, 14f);
        if (!geschossen)
            verstoesse.Add($"{wer}: Katapult warf in 14 s nie");
        else if (abwurfAbstand < 2.5f)
            verstoesse.Add($"{wer}: erster Wurf aus {abwurfAbstand:0.0} Kacheln, soll >= 2,5");
        if (nebe.Health >= lpn)
            verstoesse.Add($"{wer}: Flächenschaden traf den Nachbarn binnen 1 Kachel nicht");
    }

    // 3) Tribok: kein Einheitenziel, Gebäude erst nach dem Aufbau, aufgebaut steht er
    {
        var w = new Welt();
        var platz = w.FreieKachel(w.Dorfbewohner().First(), 6);
        var trib = NeueEinheit(w, UnitType.Trebuchet, 0, platz);
        var feind = NeueEinheit(w, UnitType.Militia, 1, new Vector2(platz.X + 4, platz.Y));
        w.Call("AttackUnit", new List<Unit> { trib }, feind);
        if (trib.UnitTarget != null)
            verstoesse.Add($"{wer}: Tribok nahm ein Einheitenziel an");
        var lp = feind.Health;
        w.LaufeBis(() => false, 5f);
        if (feind.Health < lp)
            verstoesse.Add($"{wer}: Tribok warf auf eine Einheit");

        var haus = w.Map.AddBuilding((int)platz.X + 7, (int)platz.Y, "Haus", 1, 2);
        w.Call("AttackBuilding", new List<Unit> { trib }, haus);
        var hauslp = haus.Health;
        w.LaufeBis(() => false, 3f);   // Anmarsch + 4 s Aufbau: vorher kein Wurf
        if (haus.Health < hauslp)
            verstoesse.Add($"{wer}: Tribok warf vor dem Aufbau");
        w.LaufeBis(() => haus.Health < hauslp, 15f);
        if (haus.Health >= hauslp)
            verstoesse.Add($"{wer}: Tribok warf auch nach 15 s nicht aufs Haus");
        if (!trib.Deployed)
            verstoesse.Add($"{wer}: Tribok stand nach dem Werfen nicht aufgebaut");
        var stand = trib.Position;
        w.LaufeBis(() => false, 1f);
        if (Vector2.Distance(stand, trib.Position) > 1f)
            verstoesse.Add($"{wer}: aufgebauter Tribok ist gelaufen");

        // Laufbefehl: erst abbauen (2 s), dann fahren
        var zielKachel = new Vector2(platz.X - 4, platz.Y);
        if (w.Map.IsWalkable((int)zielKachel.X, (int)zielKachel.Y))
        {
            w.Call("IssueCommand", 0, new List<Unit> { trib }, zielKachel);
            // Der Abbau beginnt im ersten Bild, das den Weg abläuft - ein Bild warten
            w.LaufeBis(() => !trib.Deployed, 1f);
            if (trib.Deployed)
                verstoesse.Add($"{wer}: Tribok blieb nach dem Laufbefehl aufgebaut");
            var weg = stand;
            w.LaufeBis(() => Vector2.Distance(weg, trib.Position) > 8f, 12f);
            if (Vector2.Distance(weg, trib.Position) <= 8f)
                verstoesse.Add($"{wer}: Tribok fuhr nach dem Abbau nicht los");
        }
    }

    // 4) Dorfbewohner repariert ein beschädigtes Gerät: Holz vorher ab, Stärke wächst
    {
        var w = new Welt();
        w.P1.Resources.Add(Resource.Gold, 500);   // Tribok-Hälfte kostet 100 Holz + 100 Gold
        var bauer = w.Dorfbewohner().First();
        var platz = w.FreieKachel(bauer, 5);
        var trib = NeueEinheit(w, UnitType.Trebuchet, 0, platz);
        trib.Health = trib.MaxHealth / 2;
        var holz = w.P1.Resources[Resource.Wood];
        var annahme = (bool)w.Call("RepairDeviceFor", 0, trib, new List<Unit> { bauer });
        if (!annahme)
            verstoesse.Add($"{wer}: Reparatur-Auftrag abgelehnt");
        if (w.P1.Resources[Resource.Wood] >= holz)
            verstoesse.Add($"{wer}: Reparatur ohne Holzabzug");
        w.LaufeBis(() => trib.Health >= trib.MaxHealth, 120f);
        if (trib.Health < trib.MaxHealth)
            verstoesse.Add($"{wer}: Reparatur stellte in 120 s nicht voll her " +
                           $"({trib.Health}/{trib.MaxHealth}, Bauer {bauer.State})");
        // Der Auftrag endet ein Bild nach dem letzten Fortschritt — kurz nachgeben
        w.LaufeBis(() => bauer.RepairTarget == null, 10f);
        if (bauer.RepairTarget != null)
            verstoesse.Add($"{wer}: Bauer ließ nach der Fertigstellung nicht ab");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}");
}

// Pfeile (A3): ein Bogenschütze lässt jeden Pfeil so los, dass er genau beim Treffer ankommt;
// Nahkämpfer schießen keine Pfeile
static void Pfeile(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Pfeile";
    int vorher = verstoesse.Count;
    var typ = typeof(RTSGameplayScreen);
    var flug = typ.GetMethod("ArrowFlight", BindingFlags.NonPublic | BindingFlags.Static);
    foreach (var (d, soll) in new[] { (0f, 0.15f), (26f, 0.15f), (130f, 0.5f), (156f, 0.6f), (2000f, 0.6f) })
    {
        float ist = (float)flug.Invoke(null, new object[] { d });
        if (Math.Abs(ist - soll) > 0.001f)
            verstoesse.Add($"{wer}: Flugzeit über {d} px {ist:0.000} s, erwartet {soll:0.000}");
    }
    // Die Flugbahn: von From nach To im Bogen, auf halber Strecke ARROW_ARC · Strecke über der Linie
    var pfeilTyp = typ.GetNestedType("Arrow", BindingFlags.NonPublic);
    var probe = Activator.CreateInstance(pfeilTyp, true);
    pfeilTyp.GetField("From").SetValue(probe, new Vector2(100f, 200f));
    pfeilTyp.GetField("To").SetValue(probe, new Vector2(200f, 200f));
    pfeilTyp.GetField("Flight").SetValue(probe, 0.4f);
    var bahn = typ.GetMethod("ArrowAt", BindingFlags.NonPublic | BindingFlags.Static);
    (Vector2 P, float Winkel) wo(float t)
    {
        var args = new object[] { probe, t, 0f };
        var p = (Vector2)bahn.Invoke(null, args);
        return (p, (float)args[2]);
    }
    var (start, w0) = wo(0f);
    var (mitte, wm) = wo(0.2f);
    var (ende, we) = wo(0.4f);
    var (danach, _) = wo(1f);
    if (Vector2.Distance(start, new Vector2(100f, 200f)) > 0.01f || Vector2.Distance(ende, new Vector2(200f, 200f)) > 0.01f
        || Vector2.Distance(danach, ende) > 0.01f)
        verstoesse.Add($"{wer}: Flugbahn beginnt bei {start}, endet bei {ende} (danach {danach}), erwartet (100, 200) und (200, 200)");
    if (Vector2.Distance(mitte, new Vector2(150f, 200f - 22f)) > 0.01f)
        verstoesse.Add($"{wer}: auf halber Strecke bei {mitte}, erwartet (150, 178) - 22 px über der Linie");
    if (!(w0 < -0.5f && Math.Abs(wm) < 0.01f && we > 0.5f))
        verstoesse.Add($"{wer}: der Pfeil zeigt erst {w0:0.00}, oben {wm:0.00}, am Ende {we:0.00} - erwartet steigend, waagrecht, fallend");

    // Zweikampf: Bogenschütze gegen Miliz auf drei Kacheln
    var w = new Welt();
    var pfeile = (System.Collections.IList)w.Get("_arrows");
    var platz = w.FreieKachel(w.Dorfbewohner().First(), 4);
    var schuetze = NeueEinheit(w, UnitType.Archer, 0, platz);
    var gegner = NeueEinheit(w, UnitType.Militia, 1, platz);
    gegner.Position = schuetze.Position - new Vector2(3f * 32f, 0f);
    w.Call("AttackUnit", new List<Unit> { schuetze }, gegner);
    var unterwegs = new Dictionary<object, int>();
    var landungen = new List<int>();
    var treffer = new List<int>();
    int bild = 0, lp = gegner.Health, abseits = 0, losgelassen = 0;
    w.LaufeBis(() =>
    {
        bild++;
        foreach (var a in pfeile.Cast<object>().Where(a => !unterwegs.ContainsKey(a)).ToList())
        {
            unterwegs[a] = bild;
            losgelassen++;
            var von = (Vector2)Feldwert(a, "From");
            var nach = (Vector2)Feldwert(a, "To");
            // der Pfeil startet am Bogen (ArrowOrigin 9/-19, gut 21 px von den Füßen), landet auf der Brust
            if (Vector2.Distance(von, schuetze.Position) > 24f || Vector2.Distance(nach, gegner.Position) > 16f)
                abseits++;
        }
        foreach (var a in unterwegs.Keys.Where(a => !pfeile.Contains(a)).ToList())
        {
            landungen.Add(bild);
            unterwegs.Remove(a);
        }
        if (gegner.Health < lp)
            treffer.Add(bild);
        lp = gegner.Health;
        return gegner.State == UnitState.Dead || !w.Map.Units.Contains(gegner) || treffer.Count >= 4;
    }, 40f);
    if (treffer.Count < 2)
        verstoesse.Add($"{wer}: Testaufbau - nur {treffer.Count} Treffer in 40 s");
    if (losgelassen < treffer.Count)
        verstoesse.Add($"{wer}: {treffer.Count} Treffer, aber nur {losgelassen} Pfeile");
    foreach (var t in treffer)
        if (!landungen.Any(l => Math.Abs(l - t) <= 1))
        {
            verstoesse.Add($"{wer}: Treffer in Bild {t} ohne Pfeil, der dort landet (Landungen {string.Join(", ", landungen)})");
            break;
        }
    if (abseits > 0)
        verstoesse.Add($"{wer}: {abseits} Pfeile nicht vom Schützen zum Gegner");

    // Ein Nahkämpfer schießt nicht
    var w2 = new Welt();
    var pfeile2 = (System.Collections.IList)w2.Get("_arrows");
    var platz2 = w2.FreieKachel(w2.Dorfbewohner().First(), 4);
    var miliz = NeueEinheit(w2, UnitType.Militia, 0, platz2);
    var opfer = NeueEinheit(w2, UnitType.Villager, 1, platz2);
    opfer.Position = miliz.Position - new Vector2(32f, 0f);
    w2.Call("AttackUnit", new List<Unit> { miliz }, opfer);
    int nahPfeile = 0;
    w2.LaufeBis(() => { nahPfeile = Math.Max(nahPfeile, pfeile2.Count); return opfer.Health < opfer.MaxHealth / 2; }, 20f);
    if (nahPfeile > 0)
        verstoesse.Add($"{wer}: eine Miliz hat {nahPfeile} Pfeile geschossen");

    // Befiederte Pfeile (A4, Nutzer 2026-10-20: „nach der Weiterentwicklung müssen sie ja etwas
    // anders aussehen“): nach der Forschung fliegt der längere, befiederte Pfeil - aber nur bei
    // dem Spieler, der sie erforscht hat
    var laenge = typ.GetMethod("ArrowLength", BindingFlags.NonPublic | BindingFlags.Static);
    if (laenge is null)
        verstoesse.Add($"{wer}: ArrowLength fehlt");
    else if (!((float)laenge.Invoke(null, new object[] { true }) > (float)laenge.Invoke(null, new object[] { false })))
        verstoesse.Add($"{wer}: der befiederte Pfeil ist nicht länger als der einfache");
    foreach (var (forscher, besitzer, soll) in new[] { (-1, 0, false), (0, 0, true), (1, 1, true), (1, 0, false), (0, 1, false) })
    {
        var wb = new Welt();
        if (forscher >= 0)
        {
            var spieler = (AgeOfEvolutions.Core.Data.Player)wb.Get(forscher == 0 ? "player1" : "player2");
            spieler.Techs.Begin(Tech.Fletching);
            spieler.Techs.Complete(Tech.Fletching);
        }
        var pfeileB = (System.Collections.IList)wb.Get("_arrows");
        var platzB = wb.FreieKachel(wb.Dorfbewohner().First(), 4);
        var schuetzeB = NeueEinheit(wb, UnitType.Archer, besitzer, platzB);
        var zielB = NeueEinheit(wb, UnitType.Militia, 1 - besitzer, platzB);
        zielB.Position = schuetzeB.Position - new Vector2(3f * 32f, 0f);
        wb.Call("AttackUnit", new List<Unit> { schuetzeB }, zielB);
        var befiedert = new List<bool>();
        var gesehenB = new HashSet<object>();
        wb.LaufeBis(() =>
        {
            foreach (var a in pfeileB.Cast<object>().Where(gesehenB.Add))
                befiedert.Add((bool)Feldwert(a, "Fletched"));
            return befiedert.Count >= 2;
        }, 20f);
        string fall = forscher < 0 ? "ohne Forschung" : $"Spieler {forscher} hat „Befiederte Pfeile“";
        if (befiedert.Count == 0)
            verstoesse.Add($"{wer}: Testaufbau - {fall}, Schütze von Spieler {besitzer}: kein Pfeil in 20 s");
        else if (befiedert.Any(f => f != soll))
            verstoesse.Add($"{wer}: {fall}, Schütze von Spieler {besitzer}: Pfeile befiedert {string.Join(", ", befiedert)}, erwartet {soll}");
    }

    // Auf ein Gebäude: der Pfeil fliegt in seine Mitte und landet beim Treffer
    var w3 = new Welt();
    var pfeile3 = (System.Collections.IList)w3.Get("_arrows");
    var platz3 = w3.FreieKachel(w3.Dorfbewohner().First(), 6);
    var haus = w3.Map.AddBuilding((int)platz3.X, (int)platz3.Y, "Haus", 1, 2);
    var schuetze3 = NeueEinheit(w3, UnitType.Archer, 0, new Vector2(platz3.X - 3, platz3.Y + 1));
    w3.Call("AttackBuilding", new List<Unit> { schuetze3 }, haus);
    var mitteHaus = new Vector2((haus.X + 1f) * 32f, (haus.Y + 1f) * 32f - 32f * 0.4f);
    int gebaeudePfeile = 0, falschesZiel = 0, lpHaus = haus.Health;
    var gesehen = new HashSet<object>();
    w3.LaufeBis(() =>
    {
        foreach (var a in pfeile3.Cast<object>().Where(gesehen.Add))
        {
            gebaeudePfeile++;
            if (Vector2.Distance((Vector2)Feldwert(a, "To"), mitteHaus) > 1f)
                falschesZiel++;
        }
        return gebaeudePfeile >= 2 && haus.Health < lpHaus;
    }, 30f);
    if (gebaeudePfeile == 0)
        verstoesse.Add($"{wer}: auf das Haus flog kein Pfeil ({schuetze3.State})");
    if (falschesZiel > 0)
        verstoesse.Add($"{wer}: {falschesZiel} Pfeile nicht auf die Mitte des Hauses");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Flugzeit und Bahn, {losgelassen} Pfeile im Zweikampf landen mit den {treffer.Count} Treffern, "
                          + $"Miliz ohne Pfeile, {gebaeudePfeile} Pfeile aufs Haus");
}

// Fester Boden (G15). Der Nutzer (2026-10-17): „gras und pfäde dürfen sich nicht mehr ändern
// wenn sie mal erstelt sind. Über gras kann nur noch der Pfad oder Strassen gelegt werden. Aber
// Gras in ein anderes Gras nicht“. Das hohe Gras (TallGrassAt) und das Lebendbild des
// Bodenshaders (UpdateGroundMemory) bleiben, während Tiere wandern, Tritte vergehen, Bäume
// fallen und Minen leer werden; nur ein Pfad, ein Weg, ein Gebäude oder ein Feld legt sich darüber.
static void FesterBoden(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Fester Boden";
    int vorher = verstoesse.Count;
    var w = new Welt();
    int breite = w.Map.Width, hoehe = w.Map.Height;
    float hoch(int x, int y) => (float)w.Call("TallGrassAt", x, y);
    Color[] bild()
    {
        w.Call("UpdateGroundMemory", true);
        return (Color[])((Color[])w.Get("_groundLiveData")).Clone();
    }
    int idx(int x, int y) => y * breite + x;
    bool bedeckt(Tile t) => t.IsPath || t.RoadLevel >= 1 || !string.IsNullOrEmpty(t.Building) || t.Farm;

    // 1) Zwei Minuten Spiel: die Tiere wandern, auch durchs hohe Gras - der Boden bleibt
    var anfang = bild();
    var tiereVorher = new HashSet<(int, int)>();
    for (int x = 0; x < breite; x++)
        for (int y = 0; y < hoehe; y++)
            if (w.Map.GetTile(x, y).Food.IsWild())
                tiereVorher.Add((x, y));
    w.LaufeBis(() => false, 120f);
    var danach = bild();
    int gewandert = 0, geaendert = 0;
    (int, int)? erstes = null;
    for (int x = 0; x < breite; x++)
        for (int y = 0; y < hoehe; y++)
        {
            var t = w.Map.GetTile(x, y);
            if (t.Food.IsWild() != tiereVorher.Contains((x, y)))
                gewandert++;
            if (bedeckt(t))
                continue;
            var a = anfang[idx(x, y)];
            var b = danach[idx(x, y)];
            if (a.R != b.R || a.G != b.G || a.A != b.A)
            {
                geaendert++;
                erstes ??= (x, y);
            }
        }
    if (gewandert == 0)
        verstoesse.Add($"{wer}: in zwei Minuten ist kein Tier gewandert - Prüfung ohne Wirkung");
    if (geaendert > 0)
        verstoesse.Add($"{wer}: in zwei Minuten änderte sich der Boden auf {geaendert} Kacheln ohne Pfad, Weg, Gebäude oder Feld, "
                       + $"etwa bei {erstes} (Tiere wanderten auf {gewandert} Kacheln)");

    // Wiesenkacheln mit hohem Gras, frei von allem, was darüberliegt
    var frei = new List<(int X, int Y)>();
    for (int x = 2; x < breite - 2; x++)
        for (int y = 2; y < hoehe - 2; y++)
        {
            var t = w.Map.GetTile(x, y);
            if (t.Type == TileType.Grassland && t.GroundType == TileType.Grassland && !bedeckt(t) && t.Wear <= 0f
                && t.Food == FoodSource.None && t.ResourceType == null && hoch(x, y) > 0.3f)
                frei.Add((x, y));
        }
    if (frei.Count < 4)
    {
        Console.WriteLine($"      {wer}: zu wenig hohes Gras auf der Karte - Teil 2 bis 4 übersprungen");
    }
    else
    {
        // 2) Fünf Tritte ändern nichts, der sechste legt einen Pfad darüber, und der bleibt
        var (px, py) = frei[0];
        float grasVorher = hoch(px, py);
        var farbeVorher = bild()[idx(px, py)];
        for (int i = 0; i < 5; i++)
            w.Map.Trample(px, py);
        var fuenf = bild()[idx(px, py)];
        if (Math.Abs(hoch(px, py) - grasVorher) > 0.001f || fuenf != farbeVorher)
            verstoesse.Add($"{wer}: fünf Tritte bei ({px},{py}) änderten das Gras ({grasVorher:0.00} -> {hoch(px, py):0.00}, {farbeVorher} -> {fuenf})");
        w.Map.Trample(px, py);
        var pfad = bild()[idx(px, py)];
        if (hoch(px, py) > 0.001f || pfad.R < 250)
            verstoesse.Add($"{wer}: nach sechs Tritten bei ({px},{py}) kein Pfad (Gras {hoch(px, py):0.00}, rot {pfad.R})");
        w.Map.RegrowGrass(TileMap.WEAR_REGROW_SECONDS * 10f);
        var spaeter = bild()[idx(px, py)];
        if (spaeter != pfad)
            verstoesse.Add($"{wer}: der Pfad bei ({px},{py}) wuchs wieder zu ({pfad} -> {spaeter})");

        // 3) Ein Tier im hohen Gras drückt es nicht weg
        var (tx, ty) = frei[1];
        float grasTier = hoch(tx, ty);
        var farbeTier = bild()[idx(tx, ty)];
        w.Map.GetTile(tx, ty).Food = FoodSource.Sheep;
        if (Math.Abs(hoch(tx, ty) - grasTier) > 0.001f || bild()[idx(tx, ty)] != farbeTier)
            verstoesse.Add($"{wer}: ein Schaf bei ({tx},{ty}) drückte das hohe Gras weg ({grasTier:0.00} -> {hoch(tx, ty):0.00})");
        w.Map.GetTile(tx, ty).Food = FoodSource.None;

        // 4) Ein Weg legt sich über das Gras, auch über einen Pfad - darunter nur niedergetretenes
        //    Gras (rot 0,35), die Kante zeichnet der Weg selbst (C16)
        var (sx, sy) = frei[2];
        w.Map.GetTile(sx, sy).RoadLevel = 1;
        if (hoch(sx, sy) > 0.001f || bild()[idx(sx, sy)].R != 0)
            verstoesse.Add($"{wer}: unter dem Weg bei ({sx},{sy}) wächst noch hohes Gras ({hoch(sx, sy):0.00}) oder steht ein Pfad");
        for (int i = 0; i < 6; i++)
            w.Map.Trample(sx, sy);
        byte unterWeg = bild()[idx(sx, sy)].R;
        if (unterWeg < 80 || unterWeg > 92)
            verstoesse.Add($"{wer}: unter dem Weg mit Pfad bei ({sx},{sy}) rot {unterWeg}, erwartet 0,35 (~89)");

        // 5) Ein Beerenbusch verdeckt das hohe Gras
        var (bx, by) = frei[3];
        w.Map.GetTile(bx, by).Food = FoodSource.Berries;
        if (hoch(bx, by) > 0.001f)
            verstoesse.Add($"{wer}: unter dem Beerenbusch bei ({bx},{by}) wächst hohes Gras ({hoch(bx, by):0.00})");
        w.Map.GetTile(bx, by).Food = FoodSource.None;
    }

    // 6) Ein gefällter Baum und eine leere Mine lassen den Boden, wie er war
    var vorFall = bild();
    Tile wald = null, mine = null;
    for (int x = 0; x < breite && (wald == null || mine == null); x++)
        for (int y = 0; y < hoehe; y++)
        {
            var t = w.Map.GetTile(x, y);
            if (wald == null && t.Type == TileType.Forest)
                wald = t;
            else if (mine == null && t.Type is TileType.Mountain or TileType.GoldMine)
                mine = t;
        }
    foreach (var quelle in new[] { wald, mine })
    {
        if (quelle == null)
            continue;
        var art = quelle.Type;
        w.Map.ClearResource(quelle);
        var nach = bild()[idx(quelle.X, quelle.Y)];
        if (quelle.Type != TileType.Grassland)
            verstoesse.Add($"{wer}: {art} bei ({quelle.X},{quelle.Y}) wurde nach dem Abbau nicht Wiese - Prüfung ohne Wirkung");
        else if (nach != vorFall[idx(quelle.X, quelle.Y)] || hoch(quelle.X, quelle.Y) > 0.001f)
            verstoesse.Add($"{wer}: nach dem Abbau von {art} bei ({quelle.X},{quelle.Y}) änderte sich der Boden "
                           + $"({vorFall[idx(quelle.X, quelle.Y)]} -> {nach}, hohes Gras {hoch(quelle.X, quelle.Y):0.00})");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: zwei Minuten mit Tieren ({gewandert} Kacheln gewandert) ohne Änderung, fünf Tritte "
                          + "unsichtbar, der sechste ein Pfad, der bleibt, Schaf und Abbau ändern nichts, Weg und Beerenbusch verdecken das Gras");
}

// Wegkarte (C16): welche Kacheln der Wege-Shader als Weg zeichnet (RoadDrawnAt) und wie
// RoadDrawData schräge Lücken auffüllt - der Shader verbindet nur gerade Nachbarn.
static void Wegkarte(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Wegkarte";
    int vorher = verstoesse.Count;
    var w = new Welt();
    // Ein freier 5x5-Fleck Wiese
    (int X, int Y)? fleck = null;
    for (int y = 2; fleck == null && y < w.Map.Height - 7; y++)
        for (int x = 2; fleck == null && x < w.Map.Width - 7; x++)
        {
            bool frei = true;
            for (int dx = 0; frei && dx < 5; dx++)
                for (int dy = 0; frei && dy < 5; dy++)
                {
                    var t = w.Map.GetTile(x + dx, y + dy);
                    frei = t.Type == TileType.Grassland && string.IsNullOrEmpty(t.Building) && !t.Farm
                           && t.ResourceType == null && t.Food == FoodSource.None && t.RoadLevel == 0;
                }
            if (frei)
                fleck = (x, y);
        }
    if (fleck is not { } f)
    {
        Console.WriteLine($"      {wer}: kein freier Fleck - übersprungen");
        return;
    }
    bool gezeichnet(int dx, int dy) => (bool)w.Call("RoadDrawnAt", f.X + dx, f.Y + dy);
    AgeOfEvolutions.Core.Data.Tile kachel(int dx, int dy) => w.Map.GetTile(f.X + dx, f.Y + dy);

    // RoadDrawnAt: Weg auf Wiese ja; ein Schaf darauf stört nicht; Gold, Feld und Gebäude nicht
    kachel(0, 0).RoadLevel = 1;
    if (!gezeichnet(0, 0))
        verstoesse.Add($"{wer}: ein Weg auf der Wiese wird nicht gezeichnet");
    if (gezeichnet(1, 0))
        verstoesse.Add($"{wer}: Wiese ohne Weg-Stufe wird als Weg gezeichnet");
    kachel(0, 0).Food = FoodSource.Sheep;
    kachel(0, 0).ResourceType = Resource.Food;
    if (!gezeichnet(0, 0))
        verstoesse.Add($"{wer}: ein Schaf auf dem Weg unterbricht ihn");
    kachel(0, 0).Food = FoodSource.None;
    kachel(0, 0).ResourceType = null;
    kachel(4, 4).RoadLevel = 1;
    kachel(4, 4).ResourceType = Resource.Gold;
    if (gezeichnet(4, 4))
        verstoesse.Add($"{wer}: auf einer Goldkachel wird ein Weg gezeichnet");
    kachel(4, 4).ResourceType = null;
    kachel(4, 4).Farm = true;
    if (gezeichnet(4, 4))
        verstoesse.Add($"{wer}: auf einem Feld wird ein Weg gezeichnet");
    kachel(4, 4).Farm = false;
    kachel(4, 4).RoadLevel = 0;

    // RoadDrawData: (0, 0) und (1, 1) nur schräg benachbart - (1, 0) wird aufgefüllt;
    // (2, 3) und (3, 2) schräg nach rechts oben, (3, 3) ist ein Gebäude - dann (2, 2)
    kachel(1, 1).RoadLevel = 1;
    kachel(2, 3).RoadLevel = 1;
    kachel(3, 2).RoadLevel = 1;
    w.Map.AddBuilding(f.X + 3, f.Y + 3, "Palisadenmauer", 0, 1);
    w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
    w.Call("UpdateGroundMemory", true);
    var gesehen = (Color[])w.Get("_roadMapData");
    var zeichnen = (Color[])w.Call("RoadDrawData");
    int i(int dx, int dy) => (f.Y + dy) * w.Map.Width + f.X + dx;
    if (gesehen[i(1, 0)].R > 10 || gesehen[i(3, 3)].G < 250)
        verstoesse.Add($"{wer}: _roadMapData stimmt nicht (Lücke {gesehen[i(1, 0)].R}, Gebäude {gesehen[i(3, 3)].G})");
    if (zeichnen[i(1, 0)].R < 250 || zeichnen[i(0, 1)].R > 10)
        verstoesse.Add($"{wer}: die schräge Lücke (0,0)-(1,1) ist nicht über (1,0) gefüllt");
    if (zeichnen[i(2, 2)].R < 250 || zeichnen[i(3, 3)].R > 10)
        verstoesse.Add($"{wer}: die Lücke (2,3)-(3,2) ist nicht über (2,2) gefüllt (dort, wo kein Gebäude steht)");
    if (gesehen[i(2, 2)].R > 10)
        verstoesse.Add($"{wer}: RoadDrawData hat das Gesehene (_roadMapData) verändert");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Wiese ja, Schaf stört nicht, Gold und Feld nicht, schräge Lücken über die freie Kachel gefüllt");
}

// Wege von Gebäuden (C16): ab der Feudalzeit führt von jedem fertigen Gebäude ein
// Weg zum Wegenetz oder zum Stadtzentrum. In der Dunklen Zeit nicht; beim Aufstieg
// bekommen die schon stehenden Gebäude ihren Weg, danach jedes neu fertige. Mauern
// bleiben ohne Weg, und wer selbst noch in der Dunklen Zeit ist, bekommt keinen -
// auch wenn der andere Spieler weiter ist. Gebaut wird ohne Laufweg (der Erbauer
// steht schon an der Baustelle), damit kein Trampelpfad das Ergebnis verfälscht.
static void GebaeudeWege(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Gebäudewege";
    int vorher = verstoesse.Count;
    var w = new Welt();
    var tc1 = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
    var tc2 = w.Map.Buildings.First(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.TownCenter);

    int wege()
    {
        int n = 0;
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
                if (w.Map.GetTile(x, y).RoadLevel >= 1)
                    n++;
        return n;
    }

    bool imRing(Building g, int x, int y)
        => x >= g.X - 1 && x <= g.X + g.Width && y >= g.Y - 1 && y <= g.Y + g.Height
           && !(x >= g.X && x < g.X + g.Width && y >= g.Y && y < g.Y + g.Height);

    // Ob Wegkacheln (vier Nachbarn) vom Ring um von bis zum Ring um bis reichen
    bool kette(Building von, Building bis)
    {
        var offen = new Queue<(int X, int Y)>();
        var gesehen = new HashSet<(int, int)>();
        for (int x = von.X - 1; x <= von.X + von.Width; x++)
            for (int y = von.Y - 1; y <= von.Y + von.Height; y++)
                if (imRing(von, x, y) && w.Map.GetTile(x, y) is { RoadLevel: >= 1 } && gesehen.Add((x, y)))
                    offen.Enqueue((x, y));
        while (offen.Count > 0)
        {
            var (x, y) = offen.Dequeue();
            if (imRing(bis, x, y))
                return true;
            foreach (var n in new[] { (x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1) })
                if (w.Map.GetTile(n.Item1, n.Item2) is { RoadLevel: >= 1 } && gesehen.Add(n))
                    offen.Enqueue(n);
        }
        return false;
    }

    bool ringOhneWeg(Building g)
    {
        for (int x = g.X - 1; x <= g.X + g.Width; x++)
            for (int y = g.Y - 1; y <= g.Y + g.Height; y++)
                if (imRing(g, x, y) && w.Map.GetTile(x, y) is { RoadLevel: >= 1 })
                    return false;
        return true;
    }

    // Wie viele Kacheln der kürzeste mögliche Weg eines Gebäudes auf (x, y) hat: von der Reihe
    // unter der Grundfläche über Kacheln, die einen Weg tragen dürfen, bis an das Stadtzentrum
    // tc - wie TileMap.ConnectBuilding (seit C16c ohne Höchstlänge); null, wenn es keinen gibt.
    // Ohne das wählte die Prüfung auf mancher Karte einen Platz hinter Wald oder Gold, an dem es
    // zu Recht keinen Weg gibt.
    int? weglaenge(Building tc, int x, int y, int groesse)
    {
        bool fuss(int fx, int fy) => fx >= x && fx < x + groesse && fy >= y && fy < y + groesse;
        var laenge = new Dictionary<(int, int), int>();
        var offen = new Queue<(int X, int Y)>();
        for (int fx = x; fx < x + groesse; fx++)
            if (w.Map.CanCarryRoad(fx, y + groesse))
            {
                laenge[(fx, y + groesse)] = 1;
                offen.Enqueue((fx, y + groesse));
            }
        while (offen.Count > 0)
        {
            var (cx, cy) = offen.Dequeue();
            if (imRing(tc, cx, cy))
                return laenge[(cx, cy)];
            foreach (var n in new[] { (cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1) })
                if (!laenge.ContainsKey(n) && !fuss(n.Item1, n.Item2) && w.Map.CanCarryRoad(n.Item1, n.Item2))
                {
                    laenge[n] = laenge[(cx, cy)] + 1;
                    offen.Enqueue(n);
                }
        }
        return null;
    }

    bool anschliessbar(Building tc, int x, int y, int groesse) => weglaenge(tc, x, y, groesse) != null;

    // Ein Bauplatz etwa abstand Kacheln von der Mitte des Stadtzentrums, auf und um
    // den noch kein Weg liegt, mit freier Kachel unter der Vorderseite und möglichem Anschluss
    Vector2? platz(Building tc, int groesse, float abstand)
    {
        var mitte = new Vector2(tc.X + tc.Width / 2f, tc.Y + tc.Height / 2f);
        Vector2? bester = null;
        float besterFehler = float.MaxValue;
        for (int x = 1; x + groesse < w.Map.Width - 1; x++)
            for (int y = 1; y + groesse < w.Map.Height - 1; y++)
            {
                if (!w.Map.CanPlaceBuilding(x, y, groesse))
                    continue;
                bool frei = w.Map.CanCarryRoad(x, y + groesse);
                for (int bx = x - 1; frei && bx <= x + groesse; bx++)
                    for (int by = y - 1; frei && by <= y + groesse; by++)
                        frei = w.Map.GetTile(bx, by) is { RoadLevel: 0 }
                               && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(bx, by));
                if (!frei)
                    continue;
                float fehler = Math.Abs(Vector2.Distance(new Vector2(x + groesse / 2f, y + groesse / 2f), mitte) - abstand);
                if (fehler < besterFehler && anschliessbar(tc, x, y, groesse))
                {
                    besterFehler = fehler;
                    bester = new Vector2(x, y);
                }
            }
        return bester;
    }

    Building fertig(BuildingType typ, string name, int owner, Vector2 p, int groesse)
    {
        var b = w.Map.AddBuilding((int)p.X, (int)p.Y, name, owner, groesse);
        b.Construction = new AoE.Core.Economy.Construction(BuildingRules.BuildSecondsOf(typ));
        var bauer = w.Map.Units.First(u => u.OwnerId == owner && u.Core is CoreVillager && u.BuildSite == null);
        bauer.BuildSite = b;
        bauer.State = UnitState.Building;
        bauer.Path?.Clear();
        w.Call("UpdateConstruction", 10000f);
        if (!b.IsComplete)
            verstoesse.Add($"{wer}: {name} von Spieler {owner + 1} wurde im Test nicht fertig");
        return b;
    }

    void aufstieg(Player p, Age ziel)
    {
        foreach (var r in new[] { Resource.Wood, Resource.Stone, Resource.Gold, Resource.Food })
            p.Resources.Add(r, 20000);
        p.Ages.TryStart(p.Resources);
        w.Call("UpdateAges", 2000f);
        if (p.Ages.Current != ziel)
            verstoesse.Add($"{wer}: Aufstieg auf {ziel} im Test gescheitert (jetzt {p.Ages.Current})");
    }

    // 1) Dunkle Zeit: ein fertiges Haus bekommt keinen Weg
    if (platz(tc1, 2, 7) is not { } pA)
    {
        verstoesse.Add($"{wer}: kein Bauplatz für das erste Haus");
        return;
    }
    var hausA = fertig(BuildingType.House, "Haus", 0, pA, 2);
    if (wege() != 0)
        verstoesse.Add($"{wer}: Dunkle Zeit - nach dem Haus liegen {wege()} Wegkacheln, erwartet keine");

    // 2) Aufstieg auf die Feudalzeit: das Haus aus der Dunklen Zeit bekommt seinen Weg
    aufstieg(w.P1, Age.Feudal);
    if (verstoesse.Count > vorher)
        return;
    int nachAufstieg = wege();
    if (!kette(hausA, tc1))
        verstoesse.Add($"{wer}: nach dem Aufstieg führt vom Haus ({hausA.X},{hausA.Y}) kein Weg zum Stadtzentrum ({nachAufstieg} Wegkacheln)");
    // Noch lag kein Weg: die Wegkacheln sind der kürzeste Weg plus höchstens der Türweg (T16:
    // die Straße läuft noch unter dem Haus bis an die Tür, höchstens DOOR_ROAD_MAX Kacheln)
    if (weglaenge(tc1, hausA.X, hausA.Y, 2) is { } kuerzester
        && (nachAufstieg < kuerzester || nachAufstieg > kuerzester + (int)Welt.Konstante("DOOR_ROAD_MAX")))
        verstoesse.Add($"{wer}: nach dem Aufstieg {nachAufstieg} Wegkacheln, erwartet {kuerzester} bis {kuerzester + (int)Welt.Konstante("DOOR_ROAD_MAX")} (kürzester Weg + Türweg)");
    // T16: die Tür des Hauses ist an den Weg angeschlossen
    if (w.Call("DoorRoadOf", hausA) == null)
        verstoesse.Add($"{wer}: nach dem Aufstieg liegt an der Tür des Hauses kein Weg (T16)");

    // 3) Feudalzeit: ein neues Haus bekommt beim Fertigwerden seinen Weg
    if (platz(tc1, 2, 11) is not { } pB)
    {
        verstoesse.Add($"{wer}: kein Bauplatz für das zweite Haus");
        return;
    }
    var hausB = fertig(BuildingType.House, "Haus", 0, pB, 2);
    int nachB = wege();
    if (nachB <= nachAufstieg)
        verstoesse.Add($"{wer}: Feudalzeit - das neue Haus ({hausB.X},{hausB.Y}) hat keinen Weg bekommen");
    else if (!kette(hausB, tc1))
        verstoesse.Add($"{wer}: Feudalzeit - vom neuen Haus ({hausB.X},{hausB.Y}) führt kein Weg zum Stadtzentrum");

    // 3b) Auch ein Haus weit draußen bekommt seinen Weg bis ans Stadtzentrum (C16c - bis dahin
    //     endete die Suche nach 30 Kacheln)
    int weit = 0;
    if (platz(tc1, 2, 26) is { } pD)
    {
        var hausD = fertig(BuildingType.House, "Haus", 0, pD, 2);
        weit = wege() - nachB;
        if (!kette(hausD, tc1))
            verstoesse.Add($"{wer}: vom Haus weit draußen ({hausD.X},{hausD.Y}) führt kein Weg zum Stadtzentrum ({weit} neue Wegkacheln)");
    }
    int nachD = wege();

    // 4) Eine Mauer bekommt keinen Weg
    if (platz(tc1, 1, 9) is { } pM)
    {
        fertig(BuildingType.PalisadeWall, "Palisadenmauer", 0, pM, 1);
        if (wege() != nachD)
            verstoesse.Add($"{wer}: die Palisadenmauer hat {wege() - nachD} Wegkacheln bekommen, erwartet keine");
    }

    // 5) Der Gegner ist noch in der Dunklen Zeit: sein Haus bleibt ohne Weg ...
    if (platz(tc2, 2, 7) is not { } pC)
    {
        verstoesse.Add($"{wer}: kein Bauplatz für das Haus des Gegners");
        return;
    }
    int vorC = wege();
    var hausC = fertig(BuildingType.House, "Haus", 1, pC, 2);
    if (wege() != vorC || !ringOhneWeg(hausC))
        verstoesse.Add($"{wer}: Gegner in der Dunklen Zeit - sein Haus hat einen Weg bekommen ({wege() - vorC} Kacheln)");

    // ... bis er selbst in die Feudalzeit aufsteigt
    aufstieg(w.P2, Age.Feudal);
    if (verstoesse.Count == vorher && !kette(hausC, tc2))
        verstoesse.Add($"{wer}: nach dem Aufstieg des Gegners führt von seinem Haus kein Weg zu seinem Stadtzentrum");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Dunkle Zeit kein Weg, Aufstieg {nachAufstieg} Kacheln, neues Haus +{nachB - nachAufstieg}, "
                          + $"weit draußen +{weit}, Mauer ohne Weg, Gegner erst nach seinem Aufstieg");
}

// Prüft, dass eine Reihe frei ist: Gras oder Sand, keine Ressource, kein
// Gebäude, kein Feld, kein Weg — begehbar.
static bool ReiheFrei(TileMap map, int x, int y, int laenge)
{
    if (y < 0 || y >= map.Height || x < 0 || x + laenge > map.Width)
        return false;
    for (int i = 0; i < laenge; i++)
    {
        var t = map.GetTile(x + i, y);
        if (t == null || t.RoadLevel >= 1
            || !string.IsNullOrEmpty(t.Building) || t.Farm
            || t.ResourceType != null || t.Food != FoodSource.None
            || t.Type is not (TileType.Grassland or TileType.Sand))
            return false;
    }
    return true;
}

// Reparatur (C15): beschädigte Gebäude lassen sich wieder herstellen —
// Kosten und Dauer fallen anteilig zum fehlenden Schadensvolumen: zu 50 %
// angeschlagen kostet und dauert die Reparatur rund die Hälfte. Mehr
// Arbeiter beschleunigen (AoE-II-Formel), ein unverletztes Gebäude wird
// weder repariert noch bezahlt.
static void Reparatur(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Reparatur";
    var w = new Welt();
    int vorher = verstoesse.Count;
    var arbeiter = w.Dorfbewohner().ToList();
    if (arbeiter.Count < 3)
    {
        verstoesse.Add($"{wer}: weniger als 3 Dorfbewohner auf der Karte");
        return;
    }

    // Haus in der Nähe des Dorfs (1 Erbauer), danach zu 50 % beschädigt.
    w.Waehle(new List<Unit> { arbeiter[0] });
    var platz = w.Bauplatz(BuildingType.House, arbeiter[0], 3);
    w.Call("PlaceBuilding", BuildingType.House, platz);
    var haus = w.Map.Buildings.Last();
    w.LaufeBis(() => haus.IsComplete, 60f);
    if (!haus.IsComplete)
    {
        verstoesse.Add($"{wer}: das Haus ist nach 60 s nicht fertig");
        return;
    }
    int max = haus.MaxHealth;
    haus.Health = max / 2;
    var erwartet = BuildingRules.RepairCostOf(BuildingType.House, haus.Health, max);

    // 1) Ein Reparateur: anteilige Kosten vor dem Auftrag, anteilige
    //    Dauer bis zum vollen Zustand.
    int holzVorher = w.P1.Resources[Resource.Wood];
    w.Waehle(new List<Unit> { arbeiter[1] });
    w.Linksklick(w.Map.GridToWorld(new Vector2(haus.X + 1, haus.Y + 1)));
    w.LaufeBis(() => false, 0.4f);
    int bezahlt = holzVorher - w.P1.Resources[Resource.Wood];
    if (bezahlt != erwartet[Resource.Wood])
        verstoesse.Add($"{wer}: 50 % Schaden kostet {bezahlt} Holz, erwartet {erwartet[Resource.Wood]} (die Hälfte von {25})");
    if (haus.Repair == null)
    {
        verstoesse.Add($"{wer}: nach dem Klick auf das beschädigte Haus fehlt der Reparatur-Auftrag");
        return;
    }
    if (arbeiter[1].BuildSite != haus)
        verstoesse.Add($"{wer}: der Dorfbewohner wurde nicht zur Reparatur geschickt");
    w.LaufeBis(() => arbeiter[1].BuildSite == haus && arbeiter[1].State == UnitState.Building, 30f);
    float tEins = w.LaufeBis(() => haus.Health >= max, 90f);
    float soll = BuildingRules.RepairSecondsOf(BuildingType.House, max / 2, max);
    if (haus.Health < max)
        verstoesse.Add($"{wer}: nach 90 s Reparatur stehen immer noch {haus.Health}/{max} LP");
    if (Math.Abs(tEins - soll) > 0.2f * soll)
        verstoesse.Add($"{wer}: 1 Reparateur braucht {tEins:0.0} s, erwartet rund {soll:0.0} s (die halbe Bauzeit)");
    w.LaufeBis(() => false, 0.5f);
    if (haus.Repair != null)
        verstoesse.Add($"{wer}: nach der Fertigstellung fehlt der Auftrag");
    if (arbeiter[1].BuildSite == haus)
        verstoesse.Add($"{wer}: nach der Fertigstellung fehlt der Arbeiter");

    // 2) Mehr Reparateure sind schneller (2 + n-2)/3 = (n + 2) / 3 schnell).
    w.Waehle(new List<Unit> { arbeiter[0] });
    var platzB = w.Bauplatz(BuildingType.House, arbeiter[0], 3, nahAn: platz, hoechstens: 8);
    w.Call("PlaceBuilding", BuildingType.House, platzB);
    var hausB = w.Map.Buildings.Last();
    w.LaufeBis(() => hausB.IsComplete, 60f);
    if (!hausB.IsComplete)
    {
        verstoesse.Add($"{wer}: das zweite Haus ist nach 60 s nicht fertig");
        return;
    }
    hausB.Health = max / 2;
    w.Waehle(new List<Unit> { arbeiter[1], arbeiter[2] });
    w.Linksklick(w.Map.GridToWorld(new Vector2(hausB.X + 1, hausB.Y + 1)));
    w.LaufeBis(() => false, 0.1f);   // den Befehl ankommen lassen
    if (hausB.Repair == null)
    {
        verstoesse.Add($"{wer}: beim zweiten Haus fehlt der Reparatur-Auftrag");
        return;
    }
    int reparateure = Math.Max(1, arbeiter.Count(u => u.BuildSite == hausB));
    w.LaufeBis(() => arbeiter.Any(u => u.BuildSite == hausB && u.State == UnitState.Building), 30f);
    float tViele = w.LaufeBis(() => hausB.Health >= max, 90f);
    if (hausB.Health < max)
        verstoesse.Add($"{wer}: das zweite Haus ist nach 90 s nicht repariert");
    float vieleSoll = soll / ((reparateure + 2f) / 3f);
    if (Math.Abs(tViele - vieleSoll) > 0.2f * vieleSoll)
        verstoesse.Add($"{wer}: {reparateure} Reparateure brauchen {tViele:0.0} s, erwartet rund {vieleSoll:0.0} s");
    if (reparateure >= 2 && tViele >= tEins)
        verstoesse.Add($"{wer}: {reparateure} Reparateure ({tViele:0.0} s) sind nicht schneller als einer ({tEins:0.0} s)");

    // 3) Ein unverletztes Gebäude wird weder repariert noch bezahlt.
    int holzVor3 = w.P1.Resources[Resource.Wood];
    w.Waehle(new List<Unit> { arbeiter[2] });
    w.Linksklick(w.Map.GridToWorld(new Vector2(haus.X + 1, haus.Y + 1)));
    w.LaufeBis(() => false, 0.4f);
    if (w.P1.Resources[Resource.Wood] != holzVor3)
        verstoesse.Add($"{wer}: das unverletzte Haus wurde bezahlt ({holzVor3} → {w.P1.Resources[Resource.Wood]})");
    if (haus.Repair != null)
        verstoesse.Add($"{wer}: dem unverletzten Haus fehlt ein Reparatur-Auftrag");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: 50 % Schaden → {bezahlt} Holz (Hälfte) und {tEins:0.0} s mit 1, {tViele:0.0} s mit {reparateure}; unverletzt wird nichts bezahlt");
}

// Neue Gebäude (L2): unter der ersten Tastenreihe liegt eine zweite mit den Gebäuden,
// die das Zeitalter freischaltet - Dunkle Zeit Kaserne und Palisadenmauer, ab der
// Feudalzeit Schießstand, Stall, Schmiede, Markt und Steinmauer, ab der Ritterzeit
// Stadtzentrum, Belagerungswerkstatt, Universität, Kloster und Burg, in der
// Imperialzeit das Wunder. Jedes lässt sich per Taste wählen, kostet laut
// BuildingRules und steht danach als richtiger Kerntyp auf der Karte; nach einem
// Mauerstück bleibt der Setzmodus an, damit man eine Reihe legen kann.
static void Neubauten(int karte, List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = $"Karte {karte}, Neubauten";
    var w = new Welt();
    int vorher = verstoesse.Count;
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
    var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
        ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
    foreach (var r in new[] { Resource.Wood, Resource.Stone, Resource.Gold, Resource.Food })
        w.P1.Resources.Add(r, 20000);

    var neu = new (Keys Taste, BuildingType Typ, string Name, Age Ab)[]
    {
        (Keys.K, BuildingType.Barracks, "Kaserne", Age.Dark),
        (Keys.P, BuildingType.PalisadeWall, "Palisadenmauer", Age.Dark),
        (Keys.S, BuildingType.ArcheryRange, "Schießstand", Age.Feudal),
        (Keys.L, BuildingType.Stable, "Stall", Age.Feudal),
        (Keys.E, BuildingType.Blacksmith, "Schmiede", Age.Feudal),
        (Keys.R, BuildingType.Market, "Markt", Age.Feudal),
        (Keys.W, BuildingType.StoneWall, "Steinmauer", Age.Feudal),
        (Keys.Z, BuildingType.TownCenter, "Stadtzentrum", Age.Castle),
        (Keys.X, BuildingType.SiegeWorkshop, "Belagerungswerkstatt", Age.Castle),
        (Keys.U, BuildingType.University, "Universität", Age.Castle),
        (Keys.O, BuildingType.Monastery, "Kloster", Age.Castle),
        (Keys.C, BuildingType.Castle, "Burg", Age.Castle),
        (Keys.N, BuildingType.Wonder, "Wunder", Age.Imperial),
    };
    var arbeiter = w.Dorfbewohner().Take(3).ToList();

    // Ein Tastendruck, wie das Spiel ihn sieht: ein Bild gedrückt, eines losgelassen
    void Taste(Keys k)
    {
        var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
        var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released, ButtonState.Released);
        w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
        w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
    }

    // Ohne Dorfbewohner gibt es keine Bautasten, also nur die erste Reihe
    w.Waehle(new List<Unit>());
    w.Call("LayoutButtons");
    var ohne = w.Tasten();
    int obenY = ohne[0].Rect.Y;
    if (ohne.Any(t => t.Rect.Y != obenY))
        verstoesse.Add($"{wer}: ohne Auswahl Tasten außerhalb der ersten Reihe ({string.Join(" ", ohne.Select(t => t.Label))})");

    foreach (var age in new[] { Age.Dark, Age.Feudal, Age.Castle, Age.Imperial })
    {
        if (age != Age.Dark)
        {
            ages.TryStart(w.P1.Resources);
            ages.Update(1000f);
        }
        if (ages.Current != age)
        {
            verstoesse.Add($"{wer}: Aufstieg nach {age} gescheitert (jetzt {ages.Current})");
            return;
        }
        w.Waehle(arbeiter);
        w.Call("LayoutButtons");
        var tasten = w.Tasten();
        var oben = tasten.Where(t => t.Rect.Y == obenY).ToList();
        var unten = tasten.Where(t => t.Rect.Y != obenY).ToList();
        // Der Hafen (D) steht seit 2026-11-07 in jedem Zeitalter in der ersten Reihe, hinter dem Wachturm
        var obenSoll = new[] { "H", "M", "F", "B", "G", "T", "D", "." }
            .Where(l => l != "T" || age >= Age.Feudal).ToArray();
        var untenSoll = neu.Where(e => e.Ab <= age).Select(e => e.Taste.ToString()).ToArray();
        if (!oben.Select(t => t.Label).SequenceEqual(obenSoll))
            verstoesse.Add($"{wer}, {age}: erste Reihe [{string.Join(" ", oben.Select(t => t.Label))}], erwartet [{string.Join(" ", obenSoll)}]");
        if (!unten.Select(t => t.Label).SequenceEqual(untenSoll))
            verstoesse.Add($"{wer}, {age}: zweite Reihe [{string.Join(" ", unten.Select(t => t.Label))}], erwartet [{string.Join(" ", untenSoll)}]");
        if (unten.Count == 0 || oben.Count == 0)
            continue;
        int y = unten[0].Rect.Y;
        if (unten.Any(t => t.Rect.Y != y))
            verstoesse.Add($"{wer}, {age}: die zweite Reihe liegt nicht auf einer Höhe");
        if (y < oben.Max(t => t.Rect.Bottom))
            verstoesse.Add($"{wer}, {age}: zweite Reihe (y {y}) nicht unter der ersten (unten {oben.Max(t => t.Rect.Bottom)})");
        if (unten.Max(t => t.Rect.Bottom) > bh)
            verstoesse.Add($"{wer}, {age}: zweite Reihe ragt unten aus dem Fenster");
        if (unten[0].Rect.X != oben[0].Rect.X)
            verstoesse.Add($"{wer}, {age}: zweite Reihe beginnt bei x {unten[0].Rect.X}, die erste bei {oben[0].Rect.X}");
        for (int i = 1; i < unten.Count; i++)
            if (unten[i].Rect.Left < unten[i - 1].Rect.Right)
                verstoesse.Add($"{wer}, {age}: Tasten {unten[i - 1].Label} und {unten[i].Label} überlappen");
        foreach (var e in neu)
        {
            Taste(e.Taste);
            bool an = Equals(w.Get("placing"), e.Typ);
            if (e.Ab <= age && !an)
                verstoesse.Add($"{wer}, {age}: Taste {e.Taste} setzt nicht {e.Name} (Setzmodus {w.Get("placing") ?? "aus"})");
            if (e.Ab > age && w.Get("placing") != null)
                verstoesse.Add($"{wer}, {age}: Taste {e.Taste} - Setzmodus {w.Get("placing")}, {e.Name} gibt es erst ab {e.Ab}");
            if (an)
            {
                Taste(e.Taste);   // dieselbe Taste noch einmal schaltet aus
                if (w.Get("placing") != null)
                    verstoesse.Add($"{wer}, {age}: Taste {e.Taste} zweimal - Setzmodus bleibt an");
            }
            w.Set("placing", null);
        }
        foreach (var t in new[] { "Q", "A", "." })
            if (tasten.Count(x => x.Label == t) > 1)
                verstoesse.Add($"{wer}, {age}: Taste {t} doppelt");
    }

    // Imperialzeit: jedes neue Gebäude setzen. Ohne Nebel - sonst ist das erkundete
    // Startgebiet nach ein paar großen Gebäuden voll
    TileMap.TestNoFog = true;
    try
    {
    foreach (var e in neu)
    {
        // Stadtzentrum: es gibt genau EINES (Spielregel, DefeatRule) — ein
        // zweites lässt sich nicht setzen.
        if (e.Typ == BuildingType.TownCenter)
            continue;
        w.Waehle(arbeiter);
        w.Call("TogglePlacing", e.Typ);
        var kosten = AoE.Core.Economy.BuildingRules.CostOf(e.Typ);
        var vor = kosten.Keys.ToDictionary(r => r, r => w.P1.Resources[r]);
        Vector2 platz;
        try { platz = w.Bauplatz(e.Typ, arbeiter[0], 6); }
        catch (InvalidOperationException) { verstoesse.Add($"{wer}: kein Bauplatz für {e.Name}"); continue; }
        int anzahl = w.Map.Buildings.Count;
        w.Call("PlaceBuilding", e.Typ, platz);
        if (w.Map.Buildings.Count != anzahl + 1)
        {
            verstoesse.Add($"{wer}: {e.Name} nicht gesetzt");
            continue;
        }
        var b = w.Map.Buildings.Last();
        if (b.Core.BuildingType != e.Typ || b.Type != e.Name)
            verstoesse.Add($"{wer}: gesetzt {b.Type}/{b.Core.BuildingType}, erwartet {e.Name}/{e.Typ}");
        int seite = AoE.Core.Economy.BuildingRules.SizeOf(e.Typ);
        if (b.Width != seite || b.Height != seite)
            verstoesse.Add($"{wer}: {e.Name} {b.Width}x{b.Height}, erwartet {seite}x{seite}");
        foreach (var (r, menge) in kosten)
            if (w.P1.Resources[r] != vor[r] - menge)
                verstoesse.Add($"{wer}: {e.Name} - {r} {vor[r]} -> {w.P1.Resources[r]}, erwartet {menge} weniger");
        if (b.IsComplete || b.Construction == null)
            verstoesse.Add($"{wer}: {e.Name} ist keine Baustelle");
        bool mauer = e.Typ is BuildingType.PalisadeWall or BuildingType.StoneWall;
        if (mauer && !Equals(w.Get("placing"), e.Typ))
            verstoesse.Add($"{wer}: nach einem Stück {e.Name} ist der Setzmodus aus - für eine Mauerreihe soll er an bleiben");
        if (!mauer && w.Get("placing") != null)
            verstoesse.Add($"{wer}: nach {e.Name} bleibt der Setzmodus {w.Get("placing")} an");
        w.Set("placing", null);
    }
    }
    finally
    {
        TileMap.TestNoFog = false;
    }

    // Ein Mauerstück wird von einem Arbeiter fertig gebaut
    var w2 = new Welt();
    var maurer = w2.Dorfbewohner().First();
    w2.Waehle(new List<Unit> { maurer });
    var stelle = w2.Bauplatz(BuildingType.PalisadeWall, maurer, 3);
    w2.Call("PlaceBuilding", BuildingType.PalisadeWall, stelle);
    var stueck = w2.Map.Buildings.Last();
    float dauer = w2.LaufeBis(() => stueck.IsComplete, 30f);
    if (stueck.Core.BuildingType != BuildingType.PalisadeWall || !stueck.IsComplete)
        verstoesse.Add($"{wer}: Palisadenstück nach 30 s nicht fertig");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: zweite Reihe je Zeitalter, Tasten, 13 Gebäude gesetzt, Palisade fertig nach {dauer:0.0} s");
}

// Türen (T1): wer abliefert, steht direkt vor der Tür der Abgabestelle - an der
// Unterkante der Grundfläche, in der Spalte der Tür (DoorFraction, am Bild gemessen),
// nicht irgendwo im Ring ums Gebäude oder eine Kachel daneben. Ist die Türkachel
// verstellt, steht er so nah an der Tür wie möglich, mit den Füßen am Gebäude.
static void Tueren(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Türen";
    int vorher = verstoesse.Count;
    const int T = 32;
    var notiz = new List<string>();

    static bool Nimmt(Building g, Resource r) => g.Core.DropOffType switch
    {
        AoE.Core.Entities.ResourceDropOff.TownCenter => true,
        AoE.Core.Entities.ResourceDropOff.Mill => r == Resource.Food,
        AoE.Core.Entities.ResourceDropOff.LumberCamp => r == Resource.Wood,
        AoE.Core.Entities.ResourceDropOff.MiningCamp => r is Resource.Gold or Resource.Stone,
        _ => false,
    };

    static float Abstand(Vector2 p, Building g)
    {
        float dx = Math.Max(Math.Max(g.X * T - p.X, 0), p.X - (g.X + g.Width) * T);
        float dy = Math.Max(Math.Max(g.Y * T - p.Y, 0), p.Y - (g.Y + g.Height) * T);
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    // Wo der Dorfbewohner beim Abliefern steht (sein Ort in dem Bild, in dem die
    // Traglast gutgeschrieben wird) und an welchem Gebäude
    (Vector2 Ort, Building Ziel)? Abgabe(Welt w, Unit u, Resource r, float sekunden)
    {
        int traglast = 0;
        Vector2? ort = null;
        w.LaufeBis(() =>
        {
            int jetzt = u.Job?.Carrying ?? 0;
            if (traglast > 0 && jetzt == 0 && u.Job != null)
                ort = u.Position;
            traglast = jetzt;
            return ort != null;
        }, sekunden);
        if (ort == null)
            return null;
        var ziel = w.Map.Buildings.Where(g => g.OwnerId == 0 && g.IsComplete && Nimmt(g, r))
            .OrderBy(g => Abstand(ort.Value, g)).First();
        return (ort.Value, ziel);
    }

    void Pruefe(Welt w, string fall, (Vector2 Ort, Building Ziel)? ergebnis, string erwartet)
    {
        if (ergebnis is not { } e)
        {
            verstoesse.Add($"{wer}, {fall}: keine Abgabe beobachtet");
            return;
        }
        var b = e.Ziel;
        if (b.Type != erwartet)
            verstoesse.Add($"{wer}, {fall}: abgeliefert an {b.Type}, erwartet {erwartet}");
        float anteil = (float)w.Call("DoorFraction", b);
        float tuerX = (b.X + anteil * b.Width) * T, kante = (b.Y + b.Height) * T;
        int spalte = Math.Clamp((int)(tuerX / T), b.X, b.X + b.Width - 1);
        if (w.Map.IsWalkable(spalte, b.Y + b.Height))
        {
            if (Math.Abs(e.Ort.X - tuerX) > 0.3f * T)
                verstoesse.Add($"{wer}, {fall}: steht {e.Ort.X - tuerX:+0;-0} px neben der Tür von {b.Type} (Tür bei x {tuerX:0}, er bei {e.Ort.X:0})");
            if (e.Ort.Y < kante || e.Ort.Y > kante + 0.2f * T)
                verstoesse.Add($"{wer}, {fall}: steht nicht an der Unterkante von {b.Type} (Kante y {kante:0}, er bei {e.Ort.Y:0})");
        }
        else
        {
            // Ersatz: die begehbare Ringkachel, deren Mitte der Tür am nächsten liegt
            var tuer = new Vector2(tuerX, kante);
            var ersatz = Enumerable.Range(b.X - 1, b.Width + 2)
                .SelectMany(x => Enumerable.Range(b.Y - 1, b.Height + 2).Select(y => (x, y)))
                .Where(c => (c.x == b.X - 1 || c.x == b.X + b.Width || c.y == b.Y - 1 || c.y == b.Y + b.Height)
                            && w.Map.IsWalkable(c.x, c.y))
                .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(new Vector2(c.x, c.y)), tuer))
                .First();
            if (w.Map.WorldToGrid(e.Ort) != new Vector2(ersatz.x, ersatz.y))
                verstoesse.Add($"{wer}, {fall}: Türkachel verstellt - steht in Kachel {w.Map.WorldToGrid(e.Ort)}, die der Tür nächste freie ist ({ersatz.x}, {ersatz.y})");
            if (Abstand(e.Ort, b) > 0.2f * T)
                verstoesse.Add($"{wer}, {fall}: Türkachel verstellt, aber {Abstand(e.Ort, b):0} px vom Gebäude entfernt");
        }
        notiz.Add($"{fall} {e.Ort.X - tuerX:+0;-0}/{e.Ort.Y - kante:0} px");
    }

    // Ein Dorfbewohner holt Holz vom nächsten Wald und bringt es zurück
    Unit Holzholer(Welt w)
    {
        var u = w.Dorfbewohner().First();
        var start = w.Map.WorldToGrid(u.Position);
        Vector2? baum = null;
        float best = float.MaxValue;
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
            {
                var t = w.Map.GetTile(x, y);
                if (t?.ResourceType != Resource.Wood || t.ResourceAmount <= 0)
                    continue;
                float d = Vector2.Distance(start, new Vector2(x, y));
                if (d < best && Enumerable.Range(-1, 3).Any(dx => w.Map.IsWalkable(x + dx, y)))
                {
                    best = d;
                    baum = new Vector2(x, y);
                }
            }
        w.Waehle(new List<Unit> { u });
        w.Linksklick(w.Map.GridToWorld(baum ?? throw new InvalidOperationException("kein Wald")));
        return u;
    }

    TileMap.TestNoFog = true;
    try
    {
        // Stadtzentrum, Dunkle Zeit
        var w = new Welt();
        var u = Holzholer(w);
        Pruefe(w, "Stadtzentrum", Abgabe(w, u, Resource.Wood, 120f), "Stadtzentrum");

        // Stadtzentrum, Imperialzeit - dort liegt die Tür woanders
        w = new Welt();
        var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
            ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
        foreach (var r in new[] { Resource.Food, Resource.Gold, Resource.Wood, Resource.Stone })
            w.P1.Resources.Add(r, 20000);
        for (int i = 0; i < 3; i++)
        {
            ages.TryStart(w.P1.Resources);
            ages.Update(1000f);
        }
        u = Holzholer(w);
        Pruefe(w, "Stadtzentrum Imperialzeit", Abgabe(w, u, Resource.Wood, 120f), "Stadtzentrum");

        // Türkachel verstellt: so nah an der Tür wie möglich, am Gebäude
        w = new Welt();
        var tc = w.Map.Buildings.First(g => g.OwnerId == 0 && g.Type == "Stadtzentrum");
        float f = (float)w.Call("DoorFraction", tc);
        int sp = Math.Clamp((int)(tc.X + f * tc.Width), tc.X, tc.X + tc.Width - 1);
        if (w.Map.IsWalkable(sp, tc.Y + tc.Height))
            w.Map.AddBuilding(sp, tc.Y + tc.Height, "Haus", 0, 1);
        u = Holzholer(w);
        Pruefe(w, "Tür verstellt", Abgabe(w, u, Resource.Wood, 120f), "Stadtzentrum");

        // Eingesperrt: wer die Abgabestelle nicht erreichen kann, liefert nicht ab -
        // der Auftrag endet, die Traglast bleibt
        w = new Welt();
        u = Holzholer(w);
        w.LaufeBis(() => u.Job?.Phase == AoE.Core.Economy.GatherPhase.ToDropOff, 120f);
        var zelle = w.Map.WorldToGrid(u.Position);
        for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
                if ((dx != 0 || dy != 0) && w.Map.IsWalkable((int)zelle.X + dx, (int)zelle.Y + dy))
                    w.Map.AddBuilding((int)zelle.X + dx, (int)zelle.Y + dy, "Haus", 0, 1);
        int holzVorher = w.P1.Resources[Resource.Wood];
        int last = u.Job?.Carrying ?? 0;
        w.Call("FollowJob", u);
        w.LaufeBis(() => false, 10f);
        if (last == 0)
            verstoesse.Add($"{wer}, eingesperrt: Dorfbewohner trug nichts");
        else if (w.P1.Resources[Resource.Wood] != holzVorher)
            verstoesse.Add($"{wer}, eingesperrt: lieferte {w.P1.Resources[Resource.Wood] - holzVorher} Holz ab, obwohl die Abgabestelle nicht erreichbar ist");

        // Holzfällerlager: die Erbauer sammeln danach Holz und liefern dort ab
        w = new Welt();
        var arbeiter = w.Dorfbewohner().ToList();
        w.Waehle(arbeiter);
        var platz = w.Bauplatz(BuildingType.LumberCamp, arbeiter[0], 3, waldImUmkreis: 5);
        w.Call("PlaceBuilding", BuildingType.LumberCamp, platz);
        var lager = w.Map.Buildings.Last();
        w.LaufeBis(() => lager.IsComplete, 60f);
        if (!lager.IsComplete)
            verstoesse.Add($"{wer}: Holzfällerlager nach 60 s nicht fertig");
        else
        {
            // Die Karten sind jedes Mal neu: liegt der Baum näher am Stadtzentrum, liefert
            // der Dorfbewohner zu Recht dort ab. Jede Abgabe prüft die Tür ihres Gebäudes;
            // das Lager kommt dran, sobald er es anläuft
            bool amLager = false;
            for (int i = 0; i < 4 && !amLager; i++)
            {
                var abgabe = Abgabe(w, arbeiter[0], Resource.Wood, 120f);
                amLager = abgabe?.Ziel == lager;
                Pruefe(w, amLager ? "Holzfällerlager" : $"Abgabe {i + 1} am Stadtzentrum", abgabe,
                       amLager ? "Holzfällerlager" : "Stadtzentrum");
            }
            if (!amLager)
                Console.WriteLine($"  --  {wer}: in vier Abgaben nie am Holzfällerlager - der Wald liegt näher am Stadtzentrum");
        }
    }
    finally
    {
        TileMap.TestNoFog = false;
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: abgeliefert direkt vor der Tür ({string.Join(", ", notiz)})");
}

// Gebäude auswählen (B1): ein Rechtsklick auf ein Gebäude wählt es aus und hebt die
// Einheitenauswahl auf; ein Linksklick ebenso, solange nichts ausgewählt ist - mit
// Dorfbewohnern bleibt er ein Befehl. Q (Dorfbewohner) und A (Zeitalter) gibt es nur
// mit ausgewähltem eigenen Stadtzentrum, ein zweites Stadtzentrum bildet selbst aus.
// Fremde Gebäude nur, wenn erkundet; sie zeigen ihren Status, aber keine Tasten.
static void Auswahl(int karte, List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = $"Karte {karte}, Gebäudeauswahl";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
    const float zoom = 2f;   // bei Zoom 1 läge ein Stadtzentrum in der Kartenecke unter der Minimap
    w.Set("cameraZoom", zoom);
    w.Set("cameraPosition", Vector2.Zero);
    w.P1.Resources.Add(Resource.Food, 2000);
    var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
        ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
    var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Type == "Stadtzentrum");
    var fremd = w.Map.Buildings.First(b => b.OwnerId != 0 && b.Type == "Stadtzentrum");
    var dorf = w.Dorfbewohner().ToList();
    int T = w.Map.TileSize;
    Vector2 Mitte(Building b) => new Vector2((b.X + b.Width / 2f) * T, (b.Y + b.Height / 2f) * T);
    object Gewaehlt() => w.Get("selectedBuilding");
    List<string> Tasten() { w.Call("LayoutButtons"); return w.Tasten().Select(t => t.Label).ToList(); }
    string Status(Building b) => (string)w.Call("BuildingStatus", b);
    var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
    void Maus(Vector2 p, ButtonState links, ButtonState rechts)
        => w.Call("HandleRtsInput", gt, new KeyboardState(),
                  new MouseState((int)p.X, (int)p.Y, 0, links, ButtonState.Released, rechts, ButtonState.Released, ButtonState.Released));
    // Kamera so, dass der Weltpunkt mittig im freien Kartenbereich steht (zwischen
    // oberer und unterer Leiste); die Maus dabei mittig, damit kein Kantenscrollen
    // auslöst. Zurück kommt der Bildschirmpunkt des Weltpunkts nach ClampCamera
    Vector2 ZeigeAuf(Vector2 welt)
    {
        int mitte = 56 + (bh - 56 - 200) / 2;   // Mitte des freien Kartenbereichs (HUD_TOP 56, Leiste 200)
        w.Set("cameraPosition", new Vector2(bw / 2f, mitte) / zoom - welt);
        Maus(new Vector2(bw / 2f, mitte), ButtonState.Released, ButtonState.Released);
        return (welt + (Vector2)w.Get("cameraPosition")) * zoom;
    }
    // Ein Punkt des Gebäudes, der nach dem Ausrichten nicht unter Leiste oder Minimap
    // liegt - ein Stadtzentrum in der Kartenecke kann die Kamera nicht mittig zeigen
    Vector2 Sichtbar(Building b)
    {
        foreach (float fy in new[] { 0.5f, 0.3f, 0.1f })
            foreach (float fx in new[] { 0.5f, 0.3f, 0.1f })
            {
                var welt = new Vector2((b.X + fx * b.Width) * T, (b.Y + fy * b.Height) * T);
                var bild = ZeigeAuf(welt);
                if (!(bool)w.Call("IsOverHud", new Point((int)bild.X, (int)bild.Y)))
                    return welt;
            }
        verstoesse.Add($"{wer}: Testaufbau - kein Punkt von {b.Type} bei {b.X},{b.Y} liegt frei im Bild");
        return Mitte(b);
    }
    void Rechtsklick(Vector2 welt)
    {
        var p = ZeigeAuf(welt);
        Maus(p, ButtonState.Released, ButtonState.Pressed);
        Maus(p, ButtonState.Released, ButtonState.Released);
    }
    void Linksklick(Vector2 welt)
    {
        var p = ZeigeAuf(welt);
        Maus(p, ButtonState.Pressed, ButtonState.Released);
        Maus(p, ButtonState.Released, ButtonState.Released);
    }
    void Taste(Keys k)
    {
        var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released, ButtonState.Released);
        w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
        w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
    }

    // Unerkundet: das fremde Stadtzentrum lässt sich nicht auswählen
    if (w.Map.IsTileExplored(fremd.X, fremd.Y, 0))
        Console.WriteLine($"  --  {wer}: fremdes Stadtzentrum schon erkundet, Fall unerkundet übersprungen");
    else
    {
        Rechtsklick(Mitte(fremd));
        if (Gewaehlt() != null)
            verstoesse.Add($"{wer}: unerkundetes fremdes Stadtzentrum ausgewählt");
    }

    // Rechtsklick aufs Stadtzentrum, während Dorfbewohner ausgewählt sind
    Rechtsklick(dorf[0].Position - new Vector2(0, 10));
    if (!w.Auswahl().Contains(dorf[0]))
        verstoesse.Add($"{wer}: Rechtsklick auf einen Dorfbewohner wählt ihn nicht aus");
    Rechtsklick(Mitte(tc));
    if (Gewaehlt() != tc)
        verstoesse.Add($"{wer}: Rechtsklick aufs Stadtzentrum wählt es nicht aus");
    if (w.Auswahl().Count > 0 || dorf.Any(u => u.IsSelected))
        verstoesse.Add($"{wer}: mit dem Stadtzentrum bleiben Einheiten ausgewählt");
    // Auch oben im Bild, über der Grundfläche: dort sieht man das Gebäude
    w.Call("SelectBuilding", new object[] { null });
    Rechtsklick(new Vector2((tc.X + tc.Width / 2f) * T, (tc.Y + tc.Height) * T - 2));
    if (Gewaehlt() != tc)
        verstoesse.Add($"{wer}: Rechtsklick knapp über der Unterkante trifft das Stadtzentrum nicht");
    var mitTc = Tasten();
    // W ist seit P2 der Webstuhl
    if (!mitTc.SequenceEqual(new[] { "Q", "W", "A", "." }))
        verstoesse.Add($"{wer}: mit Stadtzentrum Tasten [{string.Join(" ", mitTc)}], erwartet Q W A .");
    string s = Status(tc);
    if (!s.StartsWith("Stadtzentrum") || !s.Contains($"{tc.Health}/{tc.MaxHealth} LP"))
        verstoesse.Add($"{wer}: Status '{s}' nennt nicht Name und Lebenspunkte");

    // Q bildet aus, der Status zeigt es
    Taste(Keys.Q);
    Taste(Keys.Q);
    if (tc.Training.Count != 2)
        verstoesse.Add($"{wer}: zweimal Q - {tc.Training.Count} in der Ausbildung, erwartet 2");
    w.LaufeBis(() => false, 5f);
    s = Status(tc);
    if (!s.Contains("bildet aus: Dorfbewohner") || !s.Contains("%") || !s.Contains("+1 in der Warteschlange"))
        verstoesse.Add($"{wer}: Status während der Ausbildung '{s}'");
    if (s.Any(c => c < 32 || c > 254))
        verstoesse.Add($"{wer}: Status enthält Zeichen außerhalb 32 bis 254 ('{s}')");

    // Ein Dorfbewohner ausgewählt: kein Q, kein A, Q bildet nicht aus
    Rechtsklick(dorf[0].Position - new Vector2(0, 10));
    if (Gewaehlt() != null)
        verstoesse.Add($"{wer}: Rechtsklick auf einen Dorfbewohner lässt das Gebäude ausgewählt");
    var mitDorf = Tasten();
    if (mitDorf.Contains("Q") || mitDorf.Contains("A") || !mitDorf.Contains("H"))
        verstoesse.Add($"{wer}: mit Dorfbewohner Tasten [{string.Join(" ", mitDorf)}], erwartet Bautasten ohne Q und A");
    int inAusbildung = tc.Training.Count;
    Taste(Keys.Q);
    if (tc.Training.Count != inAusbildung)
        verstoesse.Add($"{wer}: Q ohne ausgewähltes Stadtzentrum bildet aus");

    // Linksklick mit Dorfbewohnern aufs Stadtzentrum ist ein Befehl, keine Auswahl
    Linksklick(Mitte(tc));
    if (Gewaehlt() != null)
        verstoesse.Add($"{wer}: Linksklick mit Dorfbewohnern wählt das Stadtzentrum aus");

    // Rechtsklick ins Leere: nichts ausgewählt, nur die Taste "."
    var leer = w.Map.GridToWorld(w.FreieKachel(dorf[0], 8));
    Rechtsklick(leer);
    var ohne = Tasten();
    if (Gewaehlt() != null || w.Auswahl().Count > 0 || !ohne.SequenceEqual(new[] { "." }))
        verstoesse.Add($"{wer}: nach Rechtsklick ins Leere Gebäude {Gewaehlt() ?? "keins"}, Tasten [{string.Join(" ", ohne)}]");

    // Ohne Auswahl wählt auch ein Linksklick das Gebäude
    Linksklick(Mitte(tc));
    if (Gewaehlt() != tc)
        verstoesse.Add($"{wer}: Linksklick ohne Auswahl wählt das Stadtzentrum nicht aus");

    // A startet den Aufstieg, der Status zeigt ihn
    Taste(Keys.A);
    if (ages.Target != Age.Feudal)
        verstoesse.Add($"{wer}: A mit Stadtzentrum startet keinen Aufstieg");
    else if (!Status(tc).Contains("Aufstieg in die Feudalzeit"))
        verstoesse.Add($"{wer}: Status während des Aufstiegs '{Status(tc)}'");

    TileMap.TestNoFog = true;
    try
    {
        // Fremd und erkundet: auswählbar, Status mit (Gegner), keine Tasten, Q wirkungslos
        Rechtsklick(Sichtbar(fremd));
        if (Gewaehlt() != fremd)
            verstoesse.Add($"{wer}: erkundetes fremdes Stadtzentrum nicht auswählbar");
        else
        {
            if (!Status(fremd).Contains("(Gegner)"))
                verstoesse.Add($"{wer}: Status fremd '{Status(fremd)}' ohne (Gegner)");
            var tf = Tasten();
            if (!tf.SequenceEqual(new[] { "." }))
                verstoesse.Add($"{wer}: mit fremdem Gebäude Tasten [{string.Join(" ", tf)}], erwartet nur .");
            int nahrung = w.P1.Resources[Resource.Food];
            Taste(Keys.Q);
            if (fremd.Training.Count != 0 || w.P1.Resources[Resource.Food] != nahrung)
                verstoesse.Add($"{wer}: Q bei fremdem Stadtzentrum bildet aus");
        }

        // Ein zweites Stadtzentrum bildet selbst aus
        var platz = w.Bauplatz(BuildingType.TownCenter, dorf[0], 10);
        var zweites = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Stadtzentrum", 0, 4);
        Rechtsklick(Sichtbar(zweites));
        int ersteVorher = tc.Training.Count;
        Taste(Keys.Q);
        if (Gewaehlt() != zweites || zweites.Training.Count != 1 || tc.Training.Count != ersteVorher)
            verstoesse.Add($"{wer}: zweites Stadtzentrum - ausgewählt {Gewaehlt() == zweites}, Ausbildung dort {zweites.Training.Count}, im ersten {tc.Training.Count} (vorher {ersteVorher})");

        // Eine Baustelle zeigt ihren Fortschritt
        w.Waehle(new List<Unit> { dorf[1] });
        w.Set("selectedBuilding", null);
        var hausPlatz = w.Bauplatz(BuildingType.House, dorf[1], 4);
        w.Call("PlaceBuilding", BuildingType.House, hausPlatz);
        var haus = w.Map.Buildings.Last();
        w.LaufeBis(() => haus.Construction?.Progress > 0.1f, 30f);
        Rechtsklick(Sichtbar(haus));
        if (Gewaehlt() != haus || !Status(haus).Contains("Bau ") || !Status(haus).Contains("%"))
            verstoesse.Add($"{wer}: Baustelle - ausgewählt {Gewaehlt() == haus}, Status '{Status(haus)}'");
    }
    finally
    {
        TileMap.TestNoFog = false;
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Rechts- und Linksklick, Q/A nur am eigenen Stadtzentrum, zweites bildet aus, fremd nur erkundet, Status mit Ausbildung, Aufstieg und Bau");
}

// Angriff (K2): mit Dorfbewohnern ausgewählt wählt ein Linksklick auf ein erkundetes
// fremdes Gebäude den Angriff. Sie laufen hin, schlagen alle 2 s zu, die Gebäudestärke
// sinkt sichtbar, bei 0 ist das Gebäude weg und seine Kacheln sind wieder frei. Eigene
// Gebäude greift man so nicht an, und ein neuer Befehl bricht den Angriff ab.
static void Angriff(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Angriff";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    var dorf = w.Dorfbewohner().ToList();
    int T = w.Map.TileSize;
    Vector2 Mitte(Building b) => new Vector2((b.X + b.Width / 2f) * T, (b.Y + b.Height / 2f) * T);
    var buildings = w.Map.Buildings;

    // Ein fremdes Haus in der Nähe, erkundet
    var platz = w.Bauplatz(BuildingType.House, dorf[0], 6);
    var haus = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 1, 2);
    w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
    if (!w.Map.IsTileExplored(haus.X, haus.Y, 0))
    {
        verstoesse.Add($"{wer}: Testaufbau - fremdes Haus nicht erkundet");
        return;
    }
    int voll = haus.Health;

    w.Waehle(dorf);
    w.Linksklick(Mitte(haus));
    if (dorf.Any(u => u.AttackTarget != haus))
        verstoesse.Add($"{wer}: Linksklick aufs fremde Haus - nicht alle greifen an ({string.Join(", ", dorf.Select(u => u.AttackTarget?.Type ?? "nichts"))})");

    w.LaufeBis(() => false, 20f);
    int nach20 = haus.Health;
    if (nach20 >= voll)
        verstoesse.Add($"{wer}: nach 20 s Stärke {nach20}/{voll} - sinkt nicht");
    if (dorf.Count(u => u.State == UnitState.Attacking) < dorf.Count)
        verstoesse.Add($"{wer}: nach 20 s greifen nur {dorf.Count(u => u.State == UnitState.Attacking)} von {dorf.Count} an");
    foreach (var u in dorf)
    {
        float dx = Math.Max(Math.Max(haus.X * T - u.Position.X, 0), u.Position.X - (haus.X + haus.Width) * T);
        float dy = Math.Max(Math.Max(haus.Y * T - u.Position.Y, 0), u.Position.Y - (haus.Y + haus.Height) * T);
        if (MathF.Sqrt(dx * dx + dy * dy) > 0.25f * T)
            verstoesse.Add($"{wer}: ein Angreifer steht {MathF.Sqrt(dx * dx + dy * dy):0} px vom Haus entfernt");
    }
    var status = (string)w.Call("BuildingStatus", haus);
    if (!status.Contains($"{haus.Health}/{voll} LP"))
        verstoesse.Add($"{wer}: Status '{status}' zeigt die gesunkene Stärke nicht");
    w.LaufeBis(() => false, 10f);
    if (haus.Health >= nach20 && buildings.Contains(haus))
        verstoesse.Add($"{wer}: Stärke sinkt nicht weiter ({nach20} -> {haus.Health})");

    float dauer = 30f + w.LaufeBis(() => !buildings.Contains(haus), 200f);
    if (buildings.Contains(haus))
        verstoesse.Add($"{wer}: Haus nach {dauer:0} s noch da ({haus.Health}/{voll})");
    else
    {
        for (int x = haus.X; x < haus.X + haus.Width; x++)
            for (int y = haus.Y; y < haus.Y + haus.Height; y++)
                if (!w.Map.IsWalkable(x, y) || !string.IsNullOrEmpty(w.Map.GetTile(x, y).Building))
                    verstoesse.Add($"{wer}: Kachel {x},{y} nach der Zerstörung nicht frei");
        if (dorf.Any(u => u.AttackTarget != null || u.State != UnitState.Idle))
            verstoesse.Add($"{wer}: nach der Zerstörung nicht alle untätig ({string.Join(", ", dorf.Select(u => u.State))})");
    }

    // Ein eigenes Gebäude greift ein Linksklick nicht an
    var eigen = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 0, 2);
    int eigenVoll = eigen.Health;
    w.Waehle(dorf);
    w.Linksklick(Mitte(eigen));
    w.LaufeBis(() => false, 10f);
    if (dorf.Any(u => u.AttackTarget != null) || eigen.Health < eigenVoll)
        verstoesse.Add($"{wer}: Linksklick aufs eigene Haus greift es an");

    // Ein neuer Befehl bricht den Angriff ab
    var zweites = w.Map.AddBuilding((int)platz.X + 3, (int)platz.Y, "Haus", 1, 2);
    w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
    if (w.Map.CanPlaceBuilding(zweites.X, zweites.Y, 1) || !buildings.Contains(zweites))
        verstoesse.Add($"{wer}: Testaufbau - zweites Haus nicht gesetzt");
    w.Waehle(dorf);
    w.Linksklick(Mitte(zweites));
    w.LaufeBis(() => false, 3f);
    w.Linksklick(w.Map.GridToWorld(w.FreieKachel(dorf[0], 6)));
    if (dorf.Any(u => u.AttackTarget != null))
        verstoesse.Add($"{wer}: ein Laufbefehl bricht den Angriff nicht ab");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Stärke {voll} -> {nach20} nach 20 s, Haus nach {dauer:0} s zerstört, Kacheln frei; eigenes Haus unberührt, neuer Befehl bricht ab");
}

// Soldaten (P1): Kaserne, Schießstand und Stall bilden aus, wenn sie ausgewählt sind -
// Miliz, Bogenschütze und Späher zu Kosten und Zeiten von AoE II. Die Einheit steht
// danach am Gebäude und gehört dem Spieler. Soldaten sammeln nicht, greifen aber
// Gebäude an. Baukürzel wirken nicht, solange ein Gebäude ausgewählt ist.
static void Soldaten(int karte, List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = $"Karte {karte}, Soldaten";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    int T = w.Map.TileSize;
    var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
        ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
    foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
        w.P1.Resources.Add(r, 5000);
    ages.TryStart(w.P1.Resources);
    ages.Update(1000f);   // Feudalzeit: Schießstand und Stall
    var dorf = w.Dorfbewohner().ToList();
    var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
    void Taste(Keys k)
    {
        var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released, ButtonState.Released);
        w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
        w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
    }
    List<(string Label, string Name)> Tasten()
    {
        w.Call("LayoutButtons");
        return ((System.Collections.IEnumerable)w.Get("_buttons")).Cast<object>()
            .Select(b => ((string)b.GetType().GetField("Label").GetValue(b), (string)b.GetType().GetField("Name").GetValue(b)))
            .ToList();
    }
    float Abstand(Vector2 p, Building g)
    {
        float dx = Math.Max(Math.Max(g.X * T - p.X, 0), p.X - (g.X + g.Width) * T);
        float dy = Math.Max(Math.Max(g.Y * T - p.Y, 0), p.Y - (g.Y + g.Height) * T);
        return MathF.Sqrt(dx * dx + dy * dy);
    }
    int Anzahl(UnitType typ) => w.Map.Units.Count(u => u.OwnerId == 0 && u.Type == typ);

    TileMap.TestNoFog = true;
    try
    {
        // Platz in der Bevölkerung: vier Häuser
        for (int i = 0; i < 4; i++)
        {
            var h = w.Bauplatz(BuildingType.House, dorf[0], 9 + i * 2);
            w.Map.AddBuilding((int)h.X, (int)h.Y, "Haus", 0, 2);
        }
        var faelle = new (BuildingType Typ, string Gebaeude, UnitType Einheit, string Name, Type Kern, Dictionary<Resource, int> Kosten, float Sekunden)[]
        {
            (BuildingType.Barracks, "Kaserne", UnitType.Militia, "Miliz", typeof(AoE.Core.Entities.Militia),
             new Dictionary<Resource, int> { [Resource.Food] = 60, [Resource.Gold] = 20 }, 21f),
            (BuildingType.ArcheryRange, "Schießstand", UnitType.Archer, "Bogenschütze", typeof(AoE.Core.Entities.Archer),
             new Dictionary<Resource, int> { [Resource.Wood] = 25, [Resource.Gold] = 45 }, 35f),
            (BuildingType.Stable, "Stall", UnitType.Scout, "Späher", typeof(AoE.Core.Entities.Scout),
             new Dictionary<Resource, int> { [Resource.Food] = 80 }, 30f),
        };
        var notiz = new List<string>();
        foreach (var f in faelle)
        {
            var platz = w.Bauplatz(f.Typ, dorf[0], 6);
            var g = w.Map.AddBuilding((int)platz.X, (int)platz.Y, f.Gebaeude, 0, AoE.Core.Economy.BuildingRules.SizeOf(f.Typ));
            w.Call("SelectBuilding", g);
            var tasten = Tasten();
            if (!tasten.Any(t => t.Label == "Q" && t.Name == f.Name))
                verstoesse.Add($"{wer}: {f.Gebaeude} ausgewählt - Tasten [{string.Join(" ", tasten.Select(t => t.Label + ":" + t.Name))}], erwartet Q:{f.Name}");
            var vor = f.Kosten.Keys.ToDictionary(r => r, r => w.P1.Resources[r]);
            int anzahl = Anzahl(f.Einheit);
            w.Set("hudMessage", null);
            Taste(Keys.Q);
            // Q gehört dem ausgewählten Gebäude - kein Hinweis aufs Stadtzentrum daneben
            if (w.Get("hudMessage") is string meldung && meldung.Contains("Stadtzentrum"))
                verstoesse.Add($"{wer}: Q in {f.Gebaeude} meldet zusätzlich '{meldung}'");
            if (g.Training.Count != 1)
                verstoesse.Add($"{wer}: Q in {f.Gebaeude} - {g.Training.Count} in der Ausbildung, erwartet 1");
            foreach (var (r, menge) in f.Kosten)
                if (w.P1.Resources[r] != vor[r] - menge)
                    verstoesse.Add($"{wer}: {f.Name} - {r} {vor[r]} -> {w.P1.Resources[r]}, erwartet {menge} weniger");
            w.LaufeBis(() => false, 1f);
            string status = (string)w.Call("BuildingStatus", g);
            if (!status.Contains($"bildet aus: {f.Name}"))
                verstoesse.Add($"{wer}: Status von {f.Gebaeude} '{status}'");
            float dauer = 1f + w.LaufeBis(() => Anzahl(f.Einheit) > anzahl, f.Sekunden + 5f);
            var neu = w.Map.Units.LastOrDefault(u => u.OwnerId == 0 && u.Type == f.Einheit);
            if (Anzahl(f.Einheit) <= anzahl || neu == null)
            {
                verstoesse.Add($"{wer}: {f.Name} nach {dauer:0} s nicht ausgebildet");
                continue;
            }
            if (Math.Abs(dauer - f.Sekunden) > 1.5f)
                verstoesse.Add($"{wer}: {f.Name} nach {dauer:0.0} s, erwartet {f.Sekunden} s");
            if (Abstand(neu.Position, g) > 2.5f * T)
                verstoesse.Add($"{wer}: {f.Name} steht {Abstand(neu.Position, g) / T:0.0} Kacheln vom {f.Gebaeude}");
            if (neu.Core.GetType() != f.Kern)
                verstoesse.Add($"{wer}: {f.Name} ist im Kern {neu.Core.GetType().Name}, erwartet {f.Kern.Name}");
            notiz.Add($"{f.Name} {dauer:0} s");
        }

        // Baukürzel wirken nicht, solange ein Gebäude ausgewählt ist
        Taste(Keys.H);
        if (w.Get("placing") != null)
            verstoesse.Add($"{wer}: mit ausgewähltem Gebäude schaltet H den Setzmodus ein");

        // Ein Soldat sammelt nicht, greift aber ein fremdes Gebäude an. Die Tastendrücke
        // oben haben die Kamera eingepasst - für Linksklick (Welt = Bild) zurück auf den Ursprung
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        var miliz = w.Map.Units.FirstOrDefault(u => u.OwnerId == 0 && u.Type == UnitType.Militia);
        if (miliz != null)
        {
            var start = w.Map.WorldToGrid(miliz.Position);
            Vector2? baum = null;
            for (int x = 0; x < w.Map.Width && baum == null; x++)
                for (int y = 0; y < w.Map.Height && baum == null; y++)
                    if (w.Map.GetTile(x, y)?.ResourceType == Resource.Wood && Vector2.Distance(start, new Vector2(x, y)) < 15)
                        baum = new Vector2(x, y);
            if (baum != null)
            {
                w.Waehle(new List<Unit> { miliz });
                w.Linksklick(w.Map.GridToWorld(baum.Value));
                if (miliz.Job != null)
                    verstoesse.Add($"{wer}: Miliz bekommt einen Sammelauftrag");
            }
            // Für den Angriff auf den Platz eines Dorfbewohners: am Gebäude kann die Miliz
            // zwischen Häusern und Kartenrand eingesperrt stehen (Testaufbau, nicht Spiel)
            miliz.Path.Clear();
            miliz.State = UnitState.Idle;
            miliz.Position = dorf[1].Position;
            var hp = w.Bauplatz(BuildingType.House, miliz, 4);
            var feind = w.Map.AddBuilding((int)hp.X, (int)hp.Y, "Haus", 1, 2);
            int voll = feind.Health;
            w.Waehle(new List<Unit> { miliz });
            w.Linksklick(new Vector2((feind.X + 1) * T, (feind.Y + 1) * T));
            if (miliz.AttackTarget != feind)
                verstoesse.Add($"{wer}: Linksklick aufs fremde Haus - die Miliz greift nicht an ({miliz.AttackTarget?.Type ?? "nichts"})");
            float bis = w.LaufeBis(() => feind.Health < voll, 60f);
            if (feind.Health >= voll)
                verstoesse.Add($"{wer}: Miliz greift das fremde Haus nicht an ({feind.Health}/{voll} nach 60 s)");
            else
                notiz.Add($"Miliz: Haus {voll} -> {feind.Health} nach {bis:0} s");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}; H wirkungslos mit Gebäude, Miliz sammelt nicht");
    }
    finally
    {
        TileMap.TestNoFog = false;
    }
}

// Fällstufen (Nutzer 2026-11-07: „gefällter Baum und 1-2 Stände bis zum kompletten Abbau eines
// Baumes“): drei Dorfbewohner schlagen eine Waldkachel ab (Vorrat auf 36 gesetzt, damit es schnell
// geht). Beobachtet je Bild Tile.TreeStage beider Bäume, solange die Kachel Wald ist: erst fällt der
// eine Baum (gefällt, zwei Stücke, ein Stück, Stumpf), dann der andere, nie zurück; danach wird die
// Kachel Wiese. Dazu die Rechnungen des Bildschirms: FellOrder gibt je Kachel jedem Baum eine andere
// Reihenfolge, FelledTreeRect legt den Anker des Bilds auf den Stammfuß - auch gespiegelt.
static void Faellen(int karte, List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = $"Karte {karte}, Fällen";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    var dorf = w.Dorfbewohner().ToList();
    var start = w.Map.WorldToGrid(dorf[0].Position);
    const int vorrat = 36;
    // Waldkacheln am Waldrand (ein Nachbar ist frei begehbar), die nächsten zuerst
    var kandidaten = new List<Tile>();
    for (int r = 3; r < 20 && kandidaten.Count < 3; r++)
        for (int x = (int)start.X - r; x <= start.X + r; x++)
            for (int y = (int)start.Y - r; y <= start.Y + r; y++)
            {
                if (Math.Max(Math.Abs(x - start.X), Math.Abs(y - start.Y)) != r)
                    continue;
                var t = w.Map.GetTile(x, y);
                if (t?.Type != TileType.Forest || t.ResourceType != Resource.Wood)
                    continue;
                bool rand = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }.Any(d =>
                    w.Map.GetTile(x + d.Item1, y + d.Item2) is { } n && n.Type != TileType.Forest && w.Map.IsWalkable(x + d.Item1, y + d.Item2));
                if (rand && kandidaten.Count < 3)
                    kandidaten.Add(t);
            }
    if (kandidaten.Count == 0)
    {
        verstoesse.Add($"{wer}: Aufbau - keine Waldkachel am Rand in 20 Kacheln");
        return;
    }

    var folge = new List<(int, int)>();
    TileMap.TestNoFog = true;
    try
    {
        // Die erste Kachel, an der die Holzfäller wirklich anfangen - kommt in 60 s keiner hin
        // (eingeschlossen, hinter Wasser), ist das ein Fehler des Aufbaus, nicht des Fällens
        Tile wald = null;
        var versuche = new List<string>();
        foreach (var t in kandidaten)
        {
            t.ResourceStart = vorrat;
            t.ResourceAmount = vorrat;
            w.Waehle(dorf.Take(3).ToList());
            w.Linksklick(w.Map.GridToWorld(new Vector2(t.X, t.Y)));
            w.LaufeBis(() => t.ResourceAmount < vorrat, 60f);
            if (t.ResourceAmount < vorrat)
            {
                wald = t;
                break;
            }
            versuche.Add($"({t.X}, {t.Y})");
        }
        if (wald == null)
        {
            verstoesse.Add($"{wer}: Aufbau - an keiner der Randkacheln {string.Join(" ", versuche)} fangen die Holzfäller an");
            return;
        }
        // Den Anfang hat die Suche schon verbraucht - die Stufen ab dort
        folge.Add((wald.TreeStage(0, 2), wald.TreeStage(1, 2)));
        float dauer = w.LaufeBis(() =>
        {
            if (wald.Type == TileType.Forest)
            {
                var jetzt = (wald.TreeStage(0, 2), wald.TreeStage(1, 2));
                if (folge.Count == 0 || folge[^1] != jetzt)
                    folge.Add(jetzt);
            }
            return wald.Type != TileType.Forest;
        }, 400f);
        string gesehen = string.Join(" ", folge.Select(f => $"{f.Item1}{f.Item2}"));
        var erwartet = new[] { (1, 0), (2, 0), (3, 0), (4, 0), (4, 1), (4, 2), (4, 3) };
        if (wald.Type == TileType.Forest)
            verstoesse.Add($"{wer}: nach {dauer:0} s ist die Kachel noch Wald (Vorrat {wald.ResourceAmount} von {vorrat}; Stufen {gesehen}; "
                + $"Kachel ({wald.X}, {wald.Y}), Holzfäller an {string.Join(", ", dorf.Take(3).Select(u => $"{w.Map.WorldToGrid(u.Position)} {u.Job?.Phase.ToString() ?? "-"} {u.Job?.Source}"))})");
        else if (!folge.SequenceEqual(erwartet))
            verstoesse.Add($"{wer}: Stufen der beiden Bäume {gesehen}, erwartet {string.Join(" ", erwartet.Select(f => $"{f.Item1}{f.Item2}"))}");
        else if (wald.Type != TileType.Grassland)
            verstoesse.Add($"{wer}: abgeholzt ist die Kachel {wald.Type}, erwartet Wiese");

        // Reihenfolge: auf jeder Kachel fällt genau ein Baum zuerst
        var order = typeof(RTSGameplayScreen).GetMethod("FellOrder", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("RTSGameplayScreen.FellOrder nicht gefunden");
        int zuerstLinks = 0;
        for (int x = 0; x < 60; x++)
            for (int y = 0; y < 60; y++)
            {
                int a = (int)order.Invoke(null, new object[] { x, y, 0 }), b = (int)order.Invoke(null, new object[] { x, y, 1 });
                if (a + b != 1 || a * b != 0)
                    verstoesse.Add($"{wer}: FellOrder({x}, {y}) gibt {a} und {b}, erwartet 0 und 1");
                if (a == 0) zuerstLinks++;
            }
        if (zuerstLinks < 3600 / 4 || zuerstLinks > 3600 * 3 / 4)
            verstoesse.Add($"{wer}: FellOrder - der linke Baum fällt auf {zuerstLinks} von 3600 Kacheln zuerst (erwartet etwa die Hälfte)");

        // Anker: der Stammfuß im Bild (72, 176) liegt auf dem Stammfuß am Bildschirm
        var rect = typeof(RTSGameplayScreen).GetMethod("FelledTreeRect", BindingFlags.NonPublic | BindingFlags.Static)
            ?? throw new InvalidOperationException("RTSGameplayScreen.FelledTreeRect nicht gefunden");
        var fuss = new Vector2(500, 400);
        foreach (bool links in new[] { false, true })
        {
            var r = (Rectangle)rect.Invoke(null, new object[] { fuss, 300, 240, 72f, 577, 1.5f, links });
            float px = 72f / 577 / 0.5f * 1.5f;
            float ax = (links ? 300 - 72 : 72) * px;
            if (Math.Abs(r.X + ax - fuss.X) > 1 || Math.Abs(r.Y + 176 * px - fuss.Y) > 1
                || Math.Abs(r.Width - 300 * px) > 1 || Math.Abs(r.Height - 240 * px) > 1)
                verstoesse.Add($"{wer}: FelledTreeRect ({(links ? "links" : "rechts")}) {r} - Anker bei ({r.X + ax:0}, {r.Y + 176 * px:0}), erwartet {fuss}");
        }

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {vorrat} Holz, Stufen {gesehen}, dann Wiese{(versuche.Count > 0 ? $" (Randkachel {string.Join(" ", versuche)} unerreichbar)" : "")}; Reihenfolge und Anker stimmen");
    }
    finally
    {
        TileMap.TestNoFog = false;
    }
}

// Belagerungswerkstatt (F15): in der Ritterzeit zeigt die ausgewählte Werkstatt Q Rammbock und
// W Katapult, aber noch keinen Tribok - E bildet dann nichts aus und kostet nichts. Q und W
// ziehen die Kosten ab (160 Holz + 75 Gold, 160 Holz + 135 Gold) und liefern nach 36 und 46 s
// einen Ram und einen Mangonel am Gebäude. In der Imperialzeit bildet die Burg mit W den Tribok aus
// (200 Holz + 200 Gold, 50 s, Trebuchet), die Werkstatt nicht (F17). Ohne Nebel: Werkstatt (3x3) und Burg
// (4x4) brauchen Platz im Startgebiet.
// Hafen und Schiffe (Nutzer 2026-11-07: „In der Wiking Version müssen wir dann noch Hafen
// erstellen können. Die Inseln müssen da komplett von Wasser umgeben sein und man wird nur mit
// booten von einer zur nächsten insel kommen.“ und „auch die Schiffe Truppentransport schiffe und
// Kriegsschiffe erstellen“). Auf der Wiking-Karte: Hafen nur auf Wasser am eigenen Ufer, Bau,
// Transportschiff (Q) und Kriegsschiff (W, Feudalzeit) aus dem Hafen, fünf steigen ein, der sechste
// nicht, Übersetzen auf die Gegnerinsel, Spielstand mit Passagieren, ein sinkendes Schiff nimmt alle
// mit, das Kriegsschiff trifft einen Gegner am Ufer, Nahkämpfer greifen kein Schiff an, Sammeln
// bleibt auf der eigenen Insel, und der Fährdienst der KI (AiFerry) setzt Soldaten über und baut
// selbst Hafen und Transportschiffe.
static void Hafen(List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = "Hafen";
    int vorher = verstoesse.Count;
    var w = new Welt(MapSize.Test, 1f, MapStyle.Wiking);
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    var map = w.Map;
    int T = map.TileSize;
    foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
        w.P1.Resources.Add(r, 20000);
    var ages = (AgeProgress)typeof(Player).GetProperty("Ages")!.GetValue(w.P1)!;
    ages.TryStart(w.P1.Resources);
    ages.Update(1000f);   // Feudalzeit: das Kriegsschiff
    Point Mitte(int owner)
    {
        var b = map.Buildings.First(x => x.OwnerId == owner && x.Core.BuildingType == BuildingType.TownCenter);
        return new Point(b.X + b.Width / 2, b.Y + b.Height / 2);
    }
    var tc1 = Mitte(0);
    var tc2 = Mitte(1);
    int insel1 = map.LandRegion(tc1.X, tc1.Y), insel2 = map.LandRegion(tc2.X, tc2.Y);
    if (insel1 == 0 || insel1 == insel2)
    {
        verstoesse.Add($"{wer}: Aufbau - Inseln {insel1} und {insel2}, erwartet zwei verschiedene Landmassen");
        return;
    }
    int InselVon(Unit u)
    {
        var c = map.WorldToGrid(u.Position);
        return map.LandRegionAround((int)c.X, (int)c.Y);
    }
    string hud() => (string)w.Get("hudMessage") ?? "";
    var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
    void Taste(Keys k)
    {
        var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released, ButtonState.Released);
        w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
        w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
    }
    Unit Neu(UnitType typ, int owner, Point kachel)
    {
        var u = map.AddUnit(typ, kachel.X, kachel.Y, owner);
        (owner == 0 ? w.P1 : w.P2).AddUnit(u);
        return u;
    }
    // Freie Landkacheln einer Insel, die man von einem Dorfbewohner des Besitzers aus zu Fuß
    // erreicht (Wald und das Stadtzentrum schneiden sonst Stücke ab), die dem Punkt am nächsten zuerst
    Unit Anker(int owner)
    {
        var b = map.Buildings.First(x => x.OwnerId == owner && x.Core.BuildingType == BuildingType.TownCenter);
        var mitte = map.GridToWorld(new Vector2(b.X + b.Width / 2, b.Y + b.Height / 2));
        return map.Units.Where(u => u.OwnerId == owner && u.Type == UnitType.Villager)
            .OrderBy(u => Vector2.DistanceSquared(u.Position, mitte)).FirstOrDefault();
    }
    HashSet<Point> Zufuss(int owner)
    {
        if (Anker(owner) is { } a)
            return w.KiBruecke(owner).Ferry.Reachable(a, 1000);
        // Kein Dorfbewohner mehr: vom Rand des Stadtzentrums aus
        var b = map.Buildings.First(x => x.OwnerId == owner && x.Core.BuildingType == BuildingType.TownCenter);
        var rand = Enumerable.Range(b.X - 1, b.Width + 2).SelectMany(x => new[] { new Point(x, b.Y - 1), new Point(x, b.Y + b.Height) })
            .Concat(Enumerable.Range(b.Y, b.Height).SelectMany(y => new[] { new Point(b.X - 1, y), new Point(b.X + b.Width, y) }))
            .First(p => map.IsWalkable(p.X, p.Y));
        return map.WalkReach(rand);
    }
    List<Point> Land(int insel, Point nahe, int anzahl, bool zuFuss = true)
    {
        var fuss = zuFuss ? Zufuss(insel == map.LandRegion(tc1.X, tc1.Y) ? 0 : 1)
            : Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y)))
                .Where(p => map.IsWalkable(p.X, p.Y)).ToHashSet();
        return fuss.Where(p => map.LandRegion(p.X, p.Y) == insel
                               && map.GetTile(p.X, p.Y).ResourceType == null
                               && !map.Units.Any(u => map.WorldToGrid(u.Position) == new Vector2(p.X, p.Y)))
            .OrderBy(p => (p.X - nahe.X) * (p.X - nahe.X) + (p.Y - nahe.Y) * (p.Y - nahe.Y))
            .Take(anzahl).ToList();
    }
    // Häuser für die Bevölkerung: je Spieler vier auf der eigenen Insel
    void Haeuser(int owner, Point nahe, int insel)
    {
        int gebaut = 0;
        foreach (var p in Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y)))
                     .OrderBy(p => (p.X - nahe.X) * (p.X - nahe.X) + (p.Y - nahe.Y) * (p.Y - nahe.Y)))
        {
            if (gebaut == 4) break;
            if (map.LandRegion(p.X, p.Y) != insel || Math.Abs(p.X - nahe.X) + Math.Abs(p.Y - nahe.Y) < 4
                || !(bool)w.Call("CanPlace", owner, BuildingType.House, new Vector2(p.X, p.Y)))
                continue;
            // Kein Haus, das auf der kleinen Testinsel ein Stück Ufer abriegelt: zu Fuß gehen
            // höchstens die vier Hauskacheln verloren
            int vorher = Zufuss(owner).Count;
            var haus = map.AddBuilding(p.X, p.Y, "Haus", owner, 2);
            if (Zufuss(owner).Count < vorher - 4)
            {
                map.RemoveBuilding(haus);
                continue;
            }
            gebaut++;
        }
        // Was auf der kleinen Startinsel keinen Platz fand, steht auf einer neutralen Insel -
        // Häuser zählen für die Bevölkerung, wo immer sie stehen
        foreach (var p in Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y))))
        {
            if (gebaut == 4) break;
            int r = map.LandRegion(p.X, p.Y);
            // Unerkundet - CanPlace des Bildschirms lehnte ab; die Karte selbst muss passen
            if (r == 0 || r == insel1 || r == insel2 || !map.CanPlaceBuilding(p.X, p.Y, 2))
                continue;
            map.AddBuilding(p.X, p.Y, "Haus", owner, 2);
            gebaut++;
        }
        w.Call("UpdatePopulationLimits");
    }
    var notiz = new List<string>();
    TileMap.TestNoFog = true;
    try
    {
        Haeuser(0, tc1, insel1);
        Haeuser(1, tc2, insel2);
        string HausListe(int owner) => string.Join(" ", map.Buildings.Where(b => b.OwnerId == owner && b.Core.BuildingType == BuildingType.House)
            .Select(b => $"({b.X},{b.Y}){(b.IsComplete ? "" : "Bau")}/I{map.LandRegion(b.X, b.Y)}"));
        string hausStart = $"P1 {w.P1.PopulationLimit}: {HausListe(0)}; P2 {w.P2.PopulationLimit}: {HausListe(1)}";

        // 1. Bauplatz: am Strand, ein Teil im Wasser, ein Teil auf Land (Nutzer 2026-11-07: „es muss
        //    am strand möglich sein, also ein Teil im Wasser ein Teil auf land“) - der nächste zu Fuß
        //    erreichbare, wie ihn die KI wählt
        var platz = w.KiBruecke(0).Ferry.FindDockSite(Anker(0));
        if (platz is { } kp && !(bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(kp.X, kp.Y)))
            verstoesse.Add($"{wer}: der Hafenplatz {kp} der Fähr-KI passt nicht (CanPlace)");
        if (platz is not { } hp)
        {
            var alleKacheln = Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y))).ToList();
            var amUfer = alleKacheln.Where(p => map.CanPlaceDock(p.X, p.Y, 3)
                && Enumerable.Range(0, 9).Any(i => map.LandRegion(p.X + i % 3, p.Y + i / 3) == insel1)).ToList();
            var bildschirm = amUfer.Where(p => (bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(p.X, p.Y))).ToList();
            var fuss0 = Zufuss(0);
            verstoesse.Add($"{wer}: kein Hafenplatz am Ufer der Startinsel (CanPlaceDock an Insel {insel1}: {amUfer.Count}, davon CanPlace {bildschirm.Count}: {string.Join(" ", bildschirm.Take(6))}; zu Fuß erreichbar {fuss0.Count} Kacheln)");
            Console.WriteLine("     Karte (Ziffer = Landmasse, . Wasser, T Gebäude, W Wald, M Fels, G Gold):");
            for (int y = 0; y < map.Height; y++)
                Console.WriteLine("       " + new string(Enumerable.Range(0, map.Width).Select(x =>
                    map.GetTile(x, y) is { } kt && !string.IsNullOrEmpty(kt.Building) ? 'T'
                    : map.GetTile(x, y) is { Type: TileType.Forest } ? 'W' : map.GetTile(x, y) is { Type: TileType.Mountain } ? 'M'
                    : map.GetTile(x, y) is { Type: TileType.GoldMine } ? 'G'
                    : map.LandRegion(x, y) is var r && r == 0 ? '.' : (char)('0' + r % 10)).ToArray()));
            return;
        }
        // Ganz auf Land (keine Wasserkachel in der Grundfläche) passt er nicht
        var ganzLand = Land(insel1, tc1, 200).FirstOrDefault(p => Enumerable.Range(0, 9).All(i => map.GetTile(p.X + i % 3, p.Y + i / 3) is { Type: not TileType.Water }));
        if (ganzLand != default && (bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(ganzLand.X, ganzLand.Y)))
            verstoesse.Add($"{wer}: Hafen passt ganz auf Land ({ganzLand})");
        int nass = 0, trocken = 0;
        for (int x = 0; x < 3; x++)
            for (int y = 0; y < 3; y++)
                if (map.GetTile(hp.X + x, hp.Y + y).Type == TileType.Water) nass++; else trocken++;
        if (nass < 3)
            verstoesse.Add($"{wer}: Hafenplatz {hp} hat nur {nass} Wasserkacheln, erwartet mindestens 3 (am Strand)");
        // Ganz im Wasser geht nur direkt am Strand (Nutzer 2026-11-07: „1 kachel maximal von
        // land“): eine Grundfläche ohne Land im Ring passt nicht, eine mit Strand daneben schon
        bool Strand(Point p) => Enumerable.Range(0, 3).Any(i => map.IsWalkable(p.X + i, p.Y - 1) || map.IsWalkable(p.X + i, p.Y + 3)
                                                            || map.IsWalkable(p.X - 1, p.Y + i) || map.IsWalkable(p.X + 3, p.Y + i));
        bool Nass(Point p) => Enumerable.Range(0, 9).All(i => map.GetTile(p.X + i % 3, p.Y + i / 3) is { Type: TileType.Water, Building: null or "" });
        var kacheln = Enumerable.Range(0, map.Width).SelectMany(x => Enumerable.Range(0, map.Height).Select(y => new Point(x, y))).ToList();
        var weitDraussen = kacheln.FirstOrDefault(p => Nass(p) && !Strand(p) && map.OpenWater(p.X + 1, p.Y - 1)
            && Enumerable.Range(-2, 7).All(i => map.GetTile(p.X + i, p.Y - 2) is not { Type: not TileType.Water } && map.GetTile(p.X + i, p.Y + 4) is not { Type: not TileType.Water }
                                             && map.GetTile(p.X - 2, p.Y + i) is not { Type: not TileType.Water } && map.GetTile(p.X + 4, p.Y + i) is not { Type: not TileType.Water }));
        if (weitDraussen != default && map.CanPlaceDock(weitDraussen.X, weitDraussen.Y, 3))
            verstoesse.Add($"{wer}: Hafen passt draußen im Wasser ({weitDraussen}) - mehr als eine Kachel vom Strand");
        var amStrandNass = kacheln.Where(p => Nass(p) && Strand(p)).ToList();
        if (amStrandNass.Count > 0 && !amStrandNass.Any(p => map.CanPlaceDock(p.X, p.Y, 3)))
            verstoesse.Add($"{wer}: kein Hafen ganz im Wasser direkt am Strand möglich ({amStrandNass.Count} Kandidaten)");

        // 2. Bauen: 150 Holz, zwei Dorfbewohner, fertig nach höchstens 60 s
        var dorfFuss = Zufuss(0);
        var dorf = w.Dorfbewohner().Where(u => dorfFuss.Contains(new Point((int)map.WorldToGrid(u.Position).X, (int)map.WorldToGrid(u.Position).Y)))
            .OrderBy(u => Vector2.Distance(u.Position, new Vector2(hp.X * T, hp.Y * T))).Take(2).ToList();
        int holz = w.P1.Resources[Resource.Wood];
        // Wie der Spieler: Dorfbewohner wählen, im Baumenü D (Hafen), Linksklick auf den Strand
        w.Waehle(dorf);
        w.Call("LayoutButtons");
        var hafenTaste = w.Tasten().FirstOrDefault(t => t.Label == "D");
        if (hafenTaste.Label == null)
            verstoesse.Add($"{wer}: Dorfbewohner ohne Taste D für den Hafen (da: {string.Join(" ", w.Tasten().Select(t => t.Label))})");
        else
            w.Klick(hafenTaste.Rect.Center);
        if (!Equals(w.Get("placing"), BuildingType.Dock))
        {
            verstoesse.Add($"{wer}: nach Taste D Setzmodus {w.Get("placing") ?? "aus"}, erwartet Dock");
            w.Set("placing", BuildingType.Dock);
        }
        bool vorschauGruen = (bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(hp.X, hp.Y));
        // Den Strand so anklicken, wie er auf dem Bildschirm liegt (die Kamera zentriert kleine Karten)
        var strand = (Vector2)w.Call("WorldToScreen", new Vector2(hp.X * T + T / 2, hp.Y * T + T / 2));
        w.Klick(new Point((int)strand.X, (int)strand.Y));
        if (!map.Buildings.Any(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.Dock && b.X == hp.X && b.Y == hp.Y))
        {
            verstoesse.Add($"{wer}: Klick auf den Strand bei {hp} setzt keinen Hafen (Vorschau grün {vorschauGruen}, Meldung '{w.Get("hudMessage")}', Kamera {w.Get("cameraPosition")} Zoom {w.Get("cameraZoom")}, Zeiger auf {w.Get("mouseGridCell")})");
            if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Dock, new Vector2(hp.X, hp.Y), dorf))
                return;
        }
        if (holz - w.P1.Resources[Resource.Wood] != 150)
            verstoesse.Add($"{wer}: Hafen kostete {holz - w.P1.Resources[Resource.Wood]} Holz, erwartet 150");
        var hafen = map.Buildings.Last(b => b.OwnerId == 0);
        if (hafen.Core.BuildingType != BuildingType.Dock || hafen.Type != "Hafen")
            verstoesse.Add($"{wer}: Baustelle ist {hafen.Type}/{hafen.Core.BuildingType}, erwartet Hafen/Dock");
        float bau = w.LaufeBis(() => hafen.IsComplete, 90f);
        if (!hafen.IsComplete)
        {
            var fuss = Zufuss(0);
            verstoesse.Add($"{wer}: Hafen bei {hp} nach {bau:0} s nicht fertig (Dorfbewohner: {string.Join(", ", dorf.Select(d => d.State + "@" + map.WorldToGrid(d.Position) + "/I" + InselVon(d)))}; Rand begehbar: {string.Join(" ", Enumerable.Range(-1, 5).SelectMany(x => Enumerable.Range(-1, 5).Select(y => (x, y))).Where(q => map.IsWalkable(hp.X + q.x, hp.Y + q.y)).Select(q => $"({hp.X + q.x},{hp.Y + q.y}) zu Fuß {fuss.Contains(new Point(hp.X + q.x, hp.Y + q.y))} Weg {map.FindPath(dorf[0].Position, map.GridToWorld(new Vector2(hp.X + q.x, hp.Y + q.y))).Count}"))})");
            return;
        }
        notiz.Add($"Hafen bei {hp} in {bau:0} s");
        for (int x = 0; x < 3; x++)
            for (int y = 0; y < 3; y++)
                if (map.IsWalkable(hp.X + x, hp.Y + y) || map.IsNavigable(hp.X + x, hp.Y + y))
                    verstoesse.Add($"{wer}: unter dem Hafen ist ({hp.X + x},{hp.Y + y}) begehbar oder befahrbar");

        // 3. Ausbildung: Q Transportschiff, W Kriegsschiff
        w.Set("selectedBuilding", hafen);
        w.Call("LayoutButtons");
        var tasten = w.Tasten().Select(t => t.Label).ToList();
        if (!tasten.Contains("Q") || !tasten.Contains("W"))
            verstoesse.Add($"{wer}: Tasten am Hafen {string.Join(" ", tasten)}, erwartet Q (Transportschiff) und W (Kriegsschiff)");
        Unit Ausbilden(Keys taste, UnitType typ, float sekunden)
        {
            int vor = map.Units.Count(u => u.Type == typ);
            Taste(taste);
            float t = w.LaufeBis(() => map.Units.Count(u => u.Type == typ) > vor, sekunden + 5f);
            var schiff = map.Units.LastOrDefault(u => u.Type == typ && u.OwnerId == 0);
            if (schiff == null || map.Units.Count(u => u.Type == typ) <= vor)
            {
                var wartend = (System.Collections.IDictionary)w.Get("_waitingSpawn");
                verstoesse.Add($"{wer}: {typ} nach {t:0} s nicht ausgebildet (Ausbildung {hafen.Training.Count}, Bevölkerung {w.P1.PopulationCount}/{w.P1.PopulationLimit}, Platz {w.Call("ShipSpawnCell", hafen) ?? "keiner"}, wartet {(wartend.Contains(hafen) ? wartend[hafen] : "-")}, Schiffe {string.Join(" ", map.Units.Where(u => u.IsShip).Select(u => $"{u.Type}@{map.WorldToGrid(u.Position)}"))})");
                return null;
            }
            var c = map.WorldToGrid(schiff.Position);
            if (!map.IsNavigable((int)c.X, (int)c.Y))
                verstoesse.Add($"{wer}: {typ} erscheint auf ({c.X},{c.Y}) - kein befahrbares Wasser");
            if (!schiff.IsShip)
                verstoesse.Add($"{wer}: {typ} ist kein Schiff (IsShip)");
            notiz.Add($"{typ} {t:0} s");
            return schiff;
        }
        var faehre = Ausbilden(Keys.Q, UnitType.TransportShip, 46f);
        if (faehre == null) return;
        if (faehre.Core is not AoE.Core.Entities.TransportShip)
            verstoesse.Add($"{wer}: das Transportschiff ist im Kern {faehre.Core.GetType().Name}");

        // 4. Einsteigen: sechs Milizen, fünf passen hinein
        var milizen = Land(insel1, new Point(hp.X + 1, hp.Y + 1), 6).Select(p => Neu(UnitType.Militia, 0, p)).ToList();
        int bevoelkerung = w.P1.PopulationCount;
        w.Waehle(milizen);
        w.Call("IssueCommand", 0, new List<Unit>(milizen), map.WorldToGrid(faehre.Position));
        float ein = w.LaufeBis(() => faehre.Passengers.Count >= 5 && milizen.All(m => m.BoardShip == null), 60f);
        if (faehre.Passengers.Count != 5)
            verstoesse.Add($"{wer}: nach {ein:0} s {faehre.Passengers.Count} an Bord, erwartet 5 (Zustände: {string.Join(", ", milizen.Select(m => m.State + (m.BoardShip != null ? "+Bord" : "")))})");
        var draussen = milizen.Where(m => !faehre.Passengers.Contains(m)).ToList();
        if (draussen.Count != 1 || !map.Units.Contains(draussen[0]))
            verstoesse.Add($"{wer}: {draussen.Count} Milizen an Land, erwartet genau eine");
        if (!hud().Contains("Schiff voll"))
            verstoesse.Add($"{wer}: Meldung '{hud()}', erwartet 'Schiff voll ...' für die sechste");
        if (faehre.Passengers.Any(p => map.Units.Contains(p) || w.Auswahl().Contains(p)))
            verstoesse.Add($"{wer}: Passagiere stehen noch in der Einheitenliste oder Auswahl");
        if (w.P1.PopulationCount != bevoelkerung || faehre.Passengers.Any(p => !w.P1.Units.Contains(p)))
            verstoesse.Add($"{wer}: Bevölkerung {bevoelkerung} -> {w.P1.PopulationCount} - Passagiere zählen weiter");

        // 5. Spielstand: die Passagiere kommen an Bord zurück
        var stand = (SaveGame)w.Call("CaptureSave");
        var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(stand)));
        var faehre2 = geladen.Map.Units.FirstOrDefault(u => u.Id == faehre.Id);
        if (faehre2 == null || faehre2.Passengers.Count != 5
            || faehre2.Passengers.Any(p => geladen.Map.Units.Contains(p))
            || geladen.P1.PopulationCount != w.P1.PopulationCount)
            verstoesse.Add($"{wer}: nach dem Laden {faehre2?.Passengers.Count} an Bord (erwartet 5), Bevölkerung {geladen.P1.PopulationCount} (erwartet {w.P1.PopulationCount})");

        // 6. Untergang (im geladenen Stand): alle an Bord ertrinken
        if (faehre2 != null)
        {
            int vorUntergang = geladen.P1.PopulationCount;
            var bord = faehre2.Passengers.ToList();
            faehre2.Health = 0;
            faehre2.State = AoE.Core.Entities.UnitState.Dead;
            geladen.LaufeBis(() => false, 0.1f);
            if (geladen.Map.Units.Contains(faehre2) || bord.Any(p => p.State != AoE.Core.Entities.UnitState.Dead)
                || geladen.P1.PopulationCount != vorUntergang - 6)
                verstoesse.Add($"{wer}: Untergang - Bevölkerung {vorUntergang} -> {geladen.P1.PopulationCount}, erwartet {vorUntergang - 6} (Schiff und fünf an Bord)");
        }

        // 7. Übersetzen: Linksklick des Schiffs auf die Gegnerinsel
        var ziel = Land(insel2, tc1, 1, zuFuss: false).First();
        w.Waehle(new List<Unit> { faehre });
        w.Call("IssueCommand", 0, new List<Unit> { faehre }, new Vector2(ziel.X, ziel.Y));
        if (faehre.UnloadAt == null)
        {
            var sc = map.WorldToGrid(faehre.Position);
            var seen = new HashSet<Point>(); var q = new Queue<Point>(); var s0 = new Point((int)sc.X, (int)sc.Y);
            if (map.IsNavigable(s0.X, s0.Y)) { seen.Add(s0); q.Enqueue(s0); }
            while (q.Count > 0) { var c = q.Dequeue(); foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { var n = new Point(c.X + dx, c.Y + dy); if (map.IsNavigable(n.X, n.Y) && seen.Add(n)) q.Enqueue(n); } }
            int wasserGesamt = Enumerable.Range(0, map.Width).Sum(x => Enumerable.Range(0, map.Height).Count(y => map.IsNavigable(x, y)));
            verstoesse.Add($"{wer}: Klick auf die Gegnerinsel ({ziel}) - das Schiff plant keine Anlegestelle (Schiff bei {sc}, Hafen bei {hp}, erreicht {seen.Count} von {wasserGesamt} Wasserkacheln, Karte {map.Width}x{map.Height})");
        }
        var bord7 = faehre.Passengers.ToList();
        float fahrt = w.LaufeBis(() => faehre.Passengers.Count == 0, 240f);
        if (faehre.Passengers.Count > 0)
        {
            verstoesse.Add($"{wer}: nach {fahrt:0} s noch {faehre.Passengers.Count} an Bord (Schiff {faehre.State} bei {map.WorldToGrid(faehre.Position)}, Weg {faehre.Path.Count}, UnloadAt {faehre.UnloadAt}, Ziel {ziel}, abgesetzt: {string.Join(" ", bord7.Where(p => map.Units.Contains(p)).Select(p => map.WorldToGrid(p.Position)))})");
            Console.WriteLine("     Karte (Ziffer = Landmasse, . Wasser, H Hafen, T Gebäude, Z Ziel, S Schiff, W Wald, M Fels, G Gold):");
            var sz = map.WorldToGrid(faehre.Position);
            for (int y = 0; y < map.Height; y++)
                Console.WriteLine("       " + new string(Enumerable.Range(0, map.Width).Select(x =>
                    x == ziel.X && y == ziel.Y ? 'Z' : new Vector2(x, y) == sz ? 'S'
                    : map.GetTile(x, y) is { } kt && !string.IsNullOrEmpty(kt.Building) ? (kt.Type == TileType.Water ? 'H' : 'T')
                    : map.GetTile(x, y) is { Type: TileType.Forest } ? 'W' : map.GetTile(x, y) is { Type: TileType.Mountain } ? 'M'
                    : map.GetTile(x, y) is { Type: TileType.GoldMine } ? 'G'
                    : map.LandRegion(x, y) is var r && r == 0 ? '.' : (char)('0' + r % 10)).ToArray()));
        }
        else
        {
            notiz.Add($"übergesetzt in {fahrt:0} s");
            var falsch = bord7.Where(p => !map.Units.Contains(p) || InselVon(p) != insel2).ToList();
            if (falsch.Count > 0)
                verstoesse.Add($"{wer}: {falsch.Count} Abgesetzte nicht auf der Gegnerinsel {insel2} (Inseln {string.Join(",", bord7.Select(InselVon))})");
            var felder = bord7.Select(p => map.WorldToGrid(p.Position)).Distinct().Count();
            if (felder < bord7.Count)
                verstoesse.Add($"{wer}: Abgesetzte stehen auf {felder} Kacheln für {bord7.Count} Einheiten");
        }
        // Nahkämpfer greifen kein Schiff an
        var gegnerSchiff = Neu(UnitType.TransportShip, 1, new Point((int)map.WorldToGrid(faehre.Position).X, (int)map.WorldToGrid(faehre.Position).Y));
        gegnerSchiff.Position = faehre.Position + new Vector2(T, 0);
        if (!map.IsNavigable((int)(gegnerSchiff.Position.X / T), (int)(gegnerSchiff.Position.Y / T)))
            gegnerSchiff.Position = faehre.Position;
        var nah = bord7.FirstOrDefault(p => map.Units.Contains(p));
        if (nah != null)
        {
            w.Call("AttackUnit", new List<Unit> { nah }, gegnerSchiff);
            if (nah.UnitTarget != null)
                verstoesse.Add($"{wer}: eine Miliz (Nahkampf) greift ein Schiff an");
        }

        // 8. Kriegsschiff gegen einen Gegner am Ufer
        w.Waehle(new List<Unit>());
        w.Set("selectedBuilding", hafen);
        var krieg = Ausbilden(Keys.W, UnitType.WarShip, 60f);
        if (krieg != null)
        {
            if (krieg.Core is not AoE.Core.Entities.WarShip || krieg.AttackRange < 4)
                verstoesse.Add($"{wer}: Kriegsschiff im Kern {krieg.Core.GetType().Name}, Reichweite {krieg.AttackRange}");
            // ein Gegner auf der eigenen Insel an der Küste nahe dem Hafen
            var kueste = Land(insel1, new Point(hp.X + 1, hp.Y + 1), 12)
                .First(p => Enumerable.Range(-1, 3).Any(dx => Enumerable.Range(-1, 3).Any(dy => map.IsNavigable(p.X + dx, p.Y + dy))));
            var feind = Neu(UnitType.Militia, 1, kueste);
            int lp = feind.Health;
            w.Call("IssueCommand", 0, new List<Unit> { krieg }, new Vector2(kueste.X, kueste.Y));
            float kampf = w.LaufeBis(() => feind.Health < lp || feind.State == AoE.Core.Entities.UnitState.Dead, 40f);
            if (feind.Health >= lp && feind.State != AoE.Core.Entities.UnitState.Dead)
                verstoesse.Add($"{wer}: das Kriegsschiff trifft den Gegner am Ufer in {kampf:0} s nicht (Ziel {krieg.UnitTarget != null}, {krieg.State})");
            else
                notiz.Add($"Kriegsschiff trifft nach {kampf:0} s");
        }
        // Die Kriegsschiffe liegen jetzt vor der Gegnerküste und schössen in den nächsten Schritten
        // Häuser und Hafen der KI zusammen - sie verlassen die Karte, damit Fähre und Werft der KI
        // ungestört gemessen werden
        foreach (var k in map.Units.Where(u => u.OwnerId == 0 && u.Type == UnitType.WarShip).ToList())
            w.Call("DestroyUnit", k);

        // 9. Sammeln bleibt auf der eigenen Insel
        var gather = (TileMapGatherWorld)w.Get("gatherWorld");
        foreach (var res in new[] { Resource.Wood, Resource.Stone, Resource.Gold })
        {
            if (gather.FindNearestSource(new AoE.Core.Entities.Position(tc1.X, tc1.Y), res, 200) is { } q
                && map.LandRegion(q.X, q.Y) != insel1)
                verstoesse.Add($"{wer}: Sammeln von {res} führt auf Insel {map.LandRegion(q.X, q.Y)} statt der eigenen ({insel1})");
        }

        // 10. Fährdienst der KI: Angriffsbefehl auf die Gegnerinsel -> Schiff, absetzen, weiter
        var bruecke = w.KiBruecke(0);
        bruecke.UseFerry = true;
        var fahrLog = new List<string>();
        bruecke.Ferry.Log = s => fahrLog.Add(s);
        var welle = Land(insel1, new Point(hp.X + 1, hp.Y + 1), 3).Select(p => Neu(UnitType.Militia, 0, p)).ToList();
        foreach (var m in welle)
            bruecke.Attack(m.Id.GetHashCode(), tc2.X, tc2.Y);
        if (bruecke.Ferry.Waiting != 3)
            verstoesse.Add($"{wer}: Fährdienst - {bruecke.Ferry.Waiting} warten, erwartet 3");
        float takt = 0f;
        float ueber = w.LaufeBis(() =>
        {
            takt += 1f / 60f;
            if (takt >= 0.5f) { takt = 0f; bruecke.Ferry.Tick(0.5f); }
            return Angekommen();
        }, 300f);
        // Alle Überlebenden sind drüben, mindestens zwei (eine Miliz kann unterwegs fallen - Raubtiere,
        // Soldaten der KI)
        bool Angekommen() => welle.Count(m => map.Units.Contains(m) && InselVon(m) == insel2) >= 2
                             && welle.All(m => m.State == AoE.Core.Entities.UnitState.Dead || map.Units.Contains(m) && InselVon(m) == insel2);
        if (!Angekommen())
        {
            verstoesse.Add($"{wer}: Fährdienst - nach {ueber:0} s sind {welle.Count(m => map.Units.Contains(m) && InselVon(m) == insel2)} von 3 auf der Gegnerinsel (Schiff {faehre.State} bei {map.WorldToGrid(faehre.Position)}, an Bord {faehre.Passengers.Count}, warten {bruecke.Ferry.Waiting}; Inseln zu Beginn {insel1}/{insel2}, jetzt {map.LandRegion(tc1.X, tc1.Y)}/{map.LandRegion(tc2.X, tc2.Y)}; Einheiten: {string.Join("; ", welle.Select(m => $"{m.State} {map.WorldToGrid(m.Position)} Insel {InselVon(m)} in Liste {map.Units.Contains(m)} Bord {m.BoardShip != null} LP {m.Health} braucht Fähre {bruecke.Ferry.NeedsFerry(m, tc2.X, tc2.Y)}"))})");
            Console.WriteLine("     Karte (Ziffer = Landmasse, . Wasser, H Hafen, T Gebäude, m Miliz der Welle):");
            for (int y = 0; y < map.Height; y++)
                Console.WriteLine("       " + new string(Enumerable.Range(0, map.Width).Select(x =>
                    welle.Any(m => map.WorldToGrid(m.Position) == new Vector2(x, y)) ? 'm'
                    : map.GetTile(x, y) is { } kt && !string.IsNullOrEmpty(kt.Building) ? (kt.Type == TileType.Water ? 'H' : 'T')
                    : map.LandRegion(x, y) is var r && r == 0 ? '.' : (char)('0' + r % 10)).ToArray()));
            foreach (var zeile in fahrLog.TakeLast(25))
                Console.WriteLine("     " + zeile);
        }
        else
            notiz.Add($"KI-Fähre {ueber:0} s");

        // 11. Die KI baut selbst Hafen und zwei Transportschiffe (Spieler 2). Die Milizen des Spielers
        //     aus dem Übersetzen und der Fähre stehen auf der Gegnerinsel und rissen Häuser und Hafen
        //     der KI ein - sie verlassen die Karte, damit der Schritt nur die Werft misst
        foreach (var m in map.Units.Where(u => u.OwnerId == 0 && !u.IsShip && InselVon(u) == insel2).ToList())
            w.Call("DestroyUnit", m);
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            w.P2.Resources.Add(r, 5000);
        foreach (var p in Land(insel2, tc2, 12).Take(8))
            Neu(UnitType.Villager, 1, p);
        var ki = w.KiBruecke(1);
        ki.UseFerry = true;
        var werftLog = new List<string>();
        ki.Ferry.Log = s => werftLog.Add(s);
        takt = 0f;
        float werft = w.LaufeBis(() =>
        {
            takt += 1f / 60f;
            if (takt >= 0.5f) { takt = 0f; ki.Ferry.Tick(0.5f); }
            return map.Units.Count(u => u.OwnerId == 1 && u.Type == UnitType.TransportShip) >= 2;
        }, 300f);
        var kiHafen = map.Buildings.FirstOrDefault(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.Dock);
        int kiSchiffe = map.Units.Count(u => u.OwnerId == 1 && u.Type == UnitType.TransportShip);
        if (kiHafen == null || kiSchiffe < 2)
        {
            var wartend = (System.Collections.IDictionary)w.Get("_waitingSpawn");
            verstoesse.Add($"{wer}: KI nach {werft:0} s - Hafen {(kiHafen == null ? "fehlt" : kiHafen.IsComplete ? "fertig" : "im Bau")}"
                + $"{(kiHafen != null ? $" bei ({kiHafen.X},{kiHafen.Y}), Ausbildung {kiHafen.Training.Count}, Platz {w.Call("ShipSpawnCell", kiHafen) ?? "keiner"}, wartet {(wartend.Contains(kiHafen) ? wartend[kiHafen] : "-")}" : "")}"
                + $", {kiSchiffe} Transportschiffe (erwartet 2); Bevölkerung {w.P2.PopulationCount}/{w.P2.PopulationLimit}, Holz {w.P2.Resources[Resource.Wood]}"
                + $"; Schiffe: {string.Join(" ", map.Units.Where(u => u.IsShip).Select(u => $"{u.Type}/{u.OwnerId}@{map.WorldToGrid(u.Position)}"))}"
                + $"; Hafen Spieler 2: {map.Buildings.Count(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.Dock)}"
                + $"; Häuser zu Beginn {hausStart}; jetzt P2: {HausListe(1)}");
            foreach (var zeile in werftLog.TakeLast(12))
                Console.WriteLine("     " + zeile);
        }
        else
        {
            notiz.Add($"KI-Werft {werft:0} s");
            if (Math.Abs(kiHafen.X - tc2.X) > AgeOfEvolutions.Core.AI.AiFerry.DOCK_SEARCH_RADIUS + 3
                || Math.Abs(kiHafen.Y - tc2.Y) > AgeOfEvolutions.Core.AI.AiFerry.DOCK_SEARCH_RADIUS + 3)
                verstoesse.Add($"{wer}: KI-Hafen bei ({kiHafen.X},{kiHafen.Y}) weit weg vom Stadtzentrum {tc2}");
        }
    }
    finally
    {
        TileMap.TestNoFog = false;
    }
    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}");
}

    // Anlegen: Auswahl + Klick aufs Transportschiff — die Dorfbewohner laufen zum Ufer,
    // das Schiff fährt herbei (auch aus freiem Wasser) und sie steigen ein; am Schiffsrand
    // anklicken zählt auch, und ein volles Schiff meldet sich statt zu schweigen.
    // (Wiking-Karte, Karte 1)
    static void Anlegen(List<string> verstoesse)
    {
        string wer = "Anlegen";
        int vorher = verstoesse.Count;
        // Standardgröße: auf der winzigen Testkarte ist die Startinsel zu klein,
        // um „aus dem Inselinneren“ und „verstreut“ zu testen
        var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);
        var map = w.Map;
        int T = map.TileSize;
        w.Set("screenBounds", new Rectangle(0, 0, map.Width * T, map.Height * T));
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
            w.P1.Resources.Add(r, 20000);
        var ages = (AgeProgress)typeof(Player).GetProperty("Ages")!.GetValue(w.P1)!;
        ages.TryStart(w.P1.Resources);
        ages.Update(1000f);
        string hud() => (string)w.Get("hudMessage") ?? "";
        int cap = AoE.Core.Entities.TransportShip.CAPACITY;
        TileMap.TestNoFog = true;
        try
        {
            Unit Neu(int owner, Point kachel)
            {
                var u = map.AddUnit(UnitType.Villager, kachel.X, kachel.Y, owner);
                u.TargetPosition = u.Position;
                u.State = UnitState.Idle;
                w.P1.AddUnit(u);
                return u;
            }

            int WasserDistanz(Point p)
            {
                int best = 9999;
                for (int x = Math.Max(0, p.X - 40); x <= Math.Min(map.Width - 1, p.X + 40); x++)
                    for (int y = Math.Max(0, p.Y - 40); y <= Math.Min(map.Height - 1, p.Y + 40); y++)
                    {
                        if (map.GetTile(x, y)?.Type != TileType.Water)
                            continue;
                        best = Math.Min(best, Math.Max(Math.Abs(x - p.X), Math.Abs(y - p.Y)));
                    }
                return best;
            }

            var tcB = map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
            var tcPos = new Point(tcB.X + tcB.Width / 2, tcB.Y + tcB.Height / 2);
            int insel1 = map.LandRegion(tcPos.X, tcPos.Y);
            // Keine Dorfbewohner ins Raubtier-Territorium: Wölfe in Rudeln (oder ein Bär)
            // würden sie auf dem Weg ans Schiff erledigen
            bool Raubtiere(int x, int y)
            {
                for (int dx = -12; dx <= 12; dx++)
                    for (int dy = -12; dy <= 12; dy++)
                        if (map.IsLivePredator(x + dx, y + dy))
                            return true;
                return false;
            }
            var land = new List<(Point p, int dist)>();
            for (int x = 0; x < map.Width; x++)
                for (int y = 0; y < map.Height; y++)
                {
                    if (map.LandRegion(x, y) != insel1 || !map.IsWalkable(x, y))
                        continue;
                    var tile = map.GetTile(x, y)!;
                    if (tile.Building != null || tile.Type == TileType.Forest || tile.ResourceType != null)
                        continue;
                    if (Raubtiere(x, y))
                        continue;
                    if (map.Units.Any(u => !u.IsShip && Vector2.Distance(u.Position, new Vector2(x * T + T / 2, y * T + T / 2)) <= T))
                        continue;
                    land.Add((new Point(x, y), WasserDistanz(new Point(x, y))));
                }
            var kueste = land.Where(t => t.dist >= 1 && t.dist <= 3).Select(t => t.p).ToList();
            var mittig = land.Where(t => t.dist >= 4 && t.dist <= 8).Select(t => t.p).ToList();
            var tief = land.Where(t => t.dist >= 9).Select(t => t.p).ToList();
            if (kueste.Count < 3 || mittig.Count == 0 || tief.Count == 0)
            {
                verstoesse.Add($"{wer}: die Startinsel der Testkarte hat nicht genug freie Landkacheln (Küste {kueste.Count}, Mitte {mittig.Count}, innen {tief.Count})");
                return;
            }

            // 1) Hafen und Transportboot am Ufer (Schnellweg wie die KI)
            Point? hafenKachel = null;
            for (int x = 0; x < map.Width && hafenKachel == null; x++)
                for (int y = 0; y < map.Height && hafenKachel == null; y++)
                {
                    if (map.LandRegion(x, y) != insel1 || !map.CanPlaceDock(x, y, 3))
                        continue;
                    if (!(bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(x, y)))
                        continue;
                    hafenKachel = new Point(x, y);
                }
            if (hafenKachel == null)
            {
                verstoesse.Add($"{wer}: kein Hafen-Platz an der Startinsel");
                return;
            }
            var dorf = w.Dorfbewohner().OrderBy(u => Vector2.Distance(u.Position, new Vector2(hafenKachel.Value.X * T, hafenKachel.Value.Y * T))).Take(2).ToList();
            if (dorf.Count == 0)
            {
                dorf = new List<Unit> { Neu(0, tcPos), Neu(0, tcPos) };
            }
            w.Waehle(dorf);
            if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Dock, new Vector2(hafenKachel.Value.X, hafenKachel.Value.Y), dorf))
            {
                verstoesse.Add($"{wer}: der Hafen lässt sich nicht bauen (Meldung '{hud()}')");
                return;
            }
            var hafenB = map.Buildings.Last(b => b.OwnerId == 0);
            w.LaufeBis(() => hafenB.IsComplete, 90f);
            if (!hafenB.IsComplete)
            {
                verstoesse.Add($"{wer}: der Hafen ist nach 90 s nicht fertig");
                return;
            }
            if (!(bool)w.Call("TrainSoldierForOwner", 0, hafenB, UnitType.TransportShip))
            {
                verstoesse.Add($"{wer}: das Transportschiff lässt sich nicht ausbilden (Meldung '{hud()}')");
                return;
            }
            w.LaufeBis(() => map.Units.Any(u => u.Type == UnitType.TransportShip && u.OwnerId == 0), 60f);
            var schiff = map.Units.LastOrDefault(u => u.Type == UnitType.TransportShip && u.OwnerId == 0);
            if (schiff == null)
            {
                verstoesse.Add($"{wer}: das Transportschiff erscheint nicht");
                return;
            }

            // 2) Aus dem Inselinneren: auswählen, aufs Schiff klicken → läuft ans Ufer und steigt ein
            var innen = Neu(0, tief[tief.Count - 1]);
            w.Waehle(new List<Unit> { innen });
            w.Call("IssueCommand", 0, new List<Unit> { innen }, map.WorldToGrid(schiff.Position));
            w.LaufeBis(() => schiff.Passengers.Contains(innen), 120f);
            if (!schiff.Passengers.Contains(innen))
                verstoesse.Add($"{wer}: der Dorfbewohner aus dem Inselinneren ({map.WorldToGrid(innen.Position)}) ist nach 120 s nicht an Bord (Zustand {innen.State}, BoardShip={(innen.BoardShip != null ? "gesetzt" : "leer")}, Schiff {schiff.State} @ {map.WorldToGrid(schiff.Position)}, Route {schiff.Path.Count}, Meldung '{hud()}')");

            // 3) Drei verstreute Dorfbewohner (Küste, Mitte, innen) steigen gemeinsam ein
            var k = Neu(0, kueste[0]);
            var m = Neu(0, mittig[0]);
            var i2 = Neu(0, tief[Math.Min(1, tief.Count - 1)]);
            var drey = new List<Unit> { k, m, i2 };
            w.Waehle(drey);
            w.Call("IssueCommand", 0, drey, map.WorldToGrid(schiff.Position));
            w.LaufeBis(() => schiff.Passengers.Count >= 4, 150f);
            foreach (var g in drey.Where(u => !schiff.Passengers.Contains(u)))
                verstoesse.Add($"{wer}: der verstreute Dorfbewohner bei {map.WorldToGrid(g.Position)} ist nicht an Bord (Zustand {g.State}, BoardShip={(g.BoardShip != null ? "gesetzt" : "leer")}, Meldung '{hud()}')");

            // 4) Schiff in freiem Wasser: es kommt zum Ufer, die Einheiten steigen ein
            Point schiffKachel = new Point((int)map.WorldToGrid(schiff.Position).X, (int)map.WorldToGrid(schiff.Position).Y);
            var seePunkte = new List<Point>();
            for (int x = 0; x < map.Width; x++)
                for (int y = 0; y < map.Height; y++)
                {
                    if (!map.IsNavigable(x, y))
                        continue;
                    int d = Math.Max(Math.Abs(x - schiffKachel.X), Math.Abs(y - schiffKachel.Y));
                    if (d >= 8 && d <= 14)
                        seePunkte.Add(new Point(x, y));
                }
            if (seePunkte.Count == 0)
            {
                verstoesse.Add($"{wer}: kein freies Wasser in 8–14 Kacheln um den Hafen ({schiffKachel})");
                return;
            }
            Point see = seePunkte[seePunkte.Count / 2];
            var seeZiel = new Vector2(see.X * T + T / 2, see.Y * T + T / 2);
            w.Waehle(new List<Unit> { schiff });
            w.Call("CommandShips", new List<Unit> { schiff }, new Vector2(see.X, see.Y));
            w.LaufeBis(() => schiff.State == UnitState.Idle && schiff.Path.Count == 0, 60f);
            if (Vector2.Distance(schiff.Position, seeZiel) > T * 1.5f)
                verstoesse.Add($"{wer}: das Schiff mit {schiff.Passengers.Count} Passagieren ist nicht im freien Wasser angekommen ({map.WorldToGrid(schiff.Position)} statt {see})");
            var fuenfte = Neu(0, tief[2 % tief.Count]);
            w.Waehle(new List<Unit> { fuenfte });
            w.Call("IssueCommand", 0, new List<Unit> { fuenfte }, map.WorldToGrid(schiff.Position));
            w.LaufeBis(() => schiff.Passengers.Contains(fuenfte), 150f);
            if (!schiff.Passengers.Contains(fuenfte))
                verstoesse.Add($"{wer}: der fünfte Dorfbewohner steigt nicht ins Schiff, das aus dem freien Wasser heranfährt (Zustand {fuenfte.State}, Schiff {schiff.State} @ {map.WorldToGrid(schiff.Position)}, Meldung '{hud()}')");

            // 5) Am Schiffsrand anklicken (Bug-Kachel, Bug zeigt aufs offene Wasser) → zählt aufs Schiff;
            //    das Schiff ist voll → "Schiff voll", statt dass der Klick in ein Leerlaufen mündet
            if (schiff.Passengers.Count < cap)
            {
                var fuell = Neu(0, kueste[1]);
                w.Waehle(new List<Unit> { fuell });
                w.Call("IssueCommand", 0, new List<Unit> { fuell }, map.WorldToGrid(schiff.Position));
                w.LaufeBis(() => schiff.Passengers.Count == cap, 90f);
            }
            var vorHinfahrt = schiff.Position;
            w.Waehle(new List<Unit> { schiff });
            w.Call("CommandShips", new List<Unit> { schiff }, new Vector2(see.X, see.Y));
            w.LaufeBis(() => schiff.State == UnitState.Idle && schiff.Path.Count == 0, 60f);
            var richtung = Vector2.Normalize(seeZiel - vorHinfahrt);
            var bugKachel = map.WorldToGrid(schiff.Position + richtung * T);
            var sechste = Neu(0, kueste[2]);
            w.Waehle(new List<Unit> { sechste });
            w.Call("IssueCommand", 0, new List<Unit> { sechste }, bugKachel);
            w.LaufeBis(() => hud().Contains("Schiff voll"), 150f);
            if (!hud().Contains("Schiff voll"))
                verstoesse.Add($"{wer}: der Klick auf die Bug-Kachel ({bugKachel}) wird nicht als Schiff erkannt (Dorfbewohner {map.WorldToGrid(sechste.Position)}, Zustand {sechste.State}, Meldung '{hud()}')");

            // Zusammenfassung
            Console.WriteLine($"{wer}: {schiff.Passengers.Count}/{cap} an Bord, " +
                $"Schiff {map.WorldToGrid(schiff.Position)}, {verstoesse.Count - vorher} Verstöße");
        }
        finally
        {
            TileMap.TestNoFog = false;
        }
    }

static void Werkstatt(int karte, List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = $"Karte {karte}, Werkstatt";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    int T = w.Map.TileSize;
    var ages = (AgeProgress)(typeof(Player).GetProperty("Ages")?.GetValue(w.P1)
        ?? throw new InvalidOperationException("Player.Ages nicht gefunden"));
    foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
        w.P1.Resources.Add(r, 20000);
    void Aufstieg()
    {
        ages.TryStart(w.P1.Resources);
        ages.Update(1000f);
    }
    Aufstieg();
    Aufstieg();   // Feudal-, dann Ritterzeit
    if (ages.Current != Age.Castle)
    {
        verstoesse.Add($"{wer}: Aufbau - Zeitalter {ages.Current}, erwartet Castle");
        return;
    }
    var dorf = w.Dorfbewohner().ToList();
    var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
    void Taste(Keys k)
    {
        var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released, ButtonState.Released);
        w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
        w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
    }
    List<(string Label, string Name)> Tasten()
    {
        w.Call("LayoutButtons");
        return ((System.Collections.IEnumerable)w.Get("_buttons")).Cast<object>()
            .Select(b => ((string)b.GetType().GetField("Label").GetValue(b), (string)b.GetType().GetField("Name").GetValue(b)))
            .ToList();
    }
    string Liste(List<(string Label, string Name)> t) => string.Join(" ", t.Select(x => x.Label + ":" + x.Name));
    float Abstand(Vector2 p, Building g)
    {
        float dx = Math.Max(Math.Max(g.X * T - p.X, 0), p.X - (g.X + g.Width) * T);
        float dy = Math.Max(Math.Max(g.Y * T - p.Y, 0), p.Y - (g.Y + g.Height) * T);
        return MathF.Sqrt(dx * dx + dy * dy);
    }
    int Anzahl(UnitType typ) => w.Map.Units.Count(u => u.OwnerId == 0 && u.Type == typ);
    var notiz = new List<string>();

    // Eine Einheit per Taste ausbilden und prüfen: Kosten, Status, Dauer, Platz, Kern-Typ
    void Ausbilden(Building g, string gebaeude, Keys taste, UnitType einheit, string name, Type kern,
                   Dictionary<Resource, int> kosten, float sekunden)
    {
        var vor = kosten.Keys.ToDictionary(r => r, r => w.P1.Resources[r]);
        int anzahl = Anzahl(einheit);
        Taste(taste);
        if (g.Training.Count != 1)
        {
            verstoesse.Add($"{wer}: {taste} in {gebaeude} - {g.Training.Count} in der Ausbildung, erwartet 1 ({name})");
            return;
        }
        foreach (var (r, menge) in kosten)
            if (w.P1.Resources[r] != vor[r] - menge)
                verstoesse.Add($"{wer}: {name} - {r} {vor[r]} -> {w.P1.Resources[r]}, erwartet {menge} weniger");
        w.LaufeBis(() => false, 1f);
        string status = (string)w.Call("BuildingStatus", g);
        if (!status.Contains($"bildet aus: {name}"))
            verstoesse.Add($"{wer}: Status von {gebaeude} '{status}', erwartet 'bildet aus: {name}'");
        float dauer = 1f + w.LaufeBis(() => Anzahl(einheit) > anzahl, sekunden + 5f);
        var neu = w.Map.Units.LastOrDefault(u => u.OwnerId == 0 && u.Type == einheit);
        if (Anzahl(einheit) <= anzahl || neu == null)
        {
            verstoesse.Add($"{wer}: {name} nach {dauer:0} s nicht ausgebildet");
            return;
        }
        if (Math.Abs(dauer - sekunden) > 1.5f)
            verstoesse.Add($"{wer}: {name} nach {dauer:0.0} s, erwartet {sekunden} s");
        if (Abstand(neu.Position, g) > 2.5f * T)
            verstoesse.Add($"{wer}: {name} steht {Abstand(neu.Position, g) / T:0.0} Kacheln von {gebaeude}");
        if (neu.Core.GetType() != kern)
            verstoesse.Add($"{wer}: {name} ist im Kern {neu.Core.GetType().Name}, erwartet {kern.Name}");
        notiz.Add($"{name} {dauer:0} s");
    }

    var tribokKosten = new Dictionary<Resource, int> { [Resource.Wood] = 200, [Resource.Gold] = 200 };
    TileMap.TestNoFog = true;
    try
    {
        // Platz in der Bevölkerung: vier Häuser
        for (int i = 0; i < 4; i++)
        {
            var h = w.Bauplatz(BuildingType.House, dorf[0], 9 + i * 2);
            w.Map.AddBuilding((int)h.X, (int)h.Y, "Haus", 0, 2);
        }
        var platz = w.Bauplatz(BuildingType.SiegeWorkshop, dorf[0], 6);
        var werkstatt = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Belagerungswerkstatt", 0,
                                          AoE.Core.Economy.BuildingRules.SizeOf(BuildingType.SiegeWorkshop));
        w.Call("SelectBuilding", werkstatt);

        // Ritterzeit: Rammbock und Katapult, noch kein Tribok
        var tasten = Tasten();
        if (!tasten.Any(t => t.Label == "Q" && t.Name == "Rammbock") || !tasten.Any(t => t.Label == "W" && t.Name == "Katapult"))
            verstoesse.Add($"{wer}: Werkstatt in der Ritterzeit - Tasten [{Liste(tasten)}], erwartet Q:Rammbock W:Katapult");
        if (tasten.Any(t => t.Name == "Tribok"))
            verstoesse.Add($"{wer}: Werkstatt zeigt den Tribok schon in der Ritterzeit [{Liste(tasten)}]");
        int holz = w.P1.Resources[Resource.Wood], gold = w.P1.Resources[Resource.Gold];
        Taste(Keys.E);
        if (werkstatt.Training.Count != 0 || w.P1.Resources[Resource.Wood] != holz || w.P1.Resources[Resource.Gold] != gold)
            verstoesse.Add($"{wer}: E in der Ritterzeit - {werkstatt.Training.Count} eingereiht, Holz {holz} -> {w.P1.Resources[Resource.Wood]}, "
                + $"Gold {gold} -> {w.P1.Resources[Resource.Gold]}, erwartet nichts");

        Ausbilden(werkstatt, "Werkstatt", Keys.Q, UnitType.Ram, "Rammbock", typeof(AoE.Core.Entities.Ram),
                  new Dictionary<Resource, int> { [Resource.Wood] = 160, [Resource.Gold] = 75 }, 36f);
        Ausbilden(werkstatt, "Werkstatt", Keys.W, UnitType.Catapult, "Katapult", typeof(AoE.Core.Entities.Mangonel),
                  new Dictionary<Resource, int> { [Resource.Wood] = 160, [Resource.Gold] = 135 }, 46f);

        // Imperialzeit: der Tribok kommt aus der Burg, nicht aus der Werkstatt (F17)
        Aufstieg();
        if (ages.Current != Age.Imperial)
            verstoesse.Add($"{wer}: Aufstieg - Zeitalter {ages.Current}, erwartet Imperial");
        w.Call("SelectBuilding", werkstatt);
        tasten = Tasten();
        if (tasten.Any(t => t.Name == "Tribok"))
            verstoesse.Add($"{wer}: Werkstatt in der Imperialzeit - Tasten [{Liste(tasten)}], den Tribok baut nur die Burg");
        Taste(Keys.E);
        if (werkstatt.Training.Count != 0)
            verstoesse.Add($"{wer}: E in der Werkstatt bildet in der Imperialzeit noch etwas aus");

        var bp = w.Bauplatz(BuildingType.Castle, dorf[0], 8);
        var burg = w.Map.AddBuilding((int)bp.X, (int)bp.Y, "Burg", 0,
                                     AoE.Core.Economy.BuildingRules.SizeOf(BuildingType.Castle));
        w.Call("SelectBuilding", burg);
        tasten = Tasten();
        if (!tasten.Any(t => t.Label == "W" && t.Name == "Tribok"))
            verstoesse.Add($"{wer}: Burg in der Imperialzeit - Tasten [{Liste(tasten)}], erwartet W:Tribok");
        Ausbilden(burg, "Burg", Keys.W, UnitType.Trebuchet, "Tribok", typeof(AoE.Core.Entities.Trebuchet),
                  tribokKosten, 50f);

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}; Tribok erst ab der Imperialzeit und nur in der Burg");
    }
    finally
    {
        TileMap.TestNoFog = false;
    }
}

// Markt (F8): am ausgewählten eigenen fertigen Markt kaufen Q, W, E je 100 Nahrung, Holz, Stein
// gegen Gold, Y, X, C verkaufen sie - als Tasten in der Leiste (Kaufen oben, Verkaufen direkt
// darunter) und als Tastenkürzel, mit Shift fünf Lose. Jeder Handel verschiebt den Kurs, der
// für beide Spieler gilt; die Leiste nennt ihn (BuildingStatus, Hinweis der Taste). Ohne Gold
// oder Ware kommt eine Meldung, fremde und unfertige Märkte handeln nicht. Ohne Handel kehrt
// der Kurs zurück, der Spielstand behält ihn, und die KI handelt über ihre Brücke.
// Ohne Nebel: der Markt (4x4) braucht Platz im Startgebiet.
static void Markt(int karte, List<string> verstoesse)
{
    TileMap.TestNoFog = true;
    try
    {
        MarktAblauf(karte, verstoesse);
    }
    finally
    {
        TileMap.TestNoFog = false;
    }
}

static void MarktAblauf(int karte, List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = $"Karte {karte}, Markt";
    var w = new Welt();
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    var dorf = w.Dorfbewohner().ToList();
    var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
    var kurs = w.Map.Market;
    int Vorrat(Resource r) => w.P1.Resources[r];
    void Setze(Player p, Resource r, int menge) => p.Resources.Add(r, menge - p.Resources[r]);
    string Meldung() => w.Get("hudMessage") as string ?? "";
    string Status(Building b) => (string)w.Call("BuildingStatus", b);

    // Klick wie im Spiel (ein Bild gedrückt, eines losgelassen), mit oder ohne Shift
    void Maus(Point p, bool shift = false)
    {
        var k = shift ? new KeyboardState(Keys.LeftShift) : new KeyboardState();
        foreach (var taste in new[] { ButtonState.Pressed, ButtonState.Released })
            w.Call("HandleRtsInput", gt, k,
                   new MouseState(p.X, p.Y, 0, taste, ButtonState.Released, ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released));
    }
    // Tastendruck: ein Bild gedrückt, eines losgelassen
    void Taste(Keys key, bool shift = false)
    {
        var maus = new MouseState(bw / 2, bh / 3, 0, ButtonState.Released, ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released, ButtonState.Released);
        w.Call("HandleRtsInput", gt, shift ? new KeyboardState(Keys.LeftShift, key) : new KeyboardState(key), maus);
        w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
    }
    Dictionary<string, Rectangle> Leiste()
    {
        w.Call("LayoutButtons");
        return w.Tasten().GroupBy(t => t.Label).ToDictionary(g => g.Key, g => g.First().Rect);
    }
    string Hinweis(string label)
    {
        w.Call("LayoutButtons");
        var b = ((System.Collections.IEnumerable)w.Get("_buttons")).Cast<object>()
            .FirstOrDefault(b => (string)b.GetType().GetField("Label").GetValue(b) == label);
        return b?.GetType().GetField("LiveHint").GetValue(b) is Func<string> f ? f() : "";
    }

    // Ein fertiger Markt für Spieler 0, Kurse frisch
    var platz = w.Bauplatz(BuildingType.Market, dorf[0], 8);
    var markt = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Markt", 0, 4);
    if (markt.Core.BuildingType != BuildingType.Market || !markt.IsComplete)
    {
        verstoesse.Add($"{wer}: der Markt steht nicht fertig ({markt.Core.BuildingType}, fertig {markt.IsComplete})");
        return;
    }
    Setze(w.P1, Resource.Gold, 1000);
    Setze(w.P1, Resource.Stone, 1000);
    Setze(w.P1, Resource.Food, 600);
    w.Call("SelectBuilding", markt);

    // Sechs Tasten: Kaufen oben (Q W E), Verkaufen genau darunter (Y X C)
    var tasten = Leiste();
    var paare = new[] { ("Q", "Y"), ("W", "X"), ("E", "C") };
    foreach (var (kauf, verkauf) in paare)
    {
        if (!tasten.TryGetValue(kauf, out var k) || !tasten.TryGetValue(verkauf, out var v))
        {
            verstoesse.Add($"{wer}: am Markt fehlen die Tasten {kauf}/{verkauf} (da: {string.Join(" ", tasten.Keys)})");
            return;
        }
        if (v.X != k.X || v.Top <= k.Bottom || v.Top - k.Bottom > 12)
            verstoesse.Add($"{wer}: Verkaufen {verkauf} {v} liegt nicht direkt unter Kaufen {kauf} {k}");
    }
    int leisteOben = bh - (int)Welt.Konstante("HUD_BOTTOM_HEIGHT");
    if (tasten.Values.Any(r => r.Top < leisteOben || r.Bottom > bh))
        verstoesse.Add($"{wer}: Markttasten ragen aus der Leiste (ab y {leisteOben}): {string.Join(" ", tasten.Values)}");
    if (tasten.ContainsKey("A"))
        verstoesse.Add($"{wer}: am Markt steht die Zeitalter-Taste A");

    // Die Leiste nennt die Kurse: 130 / 70 Gold je 100
    string status = Status(markt);
    foreach (var gut in new[] { "Nahrung", "Holz", "Stein" })
        if (!status.Contains($"{gut} 130/70 Gold"))
            verstoesse.Add($"{wer}: die Leiste nennt den Startkurs für {gut} nicht: '{status}'");
    if (!Hinweis("W").Contains("130 Gold"))
        verstoesse.Add($"{wer}: Hinweis der Taste W nennt den Preis nicht: '{Hinweis("W")}'");

    // Klick auf W: 100 Holz für 130 Gold, danach kostet Holz mehr - für beide
    int holz0 = Vorrat(Resource.Wood), gold0 = Vorrat(Resource.Gold);
    Maus(tasten["W"].Center);
    if (Vorrat(Resource.Wood) != holz0 + 100 || Vorrat(Resource.Gold) != gold0 - 130)
        verstoesse.Add($"{wer}: Klick auf W - Holz {holz0} -> {Vorrat(Resource.Wood)}, Gold {gold0} -> {Vorrat(Resource.Gold)}, erwartet +100 / -130");
    if (kurs.BuyCost(Resource.Wood) != 134 || !Status(markt).Contains("Holz 134/72 Gold") || !Hinweis("W").Contains("134 Gold"))
        verstoesse.Add($"{wer}: nach dem Kauf kostet Holz {kurs.BuyCost(Resource.Wood)} (Leiste '{Status(markt)}', Hinweis '{Hinweis("W")}'), erwartet 134");
    if (!ReferenceEquals(w.Get("selectedBuilding"), markt))
        verstoesse.Add($"{wer}: der Klick auf W hebt die Auswahl des Markts auf");

    // Shift+Klick auf C: fünf Lose Stein, jedes zum dann gültigen Kurs (70+68+66+64+62)
    int stein0 = Vorrat(Resource.Stone);
    gold0 = Vorrat(Resource.Gold);
    Maus(tasten["C"].Center, shift: true);
    if (Vorrat(Resource.Stone) != stein0 - 500 || Vorrat(Resource.Gold) != gold0 + 330)
        verstoesse.Add($"{wer}: Shift+Klick auf C - Stein {stein0} -> {Vorrat(Resource.Stone)}, Gold {gold0} -> {Vorrat(Resource.Gold)}, erwartet -500 / +330");

    // Tastenkürzel: Q kauft Nahrung, Shift+Y verkauft fünf Lose Nahrung
    int nahrung0 = Vorrat(Resource.Food);
    Taste(Keys.Q);
    if (Vorrat(Resource.Food) != nahrung0 + 100)
        verstoesse.Add($"{wer}: Taste Q am Markt - Nahrung {nahrung0} -> {Vorrat(Resource.Food)}, erwartet +100");
    nahrung0 = Vorrat(Resource.Food);
    Taste(Keys.Y, shift: true);
    if (Vorrat(Resource.Food) != nahrung0 - 500)
        verstoesse.Add($"{wer}: Shift+Y am Markt - Nahrung {nahrung0} -> {Vorrat(Resource.Food)}, erwartet -500");

    // Ohne Gold: nichts ändert sich, eine Meldung nennt den Preis
    Setze(w.P1, Resource.Gold, 50);
    w.Set("hudMessage", null);
    float kursNahrung = kurs.PriceOf(Resource.Food);
    nahrung0 = Vorrat(Resource.Food);
    Maus(tasten["Q"].Center);
    if (Vorrat(Resource.Food) != nahrung0 || Vorrat(Resource.Gold) != 50 || kurs.PriceOf(Resource.Food) != kursNahrung)
        verstoesse.Add($"{wer}: Kauf ohne Gold ändert Nahrung/Gold/Kurs");
    if (!Meldung().StartsWith("Nicht genug Gold"))
        verstoesse.Add($"{wer}: Kauf ohne Gold meldet '{Meldung()}'");
    // Ohne Ware ebenso
    Setze(w.P1, Resource.Stone, 99);
    w.Set("hudMessage", null);
    Maus(tasten["C"].Center);
    if (Vorrat(Resource.Stone) != 99 || !Meldung().StartsWith("Nicht genug Stein"))
        verstoesse.Add($"{wer}: Verkauf ohne Stein - Stein {Vorrat(Resource.Stone)}, Meldung '{Meldung()}'");
    // Mit ausgewähltem Markt gehört A nicht dem Zeitalter-Aufstieg an diesem Gebäude:
    // A meldet wie überall außerhalb des Stadtzentrums, dass erst das Stadtzentrum dran ist
    w.Set("hudMessage", null);
    Taste(Keys.A);
    if (Meldung() != "Erst das Stadtzentrum auswählen")
        verstoesse.Add($"{wer}: A am Markt meldet '{Meldung()}'");

    // Ohne Handel kehren die Kurse zurück (die Spielschleife ruft Market.Update)
    float holzKurs = kurs.PriceOf(Resource.Wood), steinKurs = kurs.PriceOf(Resource.Stone);
    w.LaufeBis(() => false, 20f);
    if (!(kurs.PriceOf(Resource.Wood) < holzKurs && kurs.PriceOf(Resource.Stone) > steinKurs))
        verstoesse.Add($"{wer}: nach 20 s ohne Handel Holz {holzKurs:0.0} -> {kurs.PriceOf(Resource.Wood):0.0}, Stein {steinKurs:0.0} -> {kurs.PriceOf(Resource.Stone):0.0} - die Kurse kehren nicht zurück");

    // Spielstand: die Kurse kommen genau so zurück
    var stand = (SaveGame)w.Call("CaptureSave");
    var geladen = new Welt(SaveGameStore.Deserialize(SaveGameStore.Serialize(stand)));
    foreach (var gut in AoE.Core.Economy.MarketPrices.Goods)
        if (geladen.Map.Market.PriceOf(gut) != kurs.PriceOf(gut))
            verstoesse.Add($"{wer}: nach dem Laden kostet {gut} {geladen.Map.Market.PriceOf(gut)} statt {kurs.PriceOf(gut)}");

    // Unfertiger Markt: keine Markttasten
    var bau = w.Bauplatz(BuildingType.Market, dorf[0], 14);
    var baustelle = w.Map.AddBuilding((int)bau.X, (int)bau.Y, "Markt", 0, 4);
    baustelle.Construction = new AoE.Core.Economy.Construction(600f);   // bleibt unvollendet
    w.Call("SelectBuilding", baustelle);
    if (baustelle.IsComplete || Leiste().ContainsKey("W"))
        verstoesse.Add($"{wer}: ein unfertiger Markt zeigt Markttasten (fertig {baustelle.IsComplete})");

    // KI über die Brücke: ohne eigenen fertigen Markt bleibt Trade still
    var bruecke = w.KiBruecke(1);
    Setze(w.P2, Resource.Gold, 0);
    Setze(w.P2, Resource.Stone, 1000);
    bruecke.Trade(Resource.Stone, false);
    if (w.P2.Resources[Resource.Stone] != 1000 || w.P2.Resources[Resource.Gold] != 0)
        verstoesse.Add($"{wer}: die KI handelt ohne Markt");

    // Fremder Markt (Spieler 1): keine Markttasten, Spieler 0 handelt dort nicht
    var gegner = w.Map.Units.First(u => u.OwnerId == 1 && u.Core is CoreVillager);
    var fremdPlatz = w.Bauplatz(BuildingType.Market, gegner, 8);
    var fremd = w.Map.AddBuilding((int)fremdPlatz.X, (int)fremdPlatz.Y, "Markt", 1, 4);
    w.Call("SelectBuilding", fremd);
    Setze(w.P1, Resource.Gold, 1000);
    if (Leiste().ContainsKey("W") || (int)w.Call("TradeAtMarket", fremd, Resource.Wood, true, 1) != 0 || Vorrat(Resource.Gold) != 1000)
        verstoesse.Add($"{wer}: am fremden Markt lässt sich handeln");

    // Mit eigenem Markt nennt die Brücke den Kurs, und die eingebaute KI verkauft Stein,
    // wenn ihr das Gold ausgeht
    if (bruecke.MarketSellGain(Resource.Stone) != kurs.SellGain(Resource.Stone)
        || bruecke.MarketBuyCost(Resource.Wood) != kurs.BuyCost(Resource.Wood))
        verstoesse.Add($"{wer}: die Brücke nennt andere Kurse als der Markt");
    int erloes = kurs.SellGain(Resource.Stone);
    var ki = new AoE.Core.Ai.EconomyAi();
    ki.Tick(bruecke, bruecke, 0.1f, new AoE.Core.Ai.AiContext(1));
    if (w.P2.Resources[Resource.Stone] != 900 || w.P2.Resources[Resource.Gold] != erloes)
        verstoesse.Add($"{wer}: KI ohne Gold mit Markt - Stein 1000 -> {w.P2.Resources[Resource.Stone]}, Gold 0 -> {w.P2.Resources[Resource.Gold]}, erwartet 900 / {erloes}");
}

// Warteschlange abbrechen (wie AoE II): ein Klick auf ein Feld der Warteschlange - unten im
// Infofeld der Leiste, je Lauf gleicher Einheiten eines - nimmt eine Ausbildung heraus,
// Shift+Klick fünf, ein Rechtsklick auf die Ausbildungstaste die zuletzt eingereihte. Die
// Kosten kommen voll zurück, von hinten nach vorn, die gerade ausgebildete zuletzt; erst ihr
// Abbruch kostet den Fortschritt. Ein Feld bricht nur in seinem Lauf ab. Rechtsklicks auf die
// Leiste wählen nichts ab, fremde Gebäude zeigen keine Felder und lassen sich nicht abbrechen.
// Ohne Nebel wie soldaten: im erkundeten Startgebiet fehlt neben vier Häusern oft der Platz
// für die Kaserne.
static void Warteschlange(int karte, List<string> verstoesse)
{
    TileMap.TestNoFog = true;
    try
    {
        WarteschlangeAblauf(karte, verstoesse);
    }
    finally
    {
        TileMap.TestNoFog = false;
    }
}

static void WarteschlangeAblauf(int karte, List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = $"Karte {karte}, Warteschlange";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    w.P1.Resources.Add(Resource.Food, 5000);
    w.P1.Resources.Add(Resource.Gold, 5000);
    var dorf = w.Dorfbewohner().ToList();
    var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
    int Nahrung() => w.P1.Resources[Resource.Food];
    int Gold() => w.P1.Resources[Resource.Gold];

    // Ein Klick wie im Spiel: ein Bild gedrückt, eines losgelassen, links oder rechts, mit oder ohne Shift
    void Maus(Point p, bool rechts = false, bool shift = false)
    {
        var k = shift ? new KeyboardState(Keys.LeftShift) : new KeyboardState();
        foreach (var taste in new[] { ButtonState.Pressed, ButtonState.Released })
            w.Call("HandleRtsInput", gt, k,
                   new MouseState(p.X, p.Y, 0, rechts ? ButtonState.Released : taste, ButtonState.Released,
                                  rechts ? taste : ButtonState.Released, ButtonState.Released, ButtonState.Released));
    }
    List<(Rectangle Rect, UnitType Unit, int First, int Last)> Felder()
        => ((System.Collections.IEnumerable)w.Call("QueueSlots")).Cast<object>()
            .Select(s => ((Rectangle)s.GetType().GetProperty("Rect").GetValue(s),
                          (UnitType)s.GetType().GetProperty("Unit").GetValue(s),
                          (int)s.GetType().GetProperty("First").GetValue(s),
                          (int)s.GetType().GetProperty("Last").GetValue(s)))
            .ToList();
    string Liste(IEnumerable<(Rectangle Rect, UnitType Unit, int First, int Last)> felder)
        => string.Join(" ", felder.Select(f => $"{f.Unit}[{f.First}-{f.Last}]"));
    Point Taste(string label)
    {
        w.Call("LayoutButtons");
        var t = w.Tasten().FirstOrDefault(t => t.Label == label);
        if (t.Label == null)
            throw new InvalidOperationException($"keine Taste {label} in der Leiste");
        return t.Rect.Center;
    }
    string Hinweis(string label)
        => ((System.Collections.IEnumerable)w.Get("_buttons")).Cast<object>()
            .Where(b => (string)b.GetType().GetField("Label").GetValue(b) == label)
            .Select(b => (string)b.GetType().GetField("Hint").GetValue(b)).FirstOrDefault() ?? "";

    // Platz in der Bevölkerung: vier Häuser, damit die Ausbildung läuft
    for (int i = 0; i < 4; i++)
    {
        var h = w.Bauplatz(BuildingType.House, dorf[0], 9 + i * 2);
        w.Map.AddBuilding((int)h.X, (int)h.Y, "Haus", 0, 2);
    }
    var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
    w.Call("SelectBuilding", tc);
    var q = Taste("Q");
    if (!Hinweis("Q").Contains("Rechtsklick"))
        verstoesse.Add($"{wer}: der Hinweis der Taste Q nennt den Rechtsklick nicht ('{Hinweis("Q")}')");
    if (Felder().Count != 0)
        verstoesse.Add($"{wer}: ohne Ausbildung schon Felder in der Leiste: {Liste(Felder())}");

    // Zwölf Dorfbewohner über die Taste Q
    int nahrung0 = Nahrung();
    for (int i = 0; i < 12; i++)
        Maus(q);
    int ausgegeben = nahrung0 - Nahrung();
    if (tc.Training.Count != 12 || ausgegeben <= 0 || ausgegeben % 12 != 0)
    {
        verstoesse.Add($"{wer}: zwölf Klicks auf Q - {tc.Training.Count} eingereiht, {ausgegeben} Nahrung ausgegeben");
        return;
    }
    int preis = ausgegeben / 12;
    w.LaufeBis(() => false, 5f);
    float fortschritt = tc.Training.Progress;
    if (fortschritt <= 0f || tc.Training.Count != 12)
        verstoesse.Add($"{wer}: nach 5 s Fortschritt {fortschritt:0.00}, {tc.Training.Count} eingereiht - die Ausbildung läuft nicht");

    // Ein Feld für den ganzen Lauf, unten im Infofeld: nicht unter einer Taste, nicht an der Minimap
    var felder = Felder();
    if (felder.Count != 1 || felder[0].Unit != UnitType.Villager || felder[0].First != 0 || felder[0].Last != 11)
    {
        verstoesse.Add($"{wer}: Felder {Liste(felder)}, erwartet ein Feld Villager[0-11]");
        return;
    }
    var feld = felder[0].Rect;
    int leisteOben = bh - (int)Welt.Konstante("HUD_BOTTOM_HEIGHT");
    var minimap = (Rectangle)w.Call("MinimapPanel");
    var unter = w.Tasten().Where(t => t.Rect.Intersects(feld)).Select(t => t.Label).ToList();
    if (feld.Top < leisteOben || feld.Bottom > bh || feld.Width < 16 || feld.Width != feld.Height)
        verstoesse.Add($"{wer}: Feld {feld} liegt nicht quadratisch in der Leiste (ab y {leisteOben})");
    if (unter.Count > 0)
        verstoesse.Add($"{wer}: Feld {feld} überdeckt die Tasten {string.Join(" ", unter)}");
    if (feld.Intersects(minimap))
        verstoesse.Add($"{wer}: Feld {feld} ragt in die Minimap {minimap}");

    // Shift+Klick fünf, noch einmal fünf, Klick einen: von hinten, der Fortschritt bleibt
    var schritte = new (bool Shift, int Uebrig)[] { (true, 7), (true, 2), (false, 1) };
    foreach (var (shift, rest) in schritte)
    {
        int vor = tc.Training.Count;
        Maus(feld.Center, shift: shift);
        if (tc.Training.Count != rest)
            verstoesse.Add($"{wer}: {(shift ? "Shift+Klick" : "Klick")} aufs Feld - {vor} -> {tc.Training.Count}, erwartet {rest}");
        if (Nahrung() != nahrung0 - rest * preis)
            verstoesse.Add($"{wer}: nach dem Abbruch auf {rest} - Nahrung {Nahrung()}, erwartet {nahrung0 - rest * preis}");
        if (Math.Abs(tc.Training.Progress - fortschritt) > 1e-4f)
            verstoesse.Add($"{wer}: Abbruch auf {rest} ändert den Fortschritt der vordersten ({fortschritt:0.00} -> {tc.Training.Progress:0.00})");
    }

    // Rechtsklick ins Infofeld über den Feldern: nichts geschieht, das Stadtzentrum bleibt gewählt
    Maus(new Point(feld.Left + 4, leisteOben + 30), rechts: true);
    if (tc.Training.Count != 1 || !ReferenceEquals(w.Get("selectedBuilding"), tc) || w.Get("selectionStart") != null)
        verstoesse.Add($"{wer}: Rechtsklick ins Infofeld - {tc.Training.Count} eingereiht, Auswahl {(w.Get("selectedBuilding") as Building)?.Type ?? "keine"}");

    // Rechtsklick auf Q nimmt die letzte heraus - die gerade ausgebildete: Fortschritt weg, alles zurück
    Maus(q, rechts: true);
    if (tc.Training.Count != 0 || Nahrung() != nahrung0 || tc.Training.Progress != 0f)
        verstoesse.Add($"{wer}: Rechtsklick auf Q - {tc.Training.Count} eingereiht, Nahrung {Nahrung()} statt {nahrung0}, Fortschritt {tc.Training.Progress:0.00}");
    if (!ReferenceEquals(w.Get("selectedBuilding"), tc))
        verstoesse.Add($"{wer}: Rechtsklick auf Q hebt die Auswahl des Stadtzentrums auf");
    if (Felder().Count != 0)
        verstoesse.Add($"{wer}: leere Warteschlange, aber Felder {Liste(Felder())}");
    Maus(q, rechts: true);   // nichts mehr da - darf nichts tun
    if (tc.Training.Count != 0 || Nahrung() != nahrung0)
        verstoesse.Add($"{wer}: Rechtsklick auf Q bei leerer Warteschlange ändert etwas ({tc.Training.Count}, Nahrung {Nahrung()})");

    // Shift+Rechtsklick auf Q: drei eingereiht, alle drei weg
    for (int i = 0; i < 3; i++)
        Maus(q);
    Maus(q, rechts: true, shift: true);
    if (tc.Training.Count != 0 || Nahrung() != nahrung0)
        verstoesse.Add($"{wer}: Shift+Rechtsklick auf Q bei drei eingereihten - {tc.Training.Count} übrig, Nahrung {Nahrung()} statt {nahrung0}");

    // Abgebrochen heißt abgebrochen: kein Dorfbewohner kommt mehr
    int dorfbewohner = w.Dorfbewohner().Count();
    w.LaufeBis(() => false, 30f);
    if (w.Dorfbewohner().Count() != dorfbewohner)
        verstoesse.Add($"{wer}: nach dem Abbruch aller kommen noch Dorfbewohner ({dorfbewohner} -> {w.Dorfbewohner().Count()})");

    // Gemischte Läufe (Kaserne, direkt eingereiht): Miliz, Miliz, Späher, Miliz - drei Felder;
    // Shift+Klick aufs erste nimmt nur dessen zwei, der Rechtsklick auf Q die letzte Miliz
    var kp = w.Bauplatz(BuildingType.Barracks, dorf[0], 6);
    var kaserne = w.Map.AddBuilding((int)kp.X, (int)kp.Y, "Kaserne", 0, BuildingRules.SizeOf(BuildingType.Barracks));
    w.Call("SelectBuilding", kaserne);
    int nahrungK = Nahrung(), goldK = Gold();
    var miliz = new Dictionary<Resource, int> { [Resource.Food] = 60, [Resource.Gold] = 20 };
    var spaeher = new Dictionary<Resource, int> { [Resource.Food] = 80 };
    foreach (var (einheit, kosten) in new[] { (UnitType.Militia, miliz), (UnitType.Militia, miliz), (UnitType.Scout, spaeher), (UnitType.Militia, miliz) })
        kaserne.Training.Enqueue(einheit, kosten, 20f, w.P1.Resources);
    var qk = Taste("Q");
    felder = Felder();
    string erwartet = "Militia[0-1] Scout[2-2] Militia[3-3]";
    if (Liste(felder) != erwartet)
        verstoesse.Add($"{wer}: Kaserne - Felder {Liste(felder)}, erwartet {erwartet}");
    else
    {
        Maus(felder[0].Rect.Center, shift: true);
        string rest = string.Join(" ", kaserne.Training.Units);
        if (rest != "Scout Militia")
            verstoesse.Add($"{wer}: Shift+Klick aufs erste Kasernenfeld - übrig '{rest}', erwartet 'Scout Militia'");
        Maus(qk, rechts: true);
        rest = string.Join(" ", kaserne.Training.Units);
        if (rest != "Scout")
            verstoesse.Add($"{wer}: Rechtsklick auf Q (Miliz) - übrig '{rest}', erwartet 'Scout'");
        var spaeherFeld = Felder().FirstOrDefault();
        Maus(spaeherFeld.Rect.Center);
        if (kaserne.Training.Count != 0 || Nahrung() != nahrungK || Gold() != goldK)
            verstoesse.Add($"{wer}: Kaserne leer geklickt - {kaserne.Training.Count} übrig, Nahrung {Nahrung()}/{nahrungK}, Gold {Gold()}/{goldK}");
    }

    // Ein fremdes Stadtzentrum: keine Felder, kein Abbruch
    var fremd = w.Map.Buildings.FirstOrDefault(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.TownCenter);
    if (fremd != null && (bool)w.Call("TrainVillager", 1))
    {
        int fremdVor = fremd.Training.Count, nahrungP2 = w.P2.Resources[Resource.Food];
        w.Call("SelectBuilding", fremd);
        if (Felder().Count != 0)
            verstoesse.Add($"{wer}: fremdes Stadtzentrum zeigt Felder {Liste(Felder())}");
        int ab = (int)w.Call("CancelTraining", fremd, UnitType.Villager, 5, 0, int.MaxValue);
        if (ab != 0 || fremd.Training.Count != fremdVor || w.P2.Resources[Resource.Food] != nahrungP2)
            verstoesse.Add($"{wer}: im fremden Stadtzentrum {ab} abgebrochen ({fremdVor} -> {fremd.Training.Count})");
    }
    else
    {
        verstoesse.Add($"{wer}: kein fremdes Stadtzentrum, das ausbilden kann - Prüfung fehlt");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: 12 eingereiht, Shift+Klick/Shift+Klick/Klick -> 7/2/1, Rechtsklick auf Q -> 0, je {preis} Nahrung zurück; Kaserne mit drei Läufen; fremdes Gebäude unberührt");
}

// Forschungen (P2): ein ausgewähltes eigenes Gebäude forscht mit Q, W oder E, bezahlt beim
// Start und braucht so lange, wie TechRules sagt; ein Gebäude forscht eine zur Zeit,
// verschiedene Gebäude gleichzeitig, und solange es forscht, bildet es nicht aus. Danach
// wirkt die Forschung auf alles, was der Spieler hat und noch bekommt, nicht auf den Gegner:
// Webstuhl auf Dorfbewohner, Pferdekummet auf neue Felder, Doppelaxt aufs Holzhacken,
// Goldbergbau aufs Goldschürfen, die Schmiede auf Miliz, Späher und Bogenschützen,
// Maurerkunst auf Gebäude. Und jede Wirkung ist im Kampf beweisbar: die Miliz schlägt
// mit Schmiedekunst einen Punkt härter zu, der Webstuhl macht einem eigenen Dorfbewohner
// einen Punkt weniger Schaden an, und Maurerkunst nimmt einem Gebäude einen Punkt ab.
// Wird ein forschendes Gebäude zerstört, ist die Forschung wieder offen und die Kosten
// kommen zurück.
static void Forschung(int karte, List<string> verstoesse)
{
    const int bw = 2406, bh = 1353;
    string wer = $"Karte {karte}, Forschung";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    var ages = w.P1.Ages;
    var techs = w.P1.Techs;
    foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
        w.P1.Resources.Add(r, 5000);
    var dorf = w.Dorfbewohner().ToList();
    var gt = new GameTime(TimeSpan.Zero, TimeSpan.FromSeconds(1.0 / 60));
    void Taste(Keys k)
    {
        var maus = new MouseState(bw / 2, bh / 2, 0, ButtonState.Released, ButtonState.Released,
                                  ButtonState.Released, ButtonState.Released, ButtonState.Released);
        w.Call("HandleRtsInput", gt, new KeyboardState(k), maus);
        w.Call("HandleRtsInput", gt, new KeyboardState(), maus);
    }
    List<(string Label, string Name)> Tasten()
    {
        w.Call("LayoutButtons");
        return ((System.Collections.IEnumerable)w.Get("_buttons")).Cast<object>()
            .Select(b => ((string)b.GetType().GetField("Label").GetValue(b), (string)b.GetType().GetField("Name").GetValue(b)))
            .ToList();
    }
    string Liste() => string.Join(" ", Tasten().Select(t => t.Label + ":" + t.Name));
    bool HatTaste(string label, string name) => Tasten().Any(t => t.Label == label && t.Name == name);
    string Meldung() => w.Get("hudMessage") as string ?? "";
    Building Setze(BuildingType typ, string name, float abstand)
    {
        var platz = w.Bauplatz(typ, dorf[0], abstand);
        return w.Map.AddBuilding((int)platz.X, (int)platz.Y, name, 0, AoE.Core.Economy.BuildingRules.SizeOf(typ));
    }
    // Fremde Einheiten sind hier nur Wertträger (Schaden, Rüstung): sie stehen beim gegnerischen
    // Dorf, außer Sicht - sonst griffen die eigenen Soldaten sie an (Sichtkontakt, 2026-11-01)
    Unit Neu(UnitType typ, int besitzer)
    {
        var c = w.FreieKachel(besitzer == 0 ? dorf[0] : w.Map.Units.FirstOrDefault(u => u.OwnerId == 1) ?? dorf[0], 4);
        var u = w.Map.AddUnit(typ, (int)c.X, (int)c.Y, besitzer);
        (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
        return u;
    }
    // Forschung mit ihrer Taste im ausgewählten Gebäude starten: Taste da, Kosten abgebucht,
    // die Forschung läuft und hat danach keine Taste mehr
    void Starte(Building g, Keys k, Tech tech)
    {
        w.Call("SelectBuilding", g);
        string name = TechRules.NameOf(tech);
        if (!HatTaste(k.ToString(), name))
            verstoesse.Add($"{wer}: {g.Type} ausgewählt - Tasten [{Liste()}], erwartet {k}:{name}");
        var kosten = TechRules.CostOf(tech);
        var vor = kosten.Keys.ToDictionary(r => r, r => w.P1.Resources[r]);
        Taste(k);
        foreach (var (r, menge) in kosten)
            if (w.P1.Resources[r] != vor[r] - menge)
                verstoesse.Add($"{wer}: {name} - {r} {vor[r]} -> {w.P1.Resources[r]}, erwartet {menge} weniger");
        if (g.Research.Current != tech || !techs.IsPending(tech))
            verstoesse.Add($"{wer}: Taste {k} in {g.Type} - es forscht {g.Research.Current?.ToString() ?? "nichts"}, erwartet {tech}");
        if (HatTaste(k.ToString(), name))
            verstoesse.Add($"{wer}: {name} läuft, hat aber noch eine Taste [{Liste()}]");
    }
    // Wartet, bis tech erforscht ist, und prüft die Dauer (seit dem Start, bisher schon vergangen)
    void Warte(Tech tech, ref float uhr)
    {
        uhr += w.LaufeBis(() => techs.IsResearched(tech), TechRules.SecondsOf(tech) + 15f - uhr);
        if (!techs.IsResearched(tech))
            verstoesse.Add($"{wer}: {TechRules.NameOf(tech)} nach {uhr:0} s nicht erforscht");
        else if (Math.Abs(uhr - TechRules.SecondsOf(tech)) > 1.5f)
            verstoesse.Add($"{wer}: {TechRules.NameOf(tech)} nach {uhr:0.0} s erforscht, erwartet {TechRules.SecondsOf(tech)} s");
    }

    TileMap.TestNoFog = true;
    try
    {
        // Platz in der Bevölkerung: vier Häuser
        for (int i = 0; i < 4; i++)
        {
            var h = w.Bauplatz(BuildingType.House, dorf[0], 9 + i * 2);
            w.Map.AddBuilding((int)h.X, (int)h.Y, "Haus", 0, 2);
        }
        var haus = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.House);
        var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
        var tcFeind = w.Map.Buildings.First(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.TownCenter);
        var notiz = new List<string>();

        // --- Dunkle Zeit: Webstuhl im Stadtzentrum (W), Q bildet dort weiter aus ---
        w.Call("SelectBuilding", tc);
        if (!HatTaste("Q", "Dorfbewohner"))
            verstoesse.Add($"{wer}: Stadtzentrum ausgewählt - Tasten [{Liste()}], erwartet Q:Dorfbewohner");
        Taste(Keys.Q);                              // ein Dorfbewohner wartet auf den Webstuhl
        int dorfVor = w.Dorfbewohner().Count();
        Starte(tc, Keys.W, Tech.Loom);
        // Wirkungsbeleg im Kampf: eine fremde Miliz versetzt einen eigenen Dorfbewohner
        // genau einen Punkt weniger Schaden (Rüstung +1) als vor dem Webstuhl.
        var angreiferFeind = Neu(UnitType.Militia, 1);
        int schlagAufDorfVor = angreiferFeind.DamageAgainst(dorf[0]);
        int gold = w.P1.Resources[Resource.Gold];
        Taste(Keys.W);                              // läuft schon: nichts
        if (w.P1.Resources[Resource.Gold] != gold)
            verstoesse.Add($"{wer}: W ein zweites Mal kostet {gold - w.P1.Resources[Resource.Gold]} Gold");
        w.Set("hudMessage", null);
        Taste(Keys.A);
        if (ages.IsResearching)
            verstoesse.Add($"{wer}: A startet den Aufstieg, während das Stadtzentrum forscht");
        else if (!Meldung().Contains("beschäftigt"))
            verstoesse.Add($"{wer}: A während des Webstuhls meldet '{Meldung()}', erwartet 'Das Gebäude ist beschäftigt'");
        float uhr = w.LaufeBis(() => false, 1f);
        string status = (string)w.Call("BuildingStatus", tc);
        if (!status.Contains("forscht: Webstuhl"))
            verstoesse.Add($"{wer}: Status des Stadtzentrums '{status}', erwartet 'forscht: Webstuhl'");
        if (tc.Training.Progress > 0f)
            verstoesse.Add($"{wer}: während des Webstuhls bildet das Stadtzentrum aus ({tc.Training.Progress:P0})");
        Warte(Tech.Loom, ref uhr);
        if (Meldung() != "Webstuhl erforscht")
            verstoesse.Add($"{wer}: nach dem Webstuhl meldet die Leiste '{Meldung()}'");
        if (w.Dorfbewohner().Count() != dorfVor)
            verstoesse.Add($"{wer}: ein Dorfbewohner kam, solange das Stadtzentrum forschte");
        var schwach = w.Map.Units.Where(u => u.OwnerId == 0 && u.Core is CoreVillager
                                            && (u.MaxHealth != 40 || u.Core.Stats.BaseArmor != 1)).ToList();
        if (schwach.Count > 0)
            verstoesse.Add($"{wer}: Webstuhl - {schwach.Count} eigene Dorfbewohner mit {schwach[0].MaxHealth} LP, Rüstung {schwach[0].Core.Stats.BaseArmor}; erwartet 40 und 1");
        var feindDorf = w.Map.Units.FirstOrDefault(u => u.OwnerId == 1 && u.Core is CoreVillager);
        if (feindDorf != null && feindDorf.MaxHealth != 25)
            verstoesse.Add($"{wer}: Webstuhl stärkt auch den Gegner ({feindDorf.MaxHealth} LP)");
        int schlagAufDorfNach = angreiferFeind.DamageAgainst(dorf[0]);
        if (schlagAufDorfNach != schlagAufDorfVor - 1)
            verstoesse.Add($"{wer}: Webstuhl - fremde Miliz versetzt dem eigenen Dorfbewohner {schlagAufDorfNach} Schaden, erwartet {schlagAufDorfVor} (vorher) - 1");
        if (HatTaste("W", "Webstuhl"))
            verstoesse.Add($"{wer}: Webstuhl ist erforscht, hat aber noch eine Taste");
        w.LaufeBis(() => w.Dorfbewohner().Count() > dorfVor, 30f);
        var neuDorf = w.Dorfbewohner().Except(dorf).LastOrDefault();
        if (neuDorf == null)
            verstoesse.Add($"{wer}: der wartende Dorfbewohner kommt nach dem Webstuhl nicht");
        else if (neuDorf.MaxHealth != 40 || neuDorf.Health != 40)
            verstoesse.Add($"{wer}: neuer Dorfbewohner nach dem Webstuhl {neuDorf.Health}/{neuDorf.MaxHealth} LP, erwartet 40/40");
        notiz.Add($"Webstuhl {uhr:0} s");

        // --- Feudalzeit: vier Gebäude forschen gleichzeitig ---
        ages.TryStart(w.P1.Resources);
        ages.Update(1000f);
        var muehle = Setze(BuildingType.Mill, "Mühle", 7);
        var lager = Setze(BuildingType.LumberCamp, "Holzfällerlager", 9);
        var bergbau = Setze(BuildingType.MiningCamp, "Bergbaulager", 11);
        var schmiede = Setze(BuildingType.Blacksmith, "Schmiede", 13);
        var feld1 = w.Bauplatz(BuildingType.Farm, dorf[0], 6);
        w.Call("PlaceBuildingFor", 0, BuildingType.Farm, feld1, new List<Unit>());
        var miliz = Neu(UnitType.Militia, 0);
        var spaeher = Neu(UnitType.Scout, 0);
        var bogen = Neu(UnitType.Archer, 0);
        var milizFeind = Neu(UnitType.Militia, 1);
        var bogenFeind = Neu(UnitType.Archer, 1);

        // Wirkungsbeleg im Kampf: die eigene Miliz versetzt eine fremde Miliz genau
        // einen Punkt mehr Schaden (Angriff +1) als vor der Schmiedekunst.
        int schlagMilizVor = miliz.DamageAgainst(milizFeind);

        Starte(muehle, Keys.Q, Tech.HorseCollar);
        Starte(lager, Keys.Q, Tech.DoubleBitAxe);
        Starte(bergbau, Keys.Q, Tech.GoldMining);
        Starte(schmiede, Keys.Q, Tech.Forging);
        // Die Schmiede forscht schon: W startet nichts und kostet nichts
        int nahrung = w.P1.Resources[Resource.Food];
        gold = w.P1.Resources[Resource.Gold];
        w.Set("hudMessage", null);
        Taste(Keys.W);
        if (techs.IsPending(Tech.Fletching) || w.P1.Resources[Resource.Food] != nahrung || w.P1.Resources[Resource.Gold] != gold)
            verstoesse.Add($"{wer}: W in der forschenden Schmiede startet Befiederte Pfeile oder kostet");
        else if (!Meldung().Contains("beschäftigt"))
            verstoesse.Add($"{wer}: W in der forschenden Schmiede meldet '{Meldung()}', erwartet 'Das Gebäude ist beschäftigt'");
        uhr = 0;
        foreach (var tech in new[] { Tech.HorseCollar, Tech.DoubleBitAxe, Tech.GoldMining, Tech.Forging })
            Warte(tech, ref uhr);
        notiz.Add($"gleichzeitig bis {uhr:0} s");

        // Pferdekummet: neue Felder tragen 250, auch nach dem Nachwachsen; das alte bleibt
        var feld2 = w.Bauplatz(BuildingType.Farm, dorf[0], 6);
        w.Call("PlaceBuildingFor", 0, BuildingType.Farm, feld2, new List<Unit>());
        var alt = w.Map.GetTile((int)feld1.X, (int)feld1.Y);
        var neuFeld = w.Map.GetTile((int)feld2.X, (int)feld2.Y);
        if (alt.ResourceAmount != 175)
            verstoesse.Add($"{wer}: das Feld von vor dem Pferdekummet trägt {alt.ResourceAmount}, erwartet 175");
        if (!neuFeld.Farm || neuFeld.ResourceAmount != 250)
            verstoesse.Add($"{wer}: neues Feld nach dem Pferdekummet trägt {neuFeld.ResourceAmount}, erwartet 250");
        neuFeld.ResourceAmount = 0;
        w.Map.RegrowCrop(0.01f);
        w.Map.RegrowCrop(TileMap.FARM_REGROW_SECONDS + 1f);
        if (neuFeld.ResourceAmount != 250)
            verstoesse.Add($"{wer}: das neue Feld wächst auf {neuFeld.ResourceAmount} nach, erwartet 250");

        // Schmiedekunst: eigene Miliz und Späher schlagen härter, Bogenschütze und Gegner nicht
        if (miliz.Core.Stats.BaseAttack != 5 || spaeher.Core.Stats.BaseAttack != 4)
            verstoesse.Add($"{wer}: Schmiedekunst - Miliz Angriff {miliz.Core.Stats.BaseAttack}, Späher {spaeher.Core.Stats.BaseAttack}; erwartet 5 und 4");
        if (bogen.Core.Stats.BaseAttack != 4 || milizFeind.Core.Stats.BaseAttack != 4)
            verstoesse.Add($"{wer}: Schmiedekunst wirkt auf Bogenschütze ({bogen.Core.Stats.BaseAttack}) oder gegnerische Miliz ({milizFeind.Core.Stats.BaseAttack})");
        int schlagMilizNach = miliz.DamageAgainst(milizFeind);
        if (schlagMilizNach != schlagMilizVor + 1)
            verstoesse.Add($"{wer}: Schmiedekunst - Miliz versetzt {schlagMilizNach} Schaden, erwartet {schlagMilizVor} (vorher) + 1");

        // Doppelaxt: ein Dorfbewohner hackt 20 % schneller, 0,39 * 1,2 Holz je Sekunde
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        var holzer = dorf[dorf.Count - 1];
        var start = w.Map.WorldToGrid(holzer.Position);
        Vector2? baum = null;
        for (int x = 0; x < w.Map.Width && baum == null; x++)
            for (int y = 0; y < w.Map.Height && baum == null; y++)
                if (w.Map.GetTile(x, y)?.ResourceType == Resource.Wood && w.Map.GetTile(x, y).ResourceAmount >= 20
                    && Vector2.Distance(start, new Vector2(x, y)) < 15)
                    baum = new Vector2(x, y);
        if (baum == null)
            verstoesse.Add($"{wer}: kein Baum in 15 Kacheln für die Doppelaxt");
        else
        {
            w.Waehle(new List<Unit> { holzer });
            w.Linksklick(w.Map.GridToWorld(baum.Value));
            w.LaufeBis(() => holzer.Job?.Phase == AoE.Core.Economy.GatherPhase.Gathering, 60f);
            if (holzer.Job?.Phase != AoE.Core.Economy.GatherPhase.Gathering)
                verstoesse.Add($"{wer}: der Holzfäller kommt nicht zum Baum ({holzer.Job?.Phase.ToString() ?? "kein Auftrag"})");
            else
            {
                var job = holzer.Job;
                int anfang = job.Carrying;
                float t = w.LaufeBis(() => holzer.Job != job || job.Phase != AoE.Core.Economy.GatherPhase.Gathering, 40f);
                int menge = job.Carrying - anfang;
                float rate = menge / t;
                if (menge < 5)
                    verstoesse.Add($"{wer}: Doppelaxt - nur {menge} Holz in {t:0.0} s gehackt");
                else if (Math.Abs(rate - 0.39f * 1.2f) > 0.02f)
                    verstoesse.Add($"{wer}: Doppelaxt - {rate:0.000} Holz je Sekunde, erwartet {0.39f * 1.2f:0.000} (ohne 0,390)");
                else
                    notiz.Add($"Holz {rate:0.000}/s");
            }
        }

        // Goldbergbau: Gold wird 15 % schneller gesammelt, 0,39 * 1,15 Gold je Sekunde
        var goldarbeiter = Neu(UnitType.Villager, 0);
        Vector2? ader = null;
        var startAder = w.Map.WorldToGrid(goldarbeiter.Position);
        for (int x = 0; x < w.Map.Width && ader == null; x++)
            for (int y = 0; y < w.Map.Height && ader == null; y++)
                if (w.Map.GetTile(x, y)?.ResourceType == Resource.Gold && w.Map.GetTile(x, y).ResourceAmount >= 20
                    && Vector2.Distance(startAder, new Vector2(x, y)) < 15)
                    ader = new Vector2(x, y);
        if (ader == null)
            verstoesse.Add($"{wer}: keine Goldader in 15 Kacheln für den Goldbergbau");
        else
        {
            w.Waehle(new List<Unit> { goldarbeiter });
            w.Linksklick(w.Map.GridToWorld(ader.Value));
            w.LaufeBis(() => goldarbeiter.Job?.Phase == AoE.Core.Economy.GatherPhase.Gathering, 60f);
            if (goldarbeiter.Job?.Phase != AoE.Core.Economy.GatherPhase.Gathering)
                verstoesse.Add($"{wer}: der Goldgräber kommt nicht zu der Ader ({goldarbeiter.Job?.Phase.ToString() ?? "kein Auftrag"})");
            else
            {
                var jobG = goldarbeiter.Job;
                int anfangG = jobG.Carrying;
                float tG = w.LaufeBis(() => goldarbeiter.Job != jobG || jobG.Phase != AoE.Core.Economy.GatherPhase.Gathering, 40f);
                int mengeG = jobG.Carrying - anfangG;
                float rateG = mengeG / tG;
                if (mengeG < 5)
                    verstoesse.Add($"{wer}: Goldbergbau - nur {mengeG} Gold in {tG:0.0} s");
                else if (Math.Abs(rateG - 0.39f * 1.15f) > 0.02f)
                    verstoesse.Add($"{wer}: Goldbergbau - {rateG:0.000} Gold je Sekunde, erwartet {0.39f * 1.15f:0.000} (ohne 0,390)");
                else
                    notiz.Add($"Gold {rateG:0.000}/s");
            }
        }

        // Befiederte Pfeile: eigener Bogenschütze Angriff und Reichweite +1, der Gegner nicht
        uhr = 0;
        Starte(schmiede, Keys.W, Tech.Fletching);
        Warte(Tech.Fletching, ref uhr);
        if (bogen.Core.Stats.BaseAttack != 5 || bogen.Core.Stats.Range != 5)
            verstoesse.Add($"{wer}: Befiederte Pfeile - Bogenschütze Angriff {bogen.Core.Stats.BaseAttack}, Reichweite {bogen.Core.Stats.Range}; erwartet 5 und 5");
        if (bogenFeind.Core.Stats.BaseAttack != 4 || bogenFeind.Core.Stats.Range != 4)
            verstoesse.Add($"{wer}: Befiederte Pfeile wirken auf den gegnerischen Bogenschützen");

        // Schuppenpanzer: die forschende Schmiede wird zerstört - Kosten zurück, wieder offen
        Starte(schmiede, Keys.E, Tech.ScaleMailArmor);
        w.LaufeBis(() => false, 5f);
        nahrung = w.P1.Resources[Resource.Food];
        w.Call("DestroyBuilding", schmiede);
        if (w.P1.Resources[Resource.Food] != nahrung + 100)
            verstoesse.Add($"{wer}: Schmiede zerstört - Nahrung {nahrung} -> {w.P1.Resources[Resource.Food]}, erwartet die 100 zurück");
        if (techs.IsPending(Tech.ScaleMailArmor) || techs.IsResearched(Tech.ScaleMailArmor))
            verstoesse.Add($"{wer}: Schmiede zerstört - Schuppenpanzer ist nicht wieder offen");
        var schmiede2 = Setze(BuildingType.Blacksmith, "Schmiede", 13);
        uhr = 0;
        Starte(schmiede2, Keys.E, Tech.ScaleMailArmor);
        Warte(Tech.ScaleMailArmor, ref uhr);
        if (miliz.Core.Stats.BaseArmor != 1 || spaeher.Core.Stats.BaseArmor != 0 || milizFeind.Core.Stats.BaseArmor != 0)
            verstoesse.Add($"{wer}: Schuppenpanzer - Rüstung Miliz {miliz.Core.Stats.BaseArmor}, Späher {spaeher.Core.Stats.BaseArmor}, gegnerische Miliz {milizFeind.Core.Stats.BaseArmor}; erwartet 1, 0, 0");
        w.Call("SelectBuilding", schmiede2);
        if (Tasten().Any(t => t.Name is "Schmiedekunst" or "Befiederte Pfeile" or "Schuppenpanzer"))
            verstoesse.Add($"{wer}: alles erforscht, die Schmiede hat noch Tasten [{Liste()}]");

        // Eine neue Miliz kommt mit Schmiedekunst und Schuppenpanzer
        var kaserne = Setze(BuildingType.Barracks, "Kaserne", 10);
        w.Call("SelectBuilding", kaserne);
        int milizen = w.Map.Units.Count(u => u.OwnerId == 0 && u.Type == UnitType.Militia);
        Taste(Keys.Q);
        w.LaufeBis(() => w.Map.Units.Count(u => u.OwnerId == 0 && u.Type == UnitType.Militia) > milizen, 30f);
        var neueMiliz = w.Map.Units.LastOrDefault(u => u.OwnerId == 0 && u.Type == UnitType.Militia);
        if (neueMiliz == null || neueMiliz == miliz)
            verstoesse.Add($"{wer}: die Kaserne bildet keine Miliz aus");
        else if (neueMiliz.Core.Stats.BaseAttack != 5 || neueMiliz.Core.Stats.BaseArmor != 1)
            verstoesse.Add($"{wer}: neue Miliz mit Angriff {neueMiliz.Core.Stats.BaseAttack}, Rüstung {neueMiliz.Core.Stats.BaseArmor}; erwartet 5 und 1");

        // --- Ritterzeit: Maurerkunst in der Universität ---
        ages.TryStart(w.P1.Resources);
        ages.Update(1000f);
        var uni = Setze(BuildingType.University, "Universität", 12);
        int tcLp = tc.MaxHealth, tcRuestung = tc.Core.Stats.BaseArmor, hausLp = haus.MaxHealth, feindLp = tcFeind.MaxHealth;
        uhr = 0;
        // Wirkungsbeleg im Kampf: dieselbe Miliz versetzt dem eigenen Haus genau einen
        // Punkt weniger Schaden (Gebäuderüstung +1) als vor der Maurerkunst.
        int hausSchlagVor = AoE.Core.Combat.BuildingCombat.DamagePerHit(miliz.Core, haus.Core);
        Starte(uni, Keys.Q, Tech.Masonry);
        Warte(Tech.Masonry, ref uhr);
        if (tc.MaxHealth != tcLp + tcLp / 10 || tc.Health != tc.MaxHealth || tc.Core.Stats.BaseArmor != tcRuestung + 1)
            verstoesse.Add($"{wer}: Maurerkunst - Stadtzentrum {tc.Health}/{tc.MaxHealth} LP, Rüstung {tc.Core.Stats.BaseArmor}; erwartet {tcLp + tcLp / 10} LP und Rüstung {tcRuestung + 1}");
        if (haus.MaxHealth != hausLp + hausLp / 10)
            verstoesse.Add($"{wer}: Maurerkunst - Haus {haus.MaxHealth} LP, erwartet {hausLp + hausLp / 10}");
        if (tcFeind.MaxHealth != feindLp)
            verstoesse.Add($"{wer}: Maurerkunst stärkt das gegnerische Stadtzentrum ({feindLp} -> {tcFeind.MaxHealth})");
        int hausSchlagNach = AoE.Core.Combat.BuildingCombat.DamagePerHit(miliz.Core, haus.Core);
        if (hausSchlagNach != hausSchlagVor - 1)
            verstoesse.Add($"{wer}: Maurerkunst - Miliz versetzt dem Haus {hausSchlagNach} Schaden, erwartet {hausSchlagVor} (vorher) - 1");
        var hp = w.Bauplatz(BuildingType.House, dorf[0], 8);
        w.Call("PlaceBuildingFor", 0, BuildingType.House, hp, new List<Unit>());
        var neuesHaus = w.Map.Buildings.LastOrDefault(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.House);
        if (neuesHaus == null || neuesHaus == haus || neuesHaus.MaxHealth != 440)
            verstoesse.Add($"{wer}: neues Haus nach der Maurerkunst mit {neuesHaus?.MaxHealth} LP, erwartet 440");
        notiz.Add($"Maurerkunst {uhr:0} s");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {string.Join(", ", notiz)}; Wirkung nur beim eigenen Spieler, Abbruch erstattet");
    }
    finally
    {
        TileMap.TestNoFog = false;
    }
}

// Schlag (C4n): die Schlagbilder folgen dem Schlagtakt AttackTimer - nach dem Treffer
// durchziehen und zurücknehmen, dann bereit, ausholen, über den Kopf, und das Trefferbild
// steht genau dann, wenn die Stärke sinkt (AttackTimer erreicht RELOAD_SECONDS).
static void Schlag(List<string> verstoesse)
{
    const string wer = "Schlag";
    int vorher = verstoesse.Count;
    var w = new Welt();
    float takt = AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS;
    int Bild(float t) => (int)w.Call("AttackPhase", t);
    var folge = new List<int>();
    for (float t = 0f; t < takt; t += takt / 400f)
    {
        int b = Bild(t);
        if (b < 0 || b > 7) { verstoesse.Add($"{wer}: AttackPhase({t:0.000}) = {b} liegt nicht zwischen 0 und 7"); break; }
        if (folge.Count == 0 || folge[^1] != b) folge.Add(b);
    }
    var soll = new List<int> { 6, 7, 0, 1, 2, 3, 4, 5 };
    if (!folge.SequenceEqual(soll))
        verstoesse.Add($"{wer}: Schlagbilder über einen Takt {string.Join(",", folge)} statt {string.Join(",", soll)}");
    if (Bild(takt * 0.999f) != 5)
        verstoesse.Add($"{wer}: kurz vor dem Treffer Bild {Bild(takt * 0.999f)} statt 5 (Hieb)");
    if (Bild(takt * 0.01f) != 6)
        verstoesse.Add($"{wer}: direkt nach dem Treffer Bild {Bild(takt * 0.01f)} statt 6 (durchziehen)");
    if (Bild(takt) != 5 || Bild(takt * 3f) != 5)
        verstoesse.Add($"{wer}: über dem Takt Bild {Bild(takt)} statt 5 - der Anteil ist nicht begrenzt");
    if (Bild(takt * 0.4f) != 0)
        verstoesse.Add($"{wer}: mitten im Takt Bild {Bild(takt * 0.4f)} statt 0 (bereit)");
    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: {string.Join(",", folge)} je Takt, Hieb genau beim Treffer");
}

// Bogenschuss (2026-11-27, Bildprüfung „Bogenschütze ohne Schussphasen“): die acht Schussbilder
// (bereit, ziehen, voll, los, zurück) folgen dem Schlagtakt wie die Schlagbilder, aber um die
// Flugzeit des Pfeils vorgezogen - „los“ (6) kommt genau, wenn MaybeLaunchArrow den Pfeil
// loslässt, davor steht „voll“ (5). Der Pfeil startet am Bogen (ARROW_ORIGIN 9/-19), auf der
// Seite des Ziels. Je Karte ein Schütze gegen eine Miliz rechts, links und weit weg (die
// Flugzeit ist bei ARROW_MAX_FLIGHT gedeckelt).
static void Schuss(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Schuss";
    int vorher = verstoesse.Count;
    const BindingFlags S = BindingFlags.NonPublic | BindingFlags.Static;
    var typ = typeof(RTSGameplayScreen);
    var herkunft = typ.GetMethod("ArrowOrigin", S);
    var flugzeit = typ.GetMethod("ArrowFlight", S);
    if (herkunft is null || flugzeit is null)
    {
        verstoesse.Add($"{wer}: ArrowOrigin oder ArrowFlight fehlt");
        return;
    }
    float takt = AoE.Core.Combat.BuildingCombat.RELOAD_SECONDS;
    var w = new Welt();
    var pfeile = (System.Collections.IList)w.Get("_arrows");
    var platz = w.FreieKachel(w.Dorfbewohner().First(), 4);
    var schuetze = NeueEinheit(w, UnitType.Archer, 0, platz);
    var gegner = NeueEinheit(w, UnitType.Militia, 1, platz);
    var notiz = new List<string>();
    foreach (var (kacheln, seite) in new[] { (3f, "rechts"), (-4f, "links"), (14f, "weit rechts") })
    {
        gegner.Position = schuetze.Position + new Vector2(kacheln * 32f, 0f);
        schuetze.UnitTarget = gegner;
        schuetze.AttackTarget = null;
        schuetze.State = UnitState.Attacking;
        var ziel = gegner.Position + new Vector2(0, -10);      // ArrowTarget: auf die Brust
        var soll = schuetze.Position + new Vector2(kacheln < 0 ? -9f : 9f, -19f);
        var von = (Vector2)herkunft.Invoke(null, new object[] { schuetze, ziel });
        if (Vector2.Distance(von, soll) > 0.01f)
            verstoesse.Add($"{wer}, Ziel {seite}: ArrowOrigin {von}, erwartet {soll} (am Bogen, zur Seite des Ziels)");
        float vorlauf = (float)flugzeit.Invoke(null, new object[] { Vector2.Distance(soll, ziel) });
        float abschuss = takt - vorlauf;
        int Bild(float t)
        {
            schuetze.AttackTimer = t;
            return (int)w.Call("ShotPhase", schuetze);
        }
        // Über einen ganzen Takt ab dem Abschuss: los, zurück, bereit, viermal ziehen bis voll
        var folge = new List<int>();
        for (int i = 0; i < 400; i++)
        {
            float t = (abschuss + 0.0005f + i * takt / 400f) % takt;
            int b = Bild(t);
            if (b < 0 || b > 7) { verstoesse.Add($"{wer}, Ziel {seite}: ShotPhase bei {t:0.000} s = {b}"); break; }
            if (folge.Count == 0 || folge[^1] != b) folge.Add(b);
        }
        var sollFolge = new List<int> { 6, 7, 0, 1, 2, 3, 4, 5 };
        if (!folge.SequenceEqual(sollFolge))
            verstoesse.Add($"{wer}, Ziel {seite}: Schussbilder ab dem Abschuss {string.Join(",", folge)} statt {string.Join(",", sollFolge)}");
        if (Bild(abschuss - 0.002f) != 5 || Bild(abschuss + 0.002f) != 6)
            verstoesse.Add($"{wer}, Ziel {seite}: um den Abschuss ({abschuss:0.000} s) Bild {Bild(abschuss - 0.002f)} -> {Bild(abschuss + 0.002f)} statt 5 -> 6");
        // Beim Treffer (Takt neu bei 0) ist der Pfeil schon unterwegs: nicht mehr „voll“
        if (vorlauf > 0.2f && Bild(0.001f) == 5)
            verstoesse.Add($"{wer}, Ziel {seite}: beim Treffer noch Bild 5 (voll), der Pfeil flog vor {vorlauf:0.00} s los");
        // Der Pfeil startet, wo ArrowOrigin sagt
        pfeile.Clear();
        schuetze.AttackTimer = abschuss + 0.001f;
        w.Call("MaybeLaunchArrow", schuetze, abschuss - 0.01f);
        if (pfeile.Count != 1)
            verstoesse.Add($"{wer}, Ziel {seite}: {pfeile.Count} Pfeile beim Abschuss statt 1");
        else if (Vector2.Distance((Vector2)Feldwert(pfeile[0], "From"), soll) > 0.01f)
            verstoesse.Add($"{wer}, Ziel {seite}: der Pfeil startet bei {Feldwert(pfeile[0], "From")}, erwartet {soll} (am Bogen)");
        notiz.Add($"{seite} Vorlauf {vorlauf:0.00} s");
    }
    pfeile.Clear();
    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: 6,7,0,1,2,3,4,5 ab dem Abschuss, Pfeil am Bogen ({string.Join(", ", notiz)})");
}

// Kartengrößen (C11): Standard 90, Kontinent 128, World 181 Kacheln Seitenlänge
// (Umbau 2026-10-23: frühere Groß → Standard, frühere Maximal → Kontinent, World neu);
// die Karte übernimmt das Seitenverhältnis des Bildschirms (bei jeder Größe
// die gleiche Fläche wie die quadratische Referenz). Die Stadtzentren stehen
// seit SZ1 zufällig: beide im Bereich 3..Breite-7 und mindestens halbe Kartenbreite
// (euklidisch) voneinander entfernt. Die Minimap zeigt die ganze Karte.
static void Kartengroessen(List<string> verstoesse)
{
    const string wer = "Kartengrößen";
    int vorher = verstoesse.Count;

    // Der Bildschirm, den das Spiel zur Kartenformung nutzt — hier fest,
    // damit die Prüfung reproduzierbar bleibt. Der Spielscreen leitet die
    // Karte aus screenBounds.Width/screenBounds.Height ab (Menüleisten fliegen
    // NICHT in die Rechnung ein).
    int sw = 2406, sh = 1353;
    float aspect = (float)sw / sh;
    var erwartet = new Dictionary<MapSize, int> { [MapSize.Standard] = 90, [MapSize.Continent] = 128, [MapSize.World] = 181 };
    foreach (var (groesse, seite) in erwartet)
    {
        (int mw, int mh) = MapSizes.Dimensions(groesse, aspect);
        if (MapSizes.Side(groesse) != seite)
            verstoesse.Add($"{wer}: {groesse} hat {MapSizes.Side(groesse)} Kacheln Referenzseite statt {seite}");
        var w = new Welt(groesse, aspect);
        if (w.Map.Width != mw || w.Map.Height != mh)
            verstoesse.Add($"{wer}: {groesse} ist {w.Map.Width}x{w.Map.Height} statt {mw}x{mh} (Seitenverhältnis {aspect:0.###})");
        // Die Fläche bleibt die der quadratischen Referenz (Rohstoffdichte).
        if (Math.Abs(w.Map.Width * w.Map.Height - seite * seite) > seite * seite / 100f)
            verstoesse.Add($"{wer}: {groesse}: Fläche {w.Map.Width * w.Map.Height} Kacheln weicht >1 % von {seite * seite} ab");
        // SZ1: die Startplätze sind zufällig — beide innerhalb 3..Breite-7 /
        // 3..Höhe-7 und mindestens halbe Kartenbreite voneinander entfernt.
        var zentren = w.Map.Buildings.Where(b => b.Type == "Stadtzentrum").Select(b => (b.X, b.Y)).OrderBy(p => p).ToList();
        if (zentren.Count != 2)
        {
            verstoesse.Add($"{wer}: {groesse}: Stadtzentren bei {string.Join(", ", zentren)} statt genau zwei");
        }
        else
        {
            bool imBereich((int X, int Y) z) => z.X >= 3 && z.Y >= 3 && z.X <= mw - 7 && z.Y <= mh - 7;
            if (!imBereich(zentren[0]) || !imBereich(zentren[1]))
                verstoesse.Add($"{wer}: {groesse}: Startplätze {zentren[0]} / {zentren[1]} außerhalb des Bereichs 3..{mw - 7} × 3..{mh - 7}");
            double dist = Math.Sqrt(Math.Pow(zentren[1].X - zentren[0].X, 2) + Math.Pow(zentren[1].Y - zentren[0].Y, 2));
            if (dist < mw / 2.0)
                verstoesse.Add($"{wer}: {groesse}: Startplätze {zentren[0]} / {zentren[1]} sind {dist:0.#} Kacheln entfernt statt ≥ {mw / 2.0:0.#} (halbe Kartenbreite)");
        }
        w.Set("screenBounds", new Rectangle(0, 0, sw, sh));
        var r = (Rectangle)w.Call("MinimapRect");
        // Die Minimap trägt das Seitenverhältnis der Karte und spannt sie.
        if (Math.Abs((float)r.Width / r.Height - mw / (float)mh) > 0.02f)
            verstoesse.Add($"{wer}: {groesse}: Minimap {r.Width}x{r.Height} statt Kartenformat {mw}:{mh}");
        var ecke = (Vector2)w.Call("MinimapPoint", (float)mw, (float)mh, r);
        if (Math.Abs(ecke.X - r.Right) > 0.5f || Math.Abs(ecke.Y - r.Bottom) > 0.5f)
            verstoesse.Add($"{wer}: {groesse}: die Kartenecke liegt in der Minimap bei {ecke} statt bei ({r.Right}, {r.Bottom})");
    }
    if (Enum.GetValues<MapSize>().Select(MapSizes.Name).Distinct().Count() != 3)
        verstoesse.Add($"{wer}: die drei Größen haben keine verschiedenen Namen");
    if (verstoesse.Count == vorher)
    {
        var dims = MapSizes.Dimensions(MapSize.Standard, aspect);
        var dimk = MapSizes.Dimensions(MapSize.Continent, aspect);
        var dimw = MapSizes.Dimensions(MapSize.World, aspect);
        Console.WriteLine($"  ok  {wer}: {dims} / {dimk} / {dimw} Kacheln im Bildformat, Startplätze ≥ halbe Kartenbreite voneinander");
    }
}

// Spielstand (SV3): mitten im Spiel speichern, über JSON laden und weiterspielen. Die
// geladene Welt muss genau so weitermachen wie die, aus der sie kam: dasselbe Haus wird zur
// selben Zeit fertig, dieselben Dorfbewohner sammeln dasselbe Holz und stehen am Ende an
// derselben Stelle. Dazu prüft die Gruppe, was der Spielbildschirm selbst einträgt
// (Spielzeit, KI, Kamera) - und dass die Kamera auch in einem doppelt so großen Fenster auf
// denselben Weltpunkt zeigt. Mit AOE_SPIELSTAND_DATEI schreibt sie den Spielstand von Karte 1
// dorthin; checks/sv_laden.py startet damit das echte Spiel (--laden).
static void Speichern(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Spielstand";
    int vorher = verstoesse.Count;
    var a = new Welt();
    var arbeiter = a.Dorfbewohner().ToList();
    a.Waehle(arbeiter.Take(2).ToList());
    a.Call("PlaceBuilding", BuildingType.LumberCamp, a.Bauplatz(BuildingType.LumberCamp, arbeiter[0], 3, waldImUmkreis: 5));
    var lager = a.Map.Buildings.Last();
    a.Waehle(arbeiter.Skip(2).ToList());
    a.Call("PlaceBuilding", BuildingType.House, a.Bauplatz(BuildingType.House, arbeiter[2], 5));
    var haus = a.Map.Buildings.Last();
    a.LaufeBis(() => false, 12f);
    if (lager.IsComplete || haus.IsComplete)
    {
        verstoesse.Add($"{wer}: nach 12 s schon fertig - der Ablauf speichert zu spät");
        return;
    }

    // Was der Spielbildschirm selbst einträgt; die Kamera blickt auf die Kartenmitte
    var fenster = new Rectangle(0, 0, 1920, 1080);
    a.Set("screenBounds", fenster);
    a.Set("_gameSeconds", 1234.5);
    a.Set("animationTime", 77.25f);
    a.Set("_aiProfile", AoE.Core.Ai.AiProfile.Sparta);
    float zoom = 1.7f * (float)a.Prop("ZoomScale");
    var mitte = new Vector2(a.Map.Width * a.Map.TileSize / 2f, a.Map.Height * a.Map.TileSize / 2f);
    Vector2 Blick(Rectangle f, float z, int frei)
        => new Vector2(f.Width / (2f * z), (int)Welt.Konstante("HUD_TOP_HEIGHT") / z + frei / (2f * z));
    a.Set("cameraZoom", zoom);
    a.Set("cameraPosition", Blick(fenster, zoom, (int)a.Prop("FreeHeight")) - mitte);

    var stand = (SaveGame)a.Call("CaptureSave");
    if (stand.GameSeconds != 1234.5 || stand.AnimationTime != 77.25f)
        verstoesse.Add($"{wer}: Spielzeit {stand.GameSeconds} / Takt {stand.AnimationTime} statt 1234.5 / 77.25");
    if (stand.AiDifficulty != 2 || !stand.AiEnabled || stand.BothSidesAi)
        verstoesse.Add($"{wer}: KI {stand.AiDifficulty}, an {stand.AiEnabled}, beide {stand.BothSidesAi} statt 2 (This is Sparta), an, nur Gegner");
    if (Math.Abs((DateTime.Now - stand.SavedAt).TotalMinutes) > 1)
        verstoesse.Add($"{wer}: Speicherzeit {stand.SavedAt} ist nicht jetzt");
    if (Math.Abs(stand.RelativeZoom - 1.7f) > 0.001f)
        verstoesse.Add($"{wer}: relativer Zoom {stand.RelativeZoom} statt 1.7");
    if (Vector2.Distance(new Vector2(stand.CameraCenterX, stand.CameraCenterY), mitte) > 0.5f)
        verstoesse.Add($"{wer}: Kameramitte ({stand.CameraCenterX}, {stand.CameraCenterY}) statt der Kartenmitte {mitte}");
    if (stand.Units.Count != a.Map.Units.Count || stand.Buildings.Count != a.Map.Buildings.Count)
        verstoesse.Add($"{wer}: {stand.Units.Count} Einheiten / {stand.Buildings.Count} Gebäude statt {a.Map.Units.Count} / {a.Map.Buildings.Count}");

    string json = SaveGameStore.Serialize(stand);
    var datei = Environment.GetEnvironmentVariable("AOE_SPIELSTAND_DATEI");
    if (!string.IsNullOrEmpty(datei) && karte == 1)
        new SaveGameStore(datei).Save(stand);

    var b = new Welt(SaveGameStore.Deserialize(json));
    if ((double)b.Get("_gameSeconds") != 1234.5 || (float)b.Get("animationTime") != 77.25f)
        verstoesse.Add($"{wer}: geladen läuft die Spielzeit bei {b.Get("_gameSeconds")} / {b.Get("animationTime")}");
    if (!ReferenceEquals(b.Get("_aiProfile"), AoE.Core.Ai.AiProfile.Sparta))
        verstoesse.Add($"{wer}: geladen ist die KI nicht mehr „This is Sparta“");

    // Kamera: im selben Fenster dieselbe, im doppelt so großen derselbe Weltpunkt in der Mitte
    b.Set("screenBounds", fenster);
    b.Call("RestoreCamera", stand);
    if (Math.Abs((float)b.Get("cameraZoom") - zoom) > 0.001f
        || Vector2.Distance((Vector2)b.Get("cameraPosition"), (Vector2)a.Get("cameraPosition")) > 0.5f)
        verstoesse.Add($"{wer}: geladene Kamera {b.Get("cameraPosition")} / Zoom {b.Get("cameraZoom")} statt {a.Get("cameraPosition")} / {zoom}");
    var gross = new Rectangle(0, 0, 3840, 2160);
    b.Set("screenBounds", gross);
    b.Call("RestoreCamera", stand);
    float zoomGross = (float)b.Get("cameraZoom");
    var blickGross = Blick(gross, zoomGross, (int)b.Prop("FreeHeight")) - (Vector2)b.Get("cameraPosition");
    if (Math.Abs(zoomGross - 1.7f * (float)b.Prop("ZoomScale")) > 0.001f || Vector2.Distance(blickGross, mitte) > 0.5f)
        verstoesse.Add($"{wer}: im großen Fenster Zoom {zoomGross}, Mitte {blickGross} statt {1.7f * (float)b.Prop("ZoomScale")}, {mitte}");

    // Weiterspielen: beide Welten bis das Haus steht, dann noch 90 s - lang genug, dass das
    // Lager fertig wird und Holz ankommt; erst damit vergleicht der Ablauf auch das Sammeln
    int holzBeimSpeichern = a.P1.Resources[Resource.Wood];
    var hausB = b.Map.Buildings[a.Map.Buildings.IndexOf(haus)];
    float tA = a.LaufeBis(() => haus.IsComplete, 60f);
    float tB = b.LaufeBis(() => hausB.IsComplete, 60f);
    if (!haus.IsComplete || !hausB.IsComplete || Math.Abs(tA - tB) > 0.05f)
        verstoesse.Add($"{wer}: das Haus wird ohne Laden nach {tA:0.00} s fertig ({haus.IsComplete}), geladen nach {tB:0.00} s ({hausB.IsComplete})");
    a.LaufeBis(() => false, 90f);
    b.LaufeBis(() => false, 90f);
    if (a.P1.Resources[Resource.Wood] <= holzBeimSpeichern)
        verstoesse.Add($"{wer}: in 90 s kam kein Holz an ({a.P1.Resources[Resource.Wood]}) - der Ablauf vergleicht das Sammeln nicht");
    var lagerB = b.Map.Buildings[a.Map.Buildings.IndexOf(lager)];
    if (lager.IsComplete != lagerB.IsComplete)
        verstoesse.Add($"{wer}: das Holzfällerlager ist ohne Laden {(lager.IsComplete ? "fertig" : "nicht fertig")}, geladen nicht");
    foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
        if (a.P1.Resources[r] != b.P1.Resources[r])
            verstoesse.Add($"{wer}: nach dem Weiterspielen {r} {a.P1.Resources[r]} ohne Laden, {b.P1.Resources[r]} geladen");
    for (int i = 0; i < a.Map.Units.Count; i++)
    {
        var (ua, ub) = (a.Map.Units[i], b.Map.Units[i]);
        if (ua.OwnerId == 0 && Vector2.Distance(ua.Position, ub.Position) > 1f)
            verstoesse.Add($"{wer}: Einheit {i} steht ohne Laden bei {ua.Position}, geladen bei {ub.Position}");
    }
    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: geladen wie gespeichert - Haus nach {tB:0.0} s, Holz {b.P1.Resources[Resource.Wood]}, Kamera auch im großen Fenster");
}

// Hauptmenü (E12): die Einträge stehen mittig, wachsen mit dem Fenster und
// überlappen nicht; die Maus wählt beim Zeigen und startet beim Loslassen über
// einem aktiven Eintrag, eine ruhende Maus überstimmt die Tastatur nicht, und
// der gesperrte Eintrag „Spiel laden" lässt sich weder zeigen noch klicken noch
// mit den Pfeiltasten erreichen. Seit 2026-12-13 steht unter „Anzeige“ die Sprache
// (Nutzer: „Im Hauptfenster sollte die Sprache auswählbar angezeigt werden. Deutsch
// (default) und Englisch“): ein Klick schaltet um, das Menü spricht sofort die neue
// Sprache, und die Wahl steht in den Einstellungen. Ohne Grafik: EntryRect und EvaluateMouse
// rechnen nur, MoveSelection spielt höchstens einen Ton, den es hier nicht gibt.
// Entstanden am 2026-10-03: das Menü wertete die Maus gar nicht aus.
static void Hauptmenue(List<string> verstoesse)
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    var typ = typeof(MainMenuScreen);
    MethodInfo Methode(string name) => typ.GetMethod(name, F)
        ?? throw new InvalidOperationException($"Methode MainMenuScreen.{name} nicht gefunden - umbenannt?");
    var auswahl = typ.GetField("selectedIndex", F)
        ?? throw new InvalidOperationException("Feld MainMenuScreen.selectedIndex nicht gefunden");
    var menue = new MainMenuScreen();
    const string wer = "Hauptmenü";
    int vorher = verstoesse.Count;

    MouseState Maus(Point p, bool gedrueckt) => new MouseState(p.X, p.Y, 0,
        gedrueckt ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released,
        ButtonState.Released, ButtonState.Released, ButtonState.Released);

    foreach (var (bw, bh) in new[] { (1280, 768), (2406, 1353), (4812, 2707) })
    {
        string fenster = $"{wer} {bw}x{bh}";
        Rectangle Platte(int i) => (Rectangle)Methode("EntryRect").Invoke(null, new object[] { i, bw, bh });
        (int, bool) Maus2(MouseState jetzt, MouseState zuvor)
            => ((int, bool))Methode("EvaluateMouse").Invoke(menue, new object[] { jetzt, zuvor, bw, bh });

        var platten = Enumerable.Range(0, 8).Select(Platte).ToList();
        for (int i = 0; i < platten.Count; i++)
        {
            var r = platten[i];
            if (Math.Abs(r.Center.X - bw / 2) > 1)
                verstoesse.Add($"{fenster}: Eintrag {i} nicht mittig ({r})");
            if (r.Top < 0 || r.Bottom > bh)
                verstoesse.Add($"{fenster}: Eintrag {i} ragt aus dem Fenster ({r})");
            if (r.Height < bh * 0.05f)
                verstoesse.Add($"{fenster}: Eintrag {i} nur {r.Height} px hoch - bei {bh} px Fensterhöhe zu klein");
            if (i > 0 && r.Top < platten[i - 1].Bottom)
                verstoesse.Add($"{fenster}: Eintrag {i} überlappt Eintrag {i - 1}");
        }

        var abseits = new Point(2, 2);
        // Einträge: 0 Neues Spiel, 1 Karte, 2 Land, 3 Anzeige, 4 Sprache, 5 Spiel laden (gesperrt),
        // 6 Einstellungen, 7 Beenden
        auswahl.SetValue(menue, 0);
        if (Maus2(Maus(platten[6].Center, false), Maus(abseits, false)) != (6, false))
            verstoesse.Add($"{fenster}: Zeigen auf „Einstellungen“ wählt sie nicht aus");
        if (Maus2(Maus(platten[6].Center, false), Maus(platten[6].Center, false)) != (0, false))
            verstoesse.Add($"{fenster}: ruhende Maus überstimmt die Tastaturauswahl");
        if (Maus2(Maus(platten[7].Center, false), Maus(platten[7].Center, true)) != (7, true))
            verstoesse.Add($"{fenster}: Klick auf „Beenden“ startet ihn nicht");
        if (Maus2(Maus(platten[0].Center, false), Maus(platten[0].Center, true)) != (0, true))
            verstoesse.Add($"{fenster}: Klick auf „Neues Spiel“ startet es nicht");
        if (Maus2(Maus(platten[1].Center, false), Maus(platten[1].Center, true)) != (1, true))
            verstoesse.Add($"{fenster}: Klick auf „Karte“ wechselt die Größe nicht");
        if (Maus2(Maus(platten[2].Center, false), Maus(platten[2].Center, true)) != (2, true))
            verstoesse.Add($"{fenster}: Klick auf „Land“ wechselt die Landart nicht");
        if (Maus2(Maus(platten[3].Center, false), Maus(platten[3].Center, true)) != (3, true))
            verstoesse.Add($"{fenster}: Klick auf „Anzeige“ schaltet nicht um");
        if (Maus2(Maus(platten[4].Center, false), Maus(platten[4].Center, true)) != (4, true))
            verstoesse.Add($"{fenster}: Klick auf „Sprache“ schaltet nicht um");
        if (Maus2(Maus(platten[5].Center, false), Maus(platten[5].Center, true)) != (0, false))
            verstoesse.Add($"{fenster}: der gesperrte Eintrag „Spiel laden“ reagiert auf die Maus");
        if (Maus2(Maus(abseits, false), Maus(abseits, true)) != (0, false))
            verstoesse.Add($"{fenster}: Klick neben das Menü startet etwas");
    }

    auswahl.SetValue(menue, 1);
    Methode("MoveSelection").Invoke(menue, new object[] { 1 });
    if ((int)auswahl.GetValue(menue) != 2)
        verstoesse.Add($"{wer}: Pfeil nach unten von „Karte“ landet auf {auswahl.GetValue(menue)}, erwartet 2 („Land“)");
    Methode("MoveSelection").Invoke(menue, new object[] { 1 });
    if ((int)auswahl.GetValue(menue) != 3)
        verstoesse.Add($"{wer}: Pfeil nach unten von „Land“ landet auf {auswahl.GetValue(menue)}, erwartet 3 („Anzeige“)");
    Methode("MoveSelection").Invoke(menue, new object[] { 1 });
    if ((int)auswahl.GetValue(menue) != 4)
        verstoesse.Add($"{wer}: Pfeil nach unten von „Anzeige“ landet auf {auswahl.GetValue(menue)}, erwartet 4 („Sprache“)");
    Methode("MoveSelection").Invoke(menue, new object[] { 1 });
    if ((int)auswahl.GetValue(menue) != 6)
        verstoesse.Add($"{wer}: Pfeil nach unten von „Sprache“ landet auf {auswahl.GetValue(menue)}, erwartet 6 (über das gesperrte „Spiel laden“ hinweg)");
    Methode("MoveSelection").Invoke(menue, new object[] { -1 });
    if ((int)auswahl.GetValue(menue) != 4)
        verstoesse.Add($"{wer}: Pfeil nach oben von „Einstellungen“ landet auf {auswahl.GetValue(menue)}, erwartet 4 („Sprache“)");

    // Der Karteneintrag nennt die Größe und wechselt Standard, Kontinent, World im Kreis
    var groesse = typ.GetField("mapSize", F)
        ?? throw new InvalidOperationException("Feld MainMenuScreen.mapSize nicht gefunden");
    var folge = new List<MapSize>();
    var jetzt = MapSize.Standard;
    for (int i = 0; i < 4; i++)
    {
        groesse.SetValue(menue, jetzt);
        var text = (string)Methode("EntryText").Invoke(menue, new object[] { 1 });
        if (text != $"Karte: {MapSizes.Name(jetzt)}")
            verstoesse.Add($"{wer}: der Karteneintrag heißt „{text}“ statt „Karte: {MapSizes.Name(jetzt)}“");
        folge.Add(jetzt);
        jetzt = (MapSize)Methode("NextMapSize").Invoke(null, new object[] { jetzt })!;
    }
    if (!folge.SequenceEqual(new[] { MapSize.Standard, MapSize.Continent, MapSize.World, MapSize.Standard }))
        verstoesse.Add($"{wer}: die Kartengröße wechselt {string.Join(" -> ", folge)} statt Standard -> Kontinent -> World -> Standard");
    if ((string)Methode("EntryText").Invoke(menue, new object[] { 0 }) != "Neues Spiel")
        verstoesse.Add($"{wer}: der erste Eintrag heißt nicht mehr „Neues Spiel“");

    // Die KI-Stufe steht seit 2026-12-13 nicht mehr im Hauptmenü, sondern in „Einstellungen“
    if (typ.GetField("aiLevel", F) != null || Enumerable.Range(0, 8).Any(i => ((string)Methode("EntryText").Invoke(menue, new object[] { i })).StartsWith("KI")))
        verstoesse.Add($"{wer}: die KI-Stufe steht noch im Hauptmenü");

    // Der Anzeigeeintrag nennt die Darstellung, wie das Spiel gerade läuft
    var anzeige = typ.GetField("fullScreen", F)
        ?? throw new InvalidOperationException("Feld MainMenuScreen.fullScreen nicht gefunden");
    foreach (var (vollbild, text) in new[] { (false, "Anzeige: Fenster"), (true, "Anzeige: Vollbild") })
    {
        anzeige.SetValue(menue, vollbild);
        string ist = (string)Methode("EntryText").Invoke(menue, new object[] { 3 });
        if (ist != text)
            verstoesse.Add($"{wer}: der Anzeigeeintrag heißt „{ist}“ statt „{text}“");
    }
    anzeige.SetValue(menue, false);

    // Der Landeintrag unter der Karte nennt die Landart und wechselt Europa, Ägypten, Wiking im Kreis
    var landart = typ.GetField("land", F)
        ?? throw new InvalidOperationException("Feld MainMenuScreen.land nicht gefunden");
    var laender = new List<string>();
    var l = MapStyle.Europa;
    for (int i = 0; i < 4; i++)
    {
        landart.SetValue(menue, l);
        laender.Add((string)Methode("EntryText").Invoke(menue, new object[] { 2 }));
        l = (MapStyle)Methode("NextLand").Invoke(null, new object[] { l })!;
    }
    if (!laender.SequenceEqual(new[] { "Land: Europa", "Land: Ägypten", "Land: Wiking", "Land: Europa" }))
        verstoesse.Add($"{wer}: der Landeintrag zeigt {string.Join(" -> ", laender)} statt Land: Europa -> Land: Ägypten -> Land: Wiking -> Land: Europa");
    landart.SetValue(menue, MapStyle.Europa);

    // Spiel laden (SV3, Plätze seit SV5): ohne Spielstand gesperrt - die Auswahl verlässt den
    // Eintrag -, mit Spielstand frei, mit der Maus startbar und mit den Pfeiltasten erreichbar.
    // Der Platz-Ordner kommt über AOE_SPEICHER_ORDNER aus %TEMP% - der echte Ordner neben den
    // Einstellungen bleibt unangetastet.
    string ordner = Path.Combine(Path.GetTempPath(), $"aoe-menue-{Guid.NewGuid():N}");
    Directory.CreateDirectory(ordner);
    Environment.SetEnvironmentVariable("AOE_SPEICHER_ORDNER", ordner);
    string pfad = Path.Combine(ordner, SaveGameStore.FILE_NAME);
    Rectangle Laden() => (Rectangle)Methode("EntryRect").Invoke(null, new object[] { 5, 1920, 1080 });
    (int, bool) Klick(Rectangle r) => ((int, bool))Methode("EvaluateMouse").Invoke(menue,
        new object[] { Maus(r.Center, false), Maus(r.Center, true), 1920, 1080 });
    try
    {
        auswahl.SetValue(menue, 5);
        Methode("RefreshLoadEntry").Invoke(menue, null);
        if ((int)auswahl.GetValue(menue) != 0)
            verstoesse.Add($"{wer}: ohne Spielstand bleibt die Auswahl auf dem gesperrten „Spiel laden“");
        if (Klick(Laden()) != (0, false))
            verstoesse.Add($"{wer}: ohne Spielstand lässt sich „Spiel laden“ anklicken");

        // Ein echter (kleiner) Spielstand, damit die Kopf-Lesung der Platzliste etwas vorfindet.
        new SaveGameStore(pfad).Save(new SaveGame
        {
            Version = SaveGame.CURRENT_VERSION,
            SavedAt = DateTime.Now,
            Players = { new PlayerSave { Id = 0, Name = "Spieler", Civilization = "Briten" } },
        });
        Methode("RefreshLoadEntry").Invoke(menue, null);
        if (Klick(Laden()) != (5, true))
            verstoesse.Add($"{wer}: mit Spielstand startet ein Klick „Spiel laden“ nicht");
        auswahl.SetValue(menue, 4);
        Methode("MoveSelection").Invoke(menue, new object[] { 1 });
        if ((int)auswahl.GetValue(menue) != 5)
            verstoesse.Add($"{wer}: mit Spielstand führt Pfeil nach unten von „Sprache“ auf {auswahl.GetValue(menue)} statt auf „Spiel laden“");

        File.Delete(pfad);
        Methode("RefreshLoadEntry").Invoke(menue, null);
        if ((int)auswahl.GetValue(menue) != 0 || Klick(Laden()) != (0, false))
            verstoesse.Add($"{wer}: nach dem Löschen des Spielstands ist „Spiel laden“ nicht wieder gesperrt");
    }
    finally
    {
        Environment.SetEnvironmentVariable("AOE_SPEICHER_ORDNER", null);
        if (Directory.Exists(ordner))
            Directory.Delete(ordner, recursive: true);
    }

    // Sprache: Deutsch ist der Anfang; ein Klick auf „Sprache“ schaltet auf Englisch, das Menü
    // spricht sofort Englisch, und die Wahl steht in den gespeicherten Einstellungen; ein
    // zweiter Klick schaltet zurück. Die Einstellungen liegen hier im Speicher, nicht auf der Platte.
    Sprachwahl(verstoesse, menue, Methode, auswahl);

    // Einstellungen (Nutzer 2026-12-13): Lautstärke - seit 2026-12-16 „FX Lautstärke“ -, daneben „Musik im Spiel“, die KI-Stufe;
    // Kampf-Abstand, Verbands-Abstand, Kamera-Tempo und die Anzeige stehen nicht mehr dort
    var seitenTyp = typ.Assembly.GetType("AgeOfEvolutions.Screens.SettingsScreen")
        ?? throw new InvalidOperationException("Klasse SettingsScreen nicht gefunden - umbenannt?");
    var seite = Activator.CreateInstance(seitenTyp, nonPublic: true)!;
    var optionen = ((System.Collections.IEnumerable)(seitenTyp.GetField("gameOptions", F)
        ?? throw new InvalidOperationException("Feld SettingsScreen.gameOptions nicht gefunden")).GetValue(seite)!).Cast<object>().ToList();
    string Feld(object o, string name) => o.GetType().GetField(name)!.GetValue(o)!.ToString()!;
    var namen = optionen.Select(o => Feld(o, "Label")).ToList();
    var erwartet = new[] { "FX Lautstärke", "Musik im Spiel", "KI", "Startkapital", "Bevölkerungsgrenze",
                           "Einheiten-Tempo", "Sammeln", "Produktion", "Jahreszeiten" };
    if (!namen.SequenceEqual(erwartet))
        verstoesse.Add($"Einstellungen: Optionen {string.Join(", ", namen)} statt {string.Join(", ", erwartet)}");
    var ki = optionen.FirstOrDefault(o => Feld(o, "Label") == "KI");
    if (ki != null)
    {
        var format = (Func<int, string>)ki.GetType().GetField("Format")!.GetValue(ki)!;
        var stufen = ((int[])ki.GetType().GetField("Steps")!.GetValue(ki)!).Select(format).ToList();
        if (!stufen.SequenceEqual(new[] { "Defense", "Normal", "This is Sparta" }))
            verstoesse.Add($"Einstellungen: die KI-Stufen heißen {string.Join(", ", stufen)}");
    }
    if (new AgeOfEvolutionsSettings().MusicVolume != 50)
        verstoesse.Add($"Einstellungen: „Musik im Spiel“ steht nicht auf 50 %, sondern {new AgeOfEvolutionsSettings().MusicVolume}");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: mittig, wächst mit dem Fenster, Zeigen wählt, Klick startet, „Spiel laden“ nur mit Spielstand, Karte wechselt die Größe, Land die Landart, Anzeige zeigt Vollbild/Fenster, Sprache schaltet Deutsch/Englisch und merkt es; Einstellungen mit Musik im Spiel (50 %) und KI");
}

// Die Sprachwahl im Hauptmenü (Teil der Gruppe menue). Am Ende steht die Sprache wieder auf
// Deutsch, auch wenn etwas wirft - die übrigen Prüfungen vergleichen deutsche Texte.
static void Sprachwahl(List<string> verstoesse, MainMenuScreen menue, Func<string, MethodInfo> Methode, FieldInfo auswahl)
{
    const string wer = "Sprache";
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    string Text(int i) => (string)Methode("EntryText").Invoke(menue, new object[] { i });
    var speicher = new SpeicherEinstellungen();
    var verwalterTyp = typeof(MainMenuScreen).Assembly.GetType("AgeOfEvolutions.Core.Settings.SettingsManager`1")!
        .MakeGenericType(typeof(AgeOfEvolutionsSettings));
    var verwalter = Activator.CreateInstance(verwalterTyp, speicher)!;
    var feld = typeof(MainMenuScreen).GetField("settingsManager", F)
        ?? throw new InvalidOperationException("Feld MainMenuScreen.settingsManager nicht gefunden");
    var alt = feld.GetValue(menue);
    try
    {
        feld.SetValue(menue, verwalter);
        if (new AgeOfEvolutionsSettings().UiLanguage != 0 || AgeOfEvolutions.Core.Localization.Lang.IsEnglish)
            verstoesse.Add($"{wer}: Deutsch ist nicht der Anfang");
        if (Text(4) != "Sprache: Deutsch" || Text(0) != "Neues Spiel")
            verstoesse.Add($"{wer}: auf Deutsch heißen die Einträge „{Text(4)}“, „{Text(0)}“");

        auswahl.SetValue(menue, 4);
        Methode("HandleMenuSelect").Invoke(menue, null);
        var englisch = new[] { Text(0), Text(1), Text(2), Text(3), Text(4), Text(6), Text(7) };
        var erwartet = new[] { "New Game", "Map: Standard", "Land: Europe", "Display: Window", "Language: English", "Settings", "Quit" };
        if (!AgeOfEvolutions.Core.Localization.Lang.IsEnglish || !englisch.SequenceEqual(erwartet))
            verstoesse.Add($"{wer}: nach dem Klick heißen die Einträge {string.Join(" | ", englisch)} statt {string.Join(" | ", erwartet)}");
        if (speicher.Gespeichert?.UiLanguage != 1)
            verstoesse.Add($"{wer}: Englisch steht nicht in den gespeicherten Einstellungen ({speicher.Gespeichert?.UiLanguage})");
        // Die gespeicherte Datei trägt die Sprache - so liest das Spiel sie beim nächsten Start
        var json = System.Text.Json.JsonSerializer.Serialize(speicher.Gespeichert);
        if (System.Text.Json.JsonSerializer.Deserialize<AgeOfEvolutionsSettings>(json)?.UiLanguage != 1)
            verstoesse.Add($"{wer}: die Sprache übersteht das Speichern als JSON nicht");
        // Im Spiel: die Leiste spricht dieselbe Sprache
        if (AgeOfEvolutions.Core.Localization.Lang.F("Bev. {0}/{1}", 4, 25) != "Pop. 4/25")
            verstoesse.Add($"{wer}: die Bevölkerung heißt auf Englisch „{AgeOfEvolutions.Core.Localization.Lang.F("Bev. {0}/{1}", 4, 25)}“");
        var fehlend = AgeOfEvolutions.Core.Localization.Lang.Missing;
        if (fehlend.Count > 0)
            verstoesse.Add($"{wer}: ohne Übersetzung angezeigt: {string.Join(", ", fehlend)}");

        Methode("HandleMenuSelect").Invoke(menue, null);
        if (AgeOfEvolutions.Core.Localization.Lang.IsEnglish || Text(4) != "Sprache: Deutsch" || Text(0) != "Neues Spiel"
            || speicher.Gespeichert?.UiLanguage != 0)
            verstoesse.Add($"{wer}: der zweite Klick schaltet nicht auf Deutsch zurück ({Text(4)}, gespeichert {speicher.Gespeichert?.UiLanguage})");
    }
    finally
    {
        AgeOfEvolutions.Core.Localization.Lang.Current = AgeOfEvolutions.Core.Localization.UiLanguage.Deutsch;
        feld.SetValue(menue, alt);
    }
}

// Update-Hilfen (Gruppe updatehilfen, Teil von updatedienst): die Bausteine des
// Ersetzens an Ort und Stelle ohne Netz und ohne Menü - welche Zip die laufende
// Variante lädt, ExtractZip (Top-Ordner bleibt, nichts entkommt dem Ziel),
// StagedRoot, BackupName, ReplaceInstallation samt Rücksicherung und
// CleanupAfterUpdate.
static void UpdateHilfen(List<string> verstoesse)
{
    const string wer = "Updatehilfen";
    int vorher = verstoesse.Count;
    bool windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
    string exeName = UpdateService.AppHostName;
    bool altDx = UpdateService.WindowsDX;
    string temp = Path.Combine(Path.GetTempPath(), $"aoe-updatehilfen-{Guid.NewGuid():N}");
    try
    {
        // ---- Variante: Windows lädt die Zip der laufenden Variante (DX bleibt DX)
        if (windows && RuntimeInformation.ProcessArchitecture == Architecture.X64)
        {
            UpdateService.WindowsDX = true;
            if (UpdateService.PlatformZip(new Version(9, 9, 9)) != "AoE_Evolutions_v9.9.9_win-x64-windowsdx.zip")
                verstoesse.Add($"{wer}: WindowsDX lädt {UpdateService.PlatformZip(new Version(9, 9, 9))}, erwartet die windowsdx-Zip");
            UpdateService.WindowsDX = false;
            if (UpdateService.PlatformZip(new Version(9, 9, 9)) != "AoE_Evolutions_v9.9.9_win-x64-desktopgl.zip")
                verstoesse.Add($"{wer}: DesktopGL lädt {UpdateService.PlatformZip(new Version(9, 9, 9))}, erwartet die desktopgl-Zip");
            UpdateService.WindowsDX = true;
        }

        // ---- ExtractZip: Ordner der Zip bleiben erhalten, „../“-Einträge entkommen dem Ziel nicht
        Directory.CreateDirectory(temp);
        string zipPfad = Path.Combine(temp, "probe.zip");
        using (var za = ZipFile.Open(zipPfad, ZipArchiveMode.Create))
        {
            void Eintrag(string pfad, string inhalt)
            {
                var e = za.CreateEntry(pfad);
                e.LastWriteTime = new DateTimeOffset(2001, 2, 3, 4, 5, 6, TimeSpan.Zero);
                using var s = e.Open();
                var b = System.Text.Encoding.UTF8.GetBytes(inhalt);
                s.Write(b, 0, b.Length);
            }
            Eintrag("rid/" + exeName, "EXE");
            Eintrag("rid/Content/a.xnb", "A");
            Eintrag("../entkommen.txt", "BÖSE");
        }
        string ziel = Path.Combine(temp, "ziel");
        UpdateService.ExtractZip(zipPfad, ziel);
        if (!File.Exists(Path.Combine(ziel, "rid", exeName)) || File.ReadAllText(Path.Combine(ziel, "rid", "Content", "a.xnb")) != "A")
            verstoesse.Add($"{wer}: ExtractZip legt die Dateien nicht unter rid/ und rid/Content/ ab");
        if (File.Exists(Path.Combine(temp, "entkommen.txt")))
            verstoesse.Add($"{wer}: ExtractZip schreibt einen „../“-Eintrag aus dem Ziel heraus");
        // ExtractToFile übernimmt Zeitstempel und (unter macOS/Linux) die Unix-Rechte aus der
        // Zip; eine Stream-Kopie verlöre das Ausführungsrecht des Apphosts - unter Windows
        // sieht man den Unterschied am Zeitstempel
        if (File.Exists(Path.Combine(ziel, "rid", exeName)) && File.GetLastWriteTime(Path.Combine(ziel, "rid", exeName)).Year != 2001)
            verstoesse.Add($"{wer}: ExtractZip übernimmt Zeitstempel/Rechte aus der Zip nicht (Stream-Kopie statt entry.ExtractToFile)");
        if (!OperatingSystem.IsWindows() && File.Exists(Path.Combine(ziel, "rid", exeName)))
        {
            // Unix: der Apphost muss ausführbar bleiben (hier: Rechte aus der Zip, 0755)
            using (var za2 = ZipFile.Open(zipPfad, ZipArchiveMode.Update))
                za2.GetEntry("rid/" + exeName).ExternalAttributes = (0b111_101_101 | 0x8000) << 16;
            UpdateService.ExtractZip(zipPfad, ziel);
            if ((File.GetUnixFileMode(Path.Combine(ziel, "rid", exeName)) & UnixFileMode.UserExecute) == 0)
                verstoesse.Add($"{wer}: nach ExtractZip ist der Apphost nicht ausführbar");
        }
        UpdateService.ExtractZip(zipPfad, ziel);   // zweites Mal: vorhandene Dateien werden überschrieben, kein Fehler

        // ---- Hilfen: StagedRoot und BackupName
        string ent = Path.Combine(temp, "entpackt");
        Directory.CreateDirectory(Path.Combine(ent, "win-x64-windowsdx"));
        File.WriteAllText(Path.Combine(ent, "win-x64-windowsdx", exeName), "x");
        if (UpdateService.StagedRoot(ent) != Path.Combine(ent, "win-x64-windowsdx"))
            verstoesse.Add($"{wer}: StagedRoot findet den Top-Ordner der Zip nicht ({UpdateService.StagedRoot(ent)})");
        File.WriteAllText(Path.Combine(ent, "flach.txt"), "x");
        if (UpdateService.StagedRoot(ent) != ent)
            verstoesse.Add($"{wer}: StagedRoot steigt trotz Dateien auf oberster Ebene in den Unterordner");
        string probe = Path.Combine(temp, "probe.dll");
        File.WriteAllText(probe, "x");
        if (UpdateService.BackupName(probe) != probe + UpdateService.OldSuffix)
            verstoesse.Add($"{wer}: BackupName liefert {UpdateService.BackupName(probe)}, erwartet {probe + UpdateService.OldSuffix}");
        File.WriteAllText(probe + UpdateService.OldSuffix, "rest");
        if (UpdateService.BackupName(probe) != probe + UpdateService.OldSuffix || File.Exists(probe + UpdateService.OldSuffix))
            verstoesse.Add($"{wer}: BackupName räumt eine alte, freie Sicherung nicht weg");
        File.WriteAllText(probe + UpdateService.OldSuffix, "gesperrt");
        using (new FileStream(probe + UpdateService.OldSuffix, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            if (windows && UpdateService.BackupName(probe) != probe + UpdateService.OldSuffix + "1")
                verstoesse.Add($"{wer}: BackupName weicht bei gesperrter Sicherung nicht auf …{UpdateService.OldSuffix}1 aus");
        }

        // ---- Rücksicherung: scheitert das Ersetzen mittendrin, bleibt die alte Installation
        string rInst = Path.Combine(temp, "r-install");
        string rNeu = Path.Combine(temp, "r-neu");
        Directory.CreateDirectory(rInst);
        Directory.CreateDirectory(Path.Combine(rNeu, "Content"));
        foreach (var n in new[] { "a.dll", "m.dll", "z.dll" })
        {
            File.WriteAllText(Path.Combine(rInst, n), "ALT-" + n);
            File.WriteAllText(Path.Combine(rNeu, n), "NEU-" + n);
        }
        File.WriteAllText(Path.Combine(rNeu, "Content", "c.xnb"), "NEU-c");
        if (windows)
        {
            bool geworfen = false;
            // m.dll ohne Lösch-Freigabe offen: Umbenennen scheitert (anders als bei einer laufenden Exe)
            using (new FileStream(Path.Combine(rInst, "m.dll"), FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                try { UpdateService.ReplaceInstallation(rNeu, rInst); }
                catch { geworfen = true; }
            }
            if (!geworfen)
                verstoesse.Add($"{wer}: ReplaceInstallation meldet keinen Fehler, obwohl m.dll nicht ersetzt werden konnte");
            foreach (var n in new[] { "a.dll", "m.dll", "z.dll" })
            {
                string p = Path.Combine(rInst, n);
                if (!File.Exists(p) || File.ReadAllText(p) != "ALT-" + n)
                    verstoesse.Add($"{wer}: nach dem gescheiterten Ersetzen ist {n} nicht wieder die alte Datei");
                if (!File.Exists(Path.Combine(rNeu, n)))
                    verstoesse.Add($"{wer}: nach dem gescheiterten Ersetzen fehlt die neue {n} im Quellordner");
            }
            if (Directory.GetFiles(rInst, "*" + UpdateService.OldSuffix + "*", SearchOption.AllDirectories).Length > 0)
                verstoesse.Add($"{wer}: nach dem gescheiterten Ersetzen liegen noch Sicherungen in der Installation");
        }
        // ... und ohne Sperre gelingt dasselbe Ersetzen: neue Dateien drin, Quellordner leer, Sicherungen da
        UpdateService.ReplaceInstallation(rNeu, rInst);
        foreach (var n in new[] { "a.dll", "m.dll", "z.dll" })
        {
            string p = Path.Combine(rInst, n);
            if (!File.Exists(p) || File.ReadAllText(p) != "NEU-" + n || !File.Exists(p + UpdateService.OldSuffix))
                verstoesse.Add($"{wer}: ReplaceInstallation setzt {n} nicht ein oder legt keine Sicherung an");
        }
        if (!File.Exists(Path.Combine(rInst, "Content", "c.xnb")) || Directory.GetFiles(rNeu, "*", SearchOption.AllDirectories).Length > 0)
            verstoesse.Add($"{wer}: ReplaceInstallation übernimmt Unterordner nicht oder lässt Dateien im Quellordner");


        // ---- CleanupAfterUpdate: Sicherungen in allen Unterordnern und update/ weg, sonst nichts
        string cInst = Path.Combine(temp, "c-install");
        Directory.CreateDirectory(Path.Combine(cInst, "Content", "tief"));
        Directory.CreateDirectory(Path.Combine(cInst, "update", "neu"));
        File.WriteAllText(Path.Combine(cInst, "update", "neu", "rest.dll"), "x");
        File.WriteAllText(Path.Combine(cInst, "spiel.dll"), "bleibt");
        File.WriteAllText(Path.Combine(cInst, "spiel.dll" + UpdateService.OldSuffix), "weg");
        File.WriteAllText(Path.Combine(cInst, "Content", "tief", "b.xnb" + UpdateService.OldSuffix + "2"), "weg");
        int cRest = UpdateService.CleanupAfterUpdate(cInst, 3, 10);
        if (cRest != 0 || Directory.GetFiles(cInst, "*" + UpdateService.OldSuffix + "*", SearchOption.AllDirectories).Length > 0)
            verstoesse.Add($"{wer}: CleanupAfterUpdate lässt Sicherungen liegen (gemeldet {cRest})");
        if (Directory.Exists(Path.Combine(cInst, "update")))
            verstoesse.Add($"{wer}: CleanupAfterUpdate lässt den Arbeitsordner update/ liegen");
        if (!File.Exists(Path.Combine(cInst, "spiel.dll")) || !Directory.Exists(Path.Combine(cInst, "Content", "tief")))
            verstoesse.Add($"{wer}: CleanupAfterUpdate löscht Dateien oder Ordner der Installation");
        if (windows)
        {
            File.WriteAllText(Path.Combine(cInst, "x.dll" + UpdateService.OldSuffix), "gesperrt");
            using (new FileStream(Path.Combine(cInst, "x.dll" + UpdateService.OldSuffix), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                if (UpdateService.CleanupAfterUpdate(cInst, 2, 10) != 1)
                    verstoesse.Add($"{wer}: CleanupAfterUpdate zählt eine gesperrte Sicherung nicht als Rest");
            }
        }
        if (UpdateService.CleanupAfterUpdate(Path.Combine(temp, "gibt-es-nicht"), 2, 10) != 0)
            verstoesse.Add($"{wer}: CleanupAfterUpdate meldet für einen fehlenden Ordner Reste");
    }
    finally
    {
        UpdateService.WindowsDX = altDx;
        try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Zip der laufenden Variante, ExtractZip, StagedRoot, BackupName, ReplaceInstallation mit Rücksicherung, CleanupAfterUpdate");
}

// Update (Nutzer 2026-10-18: „update system im spiel eingebaut und auch im menü
// sichtbar … wird ein Update auf x.y.z version angeboten“; „es soll wirklich
// automatisch runterladen und installieren ... vorher prüfen auf was für einem
// Computer die software läuft“; 2026-10-20: „erstens ist es nicht wie die
// anderen menüs und zweitens scheint das update nicht richtig zu funktionieren“
// - die Zeile ragte über die Tafel, und das Update entpackte DesktopGL in einen
// Unterordner der laufenden WindowsDX-Installation, die danach alt blieb).
// Gruppe updatedienst (mitMenue false) prüft nur den UpdateService: der Start
// lädt die Zip der laufenden Variante, prüft die SHA256, ersetzt die
// Installation AN ORT UND STELLE (alte Dateien werden zu *.update-alt
// umbenannt - auch die einer laufenden Exe, unter Windows ein echter Prozess),
// startet die neue Exe aus demselben Ordner; ein Fehler mitten im Ersetzen
// stellt die alte Installation wieder her; der nächste Start räumt die
// Sicherungen weg. Gruppe update (mitMenue true) prüft dazu das Hauptmenü:
// „Update“ ist ein gewöhnlicher Menüeintrag (gleiche Platte, nur mit Angebot
// sichtbar, Maus und Tasten wie bei den anderen), darunter eine Versionszeile;
// während des Updates sind „Neues Spiel“ und „Spiel laden“ gesperrt, danach
// beendet sich die alte Version genau einmal. Netz, Download, Text-Hol, Start
// und Ende sind Fake-Hooks (UpdateService.FetchJson/FetchText/DownloadFile/
// StartApp/ExitApp), InstallDir zeigt auf einen Temp-Ordner; alles wird am
// Ende wiederhergestellt.
static void UpdateMenue(List<string> verstoesse, bool mitMenue)
{
    string wer = mitMenue ? "Update" : "Updatedienst";
    int vorher = verstoesse.Count;
    var typ = typeof(MainMenuScreen);
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    MethodInfo Methode(string name) => typ.GetMethod(name, F)
        ?? throw new InvalidOperationException($"Methode MainMenuScreen.{name} nicht gefunden - umbenannt?");
    var feld = typ.GetField("updater", F)
        ?? throw new InvalidOperationException("Feld MainMenuScreen.updater nicht gefunden - umbenannt?");
    var auswahl = typ.GetField("selectedIndex", F)
        ?? throw new InvalidOperationException("Feld MainMenuScreen.selectedIndex nicht gefunden");
    UpdateService Neu(out MainMenuScreen paar)
    {
        var m = new MainMenuScreen();
        paar = m;
        return (UpdateService)feld.GetValue(m);
    }
    MouseState Maus(Point p, bool gedrueckt) => new MouseState(p.X, p.Y, 0,
        gedrueckt ? ButtonState.Pressed : ButtonState.Released, ButtonState.Released,
        ButtonState.Released, ButtonState.Released, ButtonState.Released);
    Rectangle Platte(int i, int bw, int bh) => (Rectangle)Methode("EntryRect").Invoke(null, new object[] { i, bw, bh });
    Rectangle Zeile(int letzter, int bw, int bh) => (Rectangle)Methode("VersionRect").Invoke(null, new object[] { letzter, bw, bh });
    (int, bool) Klick(MainMenuScreen m, Point p) => ((int, bool))Methode("EvaluateMouse").Invoke(m,
        new object[] { Maus(p, false), Maus(p, true), 1920, 1080 });
    void Abgleich(MainMenuScreen m) => Methode("RefreshUpdateEntry").Invoke(m, null);
    bool Waehlbar(MainMenuScreen m, int i) => (bool)Methode("EntryEnabled").Invoke(m, new object[] { i });
    string Text(MainMenuScreen m, int i) => (string)Methode("EntryText").Invoke(m, new object[] { i });
    bool Sichtbar(MainMenuScreen m, int i) => (bool)Methode("EntryVisible").Invoke(m, new object[] { i });
    void Pfeil(MainMenuScreen m, int von) { auswahl.SetValue(m, von); Methode("MoveSelection").Invoke(m, new object[] { 1 }); }
    const int UPDATE = 7, BEENDEN = 6, EINSTELLUNGEN = 5;

    var up = Neu(out _);
    string aktuell = up.CurrentVersionText;
    bool windows = RuntimeInformation.IsOSPlatform(OSPlatform.Windows);
    string exeName = UpdateService.AppHostName;

    var altFetch = UpdateService.FetchJson;
    var altOpen = UpdateService.OpenUrl;
    var altDl = UpdateService.DownloadFile;
    var altText = UpdateService.FetchText;
    var altApp = UpdateService.StartApp;
    var altExit = UpdateService.ExitApp;
    var altInstall = UpdateService.InstallDir;
    bool altDx = UpdateService.WindowsDX;

    string temp = Path.Combine(Path.GetTempPath(), $"aoe-update-{Guid.NewGuid():N}");
    string install = Path.Combine(temp, "install");
    System.Diagnostics.Process laeuft = null;

    try
    {
        // ---- Geometrie: „Update“ ist eine Platte wie die anderen, die Versionszeile liegt darunter
        if (mitMenue)
        {
            foreach (var (bw, bh) in new[] { (1280, 768), (2406, 1353), (4812, 2707) })
            {
                var beenden = Platte(BEENDEN, bw, bh);
                var platte = Platte(UPDATE, bw, bh);
                if (platte.Width != beenden.Width || platte.Height != beenden.Height)
                    verstoesse.Add($"{wer} {bw}x{bh}: die Update-Platte ist {platte.Width}x{platte.Height}, die anderen {beenden.Width}x{beenden.Height}");
                if (platte.Top < beenden.Bottom)
                    verstoesse.Add($"{wer} {bw}x{bh}: die Update-Platte überlappt „Beenden“ ({platte} vs {beenden})");
                if (Math.Abs(platte.Center.X - bw / 2) > 1 || platte.Bottom > bh)
                    verstoesse.Add($"{wer} {bw}x{bh}: die Update-Platte ist nicht mittig oder ragt aus dem Fenster ({platte})");
                foreach (int letzter in new[] { BEENDEN, UPDATE })
                {
                    var zeile = Zeile(letzter, bw, bh);
                    var ueber = Platte(letzter, bw, bh);
                    if (zeile.Top < ueber.Bottom)
                        verstoesse.Add($"{wer} {bw}x{bh}: die Versionszeile überlappt Eintrag {letzter} ({zeile} vs {ueber})");
                    if (Math.Abs(zeile.Center.X - bw / 2) > 1 || zeile.Bottom > bh || zeile.Width > ueber.Width)
                        verstoesse.Add($"{wer} {bw}x{bh}: die Versionszeile ist nicht mittig, ragt aus dem Fenster oder ist breiter als eine Platte ({zeile})");
                }
            }
        }

        // ---- Ohne Angebot: kein Eintrag „Update“ - weder zu sehen noch zu klicken noch per Pfeil
        UpdateService.FetchJson = _ => $"{{\"tag_name\":\"v{aktuell}\"}}";
        var upA = Neu(out var mA);
        upA.CheckLatest();
        if (upA.State != UpdateService.Status.UpToDate)
            verstoesse.Add($"{wer}: Neuestes == installiert ({aktuell}) → Status {upA.State}, erwartet UpToDate");
        if (upA.EntryText() != null || upA.CanStartUpdate)
            verstoesse.Add($"{wer}: ohne Angebot heißt der Update-Eintrag „{upA.EntryText()}“ (startbar {upA.CanStartUpdate}), erwartet keinen");
        if (upA.VersionLine() != $"Version {aktuell} – aktuell")
            verstoesse.Add($"{wer}: bei „aktuell“ heißt die Versionszeile „{upA.VersionLine()}“");
        if (mitMenue)
        {
            Abgleich(mA);
            if (Sichtbar(mA, UPDATE) || !Sichtbar(mA, BEENDEN))
                verstoesse.Add($"{wer}: ohne Angebot wird der Update-Eintrag gezeichnet (oder „Beenden“ nicht)");
            if (Klick(mA, Platte(UPDATE, 1920, 1080).Center) != (0, false))
                verstoesse.Add($"{wer}: ohne Angebot lässt sich der Platz des Update-Eintrags anklicken");
            Pfeil(mA, BEENDEN);
            if ((int)auswahl.GetValue(mA) != 0)
                verstoesse.Add($"{wer}: ohne Angebot führt Pfeil nach unten von „Beenden“ auf {auswahl.GetValue(mA)} statt auf „Neues Spiel“");
        }

        // Älteres Release, offline, kaputte Antwort: kein Angebot, kein Absturz, Version bleibt lesbar
        UpdateService.FetchJson = _ => "{\"tag_name\":\"v0.0.1\"}";
        var upAlt = Neu(out _);
        upAlt.CheckLatest();
        if (upAlt.State != UpdateService.Status.UpToDate)
            verstoesse.Add($"{wer}: älteres Release v0.0.1 → Status {upAlt.State}, erwartet UpToDate");
        UpdateService.FetchJson = _ => throw new Exception("offline");
        var upOff = Neu(out _);
        upOff.CheckLatest();
        if (upOff.State != UpdateService.Status.Unavailable || upOff.VersionLine() != $"Version {aktuell} – Update-Prüfung nicht möglich")
            verstoesse.Add($"{wer}: offline → Status {upOff.State}, Zeile „{upOff.VersionLine()}“; erwartet Unavailable und „Version {aktuell} – Update-Prüfung nicht möglich“");
        UpdateService.FetchJson = _ => "{\"kaputt\":true}";
        var upK = Neu(out _);
        upK.CheckLatest();
        if (upK.State != UpdateService.Status.Unavailable)
            verstoesse.Add($"{wer}: Antwort ohne tag_name → Status {upK.State}, erwartet Unavailable");
        if (UpdateService.ParseLatestTag("{\"tag_name\":\"V1.2.3-rc.1\"}") != new Version(1, 2, 3))
            verstoesse.Add($"{wer}: ParseLatestTag liest „V1.2.3-rc.1“ falsch");
        if (new UpdateService().VersionLine() != $"Version {aktuell}")
            verstoesse.Add($"{wer}: vor der Prüfung heißt die Zeile „{new UpdateService().VersionLine()}“, erwartet „Version {aktuell}“");

        Directory.CreateDirectory(temp);
        // ---- Happy Path: Angebot → Start → Download → SHA256 → Ersetzen an Ort und Stelle → Neustart
        string asset = UpdateService.PlatformZip(new Version(9, 9, 9));
        if (asset is null)
        {
            verstoesse.Add($"{wer}: Testumgebung: diese Plattform liefert kein Release-Asset — Download-Prüfung übersprungen");
            return;
        }
        string rid = asset[(asset.LastIndexOf('_') + 1)..^4];
        byte[] zipBytes;
        using (var ms = new MemoryStream())
        {
            using (var za = new ZipArchive(ms, ZipArchiveMode.Create))
            {
                void Eintrag(string pfad, string inhalt)
                {
                    using var s = za.CreateEntry(pfad).Open();
                    var b = System.Text.Encoding.UTF8.GetBytes(inhalt);
                    s.Write(b, 0, b.Length);
                }
                Eintrag($"{rid}/{exeName}", "NEU-EXE");
                Eintrag($"{rid}/AgeOfEvolutions.Core.dll", "NEU-DLL");
                Eintrag($"{rid}/Content/a.xnb", "NEU-A");
                Eintrag($"{rid}/Content/neu/b.xnb", "NEU-B");
            }
            zipBytes = ms.ToArray();
        }
        string zipSha;
        using (var sha = SHA256.Create())
            zipSha = Convert.ToHexString(sha.ComputeHash(zipBytes)).ToLowerInvariant();
        string json = $"{{\"tag_name\":\"v9.9.9\",\"assets\":[{{\"name\":\"{asset}\",\"browser_download_url\":\"https://gh.test/asset\"}},{{\"name\":\"SHA256SUMS_v9.9.9.md\",\"browser_download_url\":\"https://gh.test/sums\"}}]}}";
        string sums = $"# SHA256\r\n\r\n{zipSha}  {asset}\r\n";

        // Die laufende Installation: alte Dateien, eine Datei, die die neue Version nicht
        // mehr hat, ein Log - und unter Windows eine wirklich laufende Exe (ping als Stellvertreter)
        Directory.CreateDirectory(Path.Combine(install, "Content"));
        Directory.CreateDirectory(Path.Combine(install, "logs"));
        File.WriteAllText(Path.Combine(install, "AgeOfEvolutions.Core.dll"), "ALT-DLL");
        File.WriteAllText(Path.Combine(install, "Content", "a.xnb"), "ALT-A");
        File.WriteAllText(Path.Combine(install, "nur-alt.txt"), "NUR-ALT");
        File.WriteAllText(Path.Combine(install, "logs", "spiel.log"), "LOG");
        string altExe = Path.Combine(install, exeName);
        if (windows)
        {
            File.Copy(Path.Combine(Environment.SystemDirectory, "PING.EXE"), altExe);
            laeuft = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(altExe, "-n 120 127.0.0.1")
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
            });
            try { File.Delete(altExe); } catch { }
            if (!File.Exists(altExe))
                verstoesse.Add($"{wer}: Testaufbau: die laufende Exe ließ sich löschen - die Sperre wirkt nicht");
        }
        else
            File.WriteAllText(altExe, "ALT-EXE");
        byte[] altExeBytes = windows ? File.ReadAllBytes(Path.Combine(Environment.SystemDirectory, "PING.EXE")) : System.Text.Encoding.UTF8.GetBytes("ALT-EXE");

        var gestartet = new List<(string Exe, string Dir)>();
        int exits = 0;
        var freigabe = new System.Threading.ManualResetEventSlim(false);
        UpdateService.InstallDir = install;
        UpdateService.FetchJson = url => url == UpdateService.LatestApiUrl ? json : throw new Exception($"API-URL abgefragt: {url}");
        UpdateService.FetchText = url => url == "https://gh.test/sums" ? sums : throw new Exception($"FetchText-URL abgefragt: {url}");
        UpdateService.DownloadFile = (url, ziel, prog) =>
        {
            if (url != "https://gh.test/asset")
                throw new Exception($"Download-URL abgefragt: {url}");
            prog?.Invoke(50, 100);
            freigabe.Wait(TimeSpan.FromSeconds(20));
            File.WriteAllBytes(ziel, zipBytes);
            prog?.Invoke(zipBytes.Length, zipBytes.Length);
            return zipBytes.Length;
        };
        UpdateService.StartApp = (exe, dir) => gestartet.Add((exe, dir));
        UpdateService.ExitApp = () => exits++;
        string geoeffnet = null;
        UpdateService.OpenUrl = url => geoeffnet = url;

        var upH = Neu(out var mH);
        upH.CheckLatest();
        if (upH.State != UpdateService.Status.UpdateAvailable || !upH.CanStartUpdate)
            verstoesse.Add($"{wer}: bei neuerem Release v9.9.9 ist der Status {upH.State} (startbar {upH.CanStartUpdate}), erwartet UpdateAvailable");
        if (upH.EntryText() != "Update auf v9.9.9")
            verstoesse.Add($"{wer}: der Update-Eintrag heißt „{upH.EntryText()}“, erwartet „Update auf v9.9.9“");
        if (upH.VersionLine() != $"Version {aktuell} – v9.9.9 ist verfügbar")
            verstoesse.Add($"{wer}: die Versionszeile beim Angebot heißt „{upH.VersionLine()}“, erwartet „Version {aktuell} – v9.9.9 ist verfügbar“");
        if (mitMenue)
        {
            Abgleich(mH);
            if (!Sichtbar(mH, UPDATE) || Text(mH, UPDATE) != "Update auf v9.9.9")
                verstoesse.Add($"{wer}: mit Angebot fehlt der Update-Eintrag „Update auf v9.9.9“ (sichtbar {Sichtbar(mH, UPDATE)}, Text „{Text(mH, UPDATE)}“)");
            Pfeil(mH, BEENDEN);
            if ((int)auswahl.GetValue(mH) != UPDATE)
                verstoesse.Add($"{wer}: mit Angebot führt Pfeil nach unten von „Beenden“ auf {auswahl.GetValue(mH)} statt auf „Update“");
            if (Klick(mH, Platte(UPDATE, 1920, 1080).Center) != (UPDATE, true))
                verstoesse.Add($"{wer}: ein Klick auf den Update-Eintrag startet ihn nicht");
            auswahl.SetValue(mH, UPDATE);
            Methode("HandleMenuSelect").Invoke(mH, null);
        }
        else if (!upH.BeginUpdate())
            verstoesse.Add($"{wer}: BeginUpdate meldet false, obwohl ein Angebot vorliegt");
        for (int i = 0; i < 200 && upH.ProgressDone == 0; i++)
            System.Threading.Thread.Sleep(10);

        // Während des Downloads: Fortschritt im Eintrag, nicht erneut startbar
        if (!upH.UpdateActive || upH.UpdatePhase != UpdateService.Phase.Downloading)
            verstoesse.Add($"{wer}: nach dem Start läuft kein Download (Phase {upH.UpdatePhase})");
        if (upH.EntryText() != "Lade v9.9.9 … 50 %")
            verstoesse.Add($"{wer}: während des Downloads heißt der Eintrag „{upH.EntryText()}“, erwartet „Lade v9.9.9 … 50 %“");
        if (upH.CanStartUpdate || upH.VersionLine() != $"Version {aktuell} – Update läuft, bitte warten")
            verstoesse.Add($"{wer}: während des Downloads ist das Update startbar ({upH.CanStartUpdate}) oder die Zeile heißt „{upH.VersionLine()}“");
        if (mitMenue)
        {
            // „Neues Spiel“ und „Spiel laden“ gesperrt, Pfeile überspringen sie
            Abgleich(mH);
            if (Text(mH, UPDATE) != "Lade v9.9.9 … 50 %")
                verstoesse.Add($"{wer}: während des Downloads zeigt der Menüeintrag „{Text(mH, UPDATE)}“");
            if (Waehlbar(mH, UPDATE) || Waehlbar(mH, 0) || !Sichtbar(mH, UPDATE))
                verstoesse.Add($"{wer}: während des Downloads sind „Update“ ({Waehlbar(mH, UPDATE)}) oder „Neues Spiel“ ({Waehlbar(mH, 0)}) wählbar oder „Update“ unsichtbar");
            if (!Waehlbar(mH, EINSTELLUNGEN) || !Waehlbar(mH, BEENDEN))
                verstoesse.Add($"{wer}: während des Downloads sind „Einstellungen“ oder „Beenden“ gesperrt");
            Pfeil(mH, BEENDEN);
            if ((int)auswahl.GetValue(mH) != 1)
                verstoesse.Add($"{wer}: während des Downloads führt Pfeil nach unten von „Beenden“ auf {auswahl.GetValue(mH)} statt über die gesperrten Einträge auf „Karte“");
            if ((bool)Methode("ExitAfterUpdate").Invoke(mH, null) || exits != 0)
                verstoesse.Add($"{wer}: die alte Version beendet sich schon vor dem Abschluss des Updates");
        }
        if (upH.BeginUpdate() != true || gestartet.Count != 0)
            verstoesse.Add($"{wer}: ein zweiter Start während des Downloads verhält sich falsch");
        freigabe.Set();
        for (int i = 0; i < 800 && upH.UpdateActive; i++)
            System.Threading.Thread.Sleep(25);

        if (upH.UpdatePhase != UpdateService.Phase.Done)
            verstoesse.Add($"{wer}: der Ablauf endet in {upH.UpdatePhase} ({upH.UpdatePhaseMessage}), erwartet Done");
        string Lies(params string[] teile)
        {
            string p = Path.Combine(new[] { install }.Concat(teile).ToArray());
            return File.Exists(p) ? File.ReadAllText(p) : "—";
        }
        if (Lies(exeName) != "NEU-EXE" || Lies("AgeOfEvolutions.Core.dll") != "NEU-DLL"
            || Lies("Content", "a.xnb") != "NEU-A" || Lies("Content", "neu", "b.xnb") != "NEU-B")
            verstoesse.Add($"{wer}: die Installation ist nicht ersetzt (Exe „{Lies(exeName)}“, Core „{Lies("AgeOfEvolutions.Core.dll")}“, a.xnb „{Lies("Content", "a.xnb")}“, neu/b.xnb „{Lies("Content", "neu", "b.xnb")}“)");
        if (Lies("nur-alt.txt") != "NUR-ALT" || Lies("logs", "spiel.log") != "LOG")
            verstoesse.Add($"{wer}: Dateien, die die neue Version nicht mitbringt, wurden verändert oder gelöscht");
        string sicherung = altExe + UpdateService.OldSuffix;
        if (!File.Exists(sicherung) || !File.ReadAllBytes(sicherung).SequenceEqual(altExeBytes))
            verstoesse.Add($"{wer}: die alte Exe liegt nicht als {Path.GetFileName(sicherung)} neben der neuen");
        if (Directory.Exists(Path.Combine(install, rid)) || Directory.GetDirectories(install, "AoE_Evolutions_v*").Length > 0)
            verstoesse.Add($"{wer}: die neue Version liegt wieder in einem Unterordner statt an Ort und Stelle");
        string werk = Path.Combine(install, "update");
        if (Directory.Exists(werk) && Directory.GetFiles(werk, "*", SearchOption.AllDirectories).Length > 0)
            verstoesse.Add($"{wer}: im Arbeitsordner update/ liegen nach dem Update noch Dateien");
        if (gestartet.Count != 1 || gestartet[0].Exe != altExe || gestartet[0].Dir.TrimEnd(Path.DirectorySeparatorChar) != install)
            verstoesse.Add($"{wer}: gestartet wurde {string.Join(", ", gestartet)}, erwartet genau einmal {altExe} in {install}");
        if (upH.InstalledExe != altExe)
            verstoesse.Add($"{wer}: InstalledExe ist {upH.InstalledExe ?? "—"}, erwartet {altExe}");
        if (upH.EntryText() != "Starte v9.9.9 …" || upH.VersionLine() != $"Version {aktuell} – v9.9.9 startet, diese Version schließt sich")
            verstoesse.Add($"{wer}: nach Done heißen Eintrag und Zeile „{upH.EntryText()}“ / „{upH.VersionLine()}“");
        if (upH.CanStartUpdate)
            verstoesse.Add($"{wer}: nach Done lässt sich das Update erneut starten");
        if (mitMenue)
        {
            Abgleich(mH);
            if (Waehlbar(mH, 0) || Waehlbar(mH, UPDATE))
                verstoesse.Add($"{wer}: nach Done sind „Neues Spiel“ oder „Update“ noch wählbar");
            bool erst = (bool)Methode("ExitAfterUpdate").Invoke(mH, null);
            bool zweit = (bool)Methode("ExitAfterUpdate").Invoke(mH, null);
            if (!erst || zweit || exits != 1)
                verstoesse.Add($"{wer}: nach Done beendet sich die alte Version nicht genau einmal (ExitApp-Aufrufe {exits})");
        }

        // Nächster Start: die alte Exe läuft noch → Sicherung bleibt; danach ist alles weg
        if (laeuft is not null)
        {
            if (UpdateService.CleanupAfterUpdate(install, 1, 0) == 0)
                verstoesse.Add($"{wer}: CleanupAfterUpdate meldet 0 Reste, obwohl die alte Exe noch läuft");
            laeuft.Kill();
            laeuft.WaitForExit(5000);
        }
        File.WriteAllText(Path.Combine(install, "Content", "x.xnb" + UpdateService.OldSuffix + "3"), "rest");
        int rest = UpdateService.CleanupAfterUpdate(install, 10, 100);
        if (rest != 0 || Directory.GetFiles(install, "*" + UpdateService.OldSuffix + "*", SearchOption.AllDirectories).Length > 0)
            verstoesse.Add($"{wer}: nach dem Aufräumen liegen noch Sicherungen in der Installation (gemeldet {rest})");
        if (Directory.Exists(werk))
            verstoesse.Add($"{wer}: nach dem Aufräumen gibt es den Arbeitsordner update/ noch");
        if (Lies(exeName) != "NEU-EXE" || Lies("nur-alt.txt") != "NUR-ALT")
            verstoesse.Add($"{wer}: das Aufräumen hat Dateien der Installation gelöscht");

        // ---- Falsche Prüfsumme: Abbruch, Installation unverändert, erneut versuchbar
        sums = $"deadbeef  {asset}";
        var upS = Neu(out var mS);
        upS.CheckLatest();
        string vorExe = Lies(exeName);
        upS.BeginUpdate();
        for (int i = 0; i < 800 && upS.UpdateActive; i++)
            System.Threading.Thread.Sleep(25);
        if (upS.UpdatePhase != UpdateService.Phase.Failed || !(upS.UpdatePhaseMessage ?? "").Contains("SHA256"))
            verstoesse.Add($"{wer}: bei falscher SHA256 ist die Phase {upS.UpdatePhase} ({upS.UpdatePhaseMessage}), erwartet Failed mit SHA256");
        if (Lies(exeName) != vorExe || Directory.GetFiles(install, "*" + UpdateService.OldSuffix + "*", SearchOption.AllDirectories).Length > 0)
            verstoesse.Add($"{wer}: bei falscher SHA256 wurde die Installation trotzdem angefasst");
        if (upS.EntryText() != "Update erneut versuchen" || !upS.CanStartUpdate)
            verstoesse.Add($"{wer}: nach dem Fehler heißt der Eintrag „{upS.EntryText()}“ (startbar {upS.CanStartUpdate}), erwartet „Update erneut versuchen“");
        if (upS.VersionLine() != $"Version {aktuell} – Update fehlgeschlagen: {upS.UpdatePhaseMessage}")
            verstoesse.Add($"{wer}: nach dem Fehler heißt die Versionszeile „{upS.VersionLine()}“");
        if (mitMenue)
        {
            Abgleich(mS);
            if (Text(mS, UPDATE) != "Update erneut versuchen" || !Waehlbar(mS, UPDATE) || !Waehlbar(mS, 0))
                verstoesse.Add($"{wer}: nach dem Fehler ist „Update erneut versuchen“ ({Waehlbar(mS, UPDATE)}) oder „Neues Spiel“ ({Waehlbar(mS, 0)}) nicht wählbar");
        }

        // ---- Plattform-Zip fehlt im Release: sauberer Abbruch
        json = "{\"tag_name\":\"v9.9.9\",\"assets\":[]}";
        var upO = Neu(out _);
        upO.CheckLatest();
        upO.BeginUpdate();
        for (int i = 0; i < 800 && upO.UpdateActive; i++)
            System.Threading.Thread.Sleep(25);
        if (upO.UpdatePhase != UpdateService.Phase.Failed || !(upO.UpdatePhaseMessage ?? "").Contains("fehlt im Release"))
            verstoesse.Add($"{wer}: ohne Plattform-Zip im Release ist die Phase {upO.UpdatePhase} ({upO.UpdatePhaseMessage}), erwartet Failed „… fehlt im Release“");

        // ---- Schreibgeschützter Spielordner: Browser statt Selbst-Ersetzen
        UpdateService.InstallDir = Path.Combine(temp, "gibt-es-nicht");
        var upW = Neu(out _);
        upW.CheckLatest();
        geoeffnet = null;
        bool begonnen = upW.BeginUpdate();
        if (begonnen || upW.UpdateActive || geoeffnet != UpdateService.UpdateUrl(new Version(9, 9, 9)))
            verstoesse.Add($"{wer}: ohne Schreibrecht beginnt das Update ({begonnen}) oder öffnet {geoeffnet ?? "—"} statt der Download-Seite");
        if (upW.UpdatePhase != UpdateService.Phase.Idle || string.IsNullOrEmpty(upW.UpdatePhaseMessage)
            || upW.VersionLine() != $"Version {aktuell} – {upW.UpdatePhaseMessage}")
            verstoesse.Add($"{wer}: ohne Schreibrecht nennt die Zeile den Grund nicht („{upW.VersionLine()}“, Phase {upW.UpdatePhase})");
        if (Directory.Exists(UpdateService.InstallDir))
            verstoesse.Add($"{wer}: ohne Schreibrecht wurde der Spielordner trotzdem angelegt");

        // ---- Einträge passen auf die Platte: höchstens 24 Zeichen in jeder Phase
        foreach (var t in new[] { upH.EntryText(), upS.EntryText(), "Update auf v9.9.9" })
            if (t is null || t.Length > 24)
                verstoesse.Add($"{wer}: der Update-Eintrag „{t}“ ist zu lang für eine Platte (höchstens 24 Zeichen)");
    }
    finally
    {
        UpdateService.FetchJson = altFetch;
        UpdateService.OpenUrl = altOpen;
        UpdateService.DownloadFile = altDl;
        UpdateService.FetchText = altText;
        UpdateService.StartApp = altApp;
        UpdateService.ExitApp = altExit;
        UpdateService.InstallDir = altInstall;
        UpdateService.WindowsDX = altDx;
        try { if (laeuft is not null && !laeuft.HasExited) { laeuft.Kill(); laeuft.WaitForExit(5000); } } catch { }
        try { if (Directory.Exists(temp)) Directory.Delete(temp, true); } catch { }
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine(mitMenue
            ? $"  ok  {wer}: Eintrag wie die anderen, nur mit Angebot; während des Updates Spielstart gesperrt; danach beendet sich die alte Version genau einmal"
            : $"  ok  {wer}: lädt die Zip der laufenden Variante, prüft SHA256, ersetzt die Installation an Ort und Stelle (auch bei laufender Exe), startet neu; Rücksicherung bei Fehlern; Aufräumen beim nächsten Start");
}

// Bewegung der Figuren (C6v): UpdateUnitMotion erkennt, ob eine Einheit läuft
// und wohin sie blickt; nach kurzem Stillstand gilt sie wieder als stehend und
// behält ihre Blickrichtung. DrawVillager wählt danach Gehen, Arbeiten oder Stehen.
static void Animation(List<string> verstoesse)
{
    const string wer = "Animation";
    const float bild = 1f / 60f;
    var w = new Welt();
    int vorher = verstoesse.Count;
    var dorf = w.Dorfbewohner().First();
    var start = dorf.Position;

    object Bewegung() => ((System.Collections.IDictionary)w.Get("_unitMotion"))[dorf]
        ?? throw new InvalidOperationException("keine Bewegung zum Dorfbewohner gemerkt");
    float LaeuftNoch() => (float)Bewegung().GetType().GetField("MovingFor").GetValue(Bewegung());
    bool Links() => (bool)Bewegung().GetType().GetField("FacingLeft").GetValue(Bewegung());

    w.Call("UpdateUnitMotion", bild);              // erster Aufruf merkt die Ausgangslage
    dorf.Position = start + new Vector2(-2, 0);
    w.Call("UpdateUnitMotion", bild);
    if (LaeuftNoch() <= 0f)
        verstoesse.Add($"{wer}: nach einem Schritt gilt der Dorfbewohner nicht als laufend");
    if (!Links())
        verstoesse.Add($"{wer}: nach einem Schritt nach links blickt er nicht nach links");

    dorf.Position = start + new Vector2(1, 0);
    w.Call("UpdateUnitMotion", bild);
    if (Links())
        verstoesse.Add($"{wer}: nach einem Schritt nach rechts blickt er noch nach links");

    for (int i = 0; i < 20; i++)                    // 1/3 Sekunde Stillstand
        w.Call("UpdateUnitMotion", bild);
    if (LaeuftNoch() > 0f)
        verstoesse.Add($"{wer}: nach einer Drittelsekunde Stillstand gilt er noch als laufend");
    if (Links())
        verstoesse.Add($"{wer}: im Stand hat er die Blickrichtung gewechselt");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: läuft, blickt in Laufrichtung, steht nach kurzem Stillstand und behält die Richtung");
}

// Fenstergröße und Zoom (C10s): ändert sich die Fensterhöhe, ändert sich der
// Zoom im selben Verhältnis wie ZoomScale - der sichtbare Ausschnitt bleibt gleich
// groß. Nachgestellt wird der Start, bei dem DesktopGL das Fenster erst nach
// LoadContent vergrößert: geladen bei 768 px Höhe (Zoom 1), dann 1353 px.
// Entstanden am 2026-10-03: das Spiel begann mal mit Zoom 1, mal mit 1,25.
static void Fenster(List<string> verstoesse)
{
    const string wer = "Fenster";
    var w = new Welt();
    int vorher = verstoesse.Count;
    float Zoom() => (float)w.Get("cameraZoom");

    w.Set("screenBounds", new Rectangle(0, 0, 1280, 768));
    w.Set("cameraZoom", 1f);
    w.Set("_appliedZoomScale", 1f);
    w.Set("screenBounds", new Rectangle(0, 0, 2406, 1353));
    w.Call("SyncZoomToWindow");
    if (Math.Abs(Zoom() - 1353f / 1080f) > 0.01f)
        verstoesse.Add($"{wer}: nach dem Vergrößern auf 1353 px Zoom {Zoom():0.000}, erwartet {1353f / 1080f:0.000}");

    // Selbst gezoomt, dann das Fenster verdoppelt: der Zoom verdoppelt sich mit
    w.Set("cameraZoom", 2f);
    w.Set("screenBounds", new Rectangle(0, 0, 4812, 2706));
    w.Call("SyncZoomToWindow");
    if (Math.Abs(Zoom() - 4f) > 0.01f)
        verstoesse.Add($"{wer}: Zoom 2 bei 1353 px wird bei 2706 px {Zoom():0.000}, erwartet 4");

    // Ohne Größenänderung bleibt der Zoom, wie er ist
    w.Call("SyncZoomToWindow");
    if (Math.Abs(Zoom() - 4f) > 0.01f)
        verstoesse.Add($"{wer}: ohne Größenänderung wandert der Zoom auf {Zoom():0.000}");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: der Zoom folgt der Fensterhöhe, der Ausschnitt bleibt gleich groß");
}

// Werkzeuge (C6t): jede Arbeit hat ihr Werkzeug, und der Schlag holt langsam aus
// und schlägt schnell zu. Entstanden am 2026-10-03: die Dorfbewohner kippten beim
// Arbeiten als Ganzes vor und zurück, statt ihr Werkzeug zu schwingen.
static void Werkzeug(List<string> verstoesse)
{
    const string wer = "Werkzeug";
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    var w = new Welt();
    int vorher = verstoesse.Count;
    var dorf = w.Dorfbewohner().First();
    string Werkzeug() => w.Call("ToolFor", dorf).ToString()!;
    Tile Kachel(FoodSource quelle)
    {
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
                if (w.Map.GetTile(x, y) is { } k && k.Food == quelle && k.ResourceAmount > 0)
                    return k;
        return null;
    }
    void Erwarte(string arbeit, string werkzeug)
    {
        if (Werkzeug() != werkzeug)
            verstoesse.Add($"{wer}: {arbeit} mit {Werkzeug()}, erwartet {werkzeug}");
    }

    dorf.Job = null;
    dorf.State = UnitState.Idle;
    Erwarte("ohne Auftrag", "Hoe");
    dorf.State = UnitState.Building;
    Erwarte("am Bau", "Hammer");
    dorf.State = UnitState.Gathering;
    foreach (var (rohstoff, werkzeug) in new[] { (Resource.Wood, "Axe"), (Resource.Stone, "Pickaxe"), (Resource.Gold, "Pickaxe") })
    {
        dorf.Job = new GatherJob(0, rohstoff, new CorePosition(0, 0));
        Erwarte($"an {rohstoff}", werkzeug);
    }
    w.Map.PlantCrop(1, 1, 3);
    foreach (var (quelle, werkzeug) in new[] { (FoodSource.Farm, "Hoe"), (FoodSource.Berries, "Sickle"), (FoodSource.Fish, "Rod") })
    {
        if (Kachel(quelle) is not { } k)
            continue;   // nicht jede Karte hat Beeren oder Fische
        dorf.Job = new GatherJob(0, Resource.Food, new CorePosition(k.X, k.Y));
        Erwarte($"an {quelle}", werkzeug);
    }

    // Der Schlag: bei Takt 0 unten, nach 70 % ausgeholt, dann schnell wieder unten
    var typ = typeof(RTSGameplayScreen);
    var stile = (System.Collections.IDictionary)(typ.GetField("ToolStyles", F)?.GetValue(null)
        ?? throw new InvalidOperationException("Feld RTSGameplayScreen.ToolStyles nicht gefunden - umbenannt?"));
    var werkzeugTyp = typ.GetNestedType("Tool", BindingFlags.NonPublic)
        ?? throw new InvalidOperationException("Typ RTSGameplayScreen.Tool nicht gefunden - umbenannt?");
    var schwung = typ.GetMethod("SwingAngle", F)
        ?? throw new InvalidOperationException("Methode RTSGameplayScreen.SwingAngle nicht gefunden - umbenannt?");
    foreach (var name in new[] { "Axe", "Pickaxe", "Hoe", "Hammer" })
    {
        var stil = stile[Enum.Parse(werkzeugTyp, name)]!;
        float Wert(string feld) => (float)stil.GetType().GetProperty(feld)!.GetValue(stil)!;
        float rate = Wert("Rate"), oben = Wert("Raised"), unten = Wert("Strike");
        float Winkel(float phase) => (float)schwung.Invoke(null, new object[] { stil, phase / rate })!;

        if (!(oben < -MathF.PI / 2 && unten > 0f))
            verstoesse.Add($"{wer}: {name} holt nicht über die Senkrechte aus ({oben:0.00}) oder schlägt nicht nach vorn unten ({unten:0.00})");
        if (Math.Abs(Winkel(0f) - unten) > 0.01f || Math.Abs(Winkel(0.7f) - oben) > 0.01f)
            verstoesse.Add($"{wer}: {name} beginnt nicht unten ({Winkel(0f):0.00}) oder ist bei 70 % nicht ausgeholt ({Winkel(0.7f):0.00})");
        float ausholen = 0f, zuschlagen = 0f;
        for (int i = 0; i < 100; i++)
        {
            float a = i / 100f, b = (i + 1) / 100f;
            float schritt = Math.Abs(Winkel(Math.Min(b, 0.9999f)) - Winkel(a));
            if (b <= 0.7f) ausholen = Math.Max(ausholen, schritt);
            else if (a >= 0.7f) zuschlagen = Math.Max(zuschlagen, schritt);
        }
        if (zuschlagen < 2f * ausholen)
            verstoesse.Add($"{wer}: {name} schlägt nicht deutlich schneller zu ({zuschlagen:0.000}) als es ausholt ({ausholen:0.000})");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: jede Arbeit hat ihr Werkzeug, langsam ausgeholt und schnell zugeschlagen");
}

// Arbeitsbewegung (AR1; Nutzer 2026-11-27: „die Dorfbewohner ihre Arme sich nicht bewegen sondern
// nur das werkzeug“): ein arbeitender Dorfbewohner zeigt die Bilderfolge seiner Arbeit
// (RTSGameplayScreen.Arbeit, Bilder aus tools/bilder/arbeit.py, seit 2026-12-06 von arbeit_malen.py neu
// gemalt). Geprüft wird, welche Arbeit zu welchem Zustand und Auftrag gehört (WorkKind, WorkFor), und
// welches Bild zu welcher Zeit (WorkFrame): Bild 0 genau ab dem Aufschlag, an dem StrikeLanded das
// Werkzeug klingen lässt, danach alle Bilder der Reihe nach, gleich lang - für die 12 Puppenbilder und
// die 6 neu gemalten, die nebeneinander laufen, bis alle Arbeiten neu gemalt sind.
static void Arbeitsbild(List<string> verstoesse)
{
    const string wer = "Arbeitsbild";
    int vorher = verstoesse.Count;
    int Konstante(string name) => (int)(typeof(RTSGameplayScreen).GetField(name, BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)
        ?? throw new InvalidOperationException($"Konstante RTSGameplayScreen.{name} nicht gefunden - umbenannt?"));
    if (Konstante("WORK_FRAMES_MAX") != 12)
        verstoesse.Add($"{wer}: WORK_FRAMES_MAX ist nicht 12 (arbeit.json \"bilder\" der Puppe) - längere Folgen würden abgeschnitten");
    if (Konstante("WORK_FRAMES_MIN") != 2)
        verstoesse.Add($"{wer}: WORK_FRAMES_MIN ist nicht 2");

    // Zuordnung: Zustand, gesammelter Rohstoff und Nahrungsquelle -> Arbeit
    string Art(UnitState zustand, Resource? rohstoff, FoodSource quelle)
        => Statisch("WorkKind", zustand, rohstoff, quelle)?.ToString() ?? "keine";
    var faelle = new (UnitState, Resource?, FoodSource, string)[]
    {
        (UnitState.Building, null, FoodSource.None, "Build"),
        (UnitState.Building, Resource.Wood, FoodSource.None, "Build"),        // am Bau zählt der Bau
        (UnitState.Attacking, null, FoodSource.None, "Wood"),                 // er schlägt mit der Axt zu
        (UnitState.Gathering, Resource.Wood, FoodSource.None, "Wood"),
        (UnitState.Gathering, Resource.Stone, FoodSource.None, "Mine"),
        (UnitState.Gathering, Resource.Gold, FoodSource.None, "Mine"),
        (UnitState.Gathering, Resource.Food, FoodSource.Farm, "Harvest"),
        (UnitState.Gathering, Resource.Food, FoodSource.Berries, "Pick"),
        (UnitState.Gathering, Resource.Food, FoodSource.Fish, "Fish"),
        (UnitState.Gathering, Resource.Food, FoodSource.Sheep, "Butcher"),
        (UnitState.Gathering, Resource.Food, FoodSource.Deer, "Butcher"),
        (UnitState.Gathering, Resource.Food, FoodSource.Boar, "Butcher"),
        (UnitState.Gathering, Resource.Food, FoodSource.Rabbit, "Butcher"),
        (UnitState.Gathering, Resource.Food, FoodSource.None, "keine"),       // Quelle schon leer
        (UnitState.Gathering, null, FoodSource.Farm, "keine"),                // sammelt nicht
        (UnitState.Idle, null, FoodSource.None, "keine"),
    };
    foreach (var (zustand, rohstoff, quelle, soll) in faelle)
        if (Art(zustand, rohstoff, quelle) is var ist && ist != soll)
            verstoesse.Add($"{wer}: WorkKind({zustand}, {rohstoff?.ToString() ?? "null"}, {quelle}) = {ist}, erwartet {soll}");

    // WorkFor am lebenden Dorfbewohner: nur in der Sammelphase, Quelle von der Kachel des Auftrags
    var w = new Welt();
    var dorf = w.Dorfbewohner().First();
    string Fuer(Unit u) => w.Call("WorkFor", u)?.ToString() ?? "keine";
    var phase = typeof(GatherJob).GetProperty("Phase")!;
    dorf.State = UnitState.Building;
    dorf.Job = null;
    if (Fuer(dorf) != "Build")
        verstoesse.Add($"{wer}: WorkFor am Bau = {Fuer(dorf)}, erwartet Build");
    dorf.State = UnitState.Gathering;
    var beere = Enumerable.Range(0, w.Map.Width).SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => (x, y)))
        .FirstOrDefault(p => w.Map.GetTile(p.x, p.y)?.Food == FoodSource.Berries);
    dorf.Job = new GatherJob(0, Resource.Food, new CorePosition(beere.x, beere.y));
    if (Fuer(dorf) != "keine")
        verstoesse.Add($"{wer}: WorkFor auf dem Weg zur Quelle = {Fuer(dorf)}, erwartet keine (erst in der Sammelphase)");
    phase.SetValue(dorf.Job, AoE.Core.Economy.GatherPhase.Gathering);
    if (w.Map.GetTile(beere.x, beere.y)?.Food == FoodSource.Berries && Fuer(dorf) != "Pick")
        verstoesse.Add($"{wer}: WorkFor an Beeren ({beere.x}, {beere.y}) = {Fuer(dorf)}, erwartet Pick");
    var soldat = NeueEinheit(w, UnitType.Militia, 0, w.FreieKachel(dorf, 4));
    soldat.State = UnitState.Attacking;
    if (Fuer(soldat) != "keine")
        verstoesse.Add($"{wer}: WorkFor einer Miliz = {Fuer(soldat)}, erwartet keine (nur Dorfbewohner arbeiten)");

    // Das Bild zur Zeit: Bruchteil des Takts mal N, abgerundet - für 12 Puppenbilder und 6 neu gemalte
    var sollwerte = new Dictionary<int, (float t, float rate, int soll)[]>
    {
        [12] = new[] { (0f, 1f, 0), (0.5f, 1f, 6), (0.999f, 1f, 11), (2.04f, 1f, 0),
                       (1.25f, 0.4f, 6), (-0.25f, 1f, 9), (3.2f, 1.6f, 1) },
        [6] = new[] { (0f, 1f, 0), (0.5f, 1f, 3), (0.999f, 1f, 5), (2.04f, 1f, 0),
                      (1.25f, 0.4f, 3), (-0.25f, 1f, 4), (3.2f, 1.6f, 0) },
    };
    foreach (var (N, faelleN) in sollwerte)
    {
        int Bild(float t, float rate) => (int)Statisch("WorkFrame", t, rate, N);
        foreach (var (t, rate, soll) in faelleN)
            if (Bild(t, rate) != soll)
                verstoesse.Add($"{wer}: WorkFrame({t}, {rate}, {N}) = {Bild(t, rate)}, erwartet {soll}");
        // Im Spieltakt (60 Bilder je Sekunde): wo StrikeLanded klingt, steht Bild 0; über 10 s laufen
        // die Bilder der Reihe nach durch. Gleich lang: fein abgetastet (6000 je Sekunde), sonst
        // schwankt die Zahl je Bild mit dem Raster der 60 Spielbilder (bei 1,6 Schlägen 3 oder 4)
        const float DT = 1f / 60f;
        foreach (var rate in new[] { 0.4f, 0.9f, 1f, 1.3f, 1.6f })
        {
            int zuvor = -1, spruenge = 0, schlaege = 0, ohneNull = 0;
            var zahl = new int[N];
            for (int i = 1; i <= 60000; i++)
                zahl[Bild(0.37f + i / 6000f, rate)]++;
            for (int i = 1; i <= 600; i++)
            {
                float t = 0.37f + i * DT;
                int b = Bild(t, rate);
                if ((bool)Statisch("StrikeLanded", t, DT, rate))
                {
                    schlaege++;
                    if (b != 0) ohneNull++;
                }
                // ein Schritt weiter oder gleich - nie zurück, nie zwei auf einmal
                if (zuvor >= 0 && b != zuvor && b != (zuvor + 1) % N)
                    spruenge++;
                zuvor = b;
            }
            if (ohneNull > 0)
                verstoesse.Add($"{wer}: bei {rate} Schlägen je Sekunde zeigt der Aufschlag {ohneNull} von {schlaege} Mal nicht Bild 0");
            if (spruenge > 0)
                verstoesse.Add($"{wer}: bei {rate} Schlägen je Sekunde springen die Bilder {spruenge} Mal (rückwärts oder über ein Bild)");
            // je Takt steht jedes Bild 6000 / (rate * N) Abtastungen; ein angebrochener Takt darf fehlen
            if (zahl.Max() - zahl.Min() > 6000f / (rate * N) + 2)
                verstoesse.Add($"{wer}: bei {rate} Schlägen je Sekunde ungleich lange Bilder ({string.Join(",", zahl)}, {N} Bilder)");
        }
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: 7 Arbeiten richtig zugeordnet, Bild 0 beim Aufschlag, 12 und 6 Bilder der Reihe nach");
}

// Feld (C7f): ein Acker bildet den Grund, der Weizen steht darüber - und das
// Wachstum ist sichtbar. Die Zahlen rechnet WheatLook aus Vorrat und
// FarmRegrow: voll = gold und dichte Deckung, gerade geerntet = nackter
// Acker, dazwischen wächst der Weizen von grün nach gold heran.
static void Feld(List<string> verstoesse)
{
    const string wer = "Feld";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Map.PlantCrop(1, 1, 3);
    var kachel = w.Map.GetTile(2, 2)
        ?? throw new InvalidOperationException("Pflanzen hat keine Kachel hinterlassen");
    if (!kachel.Farm || kachel.ResourceAmount != 175)
        verstoesse.Add($"{wer}: Vorausetzung fehlt - die Kachel ist kein volles Feld (Farm={kachel.Farm}, Vorrat={kachel.ResourceAmount})");

    (float Deckung, Color Ton) Aussehen(Tile k)
    {
        object r = w.Call("WheatLook", k);
        var typ = r.GetType();
        return ((float)typ.GetField("Item1").GetValue(r), (Color)typ.GetField("Item2").GetValue(r));
    }

    // Just gepflanzt: dicht, im Ton des Feldbilds
    var (voll, tint) = Aussehen(kachel);
    if (voll < 0.99f)
        verstoesse.Add($"{wer}: voller Acker trägt keinen vollen Weizen (Deckung {voll:0.00})");
    if (tint != Color.White)
        verstoesse.Add($"{wer}: reifer Weizen zeigt das Feldbild nicht unverfälscht (R{tint.R} G{tint.G} B{tint.B})");

    // Jede Feldkachel zeigt ihren eigenen Teil des Feldbilds, zusammen das ganze Feld ohne
    // den Grasrand außerhalb des Zauns (links und oben 8, rechts und unten 3 von 384 Bildpunkten)
    var feldteile = new HashSet<Rectangle>();
    for (int fx = 1; fx <= 3; fx++)
        for (int fy = 1; fy <= 3; fy++)
        {
            var feldteil = (Rectangle)w.Call("FieldPart", w.Map.GetTile(fx, fy)!, 384, 384);
            if (feldteil != new Rectangle(8 + (fx - 1) * 124, 8 + (fy - 1) * 124, 124, 124))
                verstoesse.Add($"{wer}: Feldkachel ({fx}, {fy}) zeigt den Bildteil {feldteil} statt Spalte {fx - 1}, Zeile {fy - 1}");
            feldteile.Add(feldteil);
        }
    if (feldteile.Count != 9)
        verstoesse.Add($"{wer}: die neun Feldkacheln zeigen nur {feldteile.Count} verschiedene Bildteile");

    // Geerntet und noch nichts neu gewachsen: nackter Acker
    kachel.ResourceType = null;
    kachel.ResourceAmount = 0;
    kachel.FarmRegrow = TileMap.FARM_REGROW_SECONDS;
    var (leer, _) = Aussehen(kachel);
    if (leer > 0.01f)
        verstoesse.Add($"{wer}: eine gerade geerntete Kachel zeigt keinen nackten Acker (Deckung {leer:0.00})");

    // Halb nachgewachsen: halbe Deckung, Ton zwischen grün und gold
    kachel.FarmRegrow = TileMap.FARM_REGROW_SECONDS / 2f;
    var (halb, mittig) = Aussehen(kachel);
    if (halb < 0.25f || halb > 0.75f)
        verstoesse.Add($"{wer}: halbes Nachwachsen trägt keinen halben Weizen (Deckung {halb:0.00})");
    if (mittig.G < mittig.R)
        verstoesse.Add($"{wer}: halber Weizen ist rötlich statt grün-gold (R{mittig.R} G{mittig.G} B{mittig.B})");

    // Ganz jung: klar grün (Grün über Rot)
    kachel.FarmRegrow = TileMap.FARM_REGROW_SECONDS * 0.8f;
    var (_, jungton) = Aussehen(kachel);
    if (jungton.G <= jungton.R)
        verstoesse.Add($"{wer}: ganz junger Weizen ist nicht grün (R{jungton.R} G{jungton.G} B{jungton.B})");

    // Countdown abgelaufen: wieder voll, und RegrowCrop füllt auf
    kachel.FarmRegrow = 0f;
    (float wieder, _) = Aussehen(kachel);
    if (wieder < 0.99f)
        verstoesse.Add($"{wer}: abgelaufener Countdown ist nicht voller Weizen (Deckung {wieder:0.00})");
    w.Map.RegrowCrop(TileMap.FARM_REGROW_SECONDS);
    if (kachel.ResourceAmount != 175)
        verstoesse.Add($"{wer}: RegrowCrop füllt die Kachel nicht wieder auf (Vorrat={kachel.ResourceAmount})");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: nackter Acker, Weizen wächst sichtbar nach, bis der Vorrat wieder voll steht");
}

/// <summary>Eine Spielwelt: echte Karte, zwei Spieler, der Bildschirm ohne Grafik.</summary>
// Zielen (K5, Nutzer 2026-10-11: "Wenn ich einen Gegner angreifen möchte ..., kann ich ihn nur
// schwer auswählen. Es scheint so, dass ich ihn am Fuß auswählen muss"): mit ausgewählten
// Einheiten greift ein Linksklick irgendwo auf die Figur eines sichtbaren Gegners ihn an - bis
// dahin nur auf der Kachel unter seinen Füßen. Über dem Kopf und im Nebel nicht. Den Späher zu
// Pferd, größer gezeichnet, wählt ein Klick auf den Kopf aus.
static void Zielen(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Zielen";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    var dorf = w.Dorfbewohner().ToList();
    int T = w.Map.TileSize;
    var start = w.Map.WorldToGrid(dorf[0].Position);

    bool Frei(int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
        && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
    IEnumerable<Vector2> Kacheln() => Enumerable.Range(0, w.Map.Width)
        .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)));
    Unit Neu(UnitType typ, int besitzer, Vector2 kachel)
    {
        var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
        (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
        return u;
    }
    // Eine sichtbare freie Kachel etwa abstand Kacheln vom ersten Dorfbewohner, deren Nachbarn
    // darüber, rechts und darunter ebenfalls frei sind - dort landen die Klicks neben den Füßen
    Vector2 Platz(float abstand) => Kacheln()
        .Where(c => c.Y >= 2 && Frei((int)c.X, (int)c.Y) && Frei((int)c.X, (int)c.Y - 1) && Frei((int)c.X, (int)c.Y - 2)
                    && Frei((int)c.X + 1, (int)c.Y) && Frei((int)c.X, (int)c.Y + 1) && Frei((int)c.X + 1, (int)c.Y + 1)
                    && w.Map.IsTileVisible((int)c.X, (int)c.Y, 0))
        .OrderBy(c => Math.Abs(Vector2.Distance(c, start) - abstand))
        .First();

    var miliz = new List<Unit> { Neu(UnitType.Militia, 0, w.FreieKachel(dorf[0], 2)),
                                 Neu(UnitType.Militia, 0, w.FreieKachel(dorf[0], 2)) };
    var sel = dorf.Concat(miliz).ToList();
    var feind = Neu(UnitType.Militia, 1, Platz(5));
    var kachel = w.Map.WorldToGrid(feind.Position);
    int cx = (int)kachel.X, cy = (int)kachel.Y;
    // Laufbefehle gehen auf eine freie Kachel, weit genug vom Gegner
    var weg = Kacheln().Where(c => Frei((int)c.X, (int)c.Y) && Vector2.Distance(c, kachel) >= 3)
        .OrderBy(c => Math.Abs(Vector2.Distance(c, start) - 2)).First();
    w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
    if (!w.Map.IsTileVisible(cx, cy, 0))
    {
        verstoesse.Add($"{wer}: Testaufbau - der Gegner auf {cx},{cy} ist nicht sichtbar");
        return;
    }

    string Ziele() => string.Join(", ", sel.Select(u => u.UnitTarget == feind ? "Gegner" : u.UnitTarget == null ? "nichts" : "anderes"));
    // Ein Linksklick mit der ganzen Auswahl; unter dem Punkt darf keine eigene Figur stehen
    void Klick(Vector2 punkt, string was)
    {
        if (w.Call("OwnUnitAt", punkt) != null)
            verstoesse.Add($"{wer}: Testaufbau - {was}: dort steht eine eigene Figur");
        w.Waehle(sel);
        w.Linksklick(punkt);
    }
    // Ein Laufbefehl hebt jeden Angriff auf
    bool Zuruecksetzen()
    {
        w.Waehle(sel);
        w.Linksklick(w.Map.GridToWorld(weg));
        if (sel.All(u => u.UnitTarget == null))
            return true;
        verstoesse.Add($"{wer}: Testaufbau - ein Laufbefehl hebt den Angriff nicht auf ({Ziele()})");
        return false;
    }

    // 1. Auf die Brust: der Punkt liegt schon auf der Kachel über den Füßen
    feind.Position = new Vector2(cx * T + 16, cy * T + 5);
    Klick(feind.Position + new Vector2(0, -15), "Brust");
    if (sel.Any(u => u.UnitTarget != feind))
        verstoesse.Add($"{wer}: Klick auf die Brust des Gegners (Kachel über seinen Füßen) - Ziele: {Ziele()}; erwartet alle den Gegner");

    // 2. An die Seite: der Punkt liegt auf der Kachel rechts neben den Füßen
    if (!Zuruecksetzen()) return;
    feind.Position = new Vector2(cx * T + 29, cy * T + 20);
    Klick(feind.Position + new Vector2(9, -12), "Seite");
    if (sel.Any(u => u.UnitTarget != feind))
        verstoesse.Add($"{wer}: Klick auf die Seite des Gegners (Kachel rechts neben den Füßen) - Ziele: {Ziele()}; erwartet alle den Gegner");

    // 3. Über dem Kopf (40 Pixel über den Füßen): ein Laufbefehl, kein Angriff
    if (!Zuruecksetzen()) return;
    feind.Position = new Vector2(cx * T + 16, cy * T + 20);
    Klick(feind.Position + new Vector2(0, -40), "über dem Kopf");
    if (sel.Any(u => u.UnitTarget != null))
        verstoesse.Add($"{wer}: Klick 40 px über den Füßen des Gegners greift an ({Ziele()}) - erwartet ein Laufbefehl");

    // 4. Im Nebel: einen Gegner, den Spieler 0 gerade nicht sieht, trifft der Klick nicht
    var nebel = Kacheln().Where(c => w.Map.IsWalkable((int)c.X, (int)c.Y)
                                     && !w.Map.IsTileVisible((int)c.X, (int)c.Y, 0)
                                     && !w.Map.IsTileExplored((int)c.X, (int)c.Y, 0))
        .Select(c => (Vector2?)c).FirstOrDefault();
    if (nebel is not { } n)
        verstoesse.Add($"{wer}: Testaufbau - keine begehbare Kachel im Nebel");
    else
    {
        feind.Position = new Vector2(n.X * T + 16, n.Y * T + 20);
        Klick(feind.Position + new Vector2(0, -12), "Nebel");
        if (sel.Any(u => u.UnitTarget != null))
            verstoesse.Add($"{wer}: Klick auf einen Gegner im Nebel ({n.X},{n.Y}) greift ihn an ({Ziele()})");
    }

    // 5. Den Späher zu Pferd, 1,35-mal so groß gezeichnet, wählt ein Klick auf den Kopf aus
    var spaeher = Neu(UnitType.Scout, 0, Platz(7));
    var sk = w.Map.WorldToGrid(spaeher.Position);
    spaeher.Position = new Vector2(sk.X * T + 16, sk.Y * T + 28);
    w.Waehle(sel);
    w.Linksklick(spaeher.Position + new Vector2(0, -29));
    var auswahl = w.Auswahl();
    if (auswahl.Count != 1 || auswahl[0] != spaeher)
        verstoesse.Add($"{wer}: Klick auf den Kopf des Spähers (29 px über den Füßen) wählt ihn nicht aus - ausgewählt sind {auswahl.Count} Einheiten");

    // 6. Ein eigener Kämpfer steht vor dem Gegner (K5b, Nutzer 2026-10-11: "Wenn einer meiner
    // Leute selektiert ist und ich klicke auf den Gegner, muss dieser angegriffen werden"): mit
    // Auswahl greift der Klick den Gegner an, statt den Kämpfer davor auszuwählen
    feind.Position = new Vector2(cx * T + 16, cy * T + 20);
    var kaempfer = Neu(UnitType.Militia, 0, kachel);
    kaempfer.Position = feind.Position + new Vector2(0, 6);
    var ueberlappt = feind.Position + new Vector2(0, -12);
    var helfer = dorf[0];
    if (w.Call("OwnUnitAt", ueberlappt) != kaempfer)
        verstoesse.Add($"{wer}: Testaufbau - der eigene Kämpfer steht nicht vor dem Gegner");
    else
    {
        w.Waehle(new List<Unit> { helfer });
        w.Linksklick(ueberlappt);
        if (helfer.UnitTarget != feind || w.Auswahl().Count != 1 || w.Auswahl()[0] != helfer)
            verstoesse.Add($"{wer}: ein eigener Kämpfer steht vor dem Gegner - der Klick mit einem ausgewählten Dorfbewohner {(w.Auswahl().Contains(kaempfer) ? "wählt den Kämpfer aus" : "greift nicht an")}; erwartet: der Dorfbewohner greift den Gegner an");
        // Ohne Auswahl wählt derselbe Klick den eigenen Kämpfer aus
        w.Waehle(new List<Unit>());
        w.Linksklick(ueberlappt);
        if (w.Auswahl().Count != 1 || w.Auswahl()[0] != kaempfer)
            verstoesse.Add($"{wer}: ohne Auswahl wählt ein Klick auf den eigenen Kämpfer vor dem Gegner ihn nicht aus");
    }
    kaempfer.Position = w.Map.GridToWorld(weg);

    // 7. Kampf: der an der Brust angeklickte Gegner fällt
    feind.Position = new Vector2(cx * T + 16, cy * T + 5);
    Klick(feind.Position + new Vector2(0, -15), "Brust im Kampf");
    float dauer = w.LaufeBis(() => !w.Map.Units.Contains(feind), 60f);
    if (w.Map.Units.Contains(feind))
        verstoesse.Add($"{wer}: der angeklickte Gegner steht nach {dauer:0} s noch ({feind.Health}/{feind.MaxHealth} LP)");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Brust und Seite treffen, über dem Kopf und im Nebel nicht, auch hinter einem eigenen Kämpfer; Späher am Kopf auswählbar; Gegner nach {dauer:0.0} s besiegt");
}

// Verteidigung (K6, Nutzer 2026-10-11: "Zudem sollten Soldaten jemanden, der das Dorfzentrum
// angreift, automatisch angreifen"): greift ein Gegner ein Stadtzentrum an, greifen ihn die
// untätigen Soldaten seines Besitzers in der Nähe von selbst an - auf beiden Seiten.
// Dorfbewohner nicht, Soldaten weit draußen nicht, und wer gerade einen Befehl ausführt,
// bleibt dabei.
static void Verteidigung(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Verteidigung";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    var dorf = w.Dorfbewohner().ToList();
    int T = w.Map.TileSize;

    bool Frei(int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
        && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
    Unit Neu(UnitType typ, int besitzer, Vector2 kachel)
    {
        var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
        (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
        return u;
    }
    Vector2 Mitte(Building b) => new Vector2((b.X + b.Width / 2f) * T, (b.Y + b.Height / 2f) * T);
    // Eine freie Kachel, deren Mitte etwa abstand Kacheln von der Mitte des Gebäudes liegt
    Vector2 Kachel(Building b, float abstand) => Enumerable.Range(0, w.Map.Width)
        .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
        .Where(c => Frei((int)c.X, (int)c.Y))
        .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), Mitte(b)) / T - abstand))
        .First();
    string Ziel(Unit u, Unit feind) => u.UnitTarget == feind ? "Angreifer" : u.UnitTarget == null ? $"nichts ({u.State})" : "anderes";

    var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
    var wachen = new List<Unit> { Neu(UnitType.Militia, 0, Kachel(tc, 5)), Neu(UnitType.Militia, 0, Kachel(tc, 5)),
                                  Neu(UnitType.Archer, 0, Kachel(tc, 6)) };
    var laeufer = Neu(UnitType.Militia, 0, Kachel(tc, 5));
    var fern = Neu(UnitType.Militia, 0, Kachel(tc, 24));
    var feind = Neu(UnitType.Militia, 1, Kachel(tc, 4));
    // Die Dorfbewohner stehen untätig herum - verteidigen sollen sie trotzdem nicht
    foreach (var d in dorf)
    {
        d.Job = null;
        d.BuildSite = null;
        d.Path.Clear();
        d.State = UnitState.Idle;
    }

    w.Call("AttackBuilding", new List<Unit> { feind }, tc);
    // Verteidigt wird erst, wenn der Gegner zuschlägt - nicht schon, während er anrückt;
    // sonst liefen die Wachen jedem entgegen, der irgendwo aufs Stadtzentrum zuhält.
    // Ausnahme Sichtkontakt (2026-11-01): wem er in die Sichtweite kam, der greift ihn an.
    var gesehen = new HashSet<Unit>();
    bool zuFrueh = false;
    w.LaufeBis(() =>
    {
        foreach (var u in wachen)
            if (Vector2.Distance(u.Position, feind.Position) <= (u.Core.Stats.VisionRange + 0.5f) * T)
                gesehen.Add(u);
        if (feind.State != UnitState.Attacking && wachen.Any(u => u.UnitTarget == feind && !gesehen.Contains(u)))
            zuFrueh = true;
        return feind.State == UnitState.Attacking;
    }, 40f);
    if (feind.State != UnitState.Attacking)
    {
        verstoesse.Add($"{wer}: Testaufbau - der Gegner kommt nicht ans Stadtzentrum ({feind.State})");
        return;
    }
    if (zuFrueh)
        verstoesse.Add($"{wer}: Wachen, die ihn nie in Sichtweite hatten, greifen an, während der Gegner noch zum Stadtzentrum läuft - erst, wenn er zuschlägt");

    // Ein Soldat mit Laufbefehl bleibt dabei
    w.Waehle(new List<Unit> { laeufer });
    w.Linksklick(w.Map.GridToWorld(Kachel(tc, 14)));
    if (laeufer.State != UnitState.Moving)
        verstoesse.Add($"{wer}: Testaufbau - der Läufer läuft nicht ({laeufer.State})");

    float zeit = w.LaufeBis(() => wachen.All(u => u.UnitTarget == feind), 3f);
    if (!wachen.All(u => u.UnitTarget == feind))
        verstoesse.Add($"{wer}: {zeit:0.0} s nach Beginn des Angriffs aufs Stadtzentrum - untätige Soldaten 5 bis 6 Kacheln davon: {string.Join(", ", wachen.Select(u => Ziel(u, feind)))}; erwartet alle den Angreifer");
    if (laeufer.UnitTarget != null)
        verstoesse.Add($"{wer}: ein Soldat mit Laufbefehl lässt ihn für die Verteidigung fallen");
    if (fern.UnitTarget != null)
        verstoesse.Add($"{wer}: ein Soldat 24 Kacheln vom Stadtzentrum kommt zur Verteidigung");
    if (dorf.Any(d => d.UnitTarget != null))
        verstoesse.Add($"{wer}: {dorf.Count(d => d.UnitTarget != null)} Dorfbewohner verteidigen - nur Soldaten sollen es");

    float kampf = w.LaufeBis(() => !w.Map.Units.Contains(feind), 60f);
    if (w.Map.Units.Contains(feind))
        verstoesse.Add($"{wer}: der Angreifer steht nach {kampf:0} s Verteidigung noch ({feind.Health}/{feind.MaxHealth} LP)");
    if (!w.Map.Buildings.Contains(tc))
        verstoesse.Add($"{wer}: das Stadtzentrum ist gefallen");

    // Zwei Angreifer von zwei Seiten: jeder Verteidiger nimmt den, der ihm am nächsten steht
    Vector2 Naechste(Vector2 wunsch) => Enumerable.Range(0, w.Map.Width)
        .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
        .Where(c => Frei((int)c.X, (int)c.Y))
        .OrderBy(c => Vector2.Distance(c, wunsch))
        .First();
    var feindA = Neu(UnitType.Militia, 1, Naechste(new Vector2(tc.X + tc.Width + 2, tc.Y + 1)));
    var feindB = Neu(UnitType.Militia, 1, Naechste(new Vector2(tc.X + 1, tc.Y + tc.Height + 2)));
    w.Call("AttackBuilding", new List<Unit> { feindA, feindB }, tc);
    w.LaufeBis(() => feindA.State == UnitState.Attacking && feindB.State == UnitState.Attacking, 40f);
    if (feindA.State != UnitState.Attacking || feindB.State != UnitState.Attacking)
        verstoesse.Add($"{wer}: Testaufbau - die zwei Gegner kommen nicht ans Stadtzentrum ({feindA.State}, {feindB.State})");
    else if (Vector2.Distance(feindA.Position, feindB.Position) < 2 * T)
        verstoesse.Add($"{wer}: Testaufbau - die zwei Gegner stehen nur {Vector2.Distance(feindA.Position, feindB.Position):0} px auseinander");
    else
    {
        // Je eine frische Wache dicht neben jedem Angreifer
        var wacheA = Neu(UnitType.Militia, 0, w.Map.WorldToGrid(feindA.Position));
        wacheA.Position = feindA.Position + new Vector2(3, 0);
        var wacheB = Neu(UnitType.Militia, 0, w.Map.WorldToGrid(feindB.Position));
        wacheB.Position = feindB.Position + new Vector2(3, 0);
        w.LaufeBis(() => wacheA.UnitTarget != null && wacheB.UnitTarget != null, 2f);
        string Wer(Unit u) => u.UnitTarget == feindA ? "A" : u.UnitTarget == feindB ? "B" : "nichts";
        if (wacheA.UnitTarget != feindA || wacheB.UnitTarget != feindB)
            verstoesse.Add($"{wer}: zwei Angreifer A und B, je eine Wache daneben - die Wache bei A nimmt {Wer(wacheA)}, die bei B {Wer(wacheB)}; erwartet jede den ihr nächsten");
    }

    // Auf der Gegenseite gilt dasselbe
    var tc2 = w.Map.Buildings.First(b => b.OwnerId == 1 && b.Core.BuildingType == BuildingType.TownCenter);
    var wache2 = Neu(UnitType.Militia, 1, Kachel(tc2, 5));
    var angreifer = Neu(UnitType.Militia, 0, Kachel(tc2, 4));
    w.Call("AttackBuilding", new List<Unit> { angreifer }, tc2);
    w.LaufeBis(() => angreifer.State == UnitState.Attacking, 40f);
    if (angreifer.State != UnitState.Attacking)
        verstoesse.Add($"{wer}: Testaufbau - der eigene Angreifer kommt nicht ans gegnerische Stadtzentrum ({angreifer.State})");
    else
    {
        w.LaufeBis(() => wache2.UnitTarget == angreifer, 3f);
        if (wache2.UnitTarget != angreifer)
            verstoesse.Add($"{wer}: ein untätiger Soldat des Gegners verteidigt sein Stadtzentrum nicht ({Ziel(wache2, angreifer)})");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: drei Wachen greifen nach {zeit:0.0} s an, Läufer, ferner Soldat und Dorfbewohner nicht; Angreifer nach {kampf:0.0} s besiegt; der Gegner verteidigt ebenso");
}

// Auto-Antwort (Nutzer 2026-10-18: "Wenn die Gegner sichtbar sind und sie
// angreifen, sollten meine Soldaten in der Nähe automatisch angreifen, nicht
// nur die, die angegriffen werden"): ein Feind, der eine EIGENE EINHEIT angreift
// (nicht das Stadtzentrum — das wäre K6), wird von den untätigen Soldaten in der
// Nähe von selbst beantwortet. Nur die NÄHEN (6 Kacheln): ein Soldat 12 Kacheln
// entfernt bleibt untätig. Der nahe Soldat steht außerhalb der eigenen Sichtweite (Miliz
// 4 Kacheln) - sonst griffe ihn schon der Sichtkontakt (Gruppe sichtkontakt).
static void AutoAntwort(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Auto-Antwort";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    int T = w.Map.TileSize;

    bool Frei(int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
        && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
    Unit Neu(UnitType typ, int besitzer, Vector2 kachel)
    {
        var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
        (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
        return u;
    }
    // Eine freie Kachel, deren Mitte etwa abstand Kacheln vom Punkt liegt
    Vector2 Kachel(Vector2 punkt, float abstand) => Enumerable.Range(0, w.Map.Width)
        .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
        .Where(c => Frei((int)c.X, (int)c.Y))
        .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), punkt) / T - abstand))
        .First();

    // Weit weg von beiden Stadtzentren (Freiraum), dass K6s TC-Verteidigung
    // nicht mitmischt — nur die Auto-Antwort kann hier Soldaten befehlen.
    if (Freiraum(w, 12f) is not { } mitte)
    {
        verstoesse.Add($"{wer}: Testaufbau - kein Platz 12 Kacheln von beiden Stadtzentren ({w.Map.Width})");
        return;
    }

    var opfer = Neu(UnitType.Militia, 0, Kachel(mitte, 0));            // eigene Einheit
    var angreifer = Neu(UnitType.Militia, 1, Kachel(opfer.Position, 1));   // feindlich, gleich daneben
    var fern = Neu(UnitType.Militia, 0, Kachel(angreifer.Position, 12));  // fern: muss still bleiben

    // Der Feind greift die EIGENE EINHEIT an (kein Stadtzentrum)
    w.Call("AttackUnit", new List<Unit> { angreifer }, opfer);
    w.LaufeBis(() => angreifer.State == UnitState.Attacking, 40f);
    if (angreifer.State != UnitState.Attacking)
    {
        verstoesse.Add($"{wer}: Testaufbau - der Angreifer kommt nicht an ({angreifer.State})");
        return;
    }

    // Nahe Soldat (5 Kacheln, außer Sicht): erst jetzt aufgestellt, wo der Kampf steht -
    // so liegt er sicher zwischen Sichtweite (4) und Antwortradius (6) und greift den
    // Angreifer nur über die Auto-Antwort an
    // (mit kurzem Weg zum Kampf - nicht in einer abgeschlossenen Lichtung)
    var nebenKachel = Enumerable.Range(0, w.Map.Width)
        .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
        .Where(c => Frei((int)c.X, (int)c.Y))
        .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), angreifer.Position) / T - 5f))
        .Take(40)
        .FirstOrDefault(c => w.Map.FindPath(w.Map.GridToWorld(c), angreifer.Position).Count is > 0 and <= 10,
                        Kachel(angreifer.Position, 5));
    var neben = Neu(UnitType.Militia, 0, nebenKachel);
    float abstand = Vector2.Distance(neben.Position, angreifer.Position) / T;
    float zeit = w.LaufeBis(() => neben.UnitTarget == angreifer, 6f);
    if (neben.UnitTarget != angreifer)
        verstoesse.Add($"{wer}: {zeit:0.0} s nach dem Angriff des Feindes auf die eigene Einheit hat der nahe, untätige Soldat ({abstand:0.0} Kacheln) kein Ziel (Ziel={neben.UnitTarget?.Name}, {neben.State}; jetzt {Vector2.Distance(neben.Position, angreifer.Position) / T:0.0} Kacheln, Angreifer {angreifer.State}); erwartet: den Angreifer");

    // Ferner Soldat (12 Kacheln): bleibt ohne Ziel
    w.LaufeBis(() => neben.State == UnitState.Attacking, 10f);
    if (fern.UnitTarget != null)
        verstoesse.Add($"{wer}: der fern Untätige (12 Kacheln) greift den Feind an - nur SOLDATEN IN DER NÄHE (max. 6 Kacheln) dürfen die Auto-Antwort lösen");

    // Wirkung: der Angreifer wird getroffen (LP sinken), nicht nur befohlen
    w.LaufeBis(() => angreifer.Health < angreifer.MaxHealth, 10f);
    if (angreifer.Health >= angreifer.MaxHealth)
        verstoesse.Add($"{wer}: nach Beginn des Kampfes hat der nahe Soldat nicht getroffen (Angreifer {angreifer.Health}/{angreifer.MaxHealth} LP) - die Auto-Antwort zeigt keine Wirkung");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: naher untätiger Soldat ({abstand:0.0} Kacheln, außer Sicht) greift den angreifenden Feind im Kampf um die eigene Einheit von selbst an, trifft auch; 12 Kacheln fern bleibt er ohne Ziel");
}

// Ein Platz (Weltpixel) mindestens 9 Kacheln vom Kartenrand, der von allen Stadtzentren so
// weit wie möglich weg liegt - oder null, wenn er keinem mindestens abstand Kacheln fern ist.
// Auf der 64er-Karte liegt die Mitte nicht immer weit genug von den Startdörfern.
static Vector2? Freiraum(Welt w, float abstand)
{
    int T = w.Map.TileSize;
    var zentren = w.Map.Buildings.Where(b => b.Core.BuildingType == BuildingType.TownCenter)
        .Select(b => new Vector2((b.X + b.Width / 2f) * T, (b.Y + b.Height / 2f) * T)).ToList();
    var best = Enumerable.Range(9, Math.Max(1, w.Map.Width - 18))
        .SelectMany(x => Enumerable.Range(9, Math.Max(1, w.Map.Height - 18)).Select(y => w.Map.GridToWorld(new Vector2(x, y))))
        .MaxBy(p => zentren.Min(z => Vector2.Distance(p, z)));
    return zentren.Min(z => Vector2.Distance(best, z)) >= abstand * T ? best : null;
}

// Sichtkontakt (Nutzer 2026-11-01: "läuft ein Gegnerischer Soldat zu einem eigenen Soldate,
// muss er angegriffen werden. Aktuell scheinen meine Soldaten nichts zu machen und der
// Gegnerisch Soldat läuft einfach vorbei"): ein untätiger Soldat greift jeden feindlichen
// Soldaten an, der ihm in die Sichtweite kommt - im Anmarsch und im Vorbeigehen, nicht erst,
// wenn der zuschlägt. Weiter draußen bleibt er stehen, Dorfbewohner greifen nicht von selbst
// an, ein vorbeigehender feindlicher Dorfbewohner bleibt unbehelligt, einem schnellen Späher
// läuft er nur nach, solange er ihn sieht - und auf der Gegenseite gilt dasselbe.
// Jeder Teil spielt in einer eigenen Welt; passt die Karte nicht (kein offener Platz, kein
// Weg vorbei), wird neu gewürfelt statt rot gemeldet.
static void Sichtkontakt(int karte, List<string> verstoesse)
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
        // Fluchtpunkt 16 bis 24 Kacheln weit, möglichst in Richtung weg: dort sieht der Späher
        // (Sichtweite 7) den Soldaten nicht mehr und kehrt nicht von selbst zurück
        var flucht = FreieKacheln()
            .Where(c => Vector2.Distance(w.Map.GridToWorld(c), jaeger.Position) / T is >= 16f and <= 24f)
            .OrderByDescending(c => Vector2.Dot(Vector2.Normalize(w.Map.GridToWorld(c) - jaeger.Position), weg))
            .Take(30)
            .Where(c => Weg(spaeher.Position, w.Map.GridToWorld(c)) > 0)
            .Select(c => (Vector2?)c)
            .FirstOrDefault();
        if (flucht is not { } ziel)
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
    // stehen. Ohne Sicht von Spieler 1 (LaufeBis), damit der Feind nicht selbst herankommt.
    Teil("Dicht daneben", () =>
    {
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
        Console.WriteLine($"  ok  {wer}: anrückender Feind aus {abstand:0.0} Kacheln angegriffen, vorbeigehender im Vorbeigehen; ferner Soldat, Dorfbewohner und vorbeigehender feindlicher Dorfbewohner bleiben unberührt; Späher-Verfolgung nach {aufgabe:0.0} s aufgegeben; Gegenseite ebenso; dicht daneben getroffen");
}

// Kampfbild (K7, Nutzer 2026-10-11: "wieso wippt der Soldat, wenn er einen gegnerischen
// Dorfbewohner angreift, anstatt wie bei einem Gebäude die Waffe zu schwingen"): wer eine
// Einheit angreift, schlägt zu wie gegen ein Gebäude (IsStriking) und blickt zu ihr.
static void Kampfbild(List<string> verstoesse)
{
    const string wer = "Kampfbild";
    int vorher = verstoesse.Count;
    var w = new Welt();
    var dorf = w.Dorfbewohner().ToList();
    bool Schlaegt(Unit u) => (bool)w.Call("IsStriking", u);
    bool Links(Unit u)
    {
        var m = ((System.Collections.IDictionary)w.Get("_unitMotion"))[u]!;
        return (bool)m.GetType().GetField("FacingLeft")!.GetValue(m)!;
    }
    void Bewegung()
    {
        for (int i = 0; i < 30; i++)
            w.Call("UpdateUnitMotion", 1f / 60f);
    }

    // Eine Miliz und, 20 Pixel links von ihr, ein gegnerischer Dorfbewohner
    var platz = w.FreieKachel(dorf[0], 4);
    var miliz = w.Map.AddUnit(UnitType.Militia, (int)platz.X, (int)platz.Y, 0);
    w.P1.AddUnit(miliz);
    var opfer = w.Map.AddUnit(UnitType.Villager, (int)platz.X, (int)platz.Y, 1);
    w.P2.AddUnit(opfer);
    opfer.Position = miliz.Position - new Vector2(20, 0);

    w.Call("AttackUnit", new List<Unit> { miliz }, opfer);
    w.LaufeBis(() => miliz.State == UnitState.Attacking, 5f);
    if (miliz.State != UnitState.Attacking)
    {
        verstoesse.Add($"{wer}: Testaufbau - die Miliz greift den Dorfbewohner nicht an ({miliz.State})");
        return;
    }
    if (!Schlaegt(miliz))
        verstoesse.Add($"{wer}: die Miliz greift einen Dorfbewohner an - IsStriking ist false, sie wippt statt zuzuschlagen");

    // Blick zum Gegner: erst steht er links, dann rechts von ihr
    opfer.Position = miliz.Position - new Vector2(20, 0);
    miliz.Path.Clear();
    Bewegung();
    if (!Links(miliz))
        verstoesse.Add($"{wer}: der angegriffene Dorfbewohner steht links - die Miliz blickt nach rechts");
    opfer.Position = miliz.Position + new Vector2(20, 0);
    Bewegung();
    if (Links(miliz))
        verstoesse.Add($"{wer}: der angegriffene Dorfbewohner steht rechts - die Miliz blickt nach links");

    // Gegen ein Gebäude wie bisher; untätig oder mit totem Ziel nicht
    var fremd = w.Map.Buildings.First(b => b.OwnerId == 1);
    miliz.UnitTarget = null;
    miliz.AttackTarget = fremd;
    if (!Schlaegt(miliz))
        verstoesse.Add($"{wer}: die Miliz greift ein Gebäude an - IsStriking ist false");
    miliz.AttackTarget = null;
    miliz.UnitTarget = opfer;
    miliz.State = UnitState.Idle;
    if (Schlaegt(miliz))
        verstoesse.Add($"{wer}: eine untätige Miliz mit Ziel - IsStriking ist true");
    miliz.State = UnitState.Attacking;
    opfer.State = UnitState.Dead;
    if (Schlaegt(miliz))
        verstoesse.Add($"{wer}: die Miliz greift einen toten Dorfbewohner an - IsStriking ist true");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Schlagbilder gegen Einheit und Gebäude, nicht untätig oder gegen Tote; Blick zum Gegner links und rechts");
}

// Zielwechsel: ein Soldat bekämpft den ersten Gegner, und wenn der stirbt,
// fällt er automatisch auf den nächsten um, statt untätig zu stehen
// (Nutzer 2026-10-11: „die müssen auch automatisch angegriffen werden.
// Der Soldat darf dann nach dem ersten nicht einfach aufhören solange
// noch Gegner da sind").
static void Zielwechsel(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Zielwechsel";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    var dorf = w.Dorfbewohner().ToList();
    int T = w.Map.TileSize;

    IEnumerable<Vector2> Kacheln() => Enumerable.Range(0, w.Map.Width)
        .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)));
    var start = w.Map.WorldToGrid(dorf[0].Position);
    Unit Neu(UnitType typ, int besitzer, Vector2 kachel)
    {
        var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
        (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
        return u;
    }

    // Der Angreifer (Miliz) steht nah an den Dorfbewohnern (deren Sicht
    /// trägt), A 3 Kacheln weiter, B zwei dahinter in derselben Richtung —
    // alles im 6-Kachel-Umzugsradius und im Dorfbewohner-Sichtfeld, damit
    // beides sichtbar ist.
    var milizPos = w.FreieKachel(dorf[0], 2);
    var aPos = Kacheln()
        .Where(c => c.Y >= 1 && c.Y < w.Map.Height - 1 && c.X >= 1 && c.X < w.Map.Width - 1
                    && w.Map.IsTileVisible((int)c.X, (int)c.Y, 0)
                    && w.Map.IsWalkable((int)c.X, (int)c.Y)
                    && string.IsNullOrEmpty(w.Map.GetTile((int)c.X, (int)c.Y).Building)
                    && Math.Abs(Vector2.Distance(c, milizPos) - 3f) < 1f)
        .OrderBy(c => Vector2.Distance(c, milizPos) - 3f).First();
    var dir = (aPos - milizPos); float len = dir.Length(); dir = len > 0.5f ? dir / len : new Vector2(1, 0);
    var bPos = new Vector2((int)Math.Round(aPos.X + dir.X * 2.5f), (int)Math.Round(aPos.Y + dir.Y * 2.5f));
    var miliz = Neu(UnitType.Militia, 0, milizPos);
    var a = Neu(UnitType.Villager, 1, aPos);
    var b = Neu(UnitType.Villager, 1, bPos);
    // Seit B2 fliehen getroffene Dorfbewohner; mit 1 LP fallen sie beim ersten Treffer, sonst läge B nach der Verfolgung außerhalb der 6 Kacheln von NearestLiveEnemy.
    a.Health = 1;
    b.Health = 1;
    w.Map.UpdateFogOfWarForPlayer(0, w.Map.Units);
    if (!w.Map.IsTileExplored((int)aPos.X, (int)aPos.Y, 0) || !w.Map.IsTileExplored((int)bPos.X, (int)bPos.Y, 0))
    {
        verstoesse.Add($"{wer}: Testaufbau - A oder B nicht sichtbar ({(int)aPos.X},{(int)aPos.Y} / {(int)bPos.X},{(int)bPos.Y})");
        return;
    }

    // A angreifen
    w.Call("AttackUnit", new List<Unit> { miliz }, a);

    // A muss sterben
    float tA = w.LaufeBis(() => a.Health <= 0 || !w.Map.Units.Contains(a), 60f);
    if (a.Health > 0 && w.Map.Units.Contains(a))
    {
        verstoesse.Add($"{wer}: A stirbt nach {tA:0} s nicht (LP {a.Health}/{a.MaxHealth})");
        return;
    }

    // Kurzes Fenster: direkt nach dem Tod von A muss der Angreifer bereits B
    // verfolgen (UnitTarget == B) – kein Idle-Zwischenzustand.
    w.LaufeBis(() => false, 0.5f);
    if (miliz.UnitTarget != b && miliz.State == UnitState.Idle)
        verstoesse.Add($"{wer}: nach Tod von A ist der Soldat untätig statt auf B zu schalten");

    // B muss folgen
    float tB = w.LaufeBis(() => b.Health <= 0 || !w.Map.Units.Contains(b), 60f);
    if (b.Health > 0 && w.Map.Units.Contains(b))
    {
        verstoesse.Add($"{wer}: B stirbt nach {tB:0} s nicht, obwohl der Soldat weiterkämpfen sollte (LP {b.Health}/{b.MaxHealth})");
    }
    else if (verstoesse.Count == vorher)
    {
        Console.WriteLine($"  ok  {wer}: A nach {tA:0} s besiegt, Soldat weicht auf B aus, B nach {tB:0} s ebenfalls besiegt");
    }
}

// Eine statische Methode des Bildschirms (Welt.Call findet nur Instanzmethoden)
static object Statisch(string name, params object[] args)
{
    var m = typeof(RTSGameplayScreen).GetMethods(BindingFlags.NonPublic | BindingFlags.Static)
        .FirstOrDefault(x => x.Name == name && x.GetParameters().Length == args.Length)
        ?? throw new InvalidOperationException(
            $"statische Methode RTSGameplayScreen.{name}({args.Length} Argumente) nicht gefunden - umbenannt?");
    return m.Invoke(null, args);
}

static Unit NeueEinheit(Welt w, UnitType typ, int besitzer, Vector2 kachel)
{
    var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, besitzer);
    (besitzer == 0 ? w.P1 : w.P2).AddUnit(u);
    return u;
}

// Klangbrett (Nutzer 2026-10-11: "die sound effekte sind scheinbar generiert aber noch nicht
// eingebaut"): die Drossel des SoundBoard lässt jedes Geräusch höchstens alle MIN_GAP Sekunden
// zu, jedes für sich, und ein abgelehnter Versuch verschiebt sie nicht. Ohne geladene Datei
// bleibt Play stumm und belegt die Drossel nicht. Ob die Dateien wirklich laden, zeigt der
// Start des Spiels (checks/s_klang.py) - ohne Spielfenster gibt es kein Audiogerät.
static void Klangbrett(List<string> verstoesse)
{
    const string wer = "Klangbrett";
    int vorher = verstoesse.Count;
    var brett = new SoundBoard(new Random(1));

    if (brett.Count("axt") != 0 || brett.Count("gibt es nicht") != 0)
        verstoesse.Add($"{wer}: ohne Laden meldet Count schon Varianten (axt {brett.Count("axt")})");
    if (brett.Play("axt", 1f, 0f, 0.0))
        verstoesse.Add($"{wer}: Play ohne geladene Datei meldet abgespielt");
    if (!brett.Allow("axt", 0.0))
        verstoesse.Add($"{wer}: nach einem stummen Play ist axt gedrosselt - Play darf die Drossel erst nach der Datei befragen");
    if (brett.Allow("axt", 0.03))
        verstoesse.Add($"{wer}: axt 0,03 s nach dem letzten erlaubt - MIN_GAP ist {SoundBoard.MIN_GAP} s");
    if (!brett.Allow("hammer", 0.03))
        verstoesse.Add($"{wer}: hammer 0,03 s nach axt gedrosselt - jedes Geräusch hat seine eigene Drossel");
    // 0,03 wurde abgelehnt: die Drossel zählt weiter ab 0,0, also ist 0,08 erlaubt
    if (!brett.Allow("axt", 0.08))
        verstoesse.Add($"{wer}: axt 0,08 s nach dem letzten erlaubten abgelehnt - verschiebt ein abgelehnter Versuch die Drossel?");
    if (brett.Allow("axt", 0.10))
        verstoesse.Add($"{wer}: axt 0,02 s nach dem letzten erlaubt");

    // Jedes Bild ein Versuch: durch kommt, was MIN_GAP nach dem letzten Durchgelassenen liegt
    var neu = new SoundBoard(new Random(2));
    int durch = 0, soll = 0;
    double letzte = double.NegativeInfinity;
    for (int i = 0; i < 60; i++)
    {
        if (neu.Allow("tod", i / 60.0))
            durch++;
        if (i / 60.0 - letzte >= SoundBoard.MIN_GAP)
        {
            soll++;
            letzte = i / 60.0;
        }
    }
    if (durch != soll)
        verstoesse.Add($"{wer}: bei 60 Versuchen in einer Sekunde kommen {durch} durch, erwartet {soll} (Abstand {SoundBoard.MIN_GAP} s)");

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: ohne Datei stumm, Drossel {SoundBoard.MIN_GAP} s je Geräusch ({soll} je Sekunde), abgelehnte Versuche verschieben sie nicht");
}

// Zoomklang (Nutzer 2026-12-06): „zoomt man in die karte sollte die Lautstärke entsprechend lauter
// werden … Zoomt man ganz raus hört man nur noch 10% der lautstärke“, dann „5% statt 10% wären
// besser“. ZoomLoudness gibt den Faktor:
// ganz nah 1, ganz fern SOUND_ZOOM_FAR, dazwischen je Mausrad-Rastung (fester Zoomfaktor) gleich
// viel - also linear im Logarithmus des Zooms. Dass EmitSound ihn anwendet, prüft
// tools/ollama-agent/checks/zl1_zoomklang.py (ohne Audiogerät hört der Ablauf nichts).
static void Zoomklang(List<string> verstoesse)
{
    const string wer = "Zoomklang";
    int vorher = verstoesse.Count;
    // Nutzer 2026-12-06 erst 10 %, gleich danach „5% statt 10% wären besser“
    const float FERN = 0.05f, SPANNE = 1f - FERN;
    float fern = (float)Welt.Konstante("SOUND_ZOOM_FAR");
    if (Math.Abs(fern - FERN) > 1e-6f)
        verstoesse.Add($"{wer}: SOUND_ZOOM_FAR ist {fern}, gewünscht sind {FERN:P0}");
    float Laut(float zoom, float min, float max) => (float)Statisch("ZoomLoudness", zoom, min, max);
    void Erwarte(string fall, float zoom, float min, float max, float soll)
    {
        float ist = Laut(zoom, min, max);
        if (float.IsNaN(ist) || Math.Abs(ist - soll) > 1e-3f)
            verstoesse.Add($"{wer}: ZoomLoudness({zoom}, {min}, {max}) {fall}: {ist:0.0000}, erwartet {soll:0.0000}");
    }

    // Grenzen wie bis 1080 px Fensterhöhe (MIN_ZOOM 0,5, MAX_ZOOM 4): 8-fach, also drei Verdopplungen
    Erwarte("ganz nah", 4f, 0.5f, 4f, 1f);
    Erwarte("ganz fern", 0.5f, 0.5f, 4f, FERN);
    Erwarte("beim Startzoom 1 (ein Drittel des Wegs)", 1f, 0.5f, 4f, FERN + SPANNE / 3f);
    Erwarte("bei Zoom 2 (zwei Drittel)", 2f, 0.5f, 4f, FERN + SPANNE * 2f / 3f);
    Erwarte("in der logarithmischen Mitte", MathF.Sqrt(2f), 0.5f, 4f, FERN + SPANNE / 2f);
    Erwarte("über dem Maximum", 6f, 0.5f, 4f, 1f);
    Erwarte("unter dem Minimum", 0.3f, 0.5f, 4f, FERN);
    Erwarte("bei Zoom 0", 0f, 0.5f, 4f, FERN);
    // Hohe Fenster: beide Grenzen wachsen mit ZoomScale, der Verlauf bleibt derselbe
    Erwarte("ganz nah bei ZoomScale 2,5", 10f, 1.25f, 10f, 1f);
    Erwarte("ganz fern bei ZoomScale 2,5", 1.25f, 1.25f, 10f, FERN);
    Erwarte("beim Startzoom 2,5 (ZoomScale 2,5)", 2.5f, 1.25f, 10f, FERN + SPANNE / 3f);
    // Ohne Spielraum (Maximum nicht über dem Minimum) bleibt alles voll
    Erwarte("ohne Spielraum", 1f, 2f, 2f, 1f);
    Erwarte("mit vertauschten Grenzen", 1f, 3f, 2f, 1f);

    // Je Mausrad-Rastung (ZOOM_STEP) gleich viel lauter, von ganz fern bis ganz nah
    const float STEP = 1.12f;
    float zoom = 0.5f, alt = Laut(zoom, 0.5f, 4f);
    float schritt = SPANNE * MathF.Log(STEP) / MathF.Log(8f);
    int rasten = 0;
    while (zoom * STEP < 4f)
    {
        zoom *= STEP;
        float neu = Laut(zoom, 0.5f, 4f);
        if (Math.Abs(neu - alt - schritt) > 1e-3f)
        {
            verstoesse.Add($"{wer}: Rastung {rasten + 1} (Zoom {zoom:0.000}) macht {neu - alt:+0.0000;-0.0000} lauter, erwartet {schritt:+0.0000} wie jede Rastung");
            break;
        }
        alt = neu;
        rasten++;
    }

    // Im Bildschirm: bis ans Ende hinein- bzw. herausgezoomt treffen MinZoom und MaxZoom genau
    foreach (var (bw, bh) in new[] { (1280, 768), (4812, 2707) })
    {
        var w = new Welt();
        w.Set("screenBounds", new Rectangle(0, 0, bw, bh));
        w.Set("cameraZoom", 1f);
        var zeiger = new Vector2(bw / 2f, bh / 2f);
        float min = (float)w.Prop("MinZoom"), max = (float)w.Prop("MaxZoom");
        for (int i = 0; i < 60; i++)
            w.Call("ZoomAt", zeiger, STEP);
        float nah = Laut((float)w.Get("cameraZoom"), min, max);
        for (int i = 0; i < 120; i++)
            w.Call("ZoomAt", zeiger, 1f / STEP);
        float weit = Laut((float)w.Get("cameraZoom"), min, max);
        if (Math.Abs(nah - 1f) > 1e-3f || Math.Abs(weit - FERN) > 1e-3f)
            verstoesse.Add($"{wer} {bw}x{bh}: ganz hineingezoomt {nah:0.000}, ganz herausgezoomt {weit:0.000} - erwartet 1 und {FERN}");
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: ganz nah 1, ganz fern {fern}, Startzoom {FERN + SPANNE / 3f:0.00}, {rasten} Rastungen zu je {schritt:+0.000}");
}

// Arbeitsklang: ein arbeitender Dorfbewohner klingt genau dann, wenn sein Werkzeug in der
// Animation aufschlägt (StrikeLanded im Takt von SwingAngle) - der Holzfäller mit der Axt, der
// Bauarbeiter mit dem Hammer; welches Geräusch, hängt an Rohstoff und Quelle (WorkSoundFor).
// Hörweite und Stereo-Lage rechnet SoundMix aus dem Bildausschnitt.
static void Arbeitsklang(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Arbeitsklang";
    int vorher = verstoesse.Count;
    const float DT = 1f / 60f;
    var gathering = AoE.Core.Economy.GatherPhase.Gathering;
    float Rate(string werkzeug)
    {
        const BindingFlags S = BindingFlags.NonPublic | BindingFlags.Static;
        var typ = typeof(RTSGameplayScreen);
        var stile = (System.Collections.IDictionary)(typ.GetField("ToolStyles", S)?.GetValue(null)
            ?? throw new InvalidOperationException("Feld RTSGameplayScreen.ToolStyles nicht gefunden - umbenannt?"));
        var stil = stile[Enum.Parse(typ.GetNestedType("Tool", BindingFlags.NonPublic)!, werkzeug)]!;
        return (float)stil.GetType().GetProperty("Rate")!.GetValue(stil)!;
    }

    if (karte == 1)
    {
        // Der Aufschlag: dort, wo t * rate eine ganze Zahl erreicht
        bool Schlag(float t, float dt, float rate) => (bool)Statisch("StrikeLanded", t, dt, rate);
        if (!Schlag(2.01f, 0.02f, 1f))
            verstoesse.Add($"{wer}: StrikeLanded(2,01; 0,02; 1) ist false - zwischen 1,99 und 2,01 schlägt das Werkzeug auf");
        if (Schlag(2.5f, 0.02f, 1f))
            verstoesse.Add($"{wer}: StrikeLanded(2,5; 0,02; 1) ist true - mitten im Takt schlägt nichts auf");
        if (Schlag(2.01f, 0f, 1f))
            verstoesse.Add($"{wer}: StrikeLanded mit dt 0 ist true");
        if (!Schlag(0.63f, 0.02f, 1.6f))
            verstoesse.Add($"{wer}: StrikeLanded(0,63; 0,02; 1,6) ist false - bei 1,6 Schlägen je Sekunde trifft er bei 0,625 auf");
        foreach (var rate in new[] { 0.9f, 1f, 1.3f, 1.6f })
        {
            const float t0 = 0.37f;
            int zahl = Enumerable.Range(1, 600).Count(i => Schlag(t0 + i * DT, DT, rate));
            int soll = (int)MathF.Floor((t0 + 600 * DT) * rate) - (int)MathF.Floor(t0 * rate);
            if (Math.Abs(zahl - soll) > 1)
                verstoesse.Add($"{wer}: in 10 s bei {rate} Schlägen je Sekunde {zahl} Aufschläge, erwartet {soll}");
        }

        // Hörweite und Lage: Ausschnitt 800 x 600 Weltpixel, Ausklingen über 256 px
        float breite = (float)(typeof(RTSGameplayScreen).GetField("SOUND_PAN_WIDTH", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null)
            ?? throw new InvalidOperationException("Konstante RTSGameplayScreen.SOUND_PAN_WIDTH nicht gefunden - umbenannt?"));
        (float, float) Mix(float x, float y, float x0 = 0, float y0 = 0, float x1 = 800, float y1 = 600)
            => ((float, float))Statisch("SoundMix", new Vector2(x, y), new Vector2(x0, y0), new Vector2(x1, y1), 256f);
        void ErwarteMix(string fall, (float, float) ist, float lautstaerke, float lage)
        {
            if (Math.Abs(ist.Item1 - lautstaerke) > 0.01f || Math.Abs(ist.Item2 - lage) > 0.01f)
                verstoesse.Add($"{wer}: SoundMix {fall}: Lautstärke {ist.Item1:0.00}, Lage {ist.Item2:0.00} - erwartet {lautstaerke:0.00}, {lage:0.00}");
        }
        ErwarteMix("in der Bildmitte", Mix(400, 300), 1f, 0f);
        ErwarteMix("am linken Rand", Mix(0, 300), 1f, -breite);
        ErwarteMix("am rechten Rand", Mix(800, 300), 1f, breite);
        ErwarteMix("halb rechts", Mix(600, 300), 1f, breite / 2f);
        ErwarteMix("128 px rechts neben dem Bild", Mix(928, 300), 0.5f, breite);
        ErwarteMix("128 px über dem Bild", Mix(400, -128), 0.5f, 0f);
        ErwarteMix("schräg vor der Ecke oben links (96 und 72 px)", Mix(-96, -72), 1f - 120f / 256f, -breite);
        ErwarteMix("weit rechts außerhalb", Mix(1100, 300), 0f, breite);
        ErwarteMix("bei einem Ausschnitt ohne Breite", Mix(100, 100, 100, 100, 100, 100), 1f, 0f);
    }

    // Ein Klick sammelt nur an erkundeten Kacheln, und zu Beginn ist kein Baum erkundet -
    // wie bei den Türen sieht dieser Ablauf die ganze Karte
    TileMap.TestNoFog = true;
    try
    {
        var w = new Welt();
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        var log = new List<(string Name, Vector2 Position)>();
        w.Set("SoundLog", log);
        int gesehen = 0;
        bool Laeuft(Unit u)
        {
            var bewegung = (System.Collections.IDictionary)w.Get("_unitMotion");
            if (!bewegung.Contains(u))
                return false;
            var m = bewegung[u]!;
            return (float)m.GetType().GetField("MovingFor")!.GetValue(m)! > 0f;
        }
        // Ein Bild wie in Update: Spiellogik, Bewegung, dann die Werkzeugschläge
        void Bild(Action danach = null)
        {
            w.LaufeBis(() => false, DT);
            w.Call("UpdateUnitMotion", DT);
            w.Call("UpdateWorkSounds", DT);
            danach?.Invoke();
            gesehen = log.Count;
        }
        // Neue Geräusche dieses Bilds mit dem Namen name: Ort bei u und im Takt der Animation?
        int abseits = 0, ausDemTakt = 0;
        void PruefeSchlaege(string name, Unit u, float rate)
        {
            foreach (var e in log.Skip(gesehen).Where(e => e.Name == name))
            {
                if (Vector2.Distance(e.Position, u.Position) > 1f)
                    abseits++;
                float phase = ((float)w.Get("animationTime") + (u.GetHashCode() & 0xFF) / 40f) * rate % 1f;
                if (phase > rate * DT + 0.001f)
                    ausDemTakt++;
            }
        }

        // Ein Holzfäller am nächsten Baum
        var holz = w.Dorfbewohner().First();
        var start = w.Map.WorldToGrid(holz.Position);
        Vector2? baum = null;
        float best = float.MaxValue;
        for (int x = 0; x < w.Map.Width; x++)
            for (int y = 0; y < w.Map.Height; y++)
            {
                var t = w.Map.GetTile(x, y);
                if (t?.ResourceType != Resource.Wood || t.ResourceAmount <= 0)
                    continue;
                float d = Vector2.Distance(start, new Vector2(x, y));
                if (d < best && Enumerable.Range(-1, 3).Any(dx => w.Map.IsWalkable(x + dx, y)))
                {
                    best = d;
                    baum = new Vector2(x, y);
                }
            }
        w.Waehle(new List<Unit> { holz });
        w.Linksklick(w.Map.GridToWorld(baum ?? throw new InvalidOperationException("kein Wald")));
        for (int i = 0; i < 40 * 60 && holz.Job?.Phase != gathering; i++)
            Bild();
        if (holz.Job?.Phase != gathering)
        {
            verstoesse.Add($"{wer}: Testaufbau - der Holzfäller erreicht in 40 s keinen Baum ({holz.State})");
            return;
        }
        float axtRate = Rate("Axe");
        log.Clear();
        gesehen = 0;
        int hackt = 0;
        for (int i = 0; i < 6 * 60; i++)
            Bild(() =>
            {
                if (holz.Job?.Phase == gathering && !Laeuft(holz))
                    hackt++;
                PruefeSchlaege("axt", holz, axtRate);
            });
        int axt = log.Count(e => e.Name == "axt");
        if (hackt < 3 * 60)
            verstoesse.Add($"{wer}: Testaufbau - der Holzfäller hackt in 6 s nur {hackt / 60f:0.0} s");
        else if (Math.Abs(axt - hackt / 60f * axtRate) > 2f)
            verstoesse.Add($"{wer}: der Holzfäller hackt {hackt / 60f:0.0} s bei {axtRate} Schlägen je Sekunde - {axt} Axtschläge zu hören");
        if (log.Any(e => e.Name != "axt"))
            verstoesse.Add($"{wer}: außer dem Holzfäller arbeitet niemand - trotzdem zu hören: {string.Join(", ", log.Where(e => e.Name != "axt").Select(e => e.Name).Distinct())}");

        // Ein Bauarbeiter am Haus; der Holzfäller hört auf
        holz.Job = null;
        holz.Path.Clear();
        holz.State = UnitState.Idle;
        var bauer = w.Dorfbewohner().Skip(1).First();
        w.Waehle(new List<Unit> { bauer });
        var platz = w.Bauplatz(BuildingType.House, bauer, 3);
        w.Call("PlaceBuilding", BuildingType.House, platz);
        var haus = w.Map.Buildings.Last();
        float hammerRate = Rate("Hammer");
        log.Clear();
        gesehen = 0;
        int baut = 0;
        for (int i = 0; i < 90 * 60 && !haus.IsComplete; i++)
            Bild(() =>
            {
                if (bauer.State == UnitState.Building && !Laeuft(bauer))
                    baut++;
                PruefeSchlaege("hammer", bauer, hammerRate);
            });
        int hammer = log.Count(e => e.Name == "hammer");
        if (!haus.IsComplete || baut < 3 * 60)
            verstoesse.Add($"{wer}: Testaufbau - das Haus wird in 90 s nicht fertig oder er baut nur {baut / 60f:0.0} s");
        else if (Math.Abs(hammer - baut / 60f * hammerRate) > 2f)
            verstoesse.Add($"{wer}: der Bauarbeiter baut {baut / 60f:0.0} s bei {hammerRate} Schlägen je Sekunde - {hammer} Hammerschläge zu hören");
        if (log.Any(e => e.Name != "hammer"))
            verstoesse.Add($"{wer}: nur der Bauarbeiter arbeitet - trotzdem zu hören: {string.Join(", ", log.Where(e => e.Name != "hammer").Select(e => e.Name).Distinct())}");
        log.Clear();
        gesehen = 0;
        for (int i = 0; i < 3 * 60; i++)
            Bild();
        if (log.Count > 0)
            verstoesse.Add($"{wer}: das Haus ist fertig, niemand arbeitet - trotzdem zu hören: {string.Join(", ", log.Select(e => e.Name).Distinct())}");
        if (abseits > 0)
            verstoesse.Add($"{wer}: {abseits} Werkzeugschläge erklingen nicht am Platz des Arbeiters");
        if (ausDemTakt > 0)
            verstoesse.Add($"{wer}: {ausDemTakt} Werkzeugschläge nicht im Takt der Animation (Aufschlag am Ende des Takts, animationTime wie in DrawVillager)");

        // Welches Geräusch zu welcher Arbeit (WorkSoundFor)
        var dorf = w.Dorfbewohner().Last();
        var welt = (AoE.Core.Economy.IGatherWorld)w.Get("gatherWorld");
        void ErwarteKlang(Unit u, string arbeit, string soll)
        {
            var ist = (string)w.Call("WorkSoundFor", u);
            if (ist != soll)
                verstoesse.Add($"{wer}: {arbeit} klingt {(ist == null ? "nicht" : $"nach {ist}")}, erwartet {soll ?? "Stille"}");
        }
        Tile Kachel(Func<Tile, bool> passt)
        {
            for (int x = 0; x < w.Map.Width; x++)
                for (int y = 0; y < w.Map.Height; y++)
                    if (w.Map.GetTile(x, y) is { } k && k.ResourceAmount > 0 && passt(k))
                        return k;
            return null;
        }
        dorf.Job = null;
        dorf.State = UnitState.Idle;
        ErwarteKlang(dorf, "ein untätiger Dorfbewohner", null);
        dorf.State = UnitState.Building;
        ErwarteKlang(dorf, "ein Dorfbewohner am Bau", "hammer");
        dorf.State = UnitState.Gathering;
        w.Map.PlantCrop(1, 1, 3);
        foreach (var (fall, rohstoff, quelle, soll) in new (string, Resource, FoodSource?, string)[]
                 {
                     ("Holz", Resource.Wood, null, "axt"), ("Stein", Resource.Stone, null, "spitzhacke"),
                     ("Gold", Resource.Gold, null, "spitzhacke"), ("dem Feld", Resource.Food, FoodSource.Farm, "erde"),
                     ("dem Beerenbusch", Resource.Food, FoodSource.Berries, "rascheln"),
                     ("dem Fischgrund", Resource.Food, FoodSource.Fish, null),
                 })
        {
            var k = Kachel(t => quelle == null ? t.ResourceType == rohstoff : t.Food == quelle);
            if (k == null)
                continue;   // nicht jede Karte hat Beeren oder Fische
            var job = new GatherJob(0, rohstoff, new CorePosition(k.X, k.Y));
            dorf.Job = job;
            ErwarteKlang(dorf, $"der Weg zu {fall}", null);
            job.Arrive(welt);
            if (job.Phase != gathering)
            {
                verstoesse.Add($"{wer}: Testaufbau - an {fall} ({k.X},{k.Y}) beginnt die Sammelphase nicht ({job.Phase})");
                continue;
            }
            ErwarteKlang(dorf, $"die Arbeit an {fall}", soll);
        }
        var miliz = NeueEinheit(w, UnitType.Militia, 0, w.FreieKachel(dorf, 3));
        miliz.State = UnitState.Building;
        ErwarteKlang(miliz, "eine Miliz im Zustand Building", null);

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: {axt} Axtschläge in {hackt / 60f:0.0} s, {hammer} Hammerschläge in {baut / 60f:0.0} s, im Takt und am Platz; danach still; Geräusch je Arbeit stimmt");
    }
    finally
    {
        TileMap.TestNoFog = false;
    }
}

// Kampfklang: jeder Treffer klingt - der Bogen beim Schützen, Hieb (treffer) und Klinge
// (schwert, zwei bewaffnete Nahkämpfer) beim Getroffenen, der Schlag an der Wand (gebaeude)
// beim Angreifer; wer stirbt, fällt hörbar (tod), ein zerstörtes Gebäude stürzt ein (einsturz).
static void Kampfklang(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Kampfklang";
    int vorher = verstoesse.Count;

    // Welches Geräusch ein Treffer macht (UnitHitSound)
    {
        var w0 = new Welt();
        var p = w0.FreieKachel(w0.Dorfbewohner().First(), 4);
        Unit Neu0(UnitType typ, int besitzer) => w0.Map.AddUnit(typ, (int)p.X, (int)p.Y, besitzer);
        var miliz = Neu0(UnitType.Militia, 0);
        var gegner = Neu0(UnitType.Militia, 1);
        var schuetze = Neu0(UnitType.Archer, 0);
        var gegnerSchuetze = Neu0(UnitType.Archer, 1);
        var dorf = Neu0(UnitType.Villager, 1);
        var spaeher = Neu0(UnitType.Scout, 1);
        void ErwarteHieb(string fall, Unit a, Unit z, string soll)
        {
            var ist = (string)Statisch("UnitHitSound", a, z);
            if (ist != soll)
                verstoesse.Add($"{wer}: {fall} klingt nach {ist ?? "nichts"}, erwartet {soll}");
        }
        ErwarteHieb("Miliz gegen Dorfbewohner", miliz, dorf, "treffer");
        ErwarteHieb("Dorfbewohner gegen Miliz", dorf, miliz, "treffer");
        ErwarteHieb("Miliz gegen Miliz", miliz, gegner, "schwert");
        ErwarteHieb("Miliz gegen Späher", miliz, spaeher, "schwert");
        ErwarteHieb("Miliz gegen Bogenschütze", miliz, gegnerSchuetze, "treffer");
        ErwarteHieb("Bogenschütze gegen Miliz", schuetze, gegner, "bogen");
        ErwarteHieb("Bogenschütze gegen Dorfbewohner", schuetze, dorf, "bogen");
    }

    // Ein Zweikampf bis zum Tod von opfer: jeder Treffer - Lebenspunkte sinken - klingt genau
    // einmal nach erwartet, beim Getroffenen (beim Bogen: beim Schützen); opfer fällt einmal
    // hörbar, an seinem Sterbeort. Andere Geräusche als erwartet und tod darf es nicht geben.
    void Zweikampf(string fall, UnitType angreiferTyp, UnitType opferTyp, float abstand, string erwartet)
    {
        var w = new Welt();
        var log = new List<(string Name, Vector2 Position)>();
        w.Set("SoundLog", log);
        var platz = w.FreieKachel(w.Dorfbewohner().First(), 4);
        var angreifer = NeueEinheit(w, angreiferTyp, 0, platz);
        var opfer = NeueEinheit(w, opferTyp, 1, platz);
        opfer.Position = angreifer.Position - new Vector2(abstand, 0);
        w.Call("AttackUnit", new List<Unit> { angreifer }, opfer);

        int treffer = 0, gesehen = 0, abseits = 0;
        int lpA = angreifer.Health, lpO = opfer.Health;
        var sterbeort = opfer.Position;
        w.LaufeBis(() =>
        {
            bool aGetroffen = angreifer.Health < lpA, oGetroffen = opfer.Health < lpO;
            treffer += (aGetroffen ? 1 : 0) + (oGetroffen ? 1 : 0);
            foreach (var e in log.Skip(gesehen).Where(e => e.Name != "tod"))
            {
                // Der Bogen erklingt beim Schützen, Hieb und Klinge beim Getroffenen
                bool passt = e.Name == "bogen"
                    ? Vector2.Distance(e.Position, angreifer.Position) < 2f
                    : (aGetroffen && Vector2.Distance(e.Position, angreifer.Position) < 2f)
                      || (oGetroffen && Vector2.Distance(e.Position, opfer.Position) < 2f);
                if (!passt)
                    abseits++;
            }
            gesehen = log.Count;
            lpA = angreifer.Health;
            lpO = opfer.Health;
            if (w.Map.Units.Contains(opfer))
                sterbeort = opfer.Position;
            return !w.Map.Units.Contains(opfer) || !w.Map.Units.Contains(angreifer);
        }, 90f);

        if (w.Map.Units.Contains(opfer) && w.Map.Units.Contains(angreifer))
        {
            verstoesse.Add($"{wer}, {fall}: Testaufbau - nach 90 s ist keiner gefallen ({angreifer.State}, LP {opfer.Health}/{opfer.MaxHealth})");
            return;
        }
        int gehoert = log.Count(e => e.Name != "tod");
        if (treffer == 0)
            verstoesse.Add($"{wer}, {fall}: Testaufbau - kein Treffer beobachtet");
        if (gehoert != treffer)
            verstoesse.Add($"{wer}, {fall}: {treffer} Treffer, aber {gehoert} Treffergeräusche");
        var fremd = log.Select(e => e.Name).Where(n => n != "tod" && n != erwartet && !(erwartet == "bogen" && n == "treffer")).Distinct().ToList();
        if (fremd.Count > 0)
            verstoesse.Add($"{wer}, {fall}: zu hören ist {string.Join(", ", fremd)}, erwartet {erwartet}");
        if (log.Count(e => e.Name == erwartet) == 0)
            verstoesse.Add($"{wer}, {fall}: kein einziges Mal {erwartet} zu hören");
        if (abseits > 0)
            verstoesse.Add($"{wer}, {fall}: {abseits} Treffergeräusche nicht am richtigen Ort (Bogen beim Schützen, Hiebe beim Getroffenen)");
        var tod = log.Where(e => e.Name == "tod").ToList();
        if (tod.Count != 1)
            verstoesse.Add($"{wer}, {fall}: einer fällt - {tod.Count}-mal tod zu hören, erwartet einmal");
        else if (!w.Map.Units.Contains(opfer) && Vector2.Distance(tod[0].Position, sterbeort) > 2f)
            verstoesse.Add($"{wer}, {fall}: tod erklingt {Vector2.Distance(tod[0].Position, sterbeort):0} px vom Sterbeort");
    }
    Zweikampf("Miliz gegen Dorfbewohner", UnitType.Militia, UnitType.Villager, 20f, "treffer");
    Zweikampf("Miliz gegen Miliz", UnitType.Militia, UnitType.Militia, 20f, "schwert");
    // Der Dorfbewohner wehrt sich und schlägt den Schützen: dort klingt es nach treffer
    Zweikampf("Bogenschütze gegen Dorfbewohner", UnitType.Archer, UnitType.Villager, 3f * 32f, "bogen");

    // Ein Gebäude: der Schlag an der Wand beim Angreifer, beim Bogenschützen der Bogen; das
    // letzte stürzt hörbar ein, in der Mitte seiner Grundfläche
    void Wand(string fall, UnitType typ, bool bisZumEinsturz)
    {
        var w = new Welt();
        var log = new List<(string Name, Vector2 Position)>();
        w.Set("SoundLog", log);
        int T = w.Map.TileSize;
        var dorf0 = w.Dorfbewohner().First();
        var platz = w.Bauplatz(BuildingType.House, dorf0, 6);
        var haus = w.Map.AddBuilding((int)platz.X, (int)platz.Y, "Haus", 1, 2);
        var mitte = new Vector2((haus.X + haus.Width / 2f) * T, (haus.Y + haus.Height / 2f) * T);
        var angreifer = NeueEinheit(w, typ, 0, w.FreieKachel(dorf0, 2));
        if (bisZumEinsturz)
            haus.Health = Math.Min(haus.Health, 12);
        w.Call("AttackBuilding", new List<Unit> { angreifer }, haus);
        string erwartet = typ == UnitType.Archer ? "bogen" : "gebaeude";

        int schlaege = 0, gesehen = 0, abseits = 0, lp = haus.Health;
        float dauer = w.LaufeBis(() =>
        {
            if (haus.Health < lp)
                schlaege++;
            foreach (var e in log.Skip(gesehen).Where(e => e.Name != "einsturz"))
                if (Vector2.Distance(e.Position, angreifer.Position) > 2f)
                    abseits++;
            gesehen = log.Count;
            lp = haus.Health;
            return bisZumEinsturz ? !w.Map.Buildings.Contains(haus) : schlaege >= 3;
        }, 120f);

        if (schlaege == 0 || (bisZumEinsturz && w.Map.Buildings.Contains(haus)))
        {
            verstoesse.Add($"{wer}, {fall}: Testaufbau - nach {dauer:0} s {schlaege} Schläge, Haus {(w.Map.Buildings.Contains(haus) ? "steht" : "fiel")} ({angreifer.State})");
            return;
        }
        int gehoert = log.Count(e => e.Name == erwartet);
        if (gehoert != schlaege)
            verstoesse.Add($"{wer}, {fall}: {schlaege} Schläge ans Haus, aber {gehoert}-mal {erwartet}");
        var fremd = log.Select(e => e.Name).Where(n => n != erwartet && n != "einsturz").Distinct().ToList();
        if (fremd.Count > 0)
            verstoesse.Add($"{wer}, {fall}: zu hören ist {string.Join(", ", fremd)}, erwartet {erwartet}");
        if (abseits > 0)
            verstoesse.Add($"{wer}, {fall}: {abseits} Schläge erklingen nicht beim Angreifer");
        var einsturz = log.Where(e => e.Name == "einsturz").ToList();
        if (!bisZumEinsturz && einsturz.Count > 0)
            verstoesse.Add($"{wer}, {fall}: das Haus steht noch - trotzdem einsturz zu hören");
        if (bisZumEinsturz && einsturz.Count != 1)
            verstoesse.Add($"{wer}, {fall}: das Haus fällt - {einsturz.Count}-mal einsturz zu hören, erwartet einmal");
        else if (bisZumEinsturz && Vector2.Distance(einsturz[0].Position, mitte) > 2f)
            verstoesse.Add($"{wer}, {fall}: einsturz erklingt {Vector2.Distance(einsturz[0].Position, mitte):0} px von der Mitte des Hauses");
    }
    Wand("Miliz gegen Haus", UnitType.Militia, true);
    Wand("Bogenschütze gegen Haus", UnitType.Archer, false);

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: Hieb, Klinge und Bogen je Treffer am richtigen Ort, Schlag an der Wand, je ein tod und einsturz");
}

// ---------------------------------------------------------------------------
// Türweg (T16): die Straße läuft nicht vor der Tür auf, sondern noch unter dem
// Gebäude bis an die Türschwelle. ConnectDoorRoad bridgt die Lücke zwischen dem
// Weg in der Vorderreihe und der Türkachel; DoorRoadRects liefert die Rechtecke,
// die DrawDoorRoad in der Straßenfarbe der erreichten Stufe malt.

static void Tuerweg(int karte, List<string> verstoesse)
{
    var wer = $"Karte {karte}, Türweg";
    int vorher = verstoesse.Count;
    var lief = new List<string>();

    // Zeitaufstieg ohne Bildschirmtakt: nur die reine Logik, keine Wegenetz-Wirkungen
    void aufsteigen(Welt w, Age ziel)
    {
        var p = w.P1;
        int schritte = 0;
        while (p.Ages.Current < ziel && schritte++ < 4)
        {
            p.Resources.Add(Resource.Food, 10000);
            p.Resources.Add(Resource.Wood, 10000);
            p.Resources.Add(Resource.Gold, 10000);
            p.Resources.Add(Resource.Stone, 10000);
            if (!p.Ages.TryStart(p.Resources))
                throw new InvalidOperationException($"Der Aufstieg nach {ziel} ist nicht gestartet");
            if (!p.Ages.Update(1_000_000f))
                throw new InvalidOperationException($"Der Aufstieg nach {ziel} ist nicht fertig geworden");
        }
        if (p.Ages.Current != ziel)
            throw new InvalidOperationException($"Das Zeitalter ist {p.Ages.Current}, erwartet {ziel}");
    }

    // Ein freier 2x2-Hausplatz, dessen Vorderreihe links a und rechts b Kacheln
    // frei und weg-tauglich sind; null, wenn die Karte keinen solchen Grund hat
    (int X, int Y)? hausplatz(Welt w, int links, int rechts)
    {
        for (int y = 3; y + 4 < w.Map.Height; y++)
            for (int x = links; x + rechts + 1 < w.Map.Width; x++)
            {
                if (!w.Map.CanPlaceBuilding(x, y, 2))
                    continue;
                bool frei = true;
                for (int bx = x - links; frei && bx <= x + rechts; bx++)
                {
                    int fr = y + 2;
                    frei = w.Map.CanCarryRoad(bx, fr)
                          && w.Map.GetTile(bx, fr).RoadLevel == 0
                          && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(bx, fr));
                }
                if (frei)
                    return (x, y);
            }
        return null;
    }

    // Ein Haus auf einem freien Platz (im gewünschten Zeitalter); Haus = null, wenn kein freier Grund
    (object Haus, int X, int Y) haus(Welt w, Age zeitalter, int links, int rechts)
    {
        if (hausplatz(w, links, rechts) is not { } p)
            return (null, -1, -1);
        var b = w.Map.AddBuilding(p.X, p.Y, "Haus", 0, 2);
        if (zeitalter != Age.Dark)
            aufsteigen(w, zeitalter);
        return (b, p.X, p.Y);
    }

    // Welche Seite der Tür (+1 / -1) in der Vorderreihe abstand Reihen freie,
    // weg-taugliche Kacheln hat; null, wenn keine
    int? seite(Welt w, int doorCol, int fr, int abstand)
    {
        foreach (var s in new[] { 1, -1 })
        {
            bool frei = true;
            for (int i = 1; frei && i <= abstand; i++)
            {
                int c = doorCol + s * i;
                frei = c >= 0 && c < w.Map.Width
                      && w.Map.CanCarryRoad(c, fr)
                      && w.Map.GetTile(c, fr).RoadLevel == 0
                      && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(c, fr));
            }
            if (frei)
                return s;
        }
        return null;
    }

    // 1) Dunkle Zeit: es gibt gar keine Wege, also auch keine Türwege
    void dunkleZeit()
    {
        var w = new Welt();
        var h = haus(w, Age.Dark, 2, 2);
        if (h.Haus is null)
        {
            Console.WriteLine($"      {wer}: 1) kein freier Hausplatz - übersprungen");
            return;
        }
        lief.Add("1");
        if ((int)w.Call("ConnectDoorRoad", h.Haus) != 0)
            verstoesse.Add($"{wer}: in der Dunklen Zeit baut ConnectDoorRoad Wege aus");
        if (w.Map.GetTile(h.X, h.Y + 2).RoadLevel != 0)
            verstoesse.Add($"{wer}: in der Dunklen Zeit entsteht eine Wegkachel vor dem Haus");
        if (w.Call("DoorRoadOf", h.Haus) != null)
            verstoesse.Add($"{wer}: DoorRoadOf sieht in der Dunklen Zeit eine Tür");
        if (((List<Rectangle>)w.Call("DoorRoadRects")).Count != 0)
            verstoesse.Add($"{wer}: DoorRoadRects liefert in der Dunklen Zeit Rechtecke");
    }

    // 2) Feudalzeit ohne Weg in der Vorderreihe: nichts zu bridgen
    void ohneWeg()
    {
        var w = new Welt();
        var h = haus(w, Age.Feudal, 2, 2);
        if (h.Haus is null)
        {
            Console.WriteLine($"      {wer}: 2) kein freier Hausplatz - übersprungen");
            return;
        }
        lief.Add("2");
        w.Map.CurrentRoadLevel = 1;
        if ((int)w.Call("ConnectDoorRoad", h.Haus) != 0)
            verstoesse.Add($"{wer}: ohne Weg in der Vorderreihe baut ConnectDoorRoad Wege aus");
        if (w.Map.GetTile(h.X, h.Y + 2).RoadLevel != 0)
            verstoesse.Add($"{wer}: ohne Weg in der Vorderreihe entsteht eine Wegkachel");
        if (w.Call("DoorRoadOf", h.Haus) != null)
            verstoesse.Add($"{wer}: DoorRoadOf sieht eine Tür an einem Haus ohne Weg davor");
    }

    // 3) Feudalzeit, Weg vier Spalten neben der Tür: die Lücke wird zur Tür hin ausgeglichen
    void luecke()
    {
        var w = new Welt();
        var h = haus(w, Age.Feudal, 3, 6);
        if (h.Haus is null)
        {
            Console.WriteLine($"      {wer}: 3) kein freier Hausplatz - übersprungen");
            return;
        }
        lief.Add("3");
        w.Map.CurrentRoadLevel = 1;
        int doorCol = (int)w.Call("DoorColumnOf", h.Haus);
        int fr = h.Y + 2;
        int? s = seite(w, doorCol, fr, 4);
        if (s is null)
        {
            Console.WriteLine($"      {wer}: 3) keine freie Reihe neben dem Haus - übersprungen");
            return;
        }
        int roadCol = doorCol + s.Value * 4;
        w.Map.GetTile(roadCol, fr).RoadLevel = 1;
        int count = (int)w.Call("ConnectDoorRoad", h.Haus);
        if (count != 4)
            verstoesse.Add($"{wer}: die Lücke bei Spalte {roadCol} wird zu {count} ausgeglichen (erwartet 4)");
        if (!(bool)w.Call("RoadDrawnAt", doorCol, fr))
            verstoesse.Add($"{wer}: nach dem Ausgleich liegt auf der Türkachel (Spalte {doorCol}) kein Weg");
        if (w.Map.GetTile(doorCol, fr).RoadLevel != 1)
            verstoesse.Add($"{wer}: die Türkachel hat Stufe {w.Map.GetTile(doorCol, fr).RoadLevel}, erwartet 1");
        if (w.Call("DoorRoadOf", h.Haus) is not ValueTuple<Vector2, float> tuple
            || tuple.Item1 != new Vector2(doorCol, fr) || tuple.Item2 <= 0)
            verstoesse.Add($"{wer}: DoorRoadOf zeigt nicht auf die Türkachel oder liefert keine Tiefe");

        // Das Türweg-Rechteck: in der Türspalte, an der Unterkante, Bandbreite wie der Weg
        int ts = w.Map.TileSize;
        var rects = (List<Rectangle>)w.Call("DoorRoadRects");
        var r = rects.FirstOrDefault(rc => rc.Contains(doorCol * ts + ts / 2, fr * ts + 3));
        if (r == default)
            verstoesse.Add($"{wer}: kein Türweg-Rechteck in der Türspalte (Spalte {doorCol})");
        else if (r.Width < 14 || r.Width > 17 || r.Y != fr * ts || r.Height < 8 || r.Height > 16)
            verstoesse.Add($"{wer}: das Türweg-Rechteck ({r.X}, {r.Y}, {r.Width}x{r.Height}) passt nicht in die Türspalte an der Unterkante");
    }

    // 4) Ritterzeit (Stufe 2): der Ausgleich kommt auf Weg-Stufe 2
    void ritterzeit()
    {
        var w = new Welt();
        var h = haus(w, Age.Castle, 3, 6);
        if (h.Haus is null)
        {
            Console.WriteLine($"      {wer}: 4) kein freier Hausplatz - übersprungen");
            return;
        }
        lief.Add("4");
        w.Map.CurrentRoadLevel = 2;
        int doorCol = (int)w.Call("DoorColumnOf", h.Haus);
        int fr = h.Y + 2;
        int? s = seite(w, doorCol, fr, 4);
        if (s is null)
        {
            Console.WriteLine($"      {wer}: 4) keine freie Reihe neben dem Haus - übersprungen");
            return;
        }
        w.Map.GetTile(doorCol + s.Value * 4, fr).RoadLevel = 2;
        int count = (int)w.Call("ConnectDoorRoad", h.Haus);
        if (count != 4)
            verstoesse.Add($"{wer}: Ritterzeit: die Lücke wird zu {count} ausgeglichen (erwartet 4)");
        if (w.Map.GetTile(doorCol, fr).RoadLevel != 2)
            verstoesse.Add($"{wer}: Ritterzeit: die Türkachel hat Stufe {w.Map.GetTile(doorCol, fr).RoadLevel}, erwartet 2");
    }

    // 5) Palisadenmauer: Mauern haben keine Tür, also auch keinen Türweg
    void mauer()
    {
        var w = new Welt();
        if (hausplatz(w, 3, 3) is not { } p)
        {
            Console.WriteLine($"      {wer}: 5) kein freier Bauort - übersprungen");
            return;
        }
        lief.Add("5");
        aufsteigen(w, Age.Feudal);
        w.Map.CurrentRoadLevel = 1;
        var m = w.Map.AddBuilding(p.X, p.Y, "Palisadenmauer", 0, 1);
        int fr = p.Y + 1;
        int? s = seite(w, p.X, fr, 2);
        if (s is null)
        {
            Console.WriteLine($"      {wer}: 5) keine freie Reihe neben der Mauer - übersprungen");
            return;
        }
        w.Map.GetTile(p.X + s.Value * 2, fr).RoadLevel = 1;
        if ((int)w.Call("ConnectDoorRoad", m) != 0)
            verstoesse.Add($"{wer}: an der Palisadenmauer baut ConnectDoorRoad einen Türweg aus");
        if (w.Map.GetTile(p.X, fr).RoadLevel != 0)
            verstoesse.Add($"{wer}: vor der Palisadenmauer liegt plötzlich eine Wegkachel");
    }

    // 6) Tür bereits angeschlossen: ConnectDoorRoad lässt alles wie es ist
    void schonAngeschlossen()
    {
        var w = new Welt();
        var h = haus(w, Age.Feudal, 3, 3);
        if (h.Haus is null)
        {
            Console.WriteLine($"      {wer}: 6) kein freier Hausplatz - übersprungen");
            return;
        }
        lief.Add("6");
        w.Map.CurrentRoadLevel = 1;
        int doorCol = (int)w.Call("DoorColumnOf", h.Haus);
        int fr = h.Y + 2;
        if (!w.Map.CanCarryRoad(doorCol, fr) || w.Map.GetTile(doorCol, fr).RoadLevel != 0)
        {
            Console.WriteLine($"      {wer}: 6) Türkachel nicht frei - übersprungen");
            return;
        }
        w.Map.GetTile(doorCol, fr).RoadLevel = 1;
        if ((int)w.Call("ConnectDoorRoad", h.Haus) != 0)
            verstoesse.Add($"{wer}: ist die Tür schon angeschlossen, baut ConnectDoorRoad trotzdem noch");
        if (!(bool)w.Call("RoadDrawnAt", doorCol, fr))
            verstoesse.Add($"{wer}: die angelegte Türkachel wird nachher nicht als Weg gezeichnet");
    }

    // 7) Distanz: zwölf Spalten liegen noch vor der Tür, dreizehn schon nicht mehr
    void distanz()
    {
        var w12 = new Welt();
        var h = haus(w12, Age.Feudal, 13, 13);
        if (h.Haus is null)
        {
            Console.WriteLine($"      {wer}: 7) keine Reihe für die Distanzprobe - übersprungen");
            return;
        }
        lief.Add("7");
        w12.Map.CurrentRoadLevel = 1;
        int doorCol = (int)w12.Call("DoorColumnOf", h.Haus);
        int fr = h.Y + 2;
        int? s = seite(w12, doorCol, fr, 12);
        if (s is null)
        {
            Console.WriteLine($"      {wer}: 7) keine freie Reihe für die Distanzprobe - übersprungen");
            return;
        }
        w12.Map.GetTile(doorCol + s.Value * 12, fr).RoadLevel = 1;
        int c12 = (int)w12.Call("ConnectDoorRoad", h.Haus);
        if (c12 != 12)
            verstoesse.Add($"{wer}: 12 Spalten Abstand werden zu {c12} ausgeglichen (erwartet 12)");

        var w13 = new Welt();
        var h13 = haus(w13, Age.Feudal, 14, 13);
        if (h13.Haus is null)
        {
            Console.WriteLine($"      {wer}: 7) keine Reihe für die Distanzprobe - übersprungen");
            return;
        }
        w13.Map.CurrentRoadLevel = 1;
        int doorCol13 = (int)w13.Call("DoorColumnOf", h13.Haus);
        int fr3 = h13.Y + 2;
        int? s3 = seite(w13, doorCol13, fr3, 13);
        if (s3 is null)
        {
            Console.WriteLine($"      {wer}: 7) keine freie Reihe für die Distanzprobe - übersprungen");
            return;
        }
        w13.Map.GetTile(doorCol13 + s3.Value * 13, fr3).RoadLevel = 1;
        int c13 = (int)w13.Call("ConnectDoorRoad", h13.Haus);
        if (c13 != 0)
            verstoesse.Add($"{wer}: 13 Spalten Abstand werden trotzdem zu {c13} ausgeglichen (erwartet 0)");
        if (w13.Map.GetTile(doorCol13, fr3).RoadLevel != 0)
            verstoesse.Add($"{wer}: 13 Spalten weiter liegt plötzlich eine Wegkachel an der Tür");
    }

    // 8) Blockade: ein Goldvorkommen unterbricht den Ausgleich
    void blockade()
    {
        var w = new Welt();
        var h = haus(w, Age.Feudal, 3, 6);
        if (h.Haus is null)
        {
            Console.WriteLine($"      {wer}: 8) kein freier Hausplatz - übersprungen");
            return;
        }
        lief.Add("8");
        w.Map.CurrentRoadLevel = 1;
        int doorCol = (int)w.Call("DoorColumnOf", h.Haus);
        int fr = h.Y + 2;
        int? s = seite(w, doorCol, fr, 4);
        if (s is null)
        {
            Console.WriteLine($"      {wer}: 8) keine freie Reihe für die Blockadeprobe - übersprungen");
            return;
        }
        w.Map.GetTile(doorCol + s.Value * 4, fr).RoadLevel = 1;
        w.Map.GetTile(doorCol + s.Value * 2, fr).ResourceType = Resource.Gold;
        int count = (int)w.Call("ConnectDoorRoad", h.Haus);
        if (count != 1)
            verstoesse.Add($"{wer}: die Goldkachel bei Spalte {doorCol + s.Value * 2} unterbricht den Ausgleich, es wurden {count} ausgeglichen (erwartet 1)");
        if (w.Map.GetTile(doorCol, fr).RoadLevel != 0)
            verstoesse.Add($"{wer}: hinter der Goldkachel liegt trotzdem eine Wegkachel an der Tür");
    }

    dunkleZeit();
    ohneWeg();
    luecke();
    ritterzeit();
    mauer();
    schonAngeschlossen();
    distanz();
    blockade();

    if (!lief.Contains("3") && !lief.Contains("4") && !lief.Contains("8"))
    {
        Console.WriteLine($"      {wer}: keine Lückenprobe lief - übersprungen");
        return;
    }
    if (verstoesse.Count == vorher)
        Console.WriteLine($"      {wer}: alle {lief.Count} Pröbungen bestanden ({string.Join(", ", lief)})");
}

// F1 (Gebaeudeschuss): Wachturm und Stadtzentrum schießen auf die nächste sichtbare
// Feindeinheit in Reichweite im Takt von BuildingCombat.BOMBARD_SECONDS - außerhalb
// der Reichweite, an einem unbewaffneten Haus und an einer unvollendeten Baustelle
// bleibt der Gegner unverletzt.
static void Beschuss(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Gebaeudeschuss";
    var w = new Welt();
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    TileMap.TestNoFog = true;
    RTSGameplayScreen.TestBombard = true;   // die Welt baut ohne Beschuss (F1)
    try
    {
        // freie, weit genug von beiden Stadtzentren abliegende Kacheln (die Zentren
        // schießen inzwischen selbst - sie dürfen bei Turm- und Hausprüfungen nicht
        // mitmischen)
        var zentren = w.Map.Buildings
            .Where(b => b.Core.BuildingType == BuildingType.TownCenter)
            .Select(b => new Point(b.X + b.Width / 2, b.Y + b.Height / 2)).ToList();
        bool Frei(int x, int y) => x > 6 && y > 6 && x < w.Map.Width - 7 && y < w.Map.Height - 7
            && w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
            && string.IsNullOrEmpty(t.Building) && t.Food == FoodSource.None
            // eine Kachel Abstand zu jedem Gebäude: kein Opfer steht in einer Grundfläche
            && !w.Map.Buildings.Any(b => x >= b.X - 1 && x <= b.X + b.Width && y >= b.Y - 1 && y <= b.Y + b.Height)
            && zentren.All(z => Math.Max(Math.Abs(x - z.X), Math.Abs(y - z.Y)) >= 14)
            && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
        bool Um(int x, int y, float vonX, float vonY, float min, float max)
        {
            float d = Vector2.Distance(new Vector2(x, y), new Vector2(vonX, vonY));
            return d >= min && d <= max;
        }
        // Rollen-Kachel (Ziele und Zuschauer): begehbar, keine Grundfläche, keine
        // Einheit - das Umland darf Wald sein, die Opfer müssen nicht auf Wiese stehen
        bool Rolle(int x, int y) => x > 3 && y > 3 && x < w.Map.Width - 4 && y < w.Map.Height - 4
            && w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && string.IsNullOrEmpty(t.Building)
            && zentren.All(z => Math.Max(Math.Abs(x - z.X), Math.Abs(y - z.Y)) >= 9)
            && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
        (int, int) Suche(Func<int, int, bool> bedingung)
        {
            for (int x = 7; x < w.Map.Width - 7; x++)
                for (int y = 7; y < w.Map.Height - 7; y++)
                    if (Frei(x, y) && bedingung(x, y))
                        return (x, y);
            return (-1, -1);
        }
        (int, int) RolleSuche(Func<int, int, bool> bedingung)
        {
            for (int x = 7; x < w.Map.Width - 7; x++)
                for (int y = 7; y < w.Map.Height - 7; y++)
                    if (Rolle(x, y) && bedingung(x, y))
                        return (x, y);
            return (-1, -1);
        }
        // Abstände so gewählt, dass sich die Rollen nicht in dieselbe Kachel
        // setzen: Ziel 3..6, Zuschauer 10..13, Haus 15..17, Baustelle 18..20
        // Kacheln vom Turm; die Haus- und Baustellenopfer 2..4 Kacheln "um" ihr
        // Gebäude (drei von der Ecke an) und nie unter 9,5 vom Turm. Ein
        // Turmplatz nach dem nächsten probiert - die Wälder stehen voll.
        var starts = Enumerable.Range(7, w.Map.Width - 14).SelectMany(
            x => Enumerable.Range(7, w.Map.Height - 14).Where(y => Frei(x, y)).Select(y => (x, y))).ToList();
        (int tx, int ty, int ox, int oy, int zx, int zy, int hx, int hy, int hx2, int hy2,
         int bx, int by, int b2x, int b2y) auf = (tx: -1, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0);
        foreach (var (tx0, ty0) in starts)
        {
            float cx = tx0 + 1f, cy = ty0 + 1f;                 // Turmmitte (Grundfläche 2)
            var o = RolleSuche((x, y) => Um(x, y, cx, cy, 3f, 6f));
            var z = RolleSuche((x, y) => Um(x, y, cx, cy, 10f, 13f));
            var h = Suche((x, y) => Um(x, y, cx, cy, 15f, 17f));
            if (h == (-1, -1)) continue;
            var h2 = RolleSuche((x, y) => Um(x, y, h.Item1 + 1f, h.Item2 + 1f, 2f, 4f)
                && Um(x, y, cx, cy, 9.5f, 99f) && Math.Max(Math.Abs(x - h.Item1), Math.Abs(y - h.Item2)) >= 3
                && !(x == z.Item1 && y == z.Item2) && !(x == o.Item1 && y == o.Item2));
            var b = Suche((x, y) => Um(x, y, cx, cy, 18f, 20f));
            if (b == (-1, -1)) continue;
            var b2 = RolleSuche((x, y) => Um(x, y, b.Item1 + 1f, b.Item2 + 1f, 2f, 4f)
                && Um(x, y, cx, cy, 9.5f, 99f) && Math.Max(Math.Abs(x - b.Item1), Math.Abs(y - b.Item2)) >= 3
                && !(x == z.Item1 && y == z.Item2) && !(x == h2.Item1 && y == h2.Item2));
            if (o == (-1, -1) || z == (-1, -1) || h2 == (-1, -1) || b2 == (-1, -1))
                continue;
            auf = (tx0, ty0, o.Item1, o.Item2, z.Item1, z.Item2, h.Item1, h.Item2,
                   h2.Item1, h2.Item2, b.Item1, b.Item2, b2.Item1, b2.Item2);
            break;
        }
        if (auf.tx < 0)
        {
            verstoesse.Add($"{wer}: Testaufbau - kein freier Aufbau fern der Stadtzentren ({w.Map.Width})");
            return;
        }

        var turm = w.Map.AddBuilding(auf.tx, auf.ty, "Wachturm", 0, 2);
        var haus = w.Map.AddBuilding(auf.hx, auf.hy, "Haus", 0, 2);
        var baustelle = w.Map.AddBuilding(auf.bx, auf.by, "Wachturm", 0, 2);
        baustelle.Construction = new AoE.Core.Economy.Construction(600f);   // bleibt unvollendet

        Unit Legen(UnitType typ, int x, int y)
        {
            var u = w.Map.AddUnit(typ, x, y, 1);
            w.P2.AddUnit(u);
            return u;
        }
        var opfer = Legen(UnitType.Militia, auf.ox, auf.oy);
        var zuschauer = Legen(UnitType.Archer, auf.zx, auf.zy);
        var hausopfer = Legen(UnitType.Militia, auf.hx2, auf.hy2);
        var bauopfer = Legen(UnitType.Militia, auf.b2x, auf.b2y);

        int opferLeben = opfer.Health, zuLeben = zuschauer.Health, hausLeben = hausopfer.Health;
        int bauLeben = bauopfer?.Health ?? 0;

        // 1) Der Turm trifft: erster Schlag nach einer Taktlaenge, nicht spaeter als 3,5 s
        float zeit = w.LaufeBis(() => opfer.Health < opferLeben, 3.5f);
        if (opfer.Health >= opferLeben)
        {
            verstoesse.Add($"{wer}: der Wachturm schießt in 3,5 s nicht auf die Miliz in 4 Kacheln");
            return;
        }
        if (zeit < 1.5f)
            verstoesse.Add($"{wer}: erster Treffer nach {zeit:0.0} s - frueher als ein Takt (2 s)");

        // 2) und toetlich: acht Treffer a 5 (40 LP Miliz) - spaetestens nach 20 s tot
        w.LaufeBis(() => opfer.State == UnitState.Dead || !w.Map.Units.Contains(opfer), 20f);
        if (opfer.Health > 0 && w.Map.Units.Contains(opfer))
            verstoesse.Add($"{wer}: die Miliz steht nach 23 s noch ({opfer.Health} LP) - der Turm schießt zu selten");
        if (opfer.State == UnitState.Dead && w.Map.Units.Contains(opfer))
            verstoesse.Add($"{wer}: die tote Miliz wird nicht aus der Einheitenliste geraeumt");

        // 3) Außer Reichweite, am Haus und an der Baustelle: unverletzt
        if (zuschauer.Health != zuLeben)
            verstoesse.Add($"{wer}: der Bogenschuetze in 11 Kacheln hat {zuLeben - zuschauer.Health} LP verloren - Reichweite 8");
        if (hausopfer.Health != hausLeben)
            verstoesse.Add($"{wer}: die Miliz am Haus wurde beschossen - das Haus schießt nicht");
        if (bauopfer != null && bauopfer.Health != bauLeben)
            verstoesse.Add($"{wer}: die Miliz an der Turm-Baustelle wurde beschossen - unfertig schießt nicht");
        _ = haus;

        // 4) Das Stadtzentrum schießt selbst: Miliz 3 Kacheln vom eigenen Startzentrum
        var tc = w.Map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
        int tcx = tc.X + tc.Width / 2, tcy = tc.Y + tc.Height / 2;
        var (nx, ny) = Enumerable.Range(0, w.Map.Width * w.Map.Height)
            .Select(i => (i % w.Map.Width, i / w.Map.Width))
            .Where(p => p.Item1 > 3 && p.Item2 > 3 && p.Item1 < w.Map.Width - 4 && p.Item2 < w.Map.Height - 4
                && w.Map.GetTile(p.Item1, p.Item2) is { } t && w.Map.IsWalkable(p.Item1, p.Item2)
                && string.IsNullOrEmpty(t.Building) && t.ResourceType == null && t.Food == FoodSource.None
                && Vector2.Distance(new Vector2(p.Item1, p.Item2), new Vector2(tcx, tcy)) <= 5f
                && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(p.Item1, p.Item2)))
            .Select(p => (p.Item1, p.Item2))
            .OrderBy(p => Vector2.Distance(new Vector2(p.Item1, p.Item2), new Vector2(tcx, tcy)))
            .FirstOrDefault();
        if (nx == 0 && ny == 0)
        {
            verstoesse.Add($"{wer}: Testaufbau - keine freie Kachel 5 um das Stadtzentrum");
            return;
        }
        var tcopfer = Legen(UnitType.Militia, nx, ny);
        int tcLeben = tcopfer.Health;
        w.LaufeBis(() => tcopfer.Health < tcLeben, 3.5f);
        if (tcopfer.Health >= tcLeben)
            verstoesse.Add($"{wer}: das Stadtzentrum schießt in 3,5 s nicht auf die Miliz in 5 Kacheln");
        else
            Console.WriteLine($"  ok  {wer}: Turm trifft in {zeit:0.0} s, tot in <=23 s; Bogenschuetze, Haus und Baustelle bleiben unverletzt; Stadtzentrum trifft selbst");
    }
    finally
    {
        TileMap.TestNoFog = false;
        RTSGameplayScreen.TestBombard = false;
    }
}
// Landart (Nutzer 2026-11-07): die drei Karten ziehen je eine Landart — Karte 1
// Ägypten (Wüste, Palmen statt Wald, kein Wasser), Karte 2 Wiking (mehr als die
// Hälfte Wasser, Inseln ganz von Wasser umgeben - kein Landweg zwischen den
// Startinseln, nur per Schiff; Rohstoffe und ein Hafenplatz auf jeder Startinsel),
// Karte 3 Europa als Referenz (unverändert). Die Startplätze der Kacheln kommen
// aus den Gebäude-Listen — das private Start-Feld des TileMaps ist nicht sichtbar.
static void Landart(int karte, List<string> verstoesse)
{
    string wer = $"Landart, Karte {karte}";
    int vorher = verstoesse.Count;
    MapStyle style = karte switch { 1 => MapStyle.Egypten, 2 => MapStyle.Wiking, _ => MapStyle.Europa };
    var w = new Welt(MapSize.Test, 1f, style);
    var map = w.Map;
    var alle = Enumerable.Range(0, map.Width * map.Height)
        .Select(i => (i % map.Width, i / map.Width)).ToList();
    int zaehe(Func<Tile, bool> trifft) => alle.Count(p => map.GetTile(p.Item1, p.Item2) is { } t && trifft(t));
    double total = alle.Count;

    Point? tc(int id)
    {
        var b = map.Buildings.FirstOrDefault(x => x.OwnerId == id && x.Core.BuildingType == BuildingType.TownCenter);
        return b == null ? null : new Point(b.X + b.Width / 2, b.Y + b.Height / 2);
    }
    var tc1 = tc(0);
    var tc2 = tc(1);
    if (tc1 == null || tc2 == null)
    {
        verstoesse.Add($"{wer}: nicht beide Stadtzentren vorhanden (Spieler 1: {tc1}, Spieler 2: {tc2})");
        return;
    }

    int sand = zaehe(t => t.Type == TileType.Sand);
    int wasser = zaehe(t => t.Type == TileType.Water);
    int wiese = zaehe(t => t.Type == TileType.Grassland);
    int wald = zaehe(t => t.Type == TileType.Forest);
    int schafe = zaehe(t => t.Food == FoodSource.Sheep);
    int fisch = zaehe(t => t.Food == FoodSource.Fish);

    // Beide Stadtzentren standen bei der Erzeugung auf Land (G15: der Bodentyp der
    // Kachel vor dem Bau — die Kachel unter dem fertigen TC ist selbst nicht mehr „bebaubar“)
    foreach (var (name, p) in new[] { ("Spieler 1", tc1), ("Spieler 2", tc2) })
    {
        var t = map.GetTile(p.Value.X, p.Value.Y);
        if (t == null || t.GroundType == TileType.Water)
            verstoesse.Add($"{wer}: das Stadtzentrum von {name} ({p}) stand bei der Erzeugung auf Wasser (Boden: {t?.GroundType})");
    }

    switch (style)
    {
        case MapStyle.Egypten:
            // Oasen (Nutzer 2026-11-07: „auf der Egypt Karte sollte in der nähe von
            // Palmen auch meist etwas Wasser sein“, „und um das wasser etwas mehr grün
            // drum herum“): Wasser in der Wüste, Palmen meist am Ufer, Wiese rund um
            // das Wasser.
            if (wasser <= 0)
                verstoesse.Add($"{wer}: Ägypten hat kein Wasser (erwartet: Oasen in der Nähe der Palmen)");
            if (sand < total * 0.4)
                verstoesse.Add($"{wer}: Ägypten hat nur {sand} Sandkacheln ({sand / total:P0}, erwartet mindestens 40 %)");
            if (wald == 0)
                verstoesse.Add($"{wer}: Ägypten hat keinen Wald (Palmen)");
            if (schafe == 0)
                verstoesse.Add($"{wer}: Ägypten hat keine Schafe (Nahrung)");
            // mehr grün um das Wasser: kein Sand direkt am Wasser — statt einer
            // Sandlippe eine zweikacheln dicke Wiese (TileMap.AddGreenBanks). Tiefe
            // Seemitte ist erlaubt, sie grenzt an Wasser, nicht an Land.
            // Palmen meist am Wasser: mindestens die Hälfte der Palmenhaine (zusammenhängende
            // Wälderkacheln) steht in 6 Kacheln am Wasser.
            int sandAmUfer = 0;
            var waldkacheln = alle.Where(p => map.GetTile(p.Item1, p.Item2) is { Type: TileType.Forest }).ToList();
            int haine = 0, haineAmWasser = 0;
            var besucht = new HashSet<(int, int)>();
            foreach (var start in waldkacheln)
            {
                if (!besucht.Add(start)) continue;
                var warte = new Queue<(int, int)>(new[] { start });
                bool nahWasser = false;
                while (warte.Count > 0 && !nahWasser)
                {
                    var (x, y) = warte.Dequeue();
                    for (int dx = -6; dx <= 6 && !nahWasser; dx++)
                        for (int dy = -6; dy <= 6; dy++)
                            if (map.GetTile(x + dx, y + dy) is { Type: TileType.Water }) { nahWasser = true; break; }
                    if (nahWasser) continue;
                    for (int dx = -1; dx <= 1; dx++)
                        for (int dy = -1; dy <= 1; dy++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            if (waldkacheln.Contains((x + dx, y + dy)) && besucht.Add((x + dx, y + dy)))
                                warte.Enqueue((x + dx, y + dy));
                        }
                }
                haine++;
                if (nahWasser) haineAmWasser++;
            }
            foreach (var (x, y) in alle)
            {
                if (map.GetTile(x, y) is not { Type: TileType.Water }) continue;
                for (int dx = -1; dx <= 1 && sandAmUfer == 0; dx++)
                    for (int dy = -1; dy <= 1; dy++)
                    {
                        if (dx == 0 && dy == 0) continue;
                        if (map.GetTile(x + dx, y + dy) is { Type: TileType.Sand }) { sandAmUfer++; break; }
                    }
            }
            if (sandAmUfer > 0)
                verstoesse.Add($"{wer}: Sand direkt am Wasser in Ägypten ({sandAmUfer} Wasserkacheln berühren Sand, erwartet: grünes Oasenufer)");
            if (haine > 0 && haineAmWasser < (haine + 1) / 2)
                verstoesse.Add($"{wer}: zu wenige Palmen stehen am Wasser ({haineAmWasser} von {haine} Hainen in 6 Kacheln am Wasser, erwartet die Hälfte oder mehr)");
            break;
        case MapStyle.Wiking:
            if (wasser < total * 0.5)
                verstoesse.Add($"{wer}: Wiking hat nur {wasser} Wasserkacheln ({wasser / total:P0}, erwartet mindestens 50 % — die Karte soll überwiegend Wasser sein)");
            if (wiese + sand < total * 0.15)
                verstoesse.Add($"{wer}: Wiking hat nur {wiese + sand} Landkacheln (Wiese+Sand, {(wiese + sand) / total:P0}) — zu wenig Land für die Inseln");
            if (wald == 0)
                verstoesse.Add($"{wer}: Wiking hat keinen Wald");
            if (fisch == 0)
                verstoesse.Add($"{wer}: Wiking hat keinen Fisch an der Küste");
            // Inseln (Nutzer 2026-11-07: „Die Inseln müssen da komplett von Wasser umgeben sein und
            // man wird nur mit booten von einer zur nächsten insel kommen“): die Startinseln sind
            // verschiedene Landmassen, am Kartenrand liegt nur Wasser
            int insel1 = map.LandRegion(tc1.Value.X, tc1.Value.Y);
            int insel2 = map.LandRegion(tc2.Value.X, tc2.Value.Y);
            if (insel1 == 0 || insel2 == 0)
                verstoesse.Add($"{wer}: ein Stadtzentrum steht auf keiner Landmasse (Insel 1: {insel1}, Insel 2: {insel2})");
            else if (insel1 == insel2)
                verstoesse.Add($"{wer}: beide Stadtzentren stehen auf derselben Landmasse ({insel1}) - es gibt einen Landweg, die Inseln sind nicht von Wasser getrennt");
            // Inselzahl je Menügröße (Nutzer 2026-11-07: „die Anzahl inseln würde ich so zwischen
            // 4-12 halten“, „12 nur bei der grössten Karte“, „10 bei den anderen beiden“) - je
            // Größe drei frische Karten im 16:9-Format, gezählt werden alle Landmassen
            foreach (var groesse in new[] { MapSize.Standard, MapSize.Continent, MapSize.World })
            {
                int hoechstens = groesse == MapSize.World ? 12 : 10;
                var (bw, bh) = MapSizes.Dimensions(groesse, 16f / 9f);
                var zahlen = new List<int>();
                for (int n = 0; n < 3; n++)
                {
                    var probe = new TileMap(bw, bh, 32, MapSettings.ForStyle(MapStyle.Wiking, groesse), MapStyle.Wiking);
                    var inseln = new HashSet<int>();
                    for (int x = 0; x < bw; x++)
                        for (int y = 0; y < bh; y++)
                            if (probe.LandRegion(x, y) is var r && r != 0) inseln.Add(r);
                    zahlen.Add(inseln.Count);
                }
                if (zahlen.Any(z => z < 4 || z > hoechstens))
                    verstoesse.Add($"{wer}: {groesse} ({bw}x{bh}) hat {string.Join(", ", zahlen)} Inseln, erwartet 4 bis {hoechstens}");
                else
                    Console.WriteLine($"     Inseln {groesse} {bw}x{bh}: {string.Join(", ", zahlen)}");
            }
            // Tiere (Nutzer 2026-11-07: „achte darauf das auf den inseln nicht zu viele Tiere sind“):
            // je Landkachel höchstens 1,3-mal so viele wie auf Europa - je drei Standardkarten
            {
                var (sw, sh) = MapSizes.Dimensions(MapSize.Standard, 16f / 9f);
                (double Dichte, string Text) Tiere(MapStyle stil)
                {
                    int tiere = 0, land = 0;
                    var arten = new Dictionary<FoodSource, int>();
                    for (int n = 0; n < 3; n++)
                    {
                        var probe = new TileMap(sw, sh, 32, MapSettings.ForStyle(stil, MapSize.Standard), stil);
                        for (int x = 0; x < sw; x++)
                            for (int y = 0; y < sh; y++)
                            {
                                var kt = probe.GetTile(x, y);
                                if (kt.Type != TileType.Water) land++;
                                if (kt.Food is FoodSource.Sheep or FoodSource.Deer or FoodSource.Boar or FoodSource.Rabbit
                                    or FoodSource.Bear or FoodSource.Wolf)
                                {
                                    tiere++;
                                    arten[kt.Food] = arten.GetValueOrDefault(kt.Food) + 1;
                                }
                            }
                    }
                    double d = tiere * 1000.0 / Math.Max(1, land);
                    return (d, $"{d:0.0} je 1000 Landkacheln ({string.Join(", ", arten.OrderBy(a => a.Key.ToString()).Select(a => $"{a.Key} {a.Value / 3.0:0}"))} je Karte)");
                }
                var europa = Tiere(MapStyle.Europa);
                var wiking = Tiere(MapStyle.Wiking);
                if (wiking.Dichte > europa.Dichte * 1.3)
                    verstoesse.Add($"{wer}: zu viele Tiere auf den Inseln - Wiking {wiking.Text}, Europa {europa.Text}");
                else
                    Console.WriteLine($"     Tiere Wiking {wiking.Text}; Europa {europa.Text}");
            }
            int randLand = alle.Count(q => (q.Item1 == 0 || q.Item2 == 0 || q.Item1 == map.Width - 1 || q.Item2 == map.Height - 1)
                                           && map.GetTile(q.Item1, q.Item2) is { Type: not TileType.Water });
            if (randLand > 0)
                verstoesse.Add($"{wer}: {randLand} Landkacheln am Kartenrand - die Inseln sollen ganz von Wasser umgeben sein");
            // Jede Startinsel trägt Holz, Stein und Gold und hat einen Hafenplatz am Ufer
            foreach (var (name, insel, mitte) in new[] { ("Spieler 1", insel1, tc1.Value), ("Spieler 2", insel2, tc2.Value) })
            {
                if (insel == 0) continue;
                foreach (var (rohstoff, art) in new[] { ("Holz", TileType.Forest), ("Stein", TileType.Mountain), ("Gold", TileType.GoldMine) })
                {
                    if (!alle.Any(q => map.GetTile(q.Item1, q.Item2) is { } kt && kt.Type == art && map.LandRegion(q.Item1, q.Item2) == insel))
                    {
                        verstoesse.Add($"{wer}: auf der Startinsel von {name} gibt es kein {rohstoff}");
                        // Textbild der Startinsel: . Wasser, g Wiese, s Sand, W Wald, M Stein, G Gold, T Stadtzentrum
                        var zeilen = new List<string>();
                        for (int y = Math.Max(0, mitte.Y - 12); y <= Math.Min(map.Height - 1, mitte.Y + 12); y++)
                            zeilen.Add(new string(Enumerable.Range(Math.Max(0, mitte.X - 12), Math.Min(map.Width - 1, mitte.X + 12) - Math.Max(0, mitte.X - 12) + 1)
                                .Select(x => map.GetTile(x, y) is not { } kt ? ' ' : !string.IsNullOrEmpty(kt.Building) ? 'T'
                                    : kt.Type switch { TileType.Water => '.', TileType.Grassland => 'g', TileType.Sand => 's', TileType.Forest => 'W', TileType.Mountain => 'M', TileType.GoldMine => 'G', _ => '?' })
                                .ToArray()));
                        Console.WriteLine($"     Startinsel {name} um {mitte}:\n       " + string.Join("\n       ", zeilen));
                    }
                }
                bool hafen = false;
                for (int x = mitte.X - 26; x <= mitte.X + 26 && !hafen; x++)
                    for (int y = mitte.Y - 26; y <= mitte.Y + 26 && !hafen; y++)
                        if (map.CanPlaceDock(x, y, 3)
                            && Enumerable.Range(0, 3).Any(i => map.IsWalkable(x + i, y - 1) && map.LandRegion(x + i, y - 1) == insel
                                                              || map.IsWalkable(x + i, y + 3) && map.LandRegion(x + i, y + 3) == insel
                                                              || map.IsWalkable(x - 1, y + i) && map.LandRegion(x - 1, y + i) == insel
                                                              || map.IsWalkable(x + 3, y + i) && map.LandRegion(x + 3, y + i) == insel))
                            hafen = true;
                if (!hafen)
                    verstoesse.Add($"{wer}: an der Startinsel von {name} ist kein Platz für einen Hafen");
            }
            break;
        default: // Europa bleibt die Referenz: überwiegend Wiese, Wald und Schafe da
            if (wiese < total * 0.5)
                verstoesse.Add($"{wer}: Europa hat nur {wiese} Wiesenkacheln ({wiese / total:P0}, erwartet mindestens 50 %)");
            if (wald == 0)
                verstoesse.Add($"{wer}: die Europa-Referenz hat keinen Wald");
            if (schafe == 0)
                verstoesse.Add($"{wer}: die Europa-Referenz hat keine Schafe");
            break;
    }

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: {MapStyles.Name(style)} — Sand {sand / total:P0}, Wasser {wasser / total:P0}, Wiese {wiese / total:P0}, Wald {wald}, Schafe {schafe}, Fisch {fisch}");
}

// B1 (Nutzer 2026-11-08: „Dorfbewohner hören auf zu Arbeiten nach einem Angriff.
// Dorfbewohner sollten flüchten nicht angreifen da sie keine Krieger sind. Ist der
// Angriff vorbei müssen sie wieder die Arbeit aufnehmen wo sie vorher dran waren und
// das selbständig.“): ein von einer feindlichen Einheit getroffener Dorfbewohner flieht
// statt sich zu wehren, merkt sich seine Baustelle, kehrt nach dem Angriff von selbst
// zu ihr zurück — und ein neuer Befehl beendet die Flucht und die gemerkte Arbeit.
static void Flucht(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Flucht";
    int vorher = verstoesse.Count;
    var w = new Welt();
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    int T = w.Map.TileSize;

    var frei = (int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
        && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y));
    var freie = () => Enumerable.Range(0, w.Map.Width)
        .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
        .Where(c => frei((int)c.X, (int)c.Y));
    var neu = (UnitType typ, Vector2 kachel) =>
    {
        var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, 0);
        u.TargetPosition = u.Position;
        u.State = UnitState.Idle;
        w.P1.AddUnit(u);
        return u;
    };
    var neuFoe = (UnitType typ, Vector2 kachel) =>
    {
        var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, 1);
        u.TargetPosition = u.Position;
        u.State = UnitState.Idle;
        w.P2.AddUnit(u);
        return u;
    };
    // wie im Spiel rechnet auch der Gegner seine Sicht von seiner Basis aus
    void lauf(Func<bool> bedingung, float sekunden)
        => w.LaufeBis(() => { w.Map.UpdateFogOfWarForPlayer(1, w.Map.Units); return bedingung(); }, sekunden);

    // CanPlace verlangt erkannte Kacheln (IsTileExplored) — im Freiraum liegt
    // Nebel, also aus (wie Anlegen und Jagd); danach wieder an
    TileMap.TestNoFog = true;
    try
    {
        // Freiraum weit von beiden Startdörfern, damit K6 und die Dorfsicht nicht mitmischen
        if (Freiraum(w, 12f) is not { } start)
        {
            Console.WriteLine($"      {wer}: kein Platz 12 Kacheln von den Startdörfern - übersprungen");
            return;   // keine Karte mit offenem Platz — überspringen
        }
        var dorf = neu(UnitType.Villager, freie()
            .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(c), start)).First());

        // Eine Baustelle für den Dorfbewohner
        var hausPlatz = freie()
            .Where(c => Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) >= 2f * T && Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) <= 6f * T)
            .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(c), dorf.Position))
            .Select(c => (Vector2?)c)
            .FirstOrDefault(c => c != null && (bool)w.Call("CanPlace", BuildingType.House, c.Value));
        if (hausPlatz == null)
        {
            Console.WriteLine($"      {wer}: kein Haus-Bauplatz 2–6 Kacheln frei - übersprungen");
            return;   // kein Bauplatz in der Nähe — überspringen
        }
        w.Waehle(new List<Unit> { dorf });
        w.Call("PlaceBuilding", BuildingType.House, hausPlatz.Value);
        var haus = w.Map.Buildings.Last(b => b.OwnerId == 0);
        lauf(() => dorf.State == UnitState.Building, 20f);
        if (dorf.State != UnitState.Building)
        {
            string hud = (string)w.Get("hudMessage") ?? "";
            bool gebaut = w.Map.Buildings.Any(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.House);
            Console.WriteLine($"      {wer}: [DIAG] kein Bau: dorf {dorf.State} @ {w.Map.WorldToGrid(dorf.Position)}, Haus vorhanden? {gebaut}, HUD „{hud}“");
            verstoesse.Add($"{wer}: der Dorfbewohner beginnt in 20 s nicht zu bauen ({dorf.State}) - Aufbau nicht möglich");
            return;
        }

        // Der Angreifer läuft aus 3 Kacheln auf den Bausoldaten zu
        var angreiferKachel = freie()
            .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) / T - 3))
            .Select(c => (Vector2?)c)
            .FirstOrDefault(c => c != null && w.Map.FindPath(w.Map.GridToWorld(c.Value), dorf.Position).Count > 0);
        if (angreiferKachel == null)
        {
            Console.WriteLine($"      {wer}: kein Angreifer-Platz mit Weg zum Bausoldaten - übersprungen");
            return;   // kein Anmarschweg — überspringen
        }
        var angreifer = neuFoe(UnitType.Militia, angreiferKachel.Value);
        w.Call("AttackUnit", new List<Unit> { angreifer }, dorf);
        if (angreifer.UnitTarget != dorf)
        {
            Console.WriteLine($"      {wer}: kein Anmarschweg für den Angreifer - übersprungen");
            return;   // kein Anmarschweg — überspringen
        }
        // Der Treffer und die Flucht müssen im selben Bild gemessen werden:
        // ist die Bedrohung vorbei, nimmt der Dorfbewohner die Arbeit von selbst
        // wieder auf (und das ist ja genau, was der Nutzer will)
        lauf(() => dorf.Health < dorf.MaxHealth && (bool)w.Call("IsFleeing", dorf), 30f);
        if (dorf.Health >= dorf.MaxHealth)
        {
            verstoesse.Add($"{wer}: der Dorfbewohner wird in 30 s nicht getroffen (Angreifer {angreifer.State} @ {w.Map.WorldToGrid(angreifer.Position)})");
            return;
        }
        if (!(bool)w.Call("IsFleeing", dorf))
        {
            string hud = (string)w.Get("hudMessage") ?? "";
            Console.WriteLine($"      {wer}: [DIAG] nach dem Treffer: dorf {dorf.State} @ {w.Map.WorldToGrid(dorf.Position)}, ResumeSite {(dorf.ResumeSite != null ? "gesetzt" : "leer")}, angreifer {angreifer.State} @ {w.Map.WorldToGrid(angreifer.Position)} (Ziel {angreifer.UnitTarget?.Name ?? "leer"}), HUD „{hud}“");
            verstoesse.Add($"{wer}: nach dem Treffer flieht der Dorfbewohner nicht ({dorf.State}, Ziel {dorf.UnitTarget?.Name})");
            return;
        }
        if (dorf.UnitTarget != null)
            verstoesse.Add($"{wer}: der fliehende Dorfbewohner wehrt sich ({dorf.UnitTarget?.Name}) - er ist kein Krieger");
        if (dorf.Job != null || dorf.BuildSite != null)
            verstoesse.Add($"{wer}: der fliehende Dorfbewohner hat noch einen Auftrag (Job {dorf.Job?.Resource}, Baustelle {haus.Construction.Progress:P0})");
        if (dorf.ResumeSite != haus)
            verstoesse.Add($"{wer}: die Arbeit ist nicht gemerkt (ResumeSite {(dorf.ResumeSite != null ? "gesetzt" : "leer")})");
        if (dorf.Path.Count > 0 && Vector2.Dot(dorf.TargetPosition - dorf.Position, dorf.Position - angreifer.Position) < 0f)
            verstoesse.Add($"{wer}: der Fluchtpunkt ({w.Map.WorldToGrid(dorf.TargetPosition)}) liegt nicht weg vom Angreifer ({w.Map.WorldToGrid(angreifer.Position)})");
        Console.WriteLine($"  ok  {wer}: der getroffene Dorfbewohner flieht statt zu kämpfen und merkt sich das Bau-Haus");

        // 2) Ist der Angreifer tot, geht die Arbeit von selbst weiter, wo sie stand
        //    (die Flucht hält, solange die Bedroht-Prüfung der Flucht-Logik sie hält)
        w.Call("DestroyUnit", angreifer);
        lauf(() => dorf.BuildSite == haus || dorf.Job != null, 30f);
        if (dorf.BuildSite != haus && dorf.Job == null)
            verstoesse.Add($"{wer}: nach dem Angriff kehrt der Dorfbewohner nicht von selbst zu seiner Arbeit zurück ({dorf.State})");
        else if ((bool)w.Call("IsFleeing", dorf))
            verstoesse.Add($"{wer}: der Flucht-Zustand bleibt nach der Rückkehr an die Arbeit hängen");
        else
            Console.WriteLine($"  ok  {wer}: ist der Angreifer tot, kehrt der Dorfbewohner von selbst zum Haus zurück ({dorf.State})");

        // 4) Zweiter Angriff: die Flucht beginnt wieder — und ein neuer Befehl beendet sie
        var angreifer2Kachel = freie()
            .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) / T - 3))
            .Select(c => (Vector2?)c)
            .FirstOrDefault(c => c != null && w.Map.FindPath(w.Map.GridToWorld(c.Value), dorf.Position).Count > 0);
        if (angreifer2Kachel == null)
        {
            Console.WriteLine($"      {wer}: kein zweiter Angreifer-Platz mit Weg - übersprungen");
            return;   // kein Anmarschweg — überspringen
        }
        var angreifer2 = neuFoe(UnitType.Militia, angreifer2Kachel.Value);
        w.Call("AttackUnit", new List<Unit> { angreifer2 }, dorf);
        if (angreifer2.UnitTarget == dorf)
        {
            int hpVorher = dorf.Health;   // vom ersten Angriff her unter Maximalwert
            lauf(() => dorf.Health < hpVorher && (bool)w.Call("IsFleeing", dorf), 30f);
            if (dorf.Health >= hpVorher)
            {
                Console.WriteLine($"      {wer}: zweiter Angreifer trifft in 30 s nicht ({angreifer2.State} @ {w.Map.WorldToGrid(angreifer2.Position)}) - übersprungen");
                return;   // Angreifer kam nicht heran — überspringen
            }
            if ((bool)w.Call("IsFleeing", dorf))
            {
                var ziel = freie()
                    .Where(c => Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) >= 5f * T && Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) <= 9f * T)
                    .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), dorf.Position) / T - 7))
                    .Select(c => (Vector2?)c)
                    .FirstOrDefault(c => c != null && w.Map.FindPath(dorf.Position, w.Map.GridToWorld(c.Value)).Count > 0);
                if (ziel != null)
                {
                    w.Call("IssueCommand", 0, new List<Unit> { dorf }, ziel.Value);
                    if ((bool)w.Call("IsFleeing", dorf))
                        verstoesse.Add($"{wer}: der neue Laufbefehl beendet die Flucht nicht ({dorf.State})");
                    if (dorf.BuildSite != null || dorf.ResumeSite != null)
                        verstoesse.Add($"{wer}: die gemerkte Arbeit überlebt den neuen Befehl (Baustelle {(dorf.BuildSite != null ? "gesetzt" : "leer")})");
                    else if (dorf.Path.Count > 0)
                        Console.WriteLine($"  ok  {wer}: ein neuer Befehl beendet die Flucht, der Dorfbewohner gehorcht ({dorf.State})");
                }
            }
            else
            {
                Console.WriteLine($"      {wer}: [DIAG] 2. Treffer: dorf {dorf.State} @ {w.Map.WorldToGrid(dorf.Position)} (HP {dorf.Health}/{dorf.MaxHealth}, BuildSite {(dorf.BuildSite != null ? "gesetzt" : "leer")}, ResumeSite {(dorf.ResumeSite != null ? "gesetzt" : "leer")}); angreifer2 {angreifer2.State} @ {w.Map.WorldToGrid(angreifer2.Position)} (Ziel {angreifer2.UnitTarget?.Name ?? "leer"})");
                verstoesse.Add($"{wer}: beim zweiten Treffer flieht der Dorfbewohner nicht ({dorf.State})");
            }
        }
        w.Call("DestroyUnit", angreifer2);

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: alles nach Nutzerwille (2026-11-08)");
    }
    finally
    {
        TileMap.TestNoFog = false;
    }
}

// B2 (Nutzer 2026-11-08: „wenn ein oder mehrere Dorfbewohner ausgewählt ist und man ein
// Transportschiff anklickt, soll nicht das Schiff ausgewählt werden sondern die Dorfbewohner
// sollen an board gehen. Nur wenn keine Dorfbewohner ausgewählt sind, kann das Schiff mit
// links klick ausgewählt werden.“): Linksklick aufs eigene Transportschiff — mit
// ausgewählten Landeinheiten steigen sie ein, ohne Auswahl wird das Schiff gewählt.
static void Schiffsklick(List<string> verstoesse)
{
    string wer = "Schiffsklick";
    int vorher = verstoesse.Count;
    var w = new Welt(MapSize.Standard, 1f, MapStyle.Wiking);
    var map = w.Map;
    int T = map.TileSize;
    w.Set("screenBounds", new Rectangle(0, 0, map.Width * T, map.Height * T));
    w.Set("cameraZoom", 1f);
    w.Set("cameraPosition", Vector2.Zero);
    foreach (var r in new[] { Resource.Food, Resource.Wood, Resource.Gold, Resource.Stone })
        w.P1.Resources.Add(r, 20000);
    var ages = (AgeProgress)typeof(Player).GetProperty("Ages")!.GetValue(w.P1)!;
    ages.TryStart(w.P1.Resources);
    ages.Update(1000f);
    TileMap.TestNoFog = true;
    try
    {
        // Hafen und Dorfbewohner auf der Startinsel (wie Anlegen): auf einer fremden
        // Insel kämen die Bausoldaten nie an; Raubtiere in der Nähe töten sie (wie Anlegen)
        var tcB = map.Buildings.First(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.TownCenter);
        var tcPos = new Point(tcB.X + tcB.Width / 2, tcB.Y + tcB.Height / 2);
        var insel = map.LandRegion(tcPos.X, tcPos.Y);
        var raubtiere = (int x, int y) =>
        {
            for (int dx = -12; dx <= 12; dx++)
                for (int dy = -12; dy <= 12; dy++)
                    if (map.IsLivePredator(x + dx, y + dy))
                        return true;
            return false;
        };
        var hafenKandidaten = new List<Point>();
        for (int x = 0; x < map.Width; x++)
            for (int y = 0; y < map.Height; y++)
            {
                if (map.LandRegion(x, y) != insel || !map.IsWalkable(x, y))
                    continue;
                if (Math.Max(Math.Abs(x - tcPos.X), Math.Abs(y - tcPos.Y)) > 20)
                    continue;
                if (raubtiere(x, y))
                    continue;
                if (!(bool)w.Call("CanPlace", BuildingType.Dock, new Vector2(x, y)))
                    continue;
                hafenKandidaten.Add(new Point(x, y));
            }
        hafenKandidaten.Sort((a, b) =>
            Math.Max(Math.Abs(a.X - tcPos.X), Math.Abs(a.Y - tcPos.Y)).CompareTo(
            Math.Max(Math.Abs(b.X - tcPos.X), Math.Abs(b.Y - tcPos.Y))));
        Point? hafenKachel = hafenKandidaten.FirstOrDefault() is { } hk ? hk : null;
        if (hafenKachel == null)
        {
            verstoesse.Add($"{wer}: kein Hafen-Platz auf der Startinsel");
            return;
        }
        var dorf = w.Dorfbewohner()
            .Where(u => u.OwnerId == 0
                && map.LandRegion((int)map.WorldToGrid(u.Position).X, (int)map.WorldToGrid(u.Position).Y) == insel)
            .OrderBy(u => Vector2.Distance(u.Position, new Vector2(hafenKachel.Value.X * T, hafenKachel.Value.Y * T)))
            .Take(2).ToList();
        if (dorf.Count < 2)
        {
            Console.WriteLine($"      {wer}: nicht genug Dorfbewohner auf der Startinsel - übersprungen");
            return;
        }
        w.Waehle(dorf);
        if (!(bool)w.Call("PlaceBuildingFor", 0, BuildingType.Dock, new Vector2(hafenKachel.Value.X, hafenKachel.Value.Y), dorf))
        {
            verstoesse.Add($"{wer}: der Hafen lässt sich nicht bauen");
            return;
        }
        var hafenB = map.Buildings.Last(b => b.OwnerId == 0 && b.Core.BuildingType == BuildingType.Dock);
        w.LaufeBis(() => hafenB.IsComplete, 90f);
        if (!hafenB.IsComplete)
        {
            verstoesse.Add($"{wer}: der Hafen ist nach 90 s nicht fertig");
            return;
        }
        if (!(bool)w.Call("TrainSoldierForOwner", 0, hafenB, UnitType.TransportShip))
        {
            verstoesse.Add($"{wer}: das Transportschiff lässt sich nicht ausbilden");
            return;
        }
        w.LaufeBis(() => map.Units.Any(u => u.Type == UnitType.TransportShip && u.OwnerId == 0), 60f);
        var schiff = map.Units.LastOrDefault(u => u.Type == UnitType.TransportShip && u.OwnerId == 0);
        if (schiff == null)
        {
            verstoesse.Add($"{wer}: das Transportschiff erscheint nicht");
            return;
        }

        // 1) Dorfbewohner auswählen und links aufs Schiff klicken: er steigt ein,
        //    die Auswahl bleibt beim Dorfbewohner (nicht das Schiff)
        var schiffK = map.WorldToGrid(schiff.Position);
        Point? dorfKachel = null;
        for (int x = 0; x < map.Width && dorfKachel == null; x++)
            for (int y = 0; y < map.Height && dorfKachel == null; y++)
            {
                if (map.LandRegion(x, y) != insel || !map.IsWalkable(x, y))
                    continue;
                if (map.GetTile(x, y) is not { ResourceType: null, Building: null })
                    continue;
                if (map.Units.Any(u => !u.IsShip && map.WorldToGrid(u.Position) == new Vector2(x, y)))
                    continue;
                float dist = Math.Max(Math.Abs(x - schiffK.X), Math.Abs(y - schiffK.Y));
                if (dist < 3f || dist > 6f)
                    continue;
                dorfKachel = new Point(x, y);
            }
        if (dorfKachel == null)
        {
            verstoesse.Add($"{wer}: kein Landkacheln-Ring 3–6 Kacheln um das Schiff gefunden");
            return;
        }
        var d = map.AddUnit(UnitType.Villager, dorfKachel.Value.X, dorfKachel.Value.Y, 0);
        w.P1.AddUnit(d);
        w.Waehle(new List<Unit> { d });
        w.Linksklick(schiff.Position);
        var auswahl1 = w.Auswahl();
        if (auswahl1.Count != 1 || auswahl1[0] != d)
            verstoesse.Add($"{wer}: Linksklick aufs Schiff mit Dorfbewohner-Auswahl wählt das Schiff aus ({auswahl1.Count} in der Auswahl)");
        if (d.BoardShip != schiff)
            verstoesse.Add($"{wer}: der Dorfbewohner geht nicht an Bord (BoardShip {(d.BoardShip != null ? "gesetzt" : "leer")})");
        w.LaufeBis(() => schiff.Passengers.Contains(d), 120f);
        if (!schiff.Passengers.Contains(d))
            verstoesse.Add($"{wer}: nach dem Linksklick ist der Dorfbewohner in 120 s nicht an Bord ({d.State})");
        else
            Console.WriteLine($"  ok  {wer}: Linksklick aufs Schiff mit Dorfbewohner-Auswahl = an Bord gehen, die Auswahl bleibt beim Dorfbewohner");

        // 2) Ohne Auswahl: Linksklick aufs Schiff wählt es aus
        w.Waehle(new List<Unit>());
        w.Linksklick(schiff.Position);
        var auswahl2 = w.Auswahl();
        if (auswahl2.Count != 1 || auswahl2[0] != schiff)
            verstoesse.Add($"{wer}: ohne Auswahl wählt der Linksklick das Schiff nicht aus ({auswahl2.Count} in der Auswahl)");
        else
            Console.WriteLine($"  ok  {wer}: ohne Auswahl wählt der Linksklick das Schiff aus");

        if (verstoesse.Count == vorher)
            Console.WriteLine($"  ok  {wer}: alles nach Nutzerwille (2026-11-08)");
    }
    finally
    {
        TileMap.TestNoFog = false;
    }
}

// B3 (Nutzer 2026-11-08: „Wählt man zum Beispiel Bogenschützen aus und es ist mehr als
// einer ausgewählt müssten sie immer sich in Formation bewegen und sich hinstellen. Der
// Zielpunkt ist nur der Zentrum der Aufstellung. Das Gleich gilt für alle Arten von
// Soldaten.“): zwei oder mehr Soldaten stellen sich bei einem Laufbefehl um den
// angeklickten Punkt auf (Nahkämpfer vorn, Schützen dahinter, Reiter an den Flanken,
// eine Kachel frei zwischen den Nachbarn, MITTE der Aufstellung auf dem Punkt) und
// marschieren im Gleichschritt. Ein einzelner Soldat läuft exakt auf den Punkt,
// eine gemischte Auswahl stellt nur die Soldaten auf.
static void FormationMarsch(int karte, List<string> verstoesse)
{
    string wer = $"Karte {karte}, Formation";
    int vorher = verstoesse.Count;
    Welt w = null;
    int T = 0;

    var frei = (int x, int y) => w.Map.GetTile(x, y) is { } t && w.Map.IsWalkable(x, y) && t.ResourceType == null
        && string.IsNullOrEmpty(t.Building) && !w.Map.Units.Any(u => w.Map.WorldToGrid(u.Position) == new Vector2(x, y))
        // keine fremden Einheiten in der Nähe: sonst greifen sie die Aufstellung an
        // und ein Laufbefehl wird zum Angriffsbefehl (Karte 2, 2026-11-08)
        && w.Map.Units.All(u => u.OwnerId == 0 || Vector2.Distance(w.Map.GridToWorld(new Vector2(x, y)), u.Position) >= 12f * T);
    var freie = () => Enumerable.Range(0, w.Map.Width)
        .SelectMany(x => Enumerable.Range(0, w.Map.Height).Select(y => new Vector2(x, y)))
        .Where(c => frei((int)c.X, (int)c.Y));
    var neu = (UnitType typ, Vector2 kachel) =>
    {
        var u = w.Map.AddUnit(typ, (int)kachel.X, (int)kachel.Y, 0);
        u.TargetPosition = u.Position;
        u.State = UnitState.Idle;
        w.P1.AddUnit(u);
        return u;
    };

    // Raum für die Aufstellung um einen Punkt (5 Einheiten, Schrittweite 2, PickTile-
    // Suchradius 3): 7×7 Kacheln begehbar und ohne Gebäude — eine Engstelle, Wasser oder
    // ein Haus verschöbe Plätze auf Ausweichkacheln (PickTile-Vertrag), und „vorn/hinten“
    // zu messen würde Kartenlotterie.
    bool raumFrei(Vector2 c)
    {
        for (int dx = -3; dx <= 3; dx++)
            for (int dy = -3; dy <= 3; dy++)
            {
                int x = (int)c.X + dx, y = (int)c.Y + dy;
                if (x < 0 || y < 0 || x >= w.Map.Width || y >= w.Map.Height || !w.Map.IsWalkable(x, y))
                    return false;
            }
        return true;
    }
    // Rohstoffe und Wild in diesem Raum abräumen, statt eine von Natur aus leere Fläche zu
    // suchen: die gibt es auf den wenigsten Karten (2026-11-15 liefen so 6 von 9 Karten gar
    // nicht, ein Lauf prüfte nichts und war grün). Wild muss weg, weil ein Klick neben ein
    // Reh ein Jagdbefehl ist (PredatorAt sieht die Nachbarkacheln) statt ein Laufbefehl.
    void raeume(Vector2 c)
    {
        for (int dx = -3; dx <= 3; dx++)
            for (int dy = -3; dy <= 3; dy++)
                if (w.Map.GetTile((int)c.X + dx, (int)c.Y + dy) is { } t
                    && (t.ResourceType != null || t.Food != FoodSource.None))
                {
                    w.Map.ClearResourceAndRemoveSheep(t);
                    t.Food = FoodSource.None;
                }
        w.Map.RebuildWildAnimals();
    }

    // Die Karten sind zufällig: passt eine nicht (kein offener Platz fern der Startdörfer,
    // kein erreichbarer Punkt mit Raum), wird neu gewürfelt wie in Sichtkontakt — ein Lauf,
    // der nichts prüft, darf nicht grün sein.
    Vector2 start = default;
    Vector2? ziel = null;
    List<Vector2> staellchen = null;
    for (int versuch = 0; versuch < 10 && ziel == null; versuch++)
    {
        w = new Welt();
        w.Set("cameraZoom", 1f);
        w.Set("cameraPosition", Vector2.Zero);
        T = w.Map.TileSize;
        if (Freiraum(w, 12f) is not { } platz)
            continue;
        var anfang = freie()
            .Where(c => Vector2.Distance(w.Map.GridToWorld(c), platz) >= 2f * T && Vector2.Distance(w.Map.GridToWorld(c), platz) <= 5f * T)
            .OrderBy(c => Vector2.Distance(w.Map.GridToWorld(c), platz))
            .ToList();
        if (anfang.Count < 6)
            continue;
        var punkt = freie()
            .Where(c => Vector2.Distance(w.Map.GridToWorld(c), platz) >= 5f * T && Vector2.Distance(w.Map.GridToWorld(c), platz) <= 12f * T
                        && raumFrei(c))
            .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), platz) / T - 8))
            .Select(c => (Vector2?)c)
            .FirstOrDefault(c => c != null && w.Map.FindPath(platz, w.Map.GridToWorld(c.Value)).Count > 0);
        if (punkt == null)
            continue;
        start = platz;
        staellchen = anfang;
        ziel = punkt;
    }
    if (ziel == null)
    {
        verstoesse.Add($"{wer}: auf 10 Zufallskarten kein Platz für die Aufstellung (offener Platz, sechs Startkacheln, erreichbarer Punkt mit 7×7 Kacheln Raum) — nichts geprüft");
        return;
    }
    raeume(ziel.Value);
    var zielWelt = w.Map.GridToWorld(ziel.Value);

    // 1) Zwei Nahkämpfer + ein Bogenschütze: Aufstellung um den Punkt, Schütze hinten,
    //    eine Kachel frei zwischen den Nachbarn, im Gleichschritt
    var m1 = neu(UnitType.Militia, staellchen[0]);
    var m2 = neu(UnitType.SpearMan, staellchen[1]);
    var a1 = neu(UnitType.Archer, staellchen[2]);
    w.Waehle(new List<Unit> { m1, m2, a1 });
    w.Linksklick(zielWelt);

    var tz = new (Unit s, Vector2 z)[]
    {
        (m1, w.Map.WorldToGrid(m1.TargetPosition)),
        (m2, w.Map.WorldToGrid(m2.TargetPosition)),
        (a1, w.Map.WorldToGrid(a1.TargetPosition)),
    };
    if (tz.Select(t => (t.z.X, t.z.Y)).Distinct().Count() != 3)
        verstoesse.Add($"{wer}: die drei Soldaten zielen auf dieselbe Kachel - keine Aufstellung ({string.Join(" / ", tz.Select(t => t.z))})");
    float mx = tz.Average(t => t.z.X), my = tz.Average(t => t.z.Y);
    if (Math.Abs(mx - ziel.Value.X) > 1.5f || Math.Abs(my - ziel.Value.Y) > 1.5f)
        verstoesse.Add($"{wer}: die Mitte der Aufstellung ({mx:0.#}, {my:0.#}) liegt nicht auf dem angeklickten Punkt ({ziel.Value})");
    // Blickrichtung: vom Startschwerpunkt zum Punkt (wie im Code). Vorn = +Blick:
    // die Nahkämpfer führen, der Bogenschütze schließt hinten ab.
    var f = Vector2.Normalize(zielWelt - (m1.Position + m2.Position + a1.Position) / 3f);
    float dotA = Vector2.Dot(tz[2].z - ziel.Value, f);
    float dotM1 = Vector2.Dot(tz[0].z - ziel.Value, f);
    float dotM2 = Vector2.Dot(tz[1].z - ziel.Value, f);
    if (dotA >= 0f)
        verstoesse.Add($"{wer}: der Bogenschütze ({tz[2].z}) schließt nicht hinten ab (Blick {f}, vorne {dotM1:0.##}/{dotM2:0.##})");
    if (dotM1 <= 0f || dotM2 <= 0f)
        verstoesse.Add($"{wer}: die Nahkämpfer ({tz[0].z} / {tz[1].z}) führen nicht vorn (Blick {f})");
    if (Math.Max(Math.Abs(tz[0].z.X - tz[1].z.X), Math.Abs(tz[0].z.Y - tz[1].z.Y)) < 2)
        verstoesse.Add($"{wer}: die beiden Nahkämpfer stehen nebeneinander ({tz[0].z} / {tz[1].z}) - eine Kachel soll frei sein");
    foreach (var (s, z) in tz)
    {
        if (s.State != UnitState.Moving && s.State != UnitState.Idle)
            verstoesse.Add($"{wer}: {s.Name} im unerwarteten Zustand {s.State}");
        if (s.Path.Count == 0)
            verstoesse.Add($"{wer}: {s.Name} hat keinen Weg zur Aufstellung");
    }
    var faktoren = (System.Collections.IDictionary)w.Get("_marchFactor");
    foreach (var (s, _) in tz.Where(t => t.s.Path.Count > 0))
    {
        if (!faktoren.Contains(s))
            verstoesse.Add($"{wer}: kein Marsch-Faktor (Gleichschritt) für {s.Name}");
        else
        {
            float mar = (float)faktoren[s];
            if (mar < 0.25f - 0.001f || mar > 1f + 0.001f)
                verstoesse.Add($"{wer}: der Marsch-Faktor {mar:0.00} für {s.Name} liegt nicht in 0.25–1");
        }
    }
    w.LaufeBis(() => tz.All(t => t.s.State == UnitState.Idle || Vector2.Distance(t.s.Position, t.s.TargetPosition) < T / 2f), 60f);
    foreach (var (s, z) in tz)
        if (s.State == UnitState.Moving && Vector2.Distance(s.Position, s.TargetPosition) > T / 2f)
            verstoesse.Add($"{wer}: {s.Name} kommt in 60 s nicht am Aufstellungsplatz an");

    // Die Aufstellungsgruppe rückt aus: ihre Figuren decken den Zielpunkt, und
    // ein Klick darauf würde die Auswahl (Unit-Auswahl) treffen statt ein Befehl
    // zu sein; außerdem greifen sie in der Nähe wandernde Gegner an
    foreach (var alt in new[] { m1, m2, a1 })
        w.Call("DestroyUnit", alt);

    // 2) Ein einzelner Soldat läuft auf den Punkt (das bleibt, wie der Nutzer es will)
    var solo = neu(UnitType.Militia, staellchen[3]);
    w.Waehle(new List<Unit> { solo });
    w.Linksklick(zielWelt);
    if (Vector2.Distance(solo.TargetPosition, zielWelt) > 1.5f * T)
    {
        Console.WriteLine($"      {wer}: [DIAG] solo: Zustand {solo.State}, Ziel {w.Map.WorldToGrid(solo.TargetPosition)}, Start {w.Map.WorldToGrid(solo.Position)}; Auswahl {string.Join(",", w.Auswahl().Select(u => u.Name))}; m1 {w.Map.WorldToGrid(m1.Position)}/{m1.State}, m2 {w.Map.WorldToGrid(m2.Position)}/{m2.State}, a1 {w.Map.WorldToGrid(a1.Position)}/{a1.State}; Ziel-Punkt {ziel.Value}");
        verstoesse.Add($"{wer}: ein einzelner Soldat zielt nicht auf den Punkt ({w.Map.WorldToGrid(solo.TargetPosition)} statt {ziel.Value})");
    }
    else
        Console.WriteLine($"  ok  {wer}: zwei Nahkämpfer + Bogenschütze stellen sich um den Punkt auf (Mitte auf dem Punkt, Schütze hinten, Abstand, Gleichschritt), ein einzelner zielt drauf");
    w.Call("DestroyUnit", solo);   // sonst deckt seine Figur den Punkt für den nächsten Klick

    // 3) Gemischte Auswahl: die Soldaten stellen sich auf, der Dorfbewohner läuft auf den Punkt
    var bau = neu(UnitType.Villager, staellchen[4]);
    var sm = neu(UnitType.Militia, staellchen[5]);
    var sa = neu(UnitType.Archer, staellchen[0]);
    w.Waehle(new List<Unit> { bau, sm, sa });
    w.Linksklick(zielWelt);
    var tsm = w.Map.WorldToGrid(sm.TargetPosition);
    var tsa = w.Map.WorldToGrid(sa.TargetPosition);
    if ((tsm.X, tsm.Y) == (tsa.X, tsa.Y))
        verstoesse.Add($"{wer}: in der gemischten Auswahl zielen die beiden Soldaten auf dieselbe Kachel ({tsm})");
    if (Vector2.Distance(bau.TargetPosition, zielWelt) > 1.5f * T)
        verstoesse.Add($"{wer}: der Dorfbewohner in der gemischten Auswahl zielt nicht auf den Punkt ({w.Map.WorldToGrid(bau.TargetPosition)})");
    else
        Console.WriteLine($"  ok  {wer}: in der gemischten Auswahl stellen sich die Soldaten auf, der Dorfbewohner läuft auf den Punkt");

    // 4) Formation wählbar (Nutzer 2026-11-15: „…soll man verschiedene Formationen
    //    auswählen können, für Verteidigung und für Angriff“): zwei oder mehr
    //    Soldaten in der Auswahl zeigen in der Leiste „Angriff“ und „Verteidigung“;
    //    der Klick wählt die Aufstellung des nächsten Marsches — Angriff: Nahkämpfer
    //    vorn, Schützen hinten (wie bisher); Verteidigung: Schusslinie vorn, Schild
    //    hinten. Ein einzelner Soldat marschiert auf den Punkt — und zeigt keine Reihe.
    w.Set("screenBounds", new Rectangle(0, 0, 2406, 1353));
    raeume(ziel.Value);   // Wild kann in den Fällen 1–3 herangewandert sein
    foreach (var alt in new[] { bau, sm, sa })
        w.Call("DestroyUnit", alt);

    var f1 = neu(UnitType.Militia, staellchen[1]);
    var f2 = neu(UnitType.SpearMan, staellchen[2]);
    var f3 = neu(UnitType.Militia, staellchen[3]);
    var g1 = neu(UnitType.Archer, staellchen[4]);
    var g2 = neu(UnitType.Archer, staellchen[5]);

    w.Waehle(new List<Unit> { f1, f2, f3, g1, g2 });
    w.Call("LayoutButtons");
    var angTaste = w.Tasten().FirstOrDefault(t => t.Label == "Angriff");
    var verTaste = w.Tasten().FirstOrDefault(t => t.Label == "Verteidigung");
    if (angTaste.Label == null || verTaste.Label == null)
        verstoesse.Add($"{wer}: mit 3 Soldaten + 2 Bogenschützen keine Formationstasten in der Leiste (da: {string.Join(" ", w.Tasten().Select(t => t.Label))})");

    // ein einzelner Soldat stellt nicht auf und zeigt keine Formationstasten
    var eins = neu(UnitType.Militia, staellchen[0]);
    w.Waehle(new List<Unit> { eins });
    w.Call("LayoutButtons");
    if (w.Tasten().Any(t => t.Label is "Angriff" or "Verteidigung"))
        verstoesse.Add($"{wer}: Formationstasten bei nur einem Soldaten in der Auswahl - nur zwei oder mehr stellen auf");

    w.Waehle(new List<Unit> { f1, f2, f3, g1, g2 });
    w.Call("LayoutButtons");
    angTaste = w.Tasten().FirstOrDefault(t => t.Label == "Angriff");
    verTaste = w.Tasten().FirstOrDefault(t => t.Label == "Verteidigung");
    if (angTaste.Label == null || verTaste.Label == null)
        verstoesse.Add($"{wer}: mit 3 Soldaten + 2 Bogenschützen keine Formationstasten in der Leiste (da: {string.Join(" ", w.Tasten().Select(t => t.Label))})");

    // Blickrichtung wie in FormArmyMove: Schwerpunkt zum Klick
    (float Nah, float Fern) Dots(Vector2 zielRef)
    {
        var centroid = (f1.Position + f2.Position + f3.Position + g1.Position + g2.Position) / 5f;
        var f = Vector2.Normalize(zielRef - centroid);
        float Dot(Unit u) => Vector2.Dot(w.Map.WorldToGrid(u.TargetPosition) - w.Map.WorldToGrid(zielRef), f);
        float nah = Math.Min(Dot(f1), Math.Min(Dot(f2), Dot(f3)));
        float fern = Math.Max(Dot(g1), Dot(g2));
        return (nah, fern);
    }

    // Angriff (Standard): Klick auf die Taste, dann marschieren — Nahkämpfer vorn,
    // Schützen hinten, die Mitte der Aufstellung auf dem Punkt
    w.Klick(angTaste.Rect.Center);
    if (!w.Get("_selectedFormation").Equals(AoE.Core.Ai.FormationLayout.Angriff))
        verstoesse.Add($"{wer}: Klick auf „Angriff“ — die gewählte Aufstellung ist {w.Get("_selectedFormation")}");
    w.Linksklick(zielWelt);
    var (dNah, dFern) = Dots(zielWelt);
    var mitte = (f1.TargetPosition + f2.TargetPosition + f3.TargetPosition + g1.TargetPosition + g2.TargetPosition) / 5f;
    if (Vector2.Distance(w.Map.WorldToGrid(mitte), ziel.Value) > 1.5f)
        verstoesse.Add($"{wer}: „Angriff“ — die Mitte der Aufstellung ({w.Map.WorldToGrid(mitte)}) liegt nicht auf dem Punkt ({ziel.Value})");
    if (dNah <= 0f || dFern >= 0f)
        verstoesse.Add($"{wer}: „Angriff“ — Nahkämpfer ({dNah:0.##}) führen nicht vor den Bogenschützen ({dFern:0.##})");
    else
        Console.WriteLine($"  ok  {wer}: „Angriff“ — Nahkämpfer vorn ({dNah:0.##}), Bogenschützen hinten ({dFern:0.##})");

    // Verteidigung: Klick auf die Taste, neuer Marsch — Schusslinie vorn, Schild hinten
    var ziel2 = freie()
        .Where(c => Vector2.Distance(w.Map.GridToWorld(c), staellchen[0]) >= 4f * T
                    && Vector2.Distance(w.Map.GridToWorld(c), staellchen[0]) <= 16f * T
                    && Vector2.Distance(c, ziel.Value) >= 4f
                    && raumFrei(c))
        .OrderBy(c => Math.Abs(Vector2.Distance(w.Map.GridToWorld(c), staellchen[0]) / T - 8))
        .Select(c => (Vector2?)c)
        .FirstOrDefault(c => c != null && w.Map.FindPath(w.Map.GridToWorld(staellchen[0]), w.Map.GridToWorld(c.Value)).Count > 0);
    // Kein zweiter Punkt mit Raum: derselbe Punkt noch einmal — die Soldaten stehen noch
    // am Start (seit dem ersten Klick lief kein Bild), die Aufstellung baut sich dort mit
    // getauschten Reihen neu. Übersprungen wird die Messung nie.
    ziel2 ??= ziel;
    raeume(ziel2.Value);
    {
        var ziel2Welt = w.Map.GridToWorld(ziel2.Value);
        w.Klick(verTaste.Rect.Center);
        if (!w.Get("_selectedFormation").Equals(AoE.Core.Ai.FormationLayout.Verteidigung))
            verstoesse.Add($"{wer}: Klick auf „Verteidigung“ — die gewählte Aufstellung ist {w.Get("_selectedFormation")}");
        w.Linksklick(ziel2Welt);
        var (dNah2, dFern2) = Dots(ziel2Welt);
        var mitte2 = (f1.TargetPosition + f2.TargetPosition + f3.TargetPosition + g1.TargetPosition + g2.TargetPosition) / 5f;
        if (Vector2.Distance(w.Map.WorldToGrid(mitte2), ziel2.Value) > 1.5f)
            verstoesse.Add($"{wer}: „Verteidigung“ — die Mitte der Aufstellung ({w.Map.WorldToGrid(mitte2)}) liegt nicht auf dem Punkt ({ziel2.Value})");
        if (dFern2 <= 0f || dNah2 >= 0f)
            verstoesse.Add($"{wer}: „Verteidigung“ — Bogenschützen ({dFern2:0.##}) führen nicht vor den Nahkämpfern ({dNah2:0.##})");
        else
            Console.WriteLine($"  ok  {wer}: „Verteidigung“ — Bogenschützen vorn ({dFern2:0.##}), Nahkämpfer hinten ({dNah2:0.##})");
        // die Wahl bleibt, bis eine andere Formation gewählt wird
        if (!w.Get("_selectedFormation").Equals(AoE.Core.Ai.FormationLayout.Verteidigung))
            verstoesse.Add($"{wer}: die gewählte Aufstellung ist nicht geblieben ({w.Get("_selectedFormation")})");
    }

    w.Klick(angTaste.Rect.Center);
    if (!w.Get("_selectedFormation").Equals(AoE.Core.Ai.FormationLayout.Angriff))
        verstoesse.Add($"{wer}: der Klick auf „Angriff“ stellt die Aufstellung nicht zurück ({w.Get("_selectedFormation")})");

    // 5) Soldat steht schon auf seinem Platz (Game-Crash 2026-11-15, Log 19:26 und 21:41 —
    //    KeyNotFoundException „The given key '0'“ in FormArmyMove). FindPathKnown liefert
    //    NUR DANN einen leeren Weg, wenn die Einheit bereits auf der besten Kachel steht
    //    (Vertrag: „Ist das Ziel die Startkachel selbst, eine leere Liste“); ein wirklich
    //    unerreichbarer Platz gibt den Weg bis zur nächstliegenden Kachel. Der frühere
    //    „Ersatzplatz“-Zweig lief also genau dann, wenn ein Soldat schon richtig stand —
    //    erst stürzte er ab (slots[0], die Ids laufen ab 1), nach der ersten Korrektur
    //    schickte er den Soldaten auf den Platz des Nachbarn (zwei auf einer Kachel).
    //    Verlangt: wer auf seinem Platz steht, bleibt dort; jeder Platz gehört genau einem.
    //    Aufbau mit festem Blick (1, 0): Nahkämpfer eine Kachel östlich des Punkts (sein
    //    Platz), Schütze drei Kacheln westlich — Schwerpunkt eine Kachel westlich des Punkts.
    w.Call("SetSelectedFormation", AoE.Core.Ai.FormationLayout.Angriff);
    int zx = (int)ziel.Value.X, zy = (int)ziel.Value.Y;
    var h1 = neu(UnitType.Militia, new Vector2(zx + 1, zy));
    var h2 = neu(UnitType.Archer, new Vector2(zx - 3, zy));
    bool walkable5(int x, int y)
        => x >= 0 && y >= 0 && x < w.Map.Width && y < w.Map.Height
           && w.Map.IsWalkable(x, y) && string.IsNullOrEmpty(w.Map.GetTile(x, y).Building);
    // die Plätze, wie FormArmyMove sie rechnet: Ids 1..N in Auswahl-Reihenfolge
    Dictionary<int, (int X, int Y)> Plaetze5()
    {
        var snaps = new List<AoE.Core.Ai.UnitSnapshot>();
        int id = 0;
        foreach (var (u, kind) in new[] { (h1, AoE.Core.Ai.UnitKind.Militia), (h2, AoE.Core.Ai.UnitKind.Archer) })
        {
            var at = w.Map.WorldToGrid(u.Position);
            snaps.Add(new AoE.Core.Ai.UnitSnapshot { Id = ++id, Owner = 0, Kind = kind, X = (int)at.X, Y = (int)at.Y, State = AoE.Core.Ai.UnitStateKind.Moving });
        }
        var anker = AoE.Core.Ai.Formation.AnchorForCenter((zx, zy), (1f, 0f), snaps);
        return AoE.Core.Ai.Formation.SlotsByPosition(anker, (1f, 0f), snaps, walkable5);
    }
    (int X, int Y) Kachel5(Vector2 welt) { var g = w.Map.WorldToGrid(welt); return ((int)g.X, (int)g.Y); }

    // a) nur der Nahkämpfer steht schon richtig
    var plaetze = Plaetze5();
    if (plaetze[1] != Kachel5(h1.Position))
        verstoesse.Add($"{wer}: Prüfaufbau Fall 5 — der Nahkämpfer steht auf {Kachel5(h1.Position)}, sein Platz ist {plaetze[1]}");
    w.Waehle(new List<Unit> { h1, h2 });
    w.Call("FormArmyMove", new List<Unit> { h1, h2 }, ziel.Value);
    var (k1, k2) = (Kachel5(h1.TargetPosition), Kachel5(h2.TargetPosition));
    if (k1 == k2)
        verstoesse.Add($"{wer}: steht ein Soldat schon auf seinem Platz, zielen beide auf dieselbe Kachel {k1} — jeder Platz gehört genau einem");
    else if (k1 != plaetze[1] || h1.State != UnitState.Idle)
        verstoesse.Add($"{wer}: der Nahkämpfer stand schon auf seinem Platz {plaetze[1]} und wird trotzdem verschickt (Ziel {k1}, {h1.State})");
    else if (k2 != plaetze[2] || h2.State != UnitState.Moving)
        verstoesse.Add($"{wer}: der Schütze läuft nicht auf seinen Platz {plaetze[2]} (Ziel {k2}, {h2.State})");
    else
        Console.WriteLine($"  ok  {wer}: ein Soldat steht schon auf seinem Platz — er bleibt, der andere läuft auf den eigenen ({k1} / {k2})");

    // b) beide stehen schon richtig (derselbe Klick noch einmal): keiner rührt sich,
    //    keiner tauscht mit dem Nachbarn
    h2.Position = w.Map.GridToWorld(new Vector2(plaetze[2].X, plaetze[2].Y));
    plaetze = Plaetze5();
    if (plaetze[1] != Kachel5(h1.Position) || plaetze[2] != Kachel5(h2.Position))
        verstoesse.Add($"{wer}: Prüfaufbau Fall 5b — Plätze {plaetze[1]} / {plaetze[2]}, die Soldaten stehen auf {Kachel5(h1.Position)} / {Kachel5(h2.Position)}");
    w.Call("FormArmyMove", new List<Unit> { h1, h2 }, ziel.Value);
    (k1, k2) = (Kachel5(h1.TargetPosition), Kachel5(h2.TargetPosition));
    if (k1 != plaetze[1] || k2 != plaetze[2] || h1.State != UnitState.Idle || h2.State != UnitState.Idle)
        verstoesse.Add($"{wer}: beide Soldaten standen schon auf ihren Plätzen {plaetze[1]} / {plaetze[2]} — sie müssen bleiben (Ziele {k1} / {k2}, {h1.State} / {h2.State})");
    else
        Console.WriteLine($"  ok  {wer}: beide stehen schon auf ihren Plätzen — keiner rührt sich, keiner tauscht");

    foreach (var alt in new[] { f1, f2, f3, g1, g2, eins, h1, h2 })
        w.Call("DestroyUnit", alt);

    if (verstoesse.Count == vorher)
        Console.WriteLine($"  ok  {wer}: alles nach Nutzerwille (2026-11-08) + Formation wählbar (Angriff/Verteidigung, 2026-11-15)");
}

class Welt
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Type T = typeof(RTSGameplayScreen);
    readonly RTSGameplayScreen _screen = new();
    public readonly TileMap Map;
    public readonly Player P1, P2;
    readonly List<Unit> _units;
    double _zeit, _nebel;

    /// <summary>
    /// Die Referenzkarte aller Gruppen (64×64, unskalierte <see cref="MapSettings"/>) —
    /// exakt die Karte, die vor dem Größen-Umbau (2026-10-23) „Standard“ hieß,
    /// damit die Gruppen ihre ursprünglichen Karteninhalte weiter prüfen.
    /// </summary>
    public Welt(float aspect = 1f)
        : this(MapSizes.Dimensions(MapSizes.BaseSide, aspect), MapSettings.Default, MapStyle.Europa) { }

    /// <summary>
    /// Eine Welt in der gewählten Größe (Standard 90², Kontinent 128², World 181²)
    /// mit dem zum Format passenden Seitenverhältnis und (optional) der Landart —
    /// Europa bleibt exakt die alte Karte, Ägypten und Wiking erzeugen ihren Boden.
    /// </summary>
    public Welt(MapSize groesse, float aspect = 1f, MapStyle land = MapStyle.Europa)
        : this(MapSizes.Dimensions(groesse, aspect), MapSettings.ForStyle(land, groesse), land) { }

    private Welt((int Width, int Height) dims, MapSettings settings, MapStyle land)
    {
        P1 = new(0, "P1", "Briten");
        P2 = new(1, "P2", "Azteken");
        Map = new TileMap(dims.Width, dims.Height, 32, settings, land);
        // F1: Wachtürme, Stadtzentren und Burgen schießen - viele Szenarien stehen
        // neben dem Start-Stadtzentrum und würden beschossen. Die Gruppe beschuss
        // schaltet den Beschuss für sich wieder an.
        RTSGameplayScreen.TestBombard = false;
        // Bären und Wölfe der Kartenerzeugung (RT) beißen sonst zufällig in andere Abläufe -
        // etwa die Auto-Antwort in der Kartenmitte. Die Gruppe raubtiere stellt ihre eigenen auf.
        for (int x = 0; x < Map.Width; x++)
            for (int y = 0; y < Map.Height; y++)
                if (Map.GetTile(x, y) is { } t && t.Food.IsPredator())
                {
                    t.Food = FoodSource.None;
                    t.Animal = null;
                    t.ResourceType = null;
                    t.ResourceAmount = 0;
                }
        // (die Listen der Raubtiere räumt UpdatePredators beim ersten Bild selbst auf)
        _units = Map.Units;
        foreach (var u in _units)
            (u.OwnerId == 0 ? P1 : P2).AddUnit(u);
        P1.Resources.Add(Resource.Wood, 1000);   // genug für jeden Ablauf
        Set("tileMap", Map);
        Set("gatherWorld", new TileMapGatherWorld(Map));
        Set("player1", P1);
        Set("player2", P2);
        Set("units", _units);
        Map.UpdateFogOfWarForPlayer(0, _units);
        Call("UpdatePopulationLimits");
    }

    /// <summary>
    /// Eine Welt aus einem Spielstand (SV3), so wie LoadContent sie beim Laden aufbaut:
    /// RestoreWorld, dann Spielerlisten, Sammelwelt, Einheitenliste, Sicht und Bevölkerung.
    /// </summary>
    public Welt(SaveGame stand)
    {
        Call("RestoreWorld", stand);
        RTSGameplayScreen.TestBombard = false;    // wie im Hauptbauer (F1)
        Map = (TileMap)Get("tileMap");
        P1 = (Player)Get("player1");
        P2 = (Player)Get("player2");
        _units = Map.Units;
        // wie LoadContent: auch wer an Bord eines Schiffs ist, zählt zur Bevölkerung
        foreach (var u in _units.Concat(_units.Where(s => s.IsShip).SelectMany(s => s.Passengers)).ToList())
            (u.OwnerId == 0 ? P1 : P2).AddUnit(u);
        Set("gatherWorld", new TileMapGatherWorld(Map));
        Set("units", _units);
        Map.UpdateFogOfWarForPlayer(0, _units);
        Call("UpdatePopulationLimits");
    }

    /// <summary>Wert einer privaten Eigenschaft des Spielbildschirms (ZoomScale, FreeHeight).</summary>
    public object Prop(string name) => (T.GetProperty(name, F)
        ?? throw new InvalidOperationException($"Eigenschaft RTSGameplayScreen.{name} nicht gefunden - umbenannt?"))
        .GetValue(_screen);

    /// <summary>Wert einer Konstante des Spielbildschirms (HUD_TOP_HEIGHT).</summary>
    public static object Konstante(string name) => (T.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException($"Konstante RTSGameplayScreen.{name} nicht gefunden - umbenannt?"))
        .GetValue(null);

    // Seit C4b; fehlt sie, laufen die übrigen Gruppen trotzdem - die Gruppe
    // zeitalter verlangt sie ausdrücklich
    static readonly MethodInfo UpdateAges = T.GetMethod("UpdateAges", F);
    // Seit P2: die Forschungen in den Gebäuden
    static readonly MethodInfo UpdateResearch = T.GetMethod("UpdateResearch", F);

    static FieldInfo Feld(string name) => T.GetField(name, F)
        ?? throw new InvalidOperationException($"Feld RTSGameplayScreen.{name} nicht gefunden - umbenannt?");

    public void Set(string name, object wert) => Feld(name).SetValue(_screen, wert);

    public object Get(string name) => Feld(name).GetValue(_screen);

    public RTSGameplayScreen Screen => _screen;

    /// <summary>Die Befehlstasten, wie LayoutButtons sie zuletzt angelegt hat.</summary>
    public List<(string Label, Rectangle Rect)> Tasten()
        => ((System.Collections.IEnumerable)Get("_buttons")).Cast<object>()
            .Select(b => ((string)b.GetType().GetField("Label").GetValue(b),
                          (Rectangle)b.GetType().GetField("Rect").GetValue(b)))
            .ToList();

    /// <summary>Die Befehlstasten mit ihrem vollständigen Namen für die Filterprüfung.</summary>
    public List<(string Label, string Name, string Hotkey, Rectangle Rect)> TastenDetails()
        => ((System.Collections.IEnumerable)Get("_buttons")).Cast<object>()
            .Select(b => (Label: (string)b.GetType().GetField("Label").GetValue(b),
                          Name: (string)b.GetType().GetField("Name").GetValue(b),
                          Hotkey: (string)b.GetType().GetField("Hotkey")?.GetValue(b),
                          Rect: (Rectangle)b.GetType().GetField("Rect").GetValue(b)))
            .ToList();

    /// <summary>
    /// Linksklick auf einen Bildschirmpunkt, so wie das Spiel ihn sieht: ein Bild
    /// mit gedrückter, eines mit losgelassener Taste durch HandleRtsInput.
    /// </summary>
    public void Klick(Point p)
    {
        var gt = new GameTime(TimeSpan.FromSeconds(_zeit), TimeSpan.FromSeconds(1.0 / 60));
        foreach (var taste in new[] { ButtonState.Pressed, ButtonState.Released })
            Call("HandleRtsInput", gt, new KeyboardState(),
                 new MouseState(p.X, p.Y, 0, taste, ButtonState.Released, ButtonState.Released,
                                ButtonState.Released, ButtonState.Released));
    }

    public object Call(string name, params object[] args)
    {
        // Methode nach Name UND Argumentanzahl auflösen: RTSGameplayScreen
        // hat seit der KI-Schnittstelle teils mehrere Overloads desselben Namens
        // (z. B. CanPlace/PlaceBuilding mit und ohne ownerId). GetMethod(name)
        // wirft bei mehreren Namens-Treffern AmbiguousMatchException.
        var m = T.GetMethods(F).Where(x => x.Name == name && x.GetParameters().Length == args.Length)
            .FirstOrDefault()
            ?? throw new InvalidOperationException(
                $"Methode RTSGameplayScreen.{name}({args.Length} Argumente) nicht gefunden - umbenannt?");
        return m.Invoke(_screen, args);
    }

    public IEnumerable<Unit> Dorfbewohner() => _units.Where(u => u.OwnerId == 0 && u.Core is CoreVillager);

    /// <summary>Die KI-Brücke des Spiels für <paramref name="owner"/> - wie AiAgent sie anlegt (F8).</summary>
    public AgeOfEvolutions.Core.AI.AiBridge KiBruecke(int owner) => new(_screen) { Owner = owner };

    /// <summary>Die HTTP-Schnittstelle (AiApiServer) vor dieser Welt.</summary>
    public AgeOfEvolutions.Core.AI.AiApiServer Api(int port) => new(_screen, port);

    /// <summary>Der Spielbildschirm selbst - für öffentliche Methoden wie Update.</summary>
    public RTSGameplayScreen Bildschirm => _screen;

    public List<Unit> Auswahl() => (List<Unit>)Feld("selectedUnits").GetValue(_screen);

    public void Waehle(List<Unit> auswahl)
    {
        var sel = Auswahl();
        foreach (var u in sel)
            u.IsSelected = false;
        sel.Clear();
        foreach (var u in auswahl)
        {
            u.IsSelected = true;
            sel.Add(u);
        }
        // Wie im Spiel: Einheiten und Gebäude sind nie zugleich ausgewählt (B1)
        if (auswahl.Count > 0)
            T.GetField("selectedBuilding", F)?.SetValue(_screen, null);
    }

    /// <summary>Kurzer Linksklick auf einen Weltpunkt — Kamera und Zoom werden
    /// mit umgerechnet (ScreenToWorld ist die Umkehrung).</summary>
    public void Linksklick(Vector2 welt)
    {
        // ScreenToWorld(p) = p / zoom - kamera: Bildschirm- und Weltkoordinaten
        // unterscheiden sich um Kamera und Zoom. ClampCamera kann die Kamera
        // verschieben (z. B. wenn screenBounds breiter ist als die Karte —
        // Formationstasten, 2026-11-15), deshalb Weltpunkt nach Bildschirm
        // umrechnen: (welt + kamera) * zoom.
        var kamera = (Vector2)Feld("cameraPosition").GetValue(_screen);
        float zoom = (float)Feld("cameraZoom").GetValue(_screen);
        Call("LeftClick", new Vector2((welt.X + kamera.X) * zoom, (welt.Y + kamera.Y) * zoom));
    }

    /// <summary>
    /// Ein Bauplatz, auf den das Gebäude passt, möglichst <paramref name="abstand"/>
    /// Kacheln vom Dorfbewohner. Optional mit Wald im Umkreis, oder höchstens
    /// <paramref name="hoechstens"/> Kacheln von einem anderen Bauplatz.
    /// </summary>
    public Vector2 Bauplatz(BuildingType typ, Unit von, float abstand, int waldImUmkreis = 0,
                            Vector2? nahAn = null, float hoechstens = 0)
    {
        var start = Map.WorldToGrid(von.Position);
        var kandidaten = new List<Vector2>();
        // ganze Karte abtasten - die Startplätze sind zufällig (SZ1), der
        // erkundete Streifen um sie herum kann bis an den rechten Rand reichen
        for (int x = 0; x < Map.Width; x++)
        for (int y = 0; y < Map.Height; y++)
        {
            var c = new Vector2(x, y);
            if (!(bool)Call("CanPlace", typ, c))
                continue;
            if (nahAn != null && (Vector2.Distance(c, nahAn.Value) > hoechstens || Vector2.Distance(c, nahAn.Value) < 3))
                continue;
            if (waldImUmkreis > 0 && !Umkreis(x, y, waldImUmkreis).Any(t => t?.ResourceType == Resource.Wood && t.ResourceAmount > 0))
                continue;
            kandidaten.Add(c);
        }
        if (kandidaten.Count == 0)
            throw new InvalidOperationException($"kein Bauplatz für {typ} gefunden");
        return kandidaten.OrderBy(c => Math.Abs(Vector2.Distance(c, start) - abstand)).First();
    }

    /// <summary>Eine begehbare, freie Kachel etwa <paramref name="abstand"/> Kacheln vom Dorfbewohner.</summary>
    public Vector2 FreieKachel(Unit von, float abstand)
    {
        var start = Map.WorldToGrid(von.Position);
        return Enumerable.Range(0, Map.Width).SelectMany(x => Enumerable.Range(0, Map.Height).Select(y => new Vector2(x, y)))
            .Where(c => Map.IsWalkable((int)c.X, (int)c.Y) && Map.GetTile((int)c.X, (int)c.Y).ResourceType == null
                        && !_units.Any(u => Map.WorldToGrid(u.Position) == c))
            .OrderBy(c => Math.Abs(Vector2.Distance(c, start) - abstand))
            .First();
    }

    IEnumerable<Tile> Umkreis(int x, int y, int r)
    {
        for (int dx = -r; dx <= r; dx++)
            for (int dy = -r; dy <= r; dy++)
                yield return Map.GetTile(x + dx, y + dy);
    }

    /// <summary>
    /// Lässt die Spielschleife laufen, bis die Bedingung gilt, höchstens
    /// <paramref name="sekunden"/> lang. Rückgabe: vergangene Zeit.
    /// </summary>
    public float LaufeBis(Func<bool> bedingung, float sekunden)
    {
        const float dt = 1f / 60f;
        int bilder = 0;
        while (bilder * dt < sekunden)
        {
            _zeit += dt;
            bilder++;
            var gt = new GameTime(TimeSpan.FromSeconds(_zeit), TimeSpan.FromSeconds(dt));
            Call("UpdateUnits", gt);
            Call("UpdatePopulationLimits");
            Call("UpdateTraining", dt);
            UpdateResearch?.Invoke(_screen, new object[] { dt });
            UpdateAges?.Invoke(_screen, new object[] { dt });
            Call("UpdateConstruction", dt);
            Call("UpdateRepair", dt);
            Call("UpdateDeviceRepair", dt);   // F15: Reparatur der Belagerungsgeräte
            Call("UpdateSheepClaims");
            Map.RegrowCrop(dt);
            Map.RegrowGrass(dt);
            Map.UpdateSheep(dt);
            Map.UpdateDeer(dt, _units);   // F11: Rehe fliehen vor Einheiten
            Map.UpdateRabbits(dt);
            Map.UpdateSpoilage(dt);       // F11: erlegtes Wild verdirbt
            Map.Market.Update(dt);   // Kurse am Markt kehren zurück (F8)
            _nebel -= dt;
            if (_nebel <= 0)
            {
                _nebel = 0.25;
                Map.UpdateFogOfWarForPlayer(0, _units);
            }
            if (bedingung())
                break;
        }
        return bilder * dt;
    }
}
