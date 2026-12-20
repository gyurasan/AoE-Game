using AoE.Core.Map;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Bugliste 2026-12-20, Punkt 1: neue Einheiten erschienen in einer zugebauten Tasche am Stadtzentrum.
/// <see cref="SpawnSearch.FindCell"/> sucht wie bisher Ring um Ring, nimmt aber nur Kacheln, von denen
/// ein Weg hinausführt (<see cref="SpawnSearch.IsOpen"/>); gibt es keine, die erste freie wie früher.
/// </summary>
public class SpawnSearchTests
{
    // Ein Gebäude auf freiem Feld: alles begehbar außer seiner Grundfläche
    private static Func<int, int, bool> Feld(int bx, int by, int w, int h)
        => (x, y) => !(x >= bx && x < bx + w && y >= by && y < by + h);

    private static readonly Func<int, int, bool> Frei = (_, _) => false;

    [Fact]
    public void Auf_freiem_Feld_die_Kachel_oben_links_wie_bisher()
    {
        Assert.Equal((9, 9), SpawnSearch.FindCell(10, 10, 4, 4, Feld(10, 10, 4, 4), Frei));
    }

    [Fact]
    public void Belegte_Kacheln_werden_uebersprungen()
    {
        Assert.Equal((10, 9), SpawnSearch.FindCell(10, 10, 4, 4, Feld(10, 10, 4, 4),
                                                   (x, y) => (x, y) == (9, 9)));
    }

    // Die Lage aus der Partie: Stadtzentrum (101,52) 4×4, Schießstand (98,50) 3×3, Bergbaulager
    // (100,48) 2×2, Häuser (102,49) und (104,50) 2×2 schließen (101,50), (101,51), (102,51) und
    // (103,51) ein; rechts daneben die Kaserne (105,52) 3×3.
    private static bool Verbaut(int x, int y)
    {
        bool In(int bx, int by, int s) => x >= bx && x < bx + s && y >= by && y < by + s;
        return In(101, 52, 4) || In(98, 50, 3) || In(100, 48, 2) || In(102, 49, 2) || In(104, 50, 2)
               || In(105, 52, 3);
    }

    private static readonly (int, int)[] Tasche = { (101, 50), (101, 51), (102, 51), (103, 51) };

    [Fact]
    public void Die_Tasche_aus_der_Partie_ist_nicht_offen()
    {
        foreach (var (x, y) in Tasche)
            Assert.False(SpawnSearch.IsOpen(x, y, (a, b) => !Verbaut(a, b)), $"({x},{y})");
        Assert.True(SpawnSearch.IsOpen(100, 53, (a, b) => !Verbaut(a, b)));
    }

    [Fact]
    public void Die_neue_Einheit_erscheint_ausserhalb_der_Tasche()
    {
        // Ring 1 läuft zeilenweise von (100,51): (101,51) bis (103,51) liegen in der Tasche,
        // (104,51) und (105,51) sind verbaut, in Zeile 52 auch (100,52) und (105,52) - die erste
        // offene ist (100,53).
        Assert.Equal((100, 53), SpawnSearch.FindCell(101, 52, 4, 4, (a, b) => !Verbaut(a, b), Frei));
    }

    [Fact]
    public void Ist_nichts_offen_die_erste_freie_Kachel_wie_frueher()
    {
        // Ein Kasten aus 3×3 Kacheln, in der Mitte ein Gebäude: acht freie Kacheln, keine offen
        bool Kasten(int x, int y) => x >= 4 && x <= 6 && y >= 4 && y <= 6 && (x, y) != (5, 5);
        Assert.Equal((4, 4), SpawnSearch.FindCell(5, 5, 1, 1, Kasten, Frei));
    }

    [Fact]
    public void Ohne_begehbare_Kachel_null()
    {
        Assert.Null(SpawnSearch.FindCell(5, 5, 2, 2, (_, _) => false, Frei));
    }

    [Fact]
    public void Offen_heisst_genug_Kacheln_erreichbar()
    {
        Assert.False(SpawnSearch.IsOpen(3, 3, (_, _) => false));            // Start nicht begehbar
        Assert.True(SpawnSearch.IsOpen(3, 3, (_, _) => true));               // freies Feld
        // Ein Gang aus genau OpenSize Kacheln reicht, einer weniger nicht
        int n = SpawnSearch.OpenSize;
        Assert.True(SpawnSearch.IsOpen(0, 0, (x, y) => y == 0 && x >= 0 && x < n));
        Assert.False(SpawnSearch.IsOpen(0, 0, (x, y) => y == 0 && x >= 0 && x < n - 1));
        // Schräg zählt nicht als Verbindung (nur die vier Nachbarn)
        Assert.False(SpawnSearch.IsOpen(0, 0, (x, y) => (x, y) == (0, 0) || x >= 1 && y >= 1));
    }
}
