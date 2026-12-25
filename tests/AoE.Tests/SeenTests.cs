using Xunit;
using MapSettings = AgeOfEvolutions.Core.Data.MapSettings;
using MapSize = AgeOfEvolutions.Core.Data.MapSize;
using MapStyle = AgeOfEvolutions.Core.Data.MapStyle;

namespace AoE.Tests;

/// <summary>
/// Seen auf der Europa-Karte (Nutzer 2026-12-13: „die seen in Europa etwa um 40% jeweils grösser
/// machen“, „die sind normalerweise recht klein“): der Seeradius wächst um 40 %, auf jeder
/// Kartengröße; die Oasen in Ägypten sind seit 2026-12-25 2,7-mal so groß, die Wiking-Karte hat keine Seen.
/// Wie groß die Seen auf erzeugten Karten werden, misst tools/kartenpruefung (Gruppe seen).
/// </summary>
public class SeenTests
{
    [Theory]
    [InlineData(MapSize.Standard)]
    [InlineData(MapSize.Continent)]
    [InlineData(MapSize.World)]
    [InlineData(MapSize.Test)]
    public void Europa_Seen_Sind_40_Prozent_Groesser(MapSize groesse)
    {
        Assert.Equal(1.4f, MapSettings.EUROPA_LAKE_SCALE);
        Assert.Equal(MapSettings.EUROPA_LAKE_SCALE, MapSettings.ForStyle(MapStyle.Europa, groesse).LakeScale);
        // Nutzer 2026-12-23: „in egypten die Oasen bitte doppelt so gross machen“
        // Nutzer 2026-12-25: „die Oasen können wir noch etwas vergrössern. etwa 80% grösser“ (Fläche: 2,7² / 2² = 1,8)
        Assert.Equal(2.7f, MapSettings.ForStyle(MapStyle.Egypten, groesse).LakeScale);
        Assert.Equal(1f, MapSettings.ForStyle(MapStyle.Wiking, groesse).LakeScale);
        Assert.Equal(1f, MapSettings.ForSize(groesse).LakeScale);
    }
}
