"""Ägypten-Paket (Nutzer 2026-12-21): Abriss-Taste in der Leiste (AB1 bis AB3) und ägyptische Gebäudebilder samt
Pyramide als Wunder (AG1, AG2). Trägt die Aufträge in tools/ollama-agent/tasks.json ein (vorhandene AB*/AG* werden
ersetzt) und prüft vorher, dass jeder SUCHTEXT genau einmal vorkommt. Nutzt die Hilfen aus ../wuestentiere/eintragen.py.
Aufruf aus dem Wurzelordner: python3 tools/ollama-agent/vorbereitet/aegypten/eintragen.py [--nur-pruefen]

Reihenfolge: AB3 (Prüfung, muss allein scheitern), AB1, AB2, AG1, AG2."""
import json
import sys
from pathlib import Path

HIER = Path(__file__).resolve().parent
sys.path.insert(0, str(HIER.parent / "wuestentiere"))
import eintragen as wt  # noqa: E402

CORE = wt.CORE
BAU = wt.BAU
ABRISS = "dotnet run --project tools/spielablauf -- abriss"
TUER = "dotnet run --project tools/spielablauf -- tuer tuerweg gebaeudewege abriss"

# --------------------------------------------------------------------------------------------
# AB3 tools/spielablauf/Abriss.cs - die Prüfung der Taste (zuerst, sie muss allein scheitern)
# --------------------------------------------------------------------------------------------
AB3 = [
    ("        if (verstoesse.Count == vorher)\n"
     "            Console.WriteLine($\"  ok  {wer}: {string.Join(\", \", notiz)}\");\n",
     "        // 6) Die Taste in der Leiste (Nutzer 2026-12-21: „wenn ein Dorfbewohner ein gebäude anfäng und nicht\n"
     "        //    fertig stellt, muss es auch wieder abgerissen werden können“): „Abriss“ bei der ausgewählten\n"
     "        //    Baustelle, ein Klick reißt ab wie Entf; beim Stadtzentrum gibt es die Taste nicht\n"
     "        object Knopf(string name) => ((System.Collections.IEnumerable)w.Get(\"_buttons\")).Cast<object>()\n"
     "            .FirstOrDefault(b => (string)b.GetType().GetField(\"Name\").GetValue(b) == name);\n"
     "        var r6 = Stand();\n"
     "        var baustelle = Setze(BuildingType.House, 6, new List<Unit>());\n"
     "        w.Set(\"selectedBuilding\", baustelle);\n"
     "        w.Call(\"LayoutButtons\");\n"
     "        var abriss = Knopf(\"Abriss\");\n"
     "        if (abriss is null)\n"
     "            verstoesse.Add($\"{wer}: mit ausgewählter Baustelle fehlt die Taste „Abriss“ in der Leiste\");\n"
     "        else\n"
     "        {\n"
     "            ((Action)abriss.GetType().GetField(\"Action\").GetValue(abriss))();\n"
     "            if (!Weg(baustelle) || !Stand().SequenceEqual(r6))\n"
     "                verstoesse.Add($\"{wer}: Taste „Abriss“ bei der Baustelle - weg: {Weg(baustelle)}, Rohstoffe {Text(Stand())}, erwartet {Text(r6)}\");\n"
     "            else\n"
     "                notiz.Add(\"Taste Abriss reißt die Baustelle ab\");\n"
     "        }\n"
     "        w.Set(\"selectedBuilding\", tc);\n"
     "        w.Call(\"LayoutButtons\");\n"
     "        if (Knopf(\"Abriss\") is not null)\n"
     "            verstoesse.Add($\"{wer}: beim Stadtzentrum zeigt die Leiste die Taste „Abriss“\");\n"
     "\n"
     "        if (verstoesse.Count == vorher)\n"
     "            Console.WriteLine($\"  ok  {wer}: {string.Join(\", \", notiz)}\");\n"),
]

