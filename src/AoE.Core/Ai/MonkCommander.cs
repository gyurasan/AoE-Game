using AoE.Core.Entities;

namespace AoE.Core.Ai;

/// <summary>Ein eigener Mönch aus Sicht der KI (F16). Mönche stehen nicht in
/// <see cref="IWorldState.Units"/>: sie kämpfen nicht und zählen nicht als Soldaten.</summary>
public sealed class MonkSnapshot
{
    public int Id { get; init; }
    public int X { get; init; }
    public int Y { get; init; }

    /// <summary>Er steht ohne Auftrag da - heilt und bekehrt nicht, geht nirgends hin.</summary>
    public bool Idle { get; init; }

    /// <summary>Er trägt eine Reliquie; ins Kloster geht er damit von selbst.</summary>
    public bool CarriesRelic { get; init; }

    /// <summary>Die Kachel der Reliquie, die er gerade holen geht, oder null.</summary>
    public (int X, int Y)? FetchesRelic { get; init; }
}

/// <summary>
/// Führt die Mönche des Computergegners (F16): sie holen bekannte Reliquien ins Kloster und begleiten
/// sonst die Armee. Heilen und Bekehren muss die KI nicht befehlen - das tut jeder untätige Mönch von
/// selbst, sobald Verwundete oder Feinde in Reichweite sind; die Führung muss ihn nur dorthin stellen.
/// </summary>
public sealed class MonkCommander
{
    /// <summary>Takt der Entscheidungen in Sekunden.</summary>
    public const double Interval = 2;

    /// <summary>Näher als so viele Kacheln (größte Koordinate) an einem feindlichen Soldaten, Mönch oder
    /// schießenden Gebäude holt niemand eine Reliquie.</summary>
    public const int RelicDanger = 9;

    /// <summary>So viele Sekunden wartet eine Reliquie nach einem vergeblichen Versuch (kein Weg, der
    /// Mönch fiel) auf den nächsten.</summary>
    public const double RelicRetry = 60;

    /// <summary>Ab so vielen Soldaten außerhalb des Dorfs ist die Armee unterwegs.</summary>
    public const int EscortMin = 3;

    /// <summary>So viele Kacheln hinter der Mitte der Armee gehen die Mönche.</summary>
    public const int EscortBehind = 4;

    /// <summary>So weit (Kacheln) darf ein Mönch von seinem Platz stehen, bevor er nachrückt.</summary>
    public const int EscortSlack = 5;

    private readonly AiProfile _profile;
    private double _next;
    private readonly Dictionary<(int X, int Y), double> _tried = new();

    public MonkCommander(AiProfile profile)
        => _profile = profile ?? throw new ArgumentNullException(nameof(profile));

    /// <summary>
    /// Ein Takt der KI.
    /// VERTRAG:
    /// - Nichts ohne Mönche, ohne Stadtzentrum und öfter als alle <see cref="Interval"/> Sekunden.
    /// - Befehle bekommen nur untätige Mönche ohne Reliquie, je Takt höchstens einen.
    /// - Reliquien: steht ein eigenes fertiges Kloster, geht zu jeder bekannten Reliquie am Boden
    ///   (state.KnownRelics, die dem Stadtzentrum nächsten zuerst) der nächste freie Mönch auf derselben
    ///   Landmasse - außer es holt sie schon einer, sie liegt in Gefahr (<see cref="RelicDanger"/>) oder
    ///   ein Versuch ist noch keine <see cref="RelicRetry"/> Sekunden her.
    /// - Die übrigen begleiten die Armee: stehen mindestens <see cref="EscortMin"/> Soldaten außerhalb des
    ///   Dorfs (weiter als Profile.HomeDefenseRadius vom Stadtzentrum), ist ihr Platz
    ///   <see cref="EscortBehind"/> Kacheln hinter deren Mitte, Richtung Dorf; sonst am Stadtzentrum. Wer
    ///   weiter als <see cref="EscortSlack"/> davon steht (zu Hause: weiter als HomeDefenseRadius), rückt nach -
    ///   nur zu Fuß, auf derselben Landmasse.
    /// </summary>
    public void Tick(IWorldState state, IWorldActions actions, AiContext ctx)
    {
        if (ctx.Time < _next || state.Monks.Count == 0 || state.TownCenter is not { } tc)
            return;
        _next = ctx.Time + Interval;

        var home = (X: tc.X + tc.Width / 2, Y: tc.Y + tc.Height / 2);
        var free = state.Monks.Where(m => m.Idle && !m.CarriesRelic && m.FetchesRelic is null)
                              .OrderBy(m => m.Id).ToList();
        FetchRelics(state, actions, ctx, home, free);
        Escort(state, actions, home, free);
    }

