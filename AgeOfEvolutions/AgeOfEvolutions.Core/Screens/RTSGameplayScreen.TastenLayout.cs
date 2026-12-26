using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using AgeOfEvolutions.Core.Simulation;
using Age = AoE.Core.Economy.Age;
using AgeRules = AoE.Core.Economy.AgeRules;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using BuildingType = AoE.Core.Entities.BuildingType;
using CoreVillager = AoE.Core.Entities.Villager;
using Resource = AoE.Core.Entities.Resource;
using TechEffects = AoE.Core.Economy.TechEffects;
using TechRules = AoE.Core.Economy.TechRules;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private int _buttonsLayoutHeight;    // Fensterhöhe, für die _buttons angelegt sind

    private bool _buttonsLayoutBuilders; // ob dabei ein Dorfbewohner ausgewählt war

    private Age _buttonsLayoutAge;       // und welches Zeitalter galt

    private Data.Building _buttonsLayoutBuilding;   // und welches Gebäude ausgewählt war

    private int _buttonsLayoutTechs = -1;           // und welcher Forschungsstand galt (Techs.Version)

    private List<UnitType> _buttonsLayoutSelectionTypes = new();   // und welche Einheitenarten in der Auswahl waren

    private int _buttonsLayoutArmy = -1;            // und wie viele Soldaten in der Auswahl waren (Formationstasten)

    // Befehlstasten in der unteren Leiste: ein mal anlegen (LayoutButtons),
    // dann nur noch den Zustand zeichnen. Der goldene Rahmen folgt placing.
    private void LayoutButtons()
    {
        // Neu anlegen, wenn sich die Fensterhöhe geändert hat - sonst blieben
        // die Tasten nach dem Vergrößern an der alten Stelle über der Karte -
        // oder die Auswahl: die Bautasten gibt es nur, solange ein Dorfbewohner
        // ausgewählt ist. Q (Stadtzentrum) und „." brauchen keine Auswahl.
        // Ebenso beim Zeitalter: es schaltet Gebäude frei, und A (Aufstieg)
        // gibt es nur, solange ein nächstes Zeitalter folgt.
        bool builders = VillagerSelected();
        var age = player1.Ages.Current;
        // Die Auswahl-Filter-Tasten (eigene Reihe unten) hängen an den in der
        // Auswahl vertretenen Einheitenarten — die gehören zum Layout-Zustand
        var selectedTypes = (_fullSelection ?? selectedUnits).Select(u => u.Type).Distinct().ToList();
        // Die Formationstasten (Angriff/Verteidigung) hängen an der Zahl der
        // Soldaten in der Auswahl (wie der Aufstellungs-Marsch in IssueCommand:
        // alles außer Dorfbewohnern und Schiffen) — zwei zeigen die Tasten, einer nicht
        int armyCount = selectedUnits.Count(u => u.OwnerId == 0 && !u.IsShip && !(u.Core is CoreVillager));
        if (_buttons.Count > 0 && _buttonsLayoutHeight == screenBounds.Height
            && _buttonsLayoutBuilders == builders && _buttonsLayoutAge == age
            && _buttonsLayoutBuilding == selectedBuilding
            && _buttonsLayoutTechs == player1.Techs.Version
            && _buttonsLayoutSelectionTypes.SequenceEqual(selectedTypes)
            && _buttonsLayoutArmy == armyCount)
            return;
        _buttons.Clear();
        _buttonsLayoutHeight = screenBounds.Height;
        _buttonsLayoutBuilders = builders;
        _buttonsLayoutAge = age;
        _buttonsLayoutBuilding = selectedBuilding;
        _buttonsLayoutTechs = player1.Techs.Version;
        _buttonsLayoutSelectionTypes = selectedTypes;
        _buttonsLayoutArmy = armyCount;
        int size = 60, gap = 6;
        int x = 10, y = screenBounds.Height - HUD_BOTTOM_HEIGHT + 14;
        // Q (Dorfbewohner) und A (Zeitalter) gibt es nur mit ausgewähltem
        // eigenem Stadtzentrum
        // Ausbildungstasten: ist ein fertiges eigenes Gebäude ausgewählt,
        // bekommt es seine Einheiten aus Products (ab deren Zeitalter); die
        // Taste Q heißt je Gebäude etwas anderes
        if (selectedBuilding is { OwnerId: 0, IsComplete: true } building)
        {
            foreach (var entry in GameSimulation.Products.Where(p => p.Building == building.Core.BuildingType && p.From <= age))
            {
                // Rechtsklick nimmt die zuletzt eingereihte dieser Art wieder heraus
                var b = building;
                AddButton(ref x, size, gap, y, ProductKeys[entry.Unit].ToString(),
                          sim.UnitName(entry.Unit, 0),
                          Lang.F("{0}, {1} s   Rechtsklick bricht eine Ausbildung ab", GameSimulation.CostText(entry.Cost),
                              (int)MathF.Round(entry.Seconds / TechEffects.TrainingFactor(
                                  player1.Techs, entry.Building))),
                          null, () => Train(b, entry.Unit),
                          n => CancelTraining(b, entry.Unit, n));
            }
            // Forschungen (P2): je Forschung des Gebäudes, die der Spieler in
            // seinem Zeitalter starten darf, eine Taste mit Kosten, Dauer und Wirkung
            foreach (var (tech, key) in Researches.Where(r => TechRules.BuildingOf(r.Tech) == building.Core.BuildingType
                                                             && player1.Techs.CanStart(r.Tech, age)))
            {
                var b = building;
                AddButton(ref x, size, gap, y, key.ToString(),
                          TechRules.NameOf(tech),
                          $"{GameSimulation.CostText(TechRules.CostOf(tech))}, {(int)TechRules.SecondsOf(tech)} s   {Lang.T(TechRules.EffectOf(tech))}",
                          () => Research(b, tech));
            }
            // Markt (F8): je Gut oben die Kaufen-, direkt darunter die Verkaufen-Taste
            if (building.Core.BuildingType == BuildingType.Market)
            {
                int xSell = x;
                foreach (var (good, buyKey, sellKey) in MarketKeys)
                {
                    AddMarketButton(ref x, size, gap, y, building, good, true, buyKey);
                    AddMarketButton(ref xSell, size, gap, y + size + gap, building, good, false, sellKey);
                }
            }
        }
        // A (Zeitalter) gibt es nur mit ausgewähltem eigenem Stadtzentrum und
        // solange ein nächstes Zeitalter folgt
        if (SelectedOwnTownCenter() != null && AgeRules.Next(age) is { } next)
            AddButton(ref x, size, gap, y, "A", "Zeitalter",
                      $"{Lang.T(AgeRules.NameOf(next))}, {GameSimulation.CostText(AgeRules.CostOf(next))}", AdvanceAge);
        // Abriss (Nutzer 2026-12-21: „wenn ein Dorfbewohner ein gebäude anfäng und nicht fertig stellt, muss es
        // auch wieder abgerissen werden können“): eine Taste für das ausgewählte eigene Gebäude oder die
        // Baustelle, dieselbe Wirkung wie Entf oder die Rücktaste - nie beim letzten Stadtzentrum (CanDemolish)
        if (selectedBuilding is { OwnerId: 0 } abriss && sim.CanDemolish(abriss))
            AddButton(ref x, size, gap, y, "Entf", "Abriss",
                      abriss.IsComplete ? Lang.T("reißt das Gebäude ab, die Hälfte der Kosten kommt zurück")
                                        : Lang.T("reißt die Baustelle ab, Verbautes kommt halb zurück, der Rest ganz"),
                      () => sim.DemolishBuilding(0, abriss));
        if (builders)
        {
            // Erste Tastenreihe: nur die Einträge mit Row 0
            foreach (var e in BuildMenu.Where(e => e.Row == 0 && AgeRules.IsUnlocked(e.Type, age)))
                AddButton(ref x, size, gap, y, e.Key.ToString().ToUpperInvariant(),
                          GameSimulation.BuildingName(e.Type), GameSimulation.CostText(BuildingRules.CostOf(e.Type)), e.Type,
                          () => TogglePlacing(e.Type));
        }
        AddButton(ref x, size, gap, y, ".", "Untätig", Lang.T("nächster untätiger Dorfbewohner"),
                  SelectNextIdleVillager);
        // Zweite Reihe: nur wenn builders, direkt unter der ersten, links bündig
        if (builders)
        {
            int x2 = 10;
            int y2 = y + size + gap;
            foreach (var e in BuildMenu.Where(e => e.Row == 1 && AgeRules.IsUnlocked(e.Type, age)))
                AddButton(ref x2, size, gap, y2, e.Key.ToString().ToUpperInvariant(),
                          GameSimulation.BuildingName(e.Type), GameSimulation.CostText(BuildingRules.CostOf(e.Type)), e.Type,
                          () => TogglePlacing(e.Type));
        }

        // Auswahl-Filter-Tasten: die Auswahl mischt zwei oder mehr Einheitenarten,
        // dann liegt unter den Befehlstasten eine eigene Reihe mit einer Taste je
        // Art (Dorfbewohner, Miliz, Bogenschütze, ...). Der Klick wählt aus der
        // aktuellen Auswahl nur diese Art für den nächsten Befehl (SelectOnlyType);
        // danach ist wieder die ganze Auswahl aktiv. Die Reihe bleibt solange stehen.
        //
        // Formationstasten: sind zwei oder mehr Soldaten ausgewählt, stehen in
        // derselben untersten Reihe — rechts neben den Filtertasten, mit etwas
        // Abstand — die Tasten der Aufstellungen (Angriff, Verteidigung). Der Klick
        // wählt die Aufstellung des nächsten Aufstellungs-Marsches
        // (SetSelectedFormation); die gewählte Taste ist gold markiert
        // (DrawCommandButton, _selectedFormation). Eine eigene vierte Reihe gibt es
        // nicht: die Leiste hat nur drei, die Filterreihe läge sonst auf der
        // zweiten Bautastenreihe, sobald Dorfbewohner mit in der Auswahl sind.
        int xBottom = 10;
        int yBottom = screenBounds.Height - 6 - size;   // unterste Reihe, 6 px über dem Fensterboden
        if (selectedTypes.Count >= 2)
        {
            for (int i = 0; i < selectedTypes.Count && i < FilterKeys.Length; i++)
            {
                var t = selectedTypes.OrderBy(t => (int)t).ElementAt(i);
                string name = sim.UnitName(t, 0);
                string key = FilterKeys[i].ToString().Replace("D", "");
                AddButton(ref xBottom, size, gap, yBottom, key, name,
                          Lang.F("nächster Befehl nur für: {0}   Umschalt+Klick: aus der Auswahl nehmen", Lang.T(name)),
                          null, () => SelectOnlyType(t), hotkey: key, shiftAction: () => RemoveGroup(t));
            }
            xBottom += 2 * gap;   // sichtbare Lücke zwischen Filter- und Formationstasten
        }
        if (armyCount >= 2)
        {
            AddButton(ref xBottom, size, gap, yBottom, "Angriff", "Angriff",
                      Lang.T("Nahkämpfer vorn, Schützen dahinter — gilt für den nächsten Marsch"),
                      null, () => SetSelectedFormation(AoE.Core.Ai.FormationLayout.Angriff),
                      null, AoE.Core.Ai.FormationLayout.Angriff);
            AddButton(ref xBottom, size, gap, yBottom, "Verteidigung", "Verteidigung",
                      Lang.T("Schusslinie vorn, Schild dahinter — gilt für den nächsten Marsch"),
                      null, () => SetSelectedFormation(AoE.Core.Ai.FormationLayout.Verteidigung),
                      null, AoE.Core.Ai.FormationLayout.Verteidigung);
        }
    }

    private void AddButton(ref int x, int size, int gap, int y, string label, string name,
                           string hint, Action action, string? hotkey = null)
    {
        AddButton(ref x, size, gap, y, label, name, hint, null, action, hotkey: hotkey);
    }

    private void AddButton(ref int x, int size, int gap, int y, string label, string name,
                           string hint, BuildingType? type, Action action, Action<int> rightAction = null,
                           AoE.Core.Ai.FormationLayout? formation = null, string? hotkey = null,
                           Action shiftAction = null)
    {
        // Mit Symbol quadratisch - Name und Kosten nennt die Leiste beim Zeigen.
        // Ohne Symbol (Datei fehlt, tools/spielablauf) so breit wie der Name:
        // „Bergbaulager" ist breiter als eine quadratische Taste
        // Das Symbol zuerst nach dem Namen holen: dieselbe Taste Q heißt je
        // Gebäude etwas anderes (Dorfbewohner, Miliz, Bogenschütze, Späher);
        // nur wenn es dort keins gibt, nach der Taste
        if (!_nameIcons.TryGetValue(name, out var icon))
            _buttonIcons.TryGetValue(label, out icon);
        int width = icon != null
            ? size
            : Math.Max(size, (int)(ScreenManager?.Font?.MeasureString(Lang.T(name)).X ?? 0f) + 8);
        _buttons.Add(new CommandButton
        {
            Rect = new Rectangle(x, y, width, size),
            Label = label, Name = name, Hint = hint, Hotkey = hotkey,
            Type = type, Action = action, RightAction = rightAction, Icon = icon,
            Formation = formation, ShiftAction = shiftAction,
        });
        x += width + gap;
    }

    /// <summary>
    /// Eine Markttaste (F8) für das Gut <paramref name="good"/>: kaufen oder verkaufen. Ein Klick
    /// handelt ein Los, Shift+Klick TRADE_BATCH (BatchAction); der Hinweis nennt den Kurs, wie
    /// er gerade steht (LiveHint). Symbol ist das Rohstoffsymbol der oberen Leiste.
    /// </summary>
    private void AddMarketButton(ref int x, int size, int gap, int y, Data.Building market,
                                 Resource good, bool buy, Keys key)
    {
        // Der Name bleibt deutsch (Kennung wie bei allen Tasten), übersetzt wird beim Zeichnen
        string name = $"{GameSimulation.ResourceNameDe(good)} {(buy ? "kaufen" : "verkaufen")}";
        var icon = ResourceIconOf(good);
        int width = icon != null
            ? size
            : Math.Max(size, (int)(ScreenManager?.Font?.MeasureString(Lang.T(name)).X ?? 0f) + 8);
        Action<int> trade = lots => TradeAtMarket(market, good, buy, lots);
        _buttons.Add(new CommandButton
        {
            Rect = new Rectangle(x, y, width, size),
            Label = key.ToString(), Name = name, Hint = "",
            LiveHint = () => MarketHint(good, buy),
            Action = () => trade(1), BatchAction = trade,
            Icon = icon, IconOnDark = true, TradeArrow = buy ? 1 : -1,
        });
        x += width + gap;
    }
}
