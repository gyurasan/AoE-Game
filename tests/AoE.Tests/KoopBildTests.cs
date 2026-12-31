using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Online;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Xunit;
using Resource = AoE.Core.Entities.Resource;
using UnitType = AgeOfEvolutions.Core.Data.UnitType;

namespace AoE.Tests;

/// <summary>Der Spielbildschirm mit einem Verbündeten: schreiben, schicken, Klicks (docs/Plan-Koop.md).</summary>
public class KoopBildTests : KoopNetz
{
    [Fact]
    public async Task Schreiben_schicken_und_klicken()
    {
        var c = await Spiel(Raum(1, 1, -2), "Anna", "Ben");
        var (anna, ben) = (c[0], c[1]);
        await Bis(() => anna.World.Sim.TownCenterOf(1) != null, c);
        var bild = new RTSGameplayScreen(anna);
        object? Ruf(string name, params object?[] werte) => typeof(RTSGameplayScreen).GetMethod(name, F)!.Invoke(bild, werte);
        object? Feld(string name) => typeof(RTSGameplayScreen).GetField(name, F)!.GetValue(bild);
        typeof(RTSGameplayScreen).GetField("screenBounds", F)!.SetValue(bild, new Rectangle(0, 0, 1600, 900));
        KeyboardState Tasten(params Keys[] k) => (KeyboardState)Ruf("TeamKeys", new KeyboardState(k))!;

        // Beim Schreiben gehören die Tasten der Nachricht, auch noch, bis sie losgelassen sind
        Assert.True(Tasten(Keys.H).IsKeyDown(Keys.H));
        Tasten();
        Tasten(Keys.Enter);
        Assert.NotNull(Feld("_typing"));
        Tasten();
        Assert.Equal(0, Tasten(Keys.H).GetPressedKeyCount());
        ((AgeOfEvolutions.Core.Online.TextEntry)Feld("_typing")!).Paste("Halt durch");
        Tasten();
        Assert.Equal(0, Tasten(Keys.Enter).GetPressedKeyCount());
        Assert.Null(Feld("_typing"));
        Assert.Equal(0, Tasten(Keys.Enter, Keys.Q).GetPressedKeyCount());
        Tasten();
        Assert.True(Tasten(Keys.Q).IsKeyDown(Keys.Q));
        await Bis(() => ben.Talk.Any(t => t.Text == "Halt durch" && t.Name == "Anna"), c);

        // Esc verwirft eine Nachricht, danach öffnet es wieder das Menü
        Tasten();
        Tasten(Keys.Enter);
        Assert.True((bool)Ruf("CloseTeamInput")!);
        Assert.False((bool)Ruf("CloseTeamInput")!);
        Tasten();

        // Tab: Rohstoffe schicken
        Tasten(Keys.Tab);
        Assert.True((bool)Feld("_gifts")!);
        var knopf = ((Rectangle)Ruf("GiftCell", 0, 1)!).Center;
        Assert.True((bool)Ruf("IsOverHud", knopf)!);
        var sim = Simulation();
        int vorher = sim.players[1].Resources[Resource.Wood];
        Ruf("HandleHudButtons", knopf, false);
        await Bis(() => sim.players[1].Resources[Resource.Wood] >= vorher + 100, c);

        // Der Partner ist kein Ziel, sein beschädigtes Haus aber eines für Arbeiter
        var welt = anna.World.Sim;
        var seins = welt.TownCenterOf(1);
        Assert.Contains("(Verbündeter)", bild.BuildingStatus(seins));
        var arbeiter = welt.units.First(u => u.OwnerId == 0 && u.Type == UnitType.Villager);
        ((List<Unit>)Feld("selectedUnits")!).Add(arbeiter);
        int ts = welt.tileMap.TileSize;
        var mitte = new Vector2((seins.X + seins.Width / 2f) * ts, (seins.Y + seins.Height / 2f) * ts);
        Assert.Null(bild.RepairTargetUnder(mitte));
        seins.Health = seins.MaxHealth - 30;
        Assert.Same(seins, bild.RepairTargetUnder(mitte));
        foreach (var x in c) x.Dispose();
    }
}