    private void FetchRelics(IWorldState state, IWorldActions actions, AiContext ctx, (int X, int Y) home,
                             List<MonkSnapshot> free)
    {
        if (free.Count == 0 || !state.Buildings.Any(b => b.Type == BuildingType.Monastery && b.IsComplete))
            return;
        var threats = state.VisibleEnemies()
            .Where(e => e.IsBuilding ? e.IsArmed : e.Kind != UnitKind.Villager).ToList();
        foreach (var relic in state.KnownRelics.OrderBy(r => Dist(r, home)).ThenBy(r => r.Y).ThenBy(r => r.X))
        {
            if (state.Monks.Any(m => m.FetchesRelic == relic)
                || _tried.TryGetValue(relic, out double since) && ctx.Time - since < RelicRetry
                || threats.Any(e => Dist((e.X, e.Y), relic) < RelicDanger))
                continue;
            var monk = free.Where(m => state.SameLand(m.X, m.Y, relic.X, relic.Y))
                           .MinBy(m => Dist((m.X, m.Y), relic));
            if (monk is null)
                continue;
            // Der Laufbefehl auf ihre Kachel hebt die Reliquie auf, der Träger geht von selbst heim
            actions.Move(monk.Id, relic.X, relic.Y);
            _tried[relic] = ctx.Time;
            free.Remove(monk);
            ctx.Log?.Invoke($"MOENCH {monk.Id} holt die Reliquie bei ({relic.X},{relic.Y})");
            if (free.Count == 0)
                return;
        }
    }

    private void Escort(IWorldState state, IWorldActions actions, (int X, int Y) home, List<MonkSnapshot> free)
    {
        if (free.Count == 0)
            return;
        var away = state.Units.Where(u => u.Kind != UnitKind.Villager && u.State != UnitStateKind.Dead
                                          && Dist((u.X, u.Y), home) > _profile.HomeDefenseRadius).ToList();
        var place = home;
        int slack = _profile.HomeDefenseRadius;
        if (away.Count >= EscortMin)
        {
            double mx = away.Average(u => u.X), my = away.Average(u => u.Y);
            double dx = home.X - mx, dy = home.Y - my, length = Math.Sqrt(dx * dx + dy * dy);
            double back = length > 0 ? Math.Min(1, EscortBehind / length) : 0;
            place = ((int)Math.Round(mx + dx * back), (int)Math.Round(my + dy * back));
            slack = EscortSlack;
        }
        foreach (var m in free)
        {
            if (Dist((m.X, m.Y), place) <= slack || !state.SameLand(m.X, m.Y, place.X, place.Y))
                continue;
            if (Standable(state, place) is { } spot)
                actions.Move(m.Id, spot.X, spot.Y);
        }
    }

    /// <summary>Die nächste begehbare Kachel ohne bekannte Reliquie um den Platz (bis 4 Kacheln), oder null.</summary>
    private static (int X, int Y)? Standable(IWorldState state, (int X, int Y) place)
    {
        for (int r = 0; r <= 4; r++)
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                {
                    if (Math.Max(Math.Abs(dx), Math.Abs(dy)) != r)
                        continue;
                    var c = (X: place.X + dx, Y: place.Y + dy);
                    if (state.IsWalkable(c.X, c.Y) && !state.KnownRelics.Contains(c))
                        return c;
                }
        return null;
    }

    private static int Dist((int X, int Y) a, (int X, int Y) b)
        => Math.Max(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y));
}
