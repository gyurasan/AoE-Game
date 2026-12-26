using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    // Gebäude als Sprites - erzeugt mit Qwen-Image (tools/bilder/bilder.json,
    // Gruppe gebaeude), freigestellt und je Spieler eingefärbt: _blau für
    // Spieler 0, _rot für Spieler 1. Schlüssel ist der Gebäudename der Karte.
    // Jedes Zeitalter hat einen eigenen Satz unter Gebaeude/<ordner>/ (Gruppen
    // gebaeude_dunkel bis gebaeude_imperial); gezeichnet wird der des Zeitalters,
    // in dem der Besitzer gerade ist. Fehlt dort ein Bild, gilt das des
    // Zeitalters davor, zuletzt das zeitlose direkt unter Gebaeude/.
    internal static readonly (string Type, string Asset)[] BuildingSprites =
    {
        ("Stadtzentrum", "Gebaeude/stadtzentrum"), ("Haus", "Gebaeude/haus"),
        ("Mühle", "Gebaeude/muehle"), ("Holzfällerlager", "Gebaeude/holzfaellerlager"),
        ("Bergbaulager", "Gebaeude/bergbaulager"), ("Wachturm", "Gebaeude/wachturm"),
        ("Kaserne", "Gebaeude/kaserne"), ("Palisadenmauer", "Gebaeude/palisade"),
        ("Schießstand", "Gebaeude/schiessstand"), ("Stall", "Gebaeude/stall"),
        ("Schmiede", "Gebaeude/schmiede"), ("Markt", "Gebaeude/markt"),
        ("Steinmauer", "Gebaeude/steinmauer"), ("Belagerungswerkstatt", "Gebaeude/belagerungswerkstatt"),
        ("Hafen", "Gebaeude/hafen"),
        ("Universität", "Gebaeude/universitaet"), ("Kloster", "Gebaeude/kloster"),
        ("Burg", "Gebaeude/burg"), ("Wunder", "Gebaeude/wunder"),
    };

    // Türmitte der Abgabestellen je Bild, als Anteil der Bildbreite, am Bild gemessen
    internal static readonly Dictionary<string, float> DoorCenters = new()
    {
        ["Gebaeude/dunkel/stadtzentrum"] = 0.33f,
        ["Gebaeude/feudal/stadtzentrum"] = 0.32f,
        ["Gebaeude/ritter/stadtzentrum"] = 0.31f,
        ["Gebaeude/imperial/stadtzentrum"] = 0.39f,
        ["Gebaeude/dunkel/muehle_ohne"] = 0.33f,
        ["Gebaeude/feudal/muehle_ohne"] = 0.48f,
        ["Gebaeude/ritter/muehle_ohne"] = 0.50f,
        ["Gebaeude/imperial/muehle_ohne"] = 0.50f,
        ["Gebaeude/dunkel/holzfaellerlager"] = 0.30f,
        ["Gebaeude/feudal/holzfaellerlager"] = 0.37f,
        ["Gebaeude/ritter/holzfaellerlager"] = 0.33f,
        ["Gebaeude/imperial/holzfaellerlager"] = 0.35f,
        ["Gebaeude/dunkel/bergbaulager"] = 0.31f,
        ["Gebaeude/feudal/bergbaulager"] = 0.40f,
        ["Gebaeude/ritter/bergbaulager"] = 0.29f,
        ["Gebaeude/imperial/bergbaulager"] = 0.30f,
        // Ägypten (AG, 2026-12-21): Abgabestellen, am Raster abgelesen; die Mühle ist der Kornspeicher
        ["Gebaeude/aegypten/dunkel/stadtzentrum"] = 0.27f,
        ["Gebaeude/aegypten/dunkel/muehle_ohne"] = 0.34f,
        ["Gebaeude/aegypten/dunkel/holzfaellerlager"] = 0.31f,
        ["Gebaeude/aegypten/dunkel/bergbaulager"] = 0.27f,
        ["Gebaeude/aegypten/feudal/stadtzentrum"] = 0.26f,
        ["Gebaeude/aegypten/feudal/muehle_ohne"] = 0.28f,
        ["Gebaeude/aegypten/feudal/holzfaellerlager"] = 0.40f,
        ["Gebaeude/aegypten/feudal/bergbaulager"] = 0.30f,
        ["Gebaeude/aegypten/ritter/stadtzentrum"] = 0.36f,
        ["Gebaeude/aegypten/ritter/muehle_ohne"] = 0.31f,
        ["Gebaeude/aegypten/ritter/holzfaellerlager"] = 0.35f,
        ["Gebaeude/aegypten/ritter/bergbaulager"] = 0.40f,
        ["Gebaeude/aegypten/imperial/stadtzentrum"] = 0.40f,
        ["Gebaeude/aegypten/imperial/muehle_ohne"] = 0.60f,
        ["Gebaeude/aegypten/imperial/holzfaellerlager"] = 0.31f,
        ["Gebaeude/aegypten/imperial/bergbaulager"] = 0.33f,
    };

    // Türweg (T16): die Straße läuft unter dem Gebäude bis zur Tür — die Bilder sind
    // unten frei geschnitten, dort ragt der Weg aus und endet an der Türschwelle.
    // Türmittelpunkt als Anteil der Bildbreite: nur für Bilder, die noch keinen
    // Eintrag in DoorCenters haben (die gelten weiterhin zuerst), am Bild gemessen.
    internal static readonly Dictionary<string, float> DoorFractions = new()
    {
        ["Gebaeude/dunkel/haus"] = 0.30f, ["Gebaeude/feudal/haus"] = 0.33f,
        ["Gebaeude/ritter/haus"] = 0.35f, ["Gebaeude/imperial/haus"] = 0.33f,
        ["Gebaeude/dunkel/kaserne"] = 0.35f, ["Gebaeude/feudal/kaserne"] = 0.33f,
        ["Gebaeude/ritter/kaserne"] = 0.33f, ["Gebaeude/imperial/kaserne"] = 0.50f,
        ["Gebaeude/feudal/schiessstand"] = 0.35f, ["Gebaeude/ritter/schiessstand"] = 0.42f,
        ["Gebaeude/imperial/schiessstand"] = 0.33f,
        ["Gebaeude/feudal/stall"] = 0.33f, ["Gebaeude/ritter/stall"] = 0.30f,
        ["Gebaeude/imperial/stall"] = 0.35f,
        ["Gebaeude/feudal/schmiede"] = 0.30f, ["Gebaeude/ritter/schmiede"] = 0.35f,
        ["Gebaeude/imperial/schmiede"] = 0.33f,
        ["Gebaeude/feudal/markt"] = 0.45f, ["Gebaeude/ritter/markt"] = 0.38f,
        ["Gebaeude/imperial/markt"] = 0.45f,
        ["Gebaeude/ritter/kloster"] = 0.28f, ["Gebaeude/imperial/kloster"] = 0.42f,
        ["Gebaeude/ritter/burg"] = 0.38f, ["Gebaeude/imperial/burg"] = 0.48f,
        ["Gebaeude/ritter/belagerungswerkstatt"] = 0.35f,
        ["Gebaeude/imperial/belagerungswerkstatt"] = 0.42f,
        ["Gebaeude/ritter/universitaet"] = 0.40f,
        ["Gebaeude/imperial/universitaet"] = 0.45f,
        ["Gebaeude/imperial/wunder"] = 0.33f,
        ["Gebaeude/feudal/wachturm"] = 0.45f, ["Gebaeude/ritter/wachturm"] = 0.48f,
        ["Gebaeude/imperial/wachturm"] = 0.48f,
        // Ägypten (AG, 2026-12-21): am Raster abgelesen
        ["Gebaeude/aegypten/dunkel/haus"] = 0.26f,
        ["Gebaeude/aegypten/dunkel/kaserne"] = 0.36f,
        ["Gebaeude/aegypten/feudal/haus"] = 0.26f,
        ["Gebaeude/aegypten/feudal/kaserne"] = 0.33f,
        ["Gebaeude/aegypten/feudal/markt"] = 0.36f,
        ["Gebaeude/aegypten/feudal/schiessstand"] = 0.28f,
        ["Gebaeude/aegypten/feudal/schmiede"] = 0.27f,
        ["Gebaeude/aegypten/feudal/stall"] = 0.31f,
        ["Gebaeude/aegypten/feudal/wachturm"] = 0.19f,
        ["Gebaeude/aegypten/ritter/haus"] = 0.31f,
        ["Gebaeude/aegypten/ritter/kaserne"] = 0.28f,
        ["Gebaeude/aegypten/ritter/markt"] = 0.33f,
        ["Gebaeude/aegypten/ritter/schiessstand"] = 0.40f,
        ["Gebaeude/aegypten/ritter/schmiede"] = 0.25f,
        ["Gebaeude/aegypten/ritter/stall"] = 0.41f,
        ["Gebaeude/aegypten/ritter/universitaet"] = 0.36f,
        ["Gebaeude/aegypten/ritter/kloster"] = 0.31f,
        ["Gebaeude/aegypten/ritter/burg"] = 0.28f,
        ["Gebaeude/aegypten/ritter/belagerungswerkstatt"] = 0.34f,
        ["Gebaeude/aegypten/ritter/wachturm"] = 0.25f,
        ["Gebaeude/aegypten/imperial/haus"] = 0.37f,
        ["Gebaeude/aegypten/imperial/kaserne"] = 0.43f,
        ["Gebaeude/aegypten/imperial/markt"] = 0.33f,
        ["Gebaeude/aegypten/imperial/schiessstand"] = 0.40f,
        ["Gebaeude/aegypten/imperial/schmiede"] = 0.29f,
        ["Gebaeude/aegypten/imperial/stall"] = 0.38f,
        ["Gebaeude/aegypten/imperial/universitaet"] = 0.36f,
        ["Gebaeude/aegypten/imperial/kloster"] = 0.37f,
        ["Gebaeude/aegypten/imperial/burg"] = 0.32f,
        ["Gebaeude/aegypten/imperial/belagerungswerkstatt"] = 0.28f,
        ["Gebaeude/aegypten/imperial/wachturm"] = 0.27f,
        ["Gebaeude/aegypten/imperial/wunder"] = 0.40f,
    };

    // Türweg (T16): Tiefe der Türschwelle über der Unterkante der Grundfläche, als
    // Anteil der GrundflächenHÖHE (b.Height · TileSize) — am Bild gemessen, ohne das
    // Bild selbst (tools/spielablauf läuft ohne Grafik). Mauern haben keinen Türweg.
    internal static readonly Dictionary<string, float> DoorDepths = new()
    {
        ["Gebaeude/dunkel/haus"] = 0.13f, ["Gebaeude/feudal/haus"] = 0.15f,
        ["Gebaeude/ritter/haus"] = 0.12f, ["Gebaeude/imperial/haus"] = 0.10f,
        ["Gebaeude/dunkel/stadtzentrum"] = 0.08f, ["Gebaeude/feudal/stadtzentrum"] = 0.09f,
        ["Gebaeude/ritter/stadtzentrum"] = 0.08f, ["Gebaeude/imperial/stadtzentrum"] = 0.10f,
        ["Gebaeude/dunkel/kaserne"] = 0.08f, ["Gebaeude/feudal/kaserne"] = 0.09f,
        ["Gebaeude/ritter/kaserne"] = 0.08f, ["Gebaeude/imperial/kaserne"] = 0.11f,
        ["Gebaeude/dunkel/muehle_ohne"] = 0.10f, ["Gebaeude/feudal/muehle_ohne"] = 0.11f,
        ["Gebaeude/ritter/muehle_ohne"] = 0.12f, ["Gebaeude/imperial/muehle_ohne"] = 0.14f,
        ["Gebaeude/dunkel/holzfaellerlager"] = 0.12f, ["Gebaeude/feudal/holzfaellerlager"] = 0.09f,
        ["Gebaeude/ritter/holzfaellerlager"] = 0.12f, ["Gebaeude/imperial/holzfaellerlager"] = 0.11f,
        ["Gebaeude/dunkel/bergbaulager"] = 0.07f, ["Gebaeude/feudal/bergbaulager"] = 0.09f,
        ["Gebaeude/ritter/bergbaulager"] = 0.09f, ["Gebaeude/imperial/bergbaulager"] = 0.11f,
        ["Gebaeude/feudal/schiessstand"] = 0.09f, ["Gebaeude/ritter/schiessstand"] = 0.12f,
        ["Gebaeude/imperial/schiessstand"] = 0.09f,
        ["Gebaeude/feudal/stall"] = 0.11f, ["Gebaeude/ritter/stall"] = 0.11f,
        ["Gebaeude/imperial/stall"] = 0.09f,
        ["Gebaeude/feudal/schmiede"] = 0.10f, ["Gebaeude/ritter/schmiede"] = 0.10f,
        ["Gebaeude/imperial/schmiede"] = 0.10f,
        ["Gebaeude/feudal/markt"] = 0.09f, ["Gebaeude/ritter/markt"] = 0.11f,
        ["Gebaeude/imperial/markt"] = 0.12f,
        ["Gebaeude/ritter/kloster"] = 0.15f, ["Gebaeude/imperial/kloster"] = 0.16f,
        ["Gebaeude/ritter/burg"] = 0.10f, ["Gebaeude/imperial/burg"] = 0.12f,
        ["Gebaeude/ritter/belagerungswerkstatt"] = 0.12f,
        ["Gebaeude/imperial/belagerungswerkstatt"] = 0.11f,
        ["Gebaeude/ritter/universitaet"] = 0.10f, ["Gebaeude/imperial/universitaet"] = 0.11f,
        ["Gebaeude/imperial/wunder"] = 0.10f,
        ["Gebaeude/feudal/wachturm"] = 0.14f, ["Gebaeude/ritter/wachturm"] = 0.13f,
        ["Gebaeude/imperial/wachturm"] = 0.14f,
    };

    /// <summary>
    /// Wo die Tür eines Gebäudes liegt: Mitte der Tür als Anteil seiner Breite von links,
    /// 0 bis 1. Die Türen sitzen auf der Vorderseite (unten), aber je Bild woanders.
    /// VERTRAG:
    /// - Maßgeblich ist das Bild, das DrawBuilding für das Gebäude im Zeitalter seines
    ///   Besitzers (AgeOf) zeichnet: sein Name aus BuildingSprites, für "Mühle" stattdessen
    ///   "Gebaeude/muehle_ohne" (gezeichnet wird die Mühle ohne Flügel, das Flügelkreuz
    ///   dreht sich davor). Mit AgeAsset auf das Zeitalter gebracht ist er der Schlüssel in
    ///   DoorCenters.
    /// - Hat dieses Zeitalter keinen Eintrag, gilt das nächstältere mit Eintrag - wie bei
    ///   den Bildern selbst. Danach dasselbe über DoorFractions (T16, für Bilder ohne
    ///   DoorCenters-Eintrag); gibt es auch dort keinen, 0.5 (Mitte der Vorderseite).
    /// - Nur über Namen, ohne Texturen: tools/spielablauf läuft ohne Grafik.
    /// </summary>
    internal float DoorFraction(Data.Building b)
    {
        // Bildname aus BuildingSprites; die Mühle wird ohne Flügel gezeichnet
        string asset = null;
        foreach (var (type, name) in BuildingSprites)
            if (type == b.Type)
            {
                asset = name;
                break;
            }
        if (asset == null)
            return 0.5f;
        if (b.Type == "Mühle")
            asset = "Gebaeude/muehle_ohne";

        // Zeitalter des Besitzers; fehlt dort ein Eintrag, gilt das
        // nächstältere mit Eintrag - wie bei den Bildern selbst
        int age = (int)AgeOf(b.OwnerId);
        for (int a = age; a >= 0; a--)
            if (DoorCenters.TryGetValue(StyleAgeAsset(asset, a), out float fraction))   // AG: auf Ägypten der ägyptische Satz
                return fraction;
        for (int a = age; a >= 0; a--)
            if (DoorFractions.TryGetValue(StyleAgeAsset(asset, a), out float tuer))
                return tuer;
        return 0.5f;
    }

    /// <summary>
    /// So tief die Türschwelle eines Gebäudes unter die Unterkante der Grundfläche ragt,
    /// als Anteil der GrundflächenHÖHE (b.Height · TileSize) — die Tür steht nicht auf der
    /// Kante, sondern auf der Schwelle in der Fassade (T16).
    /// VERTRAG:
    /// - Der Bildname kommt wie in DoorFraction (BuildingSprites, "Mühle" →
    ///   "Gebaeude/muehle_ohne"), das Zeitalter wie dort (AgeOf(b.OwnerId)).
    /// - Für age a vom Zeitalter herab: der erste Treffer in DoorDepths gewinnt; gibt es
    ///   keinen, 0.12 (Schwelle knapp über der Grundkante).
    /// - Nur über Namen, ohne Texturen: tools/spielablauf läuft ohne Grafik.
    /// </summary>
    internal float DoorDepthOf(Data.Building b)
    {
        string asset = null;
        foreach (var (type, name) in BuildingSprites)
            if (type == b.Type)
            {
                asset = name;
                break;
            }
        if (asset == null)
            return 0.12f;
        if (b.Type == "Mühle")
            asset = "Gebaeude/muehle_ohne";
        int age = (int)AgeOf(b.OwnerId);
        for (int a = age; a >= 0; a--)
            if (DoorDepths.TryGetValue(StyleAgeAsset(asset, a), out float tiefe))   // AG: wie DoorFraction
                return tiefe;
        return 0.12f;
    }

    /// <summary>
    /// Die Spalte, in der die Tür eines Gebäudes steht (T16): die Türtiefe als Türanteil der
    /// Bauwerksbreite, begrenzt auf die Breite des Gebäudes. Alle Türweg-Methoden (DoorRoadOf,
    /// ConnectDoorRoad, DoorRoadRects) teilen sich diese, damit sie übereinstimmen, wo die Tür
    /// liegt.
    /// VERTRAG: doorX = (b.X + DoorFraction(b) * b.Width) * tileMap.TileSize;
    /// Rückgabe MathHelper.Clamp((int)(doorX / tileMap.TileSize), b.X, b.X + b.Width - 1).
    /// </summary>
    internal int DoorColumnOf(Data.Building b)
    {
        int ts = tileMap.TileSize;
        float doorX = (b.X + DoorFraction(b) * b.Width) * ts;
        return MathHelper.Clamp((int)(doorX / ts), b.X, b.X + b.Width - 1);
    }
}
