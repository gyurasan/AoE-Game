using AoE.Core.World;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Ägyptische Kleidung der Menschen (Nutzer 2026-12-22: „die gebäude sind zwar egyptisch aber die Soldaten
/// und dorfbewohner sehen nicht so aus“): zu jedem Figurenbild unter Einheiten/ liegt das ägyptische unter
/// Einheiten/aegypten/ - derselbe Name, derselbe Unterordner des Zeitalters.
/// </summary>
public class AegyptenKleidungTests
{
    [Theory]
    [InlineData("Einheiten/dorfbewohner_blau", "Einheiten/aegypten/dorfbewohner_blau")]
    [InlineData("Einheiten/feudal/dorfbewohner_holz1_rot", "Einheiten/aegypten/feudal/dorfbewohner_holz1_rot")]
    [InlineData("Einheiten/miliz_schlag8_blau", "Einheiten/aegypten/miliz_schlag8_blau")]
    [InlineData("Einheiten/moench_reliquie_lauf3_rot", "Einheiten/aegypten/moench_reliquie_lauf3_rot")]
    public void FigurenbildBekommtDenAegyptischenNamen(string europa, string aegypten)
        => Assert.Equal(aegypten, EgyptClothes.EgyptAsset(europa));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("Einheiten/")]
    [InlineData("Gebaeude/haus_blau")]
    [InlineData("Gebaeude/aegypten/dunkel/haus_blau")]
    [InlineData("Einheiten/aegypten/dorfbewohner_blau")]
    [InlineData("einheiten/dorfbewohner_blau")]
    public void AndereNamenHabenKeinAegyptischesBild(string? asset)
        => Assert.Null(EgyptClothes.EgyptAsset(asset));

    [Fact]
    public void OrdnerStehtFest()
        => Assert.Equal("Einheiten/aegypten/", EgyptClothes.FOLDER);
}
