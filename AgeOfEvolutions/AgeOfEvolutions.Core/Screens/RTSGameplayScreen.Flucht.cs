using AgeOfEvolutions.Core.Data;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>Ob <paramref name="unit"/> gerade flieht.</summary>
    internal bool IsFleeing(Unit unit) => sim._flee.ContainsKey(unit);
}
