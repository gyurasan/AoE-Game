using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AgeOfEvolutions.Core.Inputs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Xunit;

namespace AoE.Tests;

/// <summary>
/// Mausversatz im Vollbild auf dem Mac (Nutzer 2026-12-27: „die Maus scheint hier im Vollbildmodus nicht
/// genau zu sein. Ich klicke immer weiter unten“). MonoGame rechnet die Mausposition als globale Position
/// minus ClientBounds, und SDL meldet für ein Vollbildfenster den Ursprung des Bildschirms - auf einem
/// MacBook mit Notch liegt der Inhalt aber 33 Punkte tiefer. GameMouse nimmt über dem Fenster die Lage,
/// die SDL relativ zum Fenster kennt. Gemessen am Gerät: Zeiger global 864,600 - MonoGame 864,600, SDL 864,567.
/// </summary>
public class GameMouseTests
{
    private static readonly MouseState MONOGAME = new(864, 600, 120,
        ButtonState.Pressed, ButtonState.Released, ButtonState.Pressed, ButtonState.Released, ButtonState.Pressed, 7);

    [Fact]
    public void Ueber_dem_Fenster_gilt_die_Lage_im_Fenster()
    {
        var s = GameMouse.InWindow(MONOGAME, new Point(864, 567));
        Assert.Equal(new Point(864, 567), s.Position);
        // Tasten und Mausrad bleiben, wie MonoGame sie gelesen hat
        Assert.Equal(ButtonState.Pressed, s.LeftButton);
        Assert.Equal(ButtonState.Released, s.MiddleButton);
        Assert.Equal(ButtonState.Pressed, s.RightButton);
        Assert.Equal(ButtonState.Released, s.XButton1);
        Assert.Equal(ButtonState.Pressed, s.XButton2);
        Assert.Equal(120, s.ScrollWheelValue);
        Assert.Equal(7, s.HorizontalScrollWheelValue);
    }

    [Fact]
    public void Ausserhalb_des_Fensters_bleibt_MonoGames_Wert()
    {
        // Außerhalb kennt SDL keine Lage im Fenster; MonoGames Wert wird dort auch negativ, und das
        // Kantenscrollen verlässt sich darauf, dass ein Zeiger außerhalb nicht „im Fenster“ steht
        Assert.Equal(MONOGAME, GameMouse.InWindow(MONOGAME, null));
    }

    [Fact]
    public void Das_Spiel_liest_die_Maus_nur_ueber_GameMouse()
    {
        string root = SpielOrdner();
        var fehler = new List<string>();
        foreach (var pfad in Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories))
        {
            string rel = Path.GetRelativePath(root, pfad).Replace('\\', '/');
            if (rel.StartsWith("bin/") || rel.StartsWith("obj/") || rel.Contains("/bin/") || rel.Contains("/obj/")
                || rel == "Inputs/GameMouse.cs")
                continue;
            var zeilen = File.ReadAllLines(pfad);
            for (int i = 0; i < zeilen.Length; i++)
                if (zeilen[i].Contains("Mouse.GetState(") && !zeilen[i].Contains("GameMouse.GetState("))
                    fehler.Add($"{rel}:{i + 1}: {zeilen[i].Trim()}");
        }
        Assert.True(fehler.Count == 0, "Mouse.GetState() statt GameMouse.GetState():\n" + string.Join("\n", fehler));
    }

    private static string SpielOrdner()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "AgeOfEvolutions", "AgeOfEvolutions.Core")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return Path.Combine(dir!.FullName, "AgeOfEvolutions", "AgeOfEvolutions.Core");
    }
}
