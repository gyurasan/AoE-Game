using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    /// <summary>
    /// Die Spielregeln melden ein Geräusch der Spielwelt an <paramref name="worldPos"/>
    /// (Weltpixel); hörbar macht es <see cref="Screens.RTSGameplayScreen.PlaySound"/>, sobald der Bildschirm die
    /// Ereignisse darstellt.
    /// </summary>
    internal void EmitSound(string name, Vector2 worldPos)
        => Emit(new Simulation.SimEvent.Sound(name, worldPos));
}
