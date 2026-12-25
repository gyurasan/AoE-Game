using System;
using System.Linq;
using Xunit;
using DataMap = AgeOfEvolutions.Core.Data.TileMap;
using DataPlayer = AgeOfEvolutions.Core.Data.Player;
using MapSettings = AgeOfEvolutions.Core.Data.MapSettings;
using MapSize = AgeOfEvolutions.Core.Data.MapSize;
using SaveGameMapper = AgeOfEvolutions.Core.Data.SaveGameMapper;

namespace AoE.Tests;

/// <summary>
/// Arbeitswege (Nutzer 2026-12-25): Wege führen „nur von Gebäude zu Gebäude“ und dorthin, wo Dorfbewohner „wirklich
/// häufig ablaufen“, etwa vom Wald zum Lager oder vom Feld zur Mühle; „so kurze Strassen die nirgends hinführen sollten
/// wir vermeiden“.
/// </summary>
public class ArbeitswegeTests
{
    private static DataMap Karte() => DataMap.CreateBlank(40, 24, 16, new MapSettings());

    private static AgeOfEvolutions.Core.Data.Building Lager(DataMap karte, int x, int y)
        => karte.AddBuilding(x, y, "Holzfällerlager", 0, 2);

    private static int Liefern(DataMap karte, AgeOfEvolutions.Core.Data.Building an, int x, int y, int mal, int stufe = 0)
        => Enumerable.Range(0, mal).Sum(_ => karte.NoteDelivery(an, x, y, stufe));

    private static (int X, int Y)[] Wege(DataMap karte)
        => (from x in Enumerable.Range(0, karte.Width)
            from y in Enumerable.Range(0, karte.Height)
            where karte.GetTile(x, y).IsPath || karte.GetTile(x, y).RoadLevel > 0
            select (x, y)).ToArray();

    [Fact]
    public void GenugAblieferungenLegenDieGanzeStreckeAn()
    {
        var karte = Karte();
        var lager = Lager(karte, 5, 10);
        Assert.Equal(0, Liefern(karte, lager, 20, 10, DataMap.DELIVERIES_FOR_ROAD - 1));
        Assert.Empty(Wege(karte));

        int neu = karte.NoteDelivery(lager, 20, 10, 0);
        var wege = Wege(karte);
        Assert.Equal(neu, wege.Length);
        Assert.Contains(wege, w => Math.Max(Math.Abs(w.X - 20), Math.Abs(w.Y - 10)) == 1);
        Assert.Contains(wege, w => w.X == lager.X + lager.Width && w.Y >= lager.Y - 1 && w.Y <= lager.Y + lager.Height);
        // Eine Linie ohne Lücke: von der Quelle bis ans Lager genau so viele Kacheln wie Spalten
        Assert.Equal(Enumerable.Range(7, 13), wege.Select(w => w.X).Distinct().OrderBy(x => x));
        Assert.All(wege, w => Assert.Equal(0, karte.GetTile(w.X, w.Y).RoadLevel));
    }

    [Fact]
    public void AbDerFeudalzeitIstDerArbeitswegGleichWeg()
    {
        var karte = Karte();
        Liefern(karte, Lager(karte, 5, 10), 20, 10, DataMap.DELIVERIES_FOR_ROAD, stufe: 2);
        Assert.NotEmpty(Wege(karte));
        Assert.All(Wege(karte), w => Assert.Equal(2, karte.GetTile(w.X, w.Y).RoadLevel));
    }

    [Fact]
    public void QuelleNebenDemLagerBrauchtKeinenWeg()
    {
        var karte = Karte();
        var lager = Lager(karte, 5, 10);
        Assert.Equal(0, Liefern(karte, lager, 6 + DataMap.WORK_ROAD_MIN, 10, 200));
        Assert.Empty(Wege(karte));
    }

    [Fact]
    public void EinWegAnDerQuelleGenuegt()
    {
        var karte = Karte();
        var lager = Lager(karte, 5, 10);
        Liefern(karte, lager, 20, 10, DataMap.DELIVERIES_FOR_ROAD);
        int vorher = Wege(karte).Length;
        Assert.Equal(0, Liefern(karte, lager, 20, 10, 200));
        Assert.Equal(0, Liefern(karte, lager, 16, 11, 200));
        Assert.Equal(vorher, Wege(karte).Length);
    }

    [Fact]
    public void ZweiQuellenTeilenSichDenWeg()
    {
        var karte = Karte();
        var lager = Lager(karte, 5, 10);
        Liefern(karte, lager, 25, 10, DataMap.DELIVERIES_FOR_ROAD);
        int abzweig = Liefern(karte, lager, 25, 15, DataMap.DELIVERIES_FOR_ROAD);
        Assert.InRange(abzweig, 1, 8);
    }

    [Fact]
    public void VerstreuteAblieferungenMachenKeinenWeg()
    {
        var karte = Karte();
        var lager = Lager(karte, 5, 10);
        for (int x = 12; x < 36; x += DataMap.WORK_BLOCK)
            Liefern(karte, lager, x, 10, DataMap.DELIVERIES_FOR_ROAD - 1);
        Assert.Empty(Wege(karte));
    }

