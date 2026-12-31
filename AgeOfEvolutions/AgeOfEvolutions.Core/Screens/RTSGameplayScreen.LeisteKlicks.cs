using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Warteschlangen-Felder in der Leiste: Kantenlänge und Abstand in Bildschirmpunkten
    private const int QUEUE_SLOT_SIZE = 48;

    private const int QUEUE_SLOT_GAP = 4;

    private bool IsOverHud(Point p)
        => p.Y < HUD_TOP_HEIGHT || p.Y >= screenBounds.Height - HUD_BOTTOM_HEIGHT || MinimapPanel().Contains(p) || IsOverGifts(p);

    /// <summary>
    /// Klicks auf die Leiste — einmal beim Loslassen, kein Drag. Ein Warteschlangen-Feld
    /// bricht eine Ausbildung seines Laufs ab, mit <paramref name="shift"/> CANCEL_BATCH.
    /// </summary>
    private void HandleHudButtons(Point cursor, bool shift = false)
    {
        if (IsOverGifts(cursor))
        {
            ClickGifts(cursor, shift);
            return;
        }
        if (CancelAtQueueSlot(cursor, shift))
            return;
        foreach (var b in _buttons)
            if (b.Rect.Contains(cursor))
            {
                // Markttasten (F8) handeln mit Shift TRADE_BATCH Lose
                if (b.BatchAction != null)
                    b.BatchAction(shift ? TRADE_BATCH : 1);
                else if (shift && b.ShiftAction != null)
                    b.ShiftAction();
                else
                    b.Action();
                return;
            }
        if (_minimapRect != Rectangle.Empty && _minimapRect.Contains(cursor))
            CenterCameraOnMinimapPoint(cursor);
    }

    /// <summary>
    /// Rechtsklick auf die Leiste, beim Loslassen. VERTRAG: auf einem Warteschlangen-Feld wie
    /// der Linksklick (CancelAtQueueSlot); sonst auf einer Taste mit RightAction deren Aufruf
    /// mit 1, mit <paramref name="shift"/> CANCEL_BATCH (die Ausbildungstasten brechen so ab);
    /// anderswo nichts - auch keine Auswahl.
    /// </summary>
    private void HandleHudRightClick(Point cursor, bool shift)
    {
        if (CancelAtQueueSlot(cursor, shift))
            return;
        foreach (var b in _buttons)
            if (b.Rect.Contains(cursor))
            {
                b.RightAction?.Invoke(shift ? CANCEL_BATCH : 1);
                return;
            }
    }

    /// <summary>
    /// Die Felder der Warteschlange in der Leiste - Klick oder Rechtsklick bricht ab
    /// (HandleHudButtons, HandleHudRightClick).
    /// VERTRAG:
    /// - Leer, außer ein fertiges eigenes Gebäude ist ausgewählt (selectedBuilding mit
    ///   OwnerId 0, IsComplete) und Training.Count &gt; 0.
    /// - Je Lauf gleicher Einheiten in Training.Units (die gerade ausgebildete zuerst) ein
    ///   Feld, in derselben Reihenfolge, mit Unit und den Stellen First bis Last.
    /// - Die Felder sind quadratisch, QUEUE_SLOT_SIZE groß mit QUEUE_SLOT_GAP Abstand,
    ///   schmaler, wenn sie sonst nicht in die Breite des Infofelds (InfoArea) passen
    ///   (mindestens 16); sie beginnen an dessen linker Kante, ihre Unterkante liegt 18 px
    ///   über dem Fensterboden - unten im dunklen Feld, unter dem Statustext.
    /// </summary>
    private List<QueueSlot> QueueSlots()
    {
        var slots = new List<QueueSlot>();
        if (selectedBuilding is not { OwnerId: 0, IsComplete: true } b || b.Training.Count == 0)
            return slots;

        // Läufe gleicher Einheiten: [Dorfbewohner x 12] ist ein Feld
        var units = b.Training.Units;
        var runs = new List<(UnitType Unit, int First, int Last)>();
        for (int i = 0; i < units.Count; i++)
        {
            if (runs.Count > 0 && runs[^1].Unit == units[i])
                runs[^1] = (units[i], runs[^1].First, i);
            else
                runs.Add((units[i], i, i));
        }

        // Passen sie nicht nebeneinander ins Infofeld, werden sie schmaler
        var (left, width) = InfoArea();
        int size = Math.Max(16, Math.Min(QUEUE_SLOT_SIZE, (int)((width + QUEUE_SLOT_GAP) / runs.Count) - QUEUE_SLOT_GAP));
        int y = screenBounds.Height - 18 - size;
        for (int i = 0; i < runs.Count; i++)
            slots.Add(new QueueSlot(new Rectangle(left + i * (size + QUEUE_SLOT_GAP), y, size, size),
                                    runs[i].Unit, runs[i].First, runs[i].Last));
        return slots;
    }
}