# --------------------------------------------------------------------------------------------
# AB1 TastenLayout.cs + Lang.En.cs - die Taste
# --------------------------------------------------------------------------------------------
AB1_TASTEN = [
    ("        if (SelectedOwnTownCenter() != null && AgeRules.Next(age) is { } next)\n"
     "            AddButton(ref x, size, gap, y, \"A\", \"Zeitalter\",\n"
     "                      $\"{Lang.T(AgeRules.NameOf(next))}, {CostText(AgeRules.CostOf(next))}\", AdvanceAge);\n",
     "        if (SelectedOwnTownCenter() != null && AgeRules.Next(age) is { } next)\n"
     "            AddButton(ref x, size, gap, y, \"A\", \"Zeitalter\",\n"
     "                      $\"{Lang.T(AgeRules.NameOf(next))}, {CostText(AgeRules.CostOf(next))}\", AdvanceAge);\n"
     "        // Abriss (Nutzer 2026-12-21: „wenn ein Dorfbewohner ein gebäude anfäng und nicht fertig stellt, muss es\n"
     "        // auch wieder abgerissen werden können“): eine Taste für das ausgewählte eigene Gebäude oder die\n"
     "        // Baustelle, dieselbe Wirkung wie Entf oder die Rücktaste - nie beim Stadtzentrum (DemolishBuilding)\n"
     "        if (selectedBuilding is { OwnerId: 0 } abriss && abriss.Core.BuildingType != BuildingType.TownCenter)\n"
     "            AddButton(ref x, size, gap, y, \"Entf\", \"Abriss\",\n"
     "                      Lang.T(abriss.IsComplete ? \"reißt das Gebäude ab, ohne Erstattung\"\n"
     "                                               : \"reißt die Baustelle ab, der nicht verbaute Teil kommt zurück\"),\n"
     "                      () => DemolishBuilding(0, abriss));\n"),
]
AB1_LANG = [
    ("        [\"Untätig\"] = \"Idle\",\n",
     "        [\"Untätig\"] = \"Idle\",\n"
     "        [\"Abriss\"] = \"Demolish\",\n"
     "        [\"reißt das Gebäude ab, ohne Erstattung\"] = \"demolishes the building, no refund\",\n"
     "        [\"reißt die Baustelle ab, der nicht verbaute Teil kommt zurück\"] = \"demolishes the site, the unused part is refunded\",\n"),
]

# --------------------------------------------------------------------------------------------
# AB2 BildFelder.cs - das Symbol der Taste
# --------------------------------------------------------------------------------------------
AB2 = [
    ("        (\"Angriff\", \"Icons/formation_angriff\"), (\"Verteidigung\", \"Icons/formation_verteidigung\"),\n",
     "        (\"Angriff\", \"Icons/formation_angriff\"), (\"Verteidigung\", \"Icons/formation_verteidigung\"),\n"
     "        // Abriss (Nutzer 2026-12-21): Taste beim ausgewählten eigenen Gebäude und bei der Baustelle\n"
     "        (\"Abriss\", \"Icons/abriss\"),\n"),
]

