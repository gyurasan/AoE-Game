using System;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using AgeOfEvolutions.Core.Inputs;
using AgeOfEvolutions.Core.Simulation;
using AgeRules = AoE.Core.Economy.AgeRules;
using BuildingRules = AoE.Core.Economy.BuildingRules;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Rot für die Bevölkerung am Limit und den Hinweis dazu
    private static readonly Color LimitColor = new Color(235, 80, 60);

    // Helle Oberkante der Leisten je Zeitalter: Holz, Eiche, Stein, Gold
    private static readonly Color[] PanelEdge =
        { new(150, 112, 70), new(178, 134, 82), new(176, 176, 168), new(222, 186, 96) };

    // 47 = 26 + 80 %: die Symbole dürfen ruhig aus der 34-px-Leiste ragen,
    // sie bleiben um ihre Mitte zentriert
    private const int RESOURCE_ICON_SIZE = 47;

    private void DrawUI(SpriteBatch spriteBatch)
    {
        if (ScreenManager.Font == null) return;

        // Obere Leiste
        var topBarRect = new Rectangle(0, 0, screenBounds.Width, HUD_TOP_HEIGHT);
        DrawPanel(spriteBatch, topBarRect);
        spriteBatch.Draw(px, new Rectangle(0, HUD_TOP_HEIGHT - 2, screenBounds.Width, 2), new Color(52, 40, 24));
        DrawTopTrim(spriteBatch);

        // Angriffswarnung: die Leiste glüht rot, während _underAttackTimer
        // läuft — zuletzt getroffen zählt, kurz vor dem Ausklingen wird sie
        // schwächer („leichtes Blinken" statt Dauerrot).
        if (_underAttackTimer > 0f)
        {
            float t = Math.Min(1f, _underAttackTimer / (UNDER_ATTACK_FLASH_SECONDS * 0.9f));
            float fade = _underAttackTimer < 0.6f ? _underAttackTimer / 0.6f : 1f;
            float alpha = 0.30f * t * fade;
            float pulse = 0.5f + 0.5f * Math.Abs(MathF.Sin((float)_gameSeconds * 6f));
            // vormultipliziert, sonst addiert sich das Rot voll und die Leiste wird grell rosa
            spriteBatch.Draw(px, topBarRect,
                new Color(220, 40, 30) * Math.Clamp(alpha * (0.45f + 0.55f * pulse), 0f, 1f));
        }

        // Ressourcen: je Rohstoff sein Symbol, senkrecht mittig in der Leiste, daneben der Vorrat;
        // ohne Bild das farbige Quadrat
        int startX = 10;
        int spacing = 6;
        int resourceWidth = 130;
        for (int i = 0; i < ResourceIcons.Length; i++)
        {
            (Resource res, _, Color fallback) = ResourceIcons[i];
            int x = startX + resourceWidth * i;
            var iconRect = new Rectangle(x, (HUD_TOP_HEIGHT - RESOURCE_ICON_SIZE) / 2, RESOURCE_ICON_SIZE, RESOURCE_ICON_SIZE);
            var tex = _resourceIconTex[i];
            if (tex != null)
            {
                float s = Math.Min(iconRect.Width / (float)tex.Width, iconRect.Height / (float)tex.Height);
                var dest = new Rectangle(
                    iconRect.X + (iconRect.Width - (int)(tex.Width * s)) / 2,
                    iconRect.Y + (iconRect.Height - (int)(tex.Height * s)) / 2,
                    (int)(tex.Width * s),
                    (int)(tex.Height * s));
                spriteBatch.Draw(tex, dest, Color.White);
            }
            else
            {
                spriteBatch.Draw(px, new Rectangle(iconRect.X + 7, iconRect.Y + 7, 12, 12), fallback);
            }
            var resText = Viewed.Resources[res].ToString();
            // Schriftvertikal mittel, um der höheren Leiste; die Werte stehen
            // neben dem Symbol
            float resTextY = (HUD_TOP_HEIGHT - ScreenManager.Font.LineSpacing) / 2f;
            spriteBatch.DrawString(ScreenManager.Font, resText, new Vector2(x + RESOURCE_ICON_SIZE + spacing, resTextY), Color.White);
        }

        // Bevölkerung und Zeitalter
        var popText = Lang.F("Bev. {0}/{1}", Viewed.PopulationCount, Viewed.PopulationLimit);
        var ageText = Lang.T(AgeRules.NameOf(Viewed.Ages.Current));
        var popSize = ScreenManager.Font.MeasureString(popText);
        var ageSize = ScreenManager.Font.MeasureString(ageText);
        var textX = screenBounds.Width - 10 - popSize.X - ageSize.X - 10;
        // Rot, sobald das Limit erreicht ist - dann steht die Produktion
        var popColor = Viewed.PopulationCount >= Viewed.PopulationLimit ? LimitColor : Color.White;
        float topTextY = (HUD_TOP_HEIGHT - ScreenManager.Font.LineSpacing) / 2f;
        spriteBatch.DrawString(ScreenManager.Font, popText, new Vector2(textX, topTextY), popColor);
        spriteBatch.DrawString(ScreenManager.Font, ageText, new Vector2(textX + popSize.X + 10, topTextY), Color.White);
        // Jahreszeit (JZ9) links neben Bevölkerung und Zeitalter
        float seasonLeft = DrawSeasonHud(spriteBatch, textX - 24, topTextY);
        // Wappen der Karte in der Mitte; der Hinweis weicht ihm aus (TopTextSpot)
        var crest = _crestTex == null ? Rectangle.Empty
            : CrestRect(_crestTex.Width, _crestTex.Height, screenBounds.Width, startX + resourceWidth * ResourceIcons.Length, seasonLeft - 12);
        if (!crest.IsEmpty)
            spriteBatch.Draw(_crestTex, crest, Color.White);

        // Mitte der oberen Leiste: Hinweis oder Ausbildung im Stadtzentrum
        string centerText = null;
        var centerColor = Color.White;
        var townCenter = sim.TownCenterOf(_view);
        if (hudMessageTimer > 0f)
        {
            centerText = hudMessage;
            centerColor = Color.Orange;
        }
        else if (Viewed.Ages.Target is { } ageTarget)
        {
            // Aufstieg im Stadtzentrum - die Ausbildung wartet so lange
            centerText = Lang.F("Aufstieg in die {0} {1} %", Lang.T(AgeRules.NameOf(ageTarget)), (int)(Viewed.Ages.Progress * 100));
            if (townCenter != null && townCenter.Training.Count > 0)
                centerText += "  " + Lang.F("(Dorfbewohner warten: {0})", townCenter.Training.Count);
        }
        else if (townCenter != null && townCenter.Training.Count > 0)
        {
            if (townCenter.Training.IsBlocked)
            {
                centerText = Lang.T("Bevölkerungslimit erreicht - Haus bauen mit H");
                centerColor = LimitColor;
            }
            else
            {
                centerText = Lang.F("Dorfbewohner {0} %", (int)(townCenter.Training.Progress * 100));
                if (townCenter.Training.Count > 1)
                    centerText += $"  (+{townCenter.Training.Count - 1})";
            }
        }
        if (centerText != null)
        {
            var centerSize = ScreenManager.Font.MeasureString(centerText);
            var (spot, below) = TopTextSpot(centerSize, crest, screenBounds.Width, seasonLeft, topTextY);
            if (below)
                spriteBatch.Draw(px, new Rectangle((int)spot.X - 10, (int)spot.Y - 3, (int)centerSize.X + 20, (int)centerSize.Y + 6),
                    Color.Black * 0.6f);
            spriteBatch.DrawString(ScreenManager.Font, centerText, spot, centerColor);
        }

        // Untere Leiste wie in der Spezifikation (Kommandoleiste) und im
        // Referenzbild docs/overview.jpg: Befehlstasten links, Einheiteninfo in
        // der Mitte, Minimap rechts. Klicks hier gelten nie der Karte (IsOverHud).
        int barY = screenBounds.Height - HUD_BOTTOM_HEIGHT;
        var bottomBarRect = new Rectangle(0, barY, screenBounds.Width, HUD_BOTTOM_HEIGHT);
        DrawPanel(spriteBatch, bottomBarRect);
        spriteBatch.Draw(px, new Rectangle(0, barY, screenBounds.Width, 2), PanelEdge[(int)sim.AgeOf(_view)]);

        // Die erhöhte Fläche hinter der Minimap, im Stoff der Leiste mit heller Kante
        var minimapPanel = MinimapPanel();
        DrawPanel(spriteBatch, minimapPanel);
        spriteBatch.Draw(px, new Rectangle(minimapPanel.X, minimapPanel.Y, minimapPanel.Width, 2), PanelEdge[(int)sim.AgeOf(_view)]);
        spriteBatch.Draw(px, new Rectangle(minimapPanel.X, minimapPanel.Y, 2, minimapPanel.Height), PanelEdge[(int)sim.AgeOf(_view)]);

        var minimapRect = MinimapRect();
        DrawMinimap(spriteBatch, minimapRect);

        // Quadratische Befehlstasten — dieselbe Wirkung wie Q / H / M / F / B / G / .
        var cursor = GameMouse.GetState().Position;
        if (_watch != null)
            DrawWatchCells(spriteBatch, cursor);
        else
            LayoutButtons();
        foreach (var b in _buttons)
            DrawCommandButton(spriteBatch, b, cursor);

        // Einheiteninfo in der Mitte, zwischen Tasten und Minimap. Zeigt die
        // Maus auf eine Befehlstaste, steht hier ihr Name mit Kürzel und Kosten -
        // die Tasten selbst tragen nur Symbol und Buchstaben
        var hovered = _buttons.FirstOrDefault(b => b.Rect.Contains(cursor));
        var queueSlots = QueueSlots();
        int slotIndex = queueSlots.FindIndex(s => s.Rect.Contains(cursor));
        string infoLine;
        if (_watch != null)
            infoLine = WatchInfo();
        else if (slotIndex >= 0)
        {
            // Zeiger auf einem Warteschlangen-Feld: was ein Klick dort tut
            var slot = queueSlots[slotIndex];
            infoLine = Lang.F("{0}: {1} in der Warteschlange", Lang.T(sim.UnitName(slot.Unit, 0)), slot.Count)
                     + "   " + Lang.F("Klick bricht eine Ausbildung ab   Shift+Klick {0}   die Kosten kommen voll zurück", CANCEL_BATCH);
        }
        else if (hovered.Name != null)
            infoLine = (hovered.Label == hovered.Name ? Lang.T(hovered.Name) : $"{Lang.T(hovered.Name)} ({hovered.Label})")
                     + $": {hovered.LiveHint?.Invoke() ?? hovered.Hint}";
        else if (IsWallType(placing))
            infoLine = WallInfo(placing.Value);
        else if (selectedBuilding != null && selectedUnits.Count == 0)
            infoLine = BuildingStatus(selectedBuilding);
        else if (selectedUnits.Count > 1)
            infoLine = Lang.F("{0} Einheiten ausgewählt", selectedUnits.Count) + "   "
                       + Lang.T("Umschalt + Rechts: weitere dazunehmen")
                       + (_buttons.Any(b => b.ShiftAction != null) ? "   " + Lang.T("Umschalt + Gruppe: herausnehmen") : "");
        else if (selectedUnits.Count == 1)
        {
            var u = selectedUnits[0];
            infoLine = Lang.T(sim.UnitName(u.Type, u.OwnerId)) + "  " + Lang.F("{0}/{1} LP", u.Health, u.MaxHealth)
                       + MonkStatus(u);
            if (u.Job != null)
                infoLine += "   " + Lang.F("Traglast {0}/{1} {2}", u.CarryingAmount, u.Job.Capacity, GameSimulation.ResourceName(u.Job.Resource));
            if (u.BuildSite is { IsComplete: false } site)
                infoLine += "   " + Lang.F("baut {0} {1} %", Lang.T(site.Type), (int)(site.Construction.Progress * 100));
            if (u.Type == UnitType.TransportShip)
                infoLine += "   " + Lang.F("an Bord {0}/{1}   Linksklick auf Land: absetzen", u.Passengers.Count, AoE.Core.Entities.TransportShip.CAPACITY);
        }
        else if (placing != null)
        {
            infoLine = Lang.F("{0} setzen: Linksklick ({1})   Abbrechen: Rechtsklick", Lang.T(GameSimulation.BuildingName(placing.Value)), GameSimulation.CostText(BuildingRules.CostOf(placing.Value)));
        }
        else
        {
            infoLine = Lang.T("Links: bewegen/sammeln/bauen   Rechts: auswählen   Ziehen: Karte   Buchstaben: Befehle links unten   A: Zeitalter   .: untätig");
        }
        // Im kleinsten Fenster ist der Platz schmaler als der Hilfetext - dann
        // bricht er an den Dreifach-Leerzeichen um, statt unter die Minimap zu laufen
        // Rechts neben der breitesten Tastenreihe: die letzte Taste liegt jetzt
        // in der zweiten Reihe, die erste kann breiter sein
        var (infoLeft, infoWidth) = InfoArea();
        var lines = WrapHudText(infoLine, infoWidth);
        // Dunkles Feld hinter dem Hilfetext: auf hellem Stein und Marmor bliebe weiße Schrift sonst kaum lesbar
        var infoField = new Rectangle(infoLeft - 10, barY + 10, (int)infoWidth + 20, HUD_BOTTOM_HEIGHT - 20);
        spriteBatch.Draw(px, infoField, new Color(0, 0, 0) * 0.45f);
        spriteBatch.Draw(px, new Rectangle(infoField.X, infoField.Bottom - 1, infoField.Width, 1), PanelEdge[(int)sim.AgeOf(_view)] * 0.6f);
        for (int i = 0; i < lines.Count; i++)
            spriteBatch.DrawString(ScreenManager.Font, lines[i],
                new Vector2(infoLeft, barY + 18 + i * ScreenManager.Font.LineSpacing), Color.White);

        // Warteschlange des ausgewählten Gebäudes unten im Feld: je Lauf gleicher Einheiten
        // ein Feld mit Symbol und Anzahl - ein Klick bricht ab
        foreach (var slot in queueSlots)
            DrawQueueSlot(spriteBatch, slot, cursor);
    }
}
