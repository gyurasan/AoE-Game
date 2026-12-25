using AgeOfEvolutions.Core.Audio;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Lautstärke (Nutzer 2026-12-16: „Die Sound (nicht die Musik) lässt sich zwar im Menü umstellen, hat
/// aber scheinbar keine Wirkung“; dann „FX Lautstärke“, das Maximum aller Geräusche): der Menüklick
/// folgt ihr geradlinig - vorher spielte er immer voll. Dass das laufende Spiel eine geänderte
/// Einstellung sofort übernimmt und die Musik nur „Musik im Spiel“ folgt, prüft tools/spielablauf
/// lautstaerke.
/// </summary>
public class LautstaerkeTests
{
    // Menüklick: 0 bis 100 % geradlinig, außerhalb begrenzt
    [Theory]
    [InlineData(0, 0f)]
    [InlineData(25, 0.25f)]
    [InlineData(60, 0.6f)]
    [InlineData(100, 1f)]
    [InlineData(150, 1f)]
    [InlineData(-10, 0f)]
    public void Menueklick_folgt_der_Einstellung(int percent, float expected)
    {
        Assert.Equal(expected, SoundBoard.EffectVolume(percent), 5);
    }
}
