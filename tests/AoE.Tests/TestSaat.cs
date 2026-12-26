using AgeOfEvolutions.Core.Data;

namespace AoE.Tests;

/// <summary>Erzeugt etwas mit fester Kartensaat. <see cref="TileMap.TestSeed"/> gilt nur im eigenen Faden, andere Tests merken nichts.</summary>
internal static class TestSaat
{
    public static void Mit(int saat, Action erzeuge)
    {
        TileMap.TestSeed = saat;
        try { erzeuge(); }
        finally { TileMap.TestSeed = null; }
    }
}