# --------------------------------------------------------------------------------------------
# AG1 Laden.cs + LadenInhalte.cs - der ägyptische Gebäudesatz
# --------------------------------------------------------------------------------------------
AG1_LADEN = [
    ("    private static string AgeAsset(string asset, int age)\n"
     "        => asset.Replace(\"Gebaeude/\", \"Gebaeude/\" + AgeFolders[age] + \"/\");\n",
     "    private static string AgeAsset(string asset, int age)\n"
     "        => asset.Replace(\"Gebaeude/\", \"Gebaeude/\" + AgeFolders[age] + \"/\");\n"
     "\n"
     "    /// <summary>\n"
     "    /// Das Bild asset im ägyptischen Satz des Zeitalters age (AG, Nutzer 2026-12-21: „in Egypt als Wunder eine\n"
     "    /// Pyramide … und die Gebäude mehr nach egypten aussehen“): aus Gebaeude/haus wird Gebaeude/aegypten/feudal/haus.\n"
     "    /// </summary>\n"
     "    private static string EgyptAsset(string asset, int age)\n"
     "        => asset.Replace(\"Gebaeude/\", \"Gebaeude/aegypten/\" + AgeFolders[age] + \"/\");\n"
     "\n"
     "    /// <summary>\n"
     "    /// Der Name, unter dem Tür, Fahne und Kamin des im Zeitalter age gezeichneten Gebäudebilds stehen: auf der\n"
     "    /// Ägypten-Karte EgyptAsset, sonst AgeAsset.\n"
     "    /// </summary>\n"
     "    private string StyleAgeAsset(string asset, int age)\n"
     "        => _mapStyle == Data.MapStyle.Egypten ? EgyptAsset(asset, age) : AgeAsset(asset, age);\n"),
]
AG1_INHALTE = [
    ("                var sprite = LoadBuildingSprite(asset, colour);\n"
     "                for (int age = 0; age < AgeFolders.Length; age++)\n"
     "                {\n"
     "                    sprite = LoadBuildingSprite(AgeAsset(asset, age), colour) ?? sprite;\n"
     "                    if (sprite != null)\n"
     "                        _buildingSprites[(type, (Age)age, owner)] = sprite;\n"
     "                }\n",
     "                var sprite = LoadBuildingSprite(asset, colour);\n"
     "                Texture2D egypt = null;\n"
     "                for (int age = 0; age < AgeFolders.Length; age++)\n"
     "                {\n"
     "                    sprite = LoadBuildingSprite(AgeAsset(asset, age), colour) ?? sprite;\n"
     "                    // Ägypten (AG): der ägyptische Satz geht vor - fehlt dort ein Bild, gilt das ägyptische\n"
     "                    // des Zeitalters davor, zuletzt das europäische\n"
     "                    if (_mapStyle == MapStyle.Egypten)\n"
     "                        egypt = LoadBuildingSprite(EgyptAsset(asset, age), colour) ?? egypt;\n"
     "                    if ((egypt ?? sprite) != null)\n"
     "                        _buildingSprites[(type, (Age)age, owner)] = egypt ?? sprite;\n"
     "                }\n"),
    ("            var bare = LoadBuildingSprite(\"Gebaeude/muehle_ohne\", colour);\n"
     "            for (int age = 0; age < AgeFolders.Length; age++)\n"
     "            {\n"
     "                bare = LoadBuildingSprite(AgeAsset(\"Gebaeude/muehle_ohne\", age), colour) ?? bare;\n"
     "                if (bare != null)\n"
     "                    _millBare[((Age)age, owner)] = bare;\n"
     "            }\n",
     "            var bare = LoadBuildingSprite(\"Gebaeude/muehle_ohne\", colour);\n"
     "            Texture2D egyptBare = null;\n"
     "            for (int age = 0; age < AgeFolders.Length; age++)\n"
     "            {\n"
     "                bare = LoadBuildingSprite(AgeAsset(\"Gebaeude/muehle_ohne\", age), colour) ?? bare;\n"
     "                // Ägypten (AG): kein europäisches Flügelkreuz vor dem ägyptischen Kornspeicher - nur ein\n"
     "                // ägyptisches Bild ohne Flügel bekommt eins\n"
     "                if (_mapStyle == MapStyle.Egypten)\n"
     "                {\n"
     "                    egyptBare = LoadBuildingSprite(EgyptAsset(\"Gebaeude/muehle_ohne\", age), colour) ?? egyptBare;\n"
     "                    if (egyptBare != null)\n"
     "                        _millBare[((Age)age, owner)] = egyptBare;\n"
     "                }\n"
     "                else if (bare != null)\n"
     "                    _millBare[((Age)age, owner)] = bare;\n"
     "            }\n"),
]

# --------------------------------------------------------------------------------------------
# AG2 TuerLage.cs - Türen nach dem Bild, das wirklich gezeichnet wird
# --------------------------------------------------------------------------------------------
AG2 = [
    ("            if (DoorCenters.TryGetValue(AgeAsset(asset, a), out float fraction))\n",
     "            if (DoorCenters.TryGetValue(StyleAgeAsset(asset, a), out float fraction))   // AG: auf Ägypten der ägyptische Satz\n"),
    ("            if (DoorFractions.TryGetValue(AgeAsset(asset, a), out float tuer))\n",
     "            if (DoorFractions.TryGetValue(StyleAgeAsset(asset, a), out float tuer))\n"),
    ("            if (DoorDepths.TryGetValue(AgeAsset(asset, a), out float tiefe))\n",
     "            if (DoorDepths.TryGetValue(StyleAgeAsset(asset, a), out float tiefe))   // AG: wie DoorFraction\n"),
]


