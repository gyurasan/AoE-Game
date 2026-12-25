using AgeOfEvolutions.Core.Screens;
using Xunit;

namespace AoE.Tests;

/// <summary>Das Spieltempo für Tests: 1 bis 10 Schritte je Bild (Nutzer 2026-12-25: „Tempo über 8 für Testing ist ok“).</summary>
public class TempoTests
{
    [Theory]
    [InlineData(0, 1)]
    [InlineData(8, 8)]
    [InlineData(10, 10)]
    [InlineData(99, 10)]
    public void Tempo_liegt_zwischen_1_und_10(int gewuenscht, int gilt)
    {
        var spiel = new RTSGameplayScreen { Tempo = gewuenscht };
        Assert.Equal(gilt, spiel.Tempo);
    }
}
