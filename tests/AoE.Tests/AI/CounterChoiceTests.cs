using System.Collections.Generic;
using AoE.Core.Ai;
using AoE.Core.Economy;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Konter-Wahl der KI (F2, „KI stellt ihre Wellen nach dem zusammen, was sie vom Gegner sieht“;
/// Nutzer 2026-12-17 „ok, mach weiter“ nach der Frage, ob der Computergegner Speerkämpfer, Plänkler
/// und Ritter ausbilden soll): die Kaserne bildet Speerkämpfer statt Milizen, wenn im zuletzt
/// gesehenen Heer die Reiter mindestens ein Drittel (und mindestens zwei) sind; der Schießstand
/// Plänkler statt Bogenschützen, wenn es die Schützen sind - beides ab der Feudalzeit. Der Stall
/// bildet ab der Ritterzeit Ritter statt Späher aus, wenn 60 Nahrung und 75 Gold da sind.
/// </summary>
public class CounterChoiceTests
{
    private static EnemyInfo Feind(UnitKind? art, bool gebaeude = false) => new(5, 5, gebaeude, 40, Kind: art);
    private static readonly ResourceVector Reich = new(1000, 1000, 1000, 1000);

    [Fact]
    public void Lagebild_zaehlt_Soldaten_Reiter_und_Schuetzen()
    {
        var bild = EnemyPicture.Of(new List<EnemyInfo>
        {
            Feind(UnitKind.Cavalry), Feind(UnitKind.Knight), Feind(UnitKind.Archer), Feind(UnitKind.Skirmisher),
            Feind(UnitKind.Militia), Feind(UnitKind.Spearman), Feind(UnitKind.Catapult),
            Feind(UnitKind.Villager), Feind(null), Feind(null, gebaeude: true), Feind(UnitKind.Cavalry, gebaeude: true),
        });
        Assert.Equal(new EnemyPicture(7, 2, 2), bild);
        Assert.Equal(new EnemyPicture(0, 0, 0), EnemyPicture.Of(new List<EnemyInfo>()));
    }

    [Theory]
    [InlineData(2, 6, true)]    // genau ein Drittel
    [InlineData(2, 7, false)]   // weniger als ein Drittel
    [InlineData(1, 1, false)]   // ein einzelner zählt nicht
    [InlineData(3, 3, true)]
    [InlineData(0, 0, false)]
    public void Uebergewicht_ab_zwei_und_einem_Drittel(int teil, int soldaten, bool erwartet)
        => Assert.Equal(erwartet, CounterChoice.Dominant(teil, soldaten));

    [Fact]
    public void Kaserne_Speer_gegen_Reiter_ab_der_Feudalzeit()
    {
        var reiter = new EnemyPicture(5, 2, 0);
        Assert.Equal(UnitKind.Spearman, CounterChoice.For(UnitKind.Militia, Age.Feudal, reiter, Reich));
        Assert.Equal(UnitKind.Spearman, CounterChoice.For(UnitKind.Militia, Age.Imperial, reiter, Reich));
        Assert.Equal(UnitKind.Militia, CounterChoice.For(UnitKind.Militia, Age.Dark, reiter, Reich));
        Assert.Equal(UnitKind.Militia, CounterChoice.For(UnitKind.Militia, Age.Feudal, new EnemyPicture(7, 2, 5), Reich));
        Assert.Equal(UnitKind.Militia, CounterChoice.For(UnitKind.Militia, Age.Castle, default, Reich));
    }

    [Fact]
    public void Schiessstand_Plaenkler_gegen_Schuetzen_ab_der_Feudalzeit()
    {
        var schuetzen = new EnemyPicture(4, 0, 3);
        Assert.Equal(UnitKind.Skirmisher, CounterChoice.For(UnitKind.Archer, Age.Feudal, schuetzen, Reich));
        Assert.Equal(UnitKind.Archer, CounterChoice.For(UnitKind.Archer, Age.Dark, schuetzen, Reich));
        Assert.Equal(UnitKind.Archer, CounterChoice.For(UnitKind.Archer, Age.Feudal, new EnemyPicture(4, 3, 1), Reich));
    }

    [Fact]
    public void Stall_Ritter_ab_der_Ritterzeit_wenn_bezahlbar()
    {
        Assert.Equal(new ResourceVector(60, 0, 75, 0), CounterChoice.KnightCost);
        Assert.Equal(UnitKind.Knight, CounterChoice.For(UnitKind.Cavalry, Age.Castle, default, Reich));
        Assert.Equal(UnitKind.Knight, CounterChoice.For(UnitKind.Cavalry, Age.Imperial, default, new ResourceVector(60, 0, 75, 0)));
        Assert.Equal(UnitKind.Cavalry, CounterChoice.For(UnitKind.Cavalry, Age.Feudal, default, Reich));
        Assert.Equal(UnitKind.Cavalry, CounterChoice.For(UnitKind.Cavalry, Age.Castle, default, new ResourceVector(1000, 1000, 74, 0)));
        Assert.Equal(UnitKind.Cavalry, CounterChoice.For(UnitKind.Cavalry, Age.Castle, default, new ResourceVector(59, 1000, 1000, 0)));
    }

    [Fact]
    public void Andere_Rollen_bleiben()
    {
        var alles = new EnemyPicture(9, 3, 3);
        Assert.Equal(UnitKind.Catapult, CounterChoice.For(UnitKind.Catapult, Age.Castle, alles, Reich));
        Assert.Equal(UnitKind.Spearman, CounterChoice.For(UnitKind.Spearman, Age.Castle, alles, Reich));
        Assert.Equal(UnitKind.Villager, CounterChoice.For(UnitKind.Villager, Age.Castle, alles, Reich));
    }
}