def wt8():
    """WT8: das Animationswerkzeug der Schlange - neue Datei nach Gerüst (hier eingetragen, weil
    ../wuestentiere/eintragen.py nach WT1 bis WT7 seine Suchtexte nicht mehr findet)."""
    geruest = (HIER.parent / "wuestentiere/geruest_schlangenanim.py").read_text(encoding="utf-8")
    return {
        "id": "WT8", "title": "Wüstentiere: Kriech- und Angriffsphasen der Schlange (schlangenanim.py)",
        "auto": False, "max_turns": 6, "think": "low", "context_files": [],
        "allow_write": ["tools/bilder/schlangenanim.py"],
        "verify": ["~/Apps/ComfyUI/venv/bin/python tools/ollama-agent/checks/schlangenanim.py"],
        "prompt": "Aufgabe WT8: Lege mit write_file die neue Datei tools/bilder/schlangenanim.py an. Übernimm das "
                  "Gerüst unten wörtlich (Docstrings, Namen, Signaturen, Konstanten, Importe) und ersetze nur die Zeilen "
                  "raise NotImplementedError durch Python-Code nach dem VERTRAG im Docstring darüber. Private Hilfen "
                  "(etwa lade(pfad)) sind erlaubt. tieranim stellt sichtbar(bild) (PIL-Bild -> (x0, y0, x1, y1)), "
                  "vereinige(r, s), blatt(liste_von_pil_bildern, datei, linien=()) und ZIELBREITE bereit. numpy als np, "
                  "scipy.ndimage als ndimage.\n\nGERÜST:\n" + geruest + "\n" + wt.NEU_DATEI,
    }


def alle():
    lang = wt.TEST + ' --filter "FullyQualifiedName~LangTests"'
    return [
        wt8(),
        wt.auftrag("AB3", "Abriss-Taste: Prüfung im Spielablauf (Abriss.cs)",
                   [("tools/spielablauf/Abriss.cs", AB3)],
                   ["dotnet build tools/spielablauf/Spielablauf.csproj -v q --nologo"]),
        wt.auftrag("AB1", "Abriss-Taste in der Leiste (TastenLayout.cs, Lang.En.cs)",
                   [(CORE + "Screens/RTSGameplayScreen.TastenLayout.cs", AB1_TASTEN),
                    (CORE + "Localization/Lang.En.cs", AB1_LANG)],
                   [BAU, ABRISS, lang]),
        wt.auftrag("AB2", "Symbol der Abriss-Taste (BildFelder.cs)",
                   [(CORE + "Screens/RTSGameplayScreen.BildFelder.cs", AB2)],
                   [BAU, ABRISS, lang]),
        wt.auftrag("AG1", "Ägyptischer Gebäudesatz laden (Laden.cs, LadenInhalte.cs)",
                   [(CORE + "Screens/RTSGameplayScreen.Laden.cs", AG1_LADEN),
                    (CORE + "Screens/RTSGameplayScreen.LadenInhalte.cs", AG1_INHALTE)],
                   [BAU, TUER, lang]),
        wt.auftrag("AG2", "Türen nach dem gezeichneten Bild (TuerLage.cs)",
                   [(CORE + "Screens/RTSGameplayScreen.TuerLage.cs", AG2)],
                   [BAU, TUER]),
    ]


if __name__ == "__main__":
    neu = alle()
    for t in neu:
        t["title"] = t["title"].replace("Wüstentiere: ", "Ägypten: ")
    if "--nur-pruefen" in sys.argv:
        for t in neu:
            print(t["id"], len(t["prompt"]), "Zeichen", t["verify"])
        sys.exit(0)
    pfad = wt.WURZEL / "tools/ollama-agent/tasks.json"
    daten = json.loads(pfad.read_text(encoding="utf-8"))
    daten["tasks"] = [t for t in daten["tasks"] if not (t["id"].startswith(("AB", "AG")) or t["id"] == "WT8")] + neu
    pfad.write_text(json.dumps(daten, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    print("eingetragen:", ", ".join(t["id"] for t in neu))