    private static void Baum(DataMap karte, int x, int y, int menge)
    {
        karte.GetTile(x, y).ResourceType = menge > 0 ? AoE.Core.Entities.Resource.Wood : null;
        karte.GetTile(x, y).ResourceAmount = menge;
    }

    private static void Warte(DataMap karte, int takte)
    {
        for (int i = 0; i < takte; i++) karte.RegrowRoads(DataMap.ROAD_REGROW_SECONDS);
    }

    [Fact]
    public void IstDerWaldWegWaechstDerWegVomEndeHerZu()
    {
        var karte = Karte();
        Baum(karte, 20, 10, 100);
        Liefern(karte, Lager(karte, 5, 10), 20, 10, DataMap.DELIVERIES_FOR_ROAD, stufe: 1);
        int ganz = Wege(karte).Length;
        Warte(karte, 50);
        Assert.Equal(ganz, Wege(karte).Length);

        Baum(karte, 20, 10, 0);
        karte.RegrowRoads(DataMap.ROAD_REGROW_SECONDS - 1f);
        Assert.Equal(ganz, Wege(karte).Length);
        karte.RegrowRoads(1f);
        Assert.Equal(ganz - 1, Wege(karte).Length);
        Assert.Equal(18, Wege(karte).Max(w => w.X));   // am Waldende, nicht am Lager
        Warte(karte, 50);
        Assert.Empty(Wege(karte));
    }

    [Fact]
    public void SteheNochBaeumeInDerNaeheBleibtDerWeg()
    {
        var karte = Karte();
        Baum(karte, 20, 10, 100);
        Liefern(karte, Lager(karte, 5, 10), 20, 10, DataMap.DELIVERIES_FOR_ROAD);
        int ganz = Wege(karte).Length;
        Baum(karte, 20, 10, 0);
        Baum(karte, 19 + DataMap.WORK_ROAD_KEEP, 12, 1);
        Warte(karte, 50);
        Assert.Equal(ganz, Wege(karte).Length);
    }

    [Fact]
    public void StrassenZwischenGebaeudenBleibenUndNurDerAbzweigWaechstZu()
    {
        var karte = Karte();
        karte.AddBuilding(30, 9, "Stadtzentrum", 0, 4);
        var lager = Lager(karte, 5, 10);
        Assert.True(karte.ConnectBuilding(lager, 1) > 0);
        var strasse = Wege(karte);
        Baum(karte, 18, 20, 100);
        Assert.True(Liefern(karte, lager, 18, 20, DataMap.DELIVERIES_FOR_ROAD, stufe: 1) > 0);
        Baum(karte, 18, 20, 0);
        Warte(karte, 100);
        Assert.Equal(strasse, Wege(karte));
    }

    /// <summary>Wege aus älteren Spielständen hängen teils nur über Eck zusammen - sie rissen in der Mitte auf.</summary>
    [Fact]
    public void EinWegUeberEckReisstNichtAufUndWaechstNurVomEndeHerZu()
    {
        var karte = Karte();
        Lager(karte, 5, 5);
        Lager(karte, 20, 16);
        for (int i = 0; i < 6; i++) karte.LayPath(7 + 2 * i, 7 + i, 1);        // ab der Ecke des ersten Lagers,
        for (int i = 0; i < 6; i++) karte.LayPath(8 + 2 * i, 7 + i, 1);        // je zwei Kacheln gerade, dann über Eck
        for (int y = 13; y <= 15; y++) karte.LayPath(19, y, 1);                // bis an die Ecke des zweiten
        var strasse = Wege(karte);
        Warte(karte, 100);
        Assert.Equal(strasse, Wege(karte));

        for (int i = 1; i <= 8; i++) karte.LayPath(30 + i % 2, 2 + i, 1);      // ein Zickzack ohne Gebäude
        karte.RegrowRoads(DataMap.ROAD_REGROW_SECONDS);
        Assert.Equal(strasse.Length + 6, Wege(karte).Length);
        Warte(karte, 100);
        Assert.Equal(strasse, Wege(karte));
    }

    [Fact]
    public void DerSpielstandBehaeltDieZaehler()
    {
        var karte = Karte();
        Liefern(karte, Lager(karte, 5, 10), 20, 10, DataMap.DELIVERIES_FOR_ROAD - 1);
        var save = SaveGameMapper.Capture(karte, new DataPlayer(0, "Spieler", "Briten"), new DataPlayer(1, "Gegner", "Azteken"), MapSize.Test);
        var (geladen, _, _) = SaveGameMapper.Restore(save);
        Assert.True(geladen.NoteDelivery(geladen.Buildings.Single(), 20, 10, 0) > 0);

        save.Deliveries = null;   // älterer Spielstand
        (geladen, _, _) = SaveGameMapper.Restore(save);
        Assert.Equal(0, geladen.NoteDelivery(geladen.Buildings.Single(), 20, 10, 0));
    }
}
