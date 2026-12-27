using System;

namespace AgeOfEvolutions.Screens;

/// <summary>Welcher Ausschnitt einer langen Liste zu sehen ist.</summary>
public static class MenuWindow
{
    /// <summary>Der erste sichtbare Eintrag: Die Liste rückt nur so weit, dass die Auswahl im Ausschnitt bleibt.</summary>
    /// <param name="count">Einträge in der Liste.</param>
    /// <param name="room">So viele passen hin.</param>
    /// <param name="selected">Die Auswahl; außerhalb der Liste bewegt sie nichts.</param>
    /// <param name="first">Der bisher erste sichtbare.</param>
    public static int First(int count, int room, int selected, int first)
    {
        if (selected >= 0 && selected < count)
            first = Math.Clamp(first, selected - room + 1, selected);
        return Math.Clamp(first, 0, Math.Max(0, count - room));
    }
}