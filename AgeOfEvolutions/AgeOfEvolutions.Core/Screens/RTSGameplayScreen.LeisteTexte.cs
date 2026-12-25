using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Localization;
using AgeRules = AoE.Core.Economy.AgeRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using MarketPrices = AoE.Core.Economy.MarketPrices;
using Resource = AoE.Core.Entities.Resource;
using TechRules = AoE.Core.Economy.TechRules;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Der Status eines Gebäudes für die Leiste, solange es ausgewählt ist.
    /// VERTRAG - Teile mit drei Leerzeichen "   " getrennt (WrapHudText bricht dort um), nur
    /// Zeichen 32 bis 254 (kein Gedankenstrich, keine Pfeile):
    /// - Zuerst der Name (b.Type), bei fremden Gebäuden (OwnerId ungleich 0) mit " (Gegner)",
    ///   ab drei Spielern mit Name und Farbe des Besitzers (PlayerLabel).
    /// - Dann "{b.Health}/{b.MaxHealth} LP".
    /// - Eine Baustelle (nicht IsComplete): dann noch "Bau {p} %" mit p =
    ///   (int)(b.Construction.Progress * 100), sonst nichts.
    /// - Eine Reparatur (b.Repair nicht null): dann noch "Reparatur {p} %" mit
    ///   p = (int)(b.Repair.Progress * 100), sonst nichts.
    /// - Fertig, und es ist ein Stadtzentrum, dessen Besitzer gerade aufsteigt (Ages.Target
    ///   nicht null): "Aufstieg in die {AgeRules.NameOf(Target)} {p} %" mit Ages.Progress.
    /// - Sonst, wenn das Gebäude forscht (b.Research.Current nicht null, P2):
    ///   "forscht: {TechRules.NameOf(Current)} {p} %" mit p aus b.Research.Progress, sonst nichts.
    /// - Sonst, wenn b.Training.Count > 0: steht die Ausbildung (Training.IsBlocked),
    ///   "wartet auf Platz (Häuser bauen)", sonst "bildet aus: {Name} {p} %" mit dem Namen
    ///   der ersten Einheit (CoreUnits.GermanName(Training.Units[0])) und p aus
    ///   Training.Progress; stehen weitere in der Warteschlange, dahinter
    ///   "+{Count - 1} in der Warteschlange".
    /// </summary>
    internal string BuildingStatus(Data.Building b)
    {
        // Name, bei fremden Gebäuden mit Hinweis auf den Gegner
        string text = Lang.T(b.Type) + (b.OwnerId == 0 ? "" : players.Length > 2 ? " - " + PlayerLabel(b.OwnerId) : Lang.T(" (Gegner)"));
        text += "   " + Lang.F("{0}/{1} LP", b.Health, b.MaxHealth);
        // Abriss: eigene Gebäude und Baustellen, nur nicht das letzte Stadtzentrum
        if (b.OwnerId == 0 && CanDemolish(b))
            text += "   " + Lang.T("Entf oder Rücktaste: abreißen");

        // Baustelle: Bau-Fortschritt
        if (!b.IsComplete)
        {
            text += "   " + Lang.F("Bau {0} %", (int)(b.Construction.Progress * 100));
            return text;
        }

        // Reparatur: Fortschritt der Wiederherstellung
        if (b.Repair is { } repair)
            text += "   " + Lang.F("Reparatur {0} %", (int)(repair.Progress * 100));

        // Fertiges Stadtzentrum, dessen Besitzer gerade aufsteigt
        var ages = PlayerById(b.OwnerId).Ages;
        if (IsAdvancing(b) && ages.Target is { } target)
        {
            text += "   " + Lang.F("Aufstieg in die {0} {1} %", Lang.T(AgeRules.NameOf(target)), (int)(ages.Progress * 100));
            return text;
        }

        // Forscht das Gebäude gerade, zeigt die Leiste die Forschung (P2)
        if (b.Research.Current is { } tech)
        {
            text += "   " + Lang.F("forscht: {0} {1} %", Lang.T(TechRules.NameOf(tech)), (int)(b.Research.Progress * 100));
            return text;
        }

        // Ausbildung in der Warteschlange
        if (b.Training.Count > 0)
        {
            if (b.Training.IsBlocked)
            {
                text += "   " + Lang.T("wartet auf Platz (Häuser bauen)");
            }
            else
            {
                // Der Name kommt aus CoreUnits (P1: auch Miliz, Bogenschütze, Späher)
                string unitName = UnitName(b.Training.Units[0], b.OwnerId);
                text += "   " + Lang.F("bildet aus: {0} {1} %", Lang.T(unitName), (int)(b.Training.Progress * 100));
                if (b.Training.Count > 1)
                    text += "   " + Lang.F("+{0} in der Warteschlange", b.Training.Count - 1);
            }
        }

        // Fertiger Markt (F8): die Kurse, die für alle gelten - was 100 Stück kosten und bringen
        if (b.Core.BuildingType == BuildingType.Market)
        {
            var m = tileMap.Market;
            text += "   " + Lang.T("je 100 kaufen/verkaufen:");
            foreach (var good in MarketPrices.Goods)
                text += "   " + Lang.F("{0} {1}/{2} Gold", ResourceName(good), m.BuyCost(good), m.SellGain(good));
        }
        // Fertiges eigenes Kloster (F16): seine Reliquien - fremde verrät die Leiste nicht
        if (b.OwnerId == 0)
            text += RelicStatus(b);
        return text;
    }

    /// <summary>Kosten als Text, etwa „275 Holz, 100 Stein".</summary>
    private static string CostText(Dictionary<Resource, int> cost)
        => string.Join(", ", cost.Select(c => $"{c.Value} {ResourceName(c.Key)}"));

    /// <summary>
    /// Zerlegt einen Leistentext an seinen Dreifach-Leerzeichen in Zeilen von
    /// höchstens <paramref name="maxWidth"/> Pixeln. Ein einzelner zu langer
    /// Abschnitt bleibt eine eigene Zeile.
    /// </summary>
    private List<string> WrapHudText(string text, float maxWidth)
    {
        var lines = new List<string>();
        string line = "";
        foreach (var part in text.Split("   "))
        {
            string candidate = line.Length == 0 ? part : line + "   " + part;
            if (line.Length > 0 && ScreenManager.Font.MeasureString(candidate).X > maxWidth)
            {
                lines.Add(line);
                line = part;
            }
            else
            {
                line = candidate;
            }
        }
        if (line.Length > 0)
            lines.Add(line);
        return lines;
    }
}
