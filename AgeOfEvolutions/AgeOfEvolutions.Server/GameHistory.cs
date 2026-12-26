namespace AgeOfEvolutions.Server;

/// <summary>Speichert die zeitlichen Verläufe eines Spielers.</summary>
/// <param name="Owner">Besitzer des Spielers.</param>
/// <param name="Population">Bevölkerungsverlauf.</param>
/// <param name="Soldiers">Soldatenverlauf.</param>
/// <param name="Buildings">Gebäudeverlauf.</param>
/// <param name="Resources">Verlauf der gesamten Ressourcen.</param>
public sealed record PlayerHistory(int Owner, int[] Population, int[] Soldiers, int[] Buildings, int[] Resources);

/// <summary>Art eines Eintrags in der Chronik.</summary>
public enum ChronicleKind
{
    /// <summary>Ein Spieler hat ein neues Zeitalter erreicht.</summary>
    Age,

    /// <summary>Ein wichtiges Bauwerk oder Ereignis wurde notiert.</summary>
    Landmark,

    /// <summary>Ein Spieler ist ausgeschieden.</summary>
    Defeat
}

/// <summary>Speichert einen wichtigen Ereigniszeitpunkt.</summary>
/// <param name="Seconds">Zeitpunkt in Sekunden.</param>
/// <param name="Owner">Betroffener Spieler.</param>
/// <param name="Kind">Art des Ereignisses.</param>
/// <param name="Text">Beschreibung des Ereignisses.</param>
public sealed record ChronicleEntry(double Seconds, int Owner, ChronicleKind Kind, string Text);

/// <summary>Stellt eine Kopie des Spielverlaufs und der Chronik bereit.</summary>
/// <param name="Seconds">Zeitpunkte der Messpunkte.</param>
/// <param name="Players">Verläufe der Spieler in Listenreihenfolge.</param>
/// <param name="Chronicle">Chronik von den ältesten zu den neuesten Einträgen.</param>
public sealed record HistoryView(double[] Seconds, PlayerHistory[] Players, ChronicleEntry[] Chronicle);

/// <summary>Merkt sich Messpunkte und wichtige Ereignisse eines laufenden Spiels.</summary>
public sealed class GameHistory
{
    /// <summary>Maximale Anzahl von Messpunkten vor der Halbierung.</summary>
    public const int MAX_SAMPLES = 360;

    /// <summary>Maximale Anzahl von Einträgen in der Chronik.</summary>
    public const int MAX_ENTRIES = 200;

    /// <summary>Erster Abstand zwischen zwei Messpunkten in Sekunden.</summary>
    public const double FIRST_INTERVAL = 10;

    private readonly List<double> _sampleSeconds = new();
    private readonly List<int> _owners = new();
    private readonly List<List<int>> _populations = new();
    private readonly List<List<int>> _soldiers = new();
    private readonly List<List<int>> _buildings = new();
    private readonly List<List<int>> _resources = new();
    private readonly List<ChronicleEntry> _chronicle = new();
    private readonly List<int> _previousAges = new();
    private readonly List<bool> _previousDefeated = new();
    private double _interval = FIRST_INTERVAL;
    private bool _hasPreviousCall;

    /// <summary>Vergleicht den Spielstand und nimmt bei Fälligkeit einen Messpunkt auf.</summary>
    /// <param name="seconds">Aktuelle Spielzeit in Sekunden.</param>
    /// <param name="players">Aktueller Spielstand in fester Reihenfolge.</param>
    public void Add(double seconds, IReadOnlyList<PlayerOverview> players)
    {
        if (!_hasPreviousCall)
        {
            RememberPrevious(players);
            _hasPreviousCall = true;
        }
        else
        {
            for (var i = 0; i < players.Count; i++)
            {
                var player = players[i];
                if (player.AgeIndex > _previousAges[i])
                {
                    Note(seconds, player.Owner, ChronicleKind.Age, player.Age);
                }

                if (player.Defeated && !_previousDefeated[i])
                {
                    Note(seconds, player.Owner, ChronicleKind.Defeat, "ausgeschieden");
                }
            }

            RememberPrevious(players);
        }

        if (_sampleSeconds.Count > 0 && seconds - _sampleSeconds[^1] < _interval)
        {
            return;
        }

        if (_owners.Count == 0)
        {
            for (var i = 0; i < players.Count; i++)
            {
                _owners.Add(players[i].Owner);
                _populations.Add(new List<int>());
                _soldiers.Add(new List<int>());
                _buildings.Add(new List<int>());
                _resources.Add(new List<int>());
            }
        }

        _sampleSeconds.Add(seconds);
        for (var i = 0; i < players.Count; i++)
        {
            var player = players[i];
            _populations[i].Add(player.Population);
            _soldiers[i].Add(player.Soldiers);
            _buildings[i].Add(player.Buildings);
            _resources[i].Add(player.Food + player.Wood + player.Gold + player.Stone);
        }

        if (_sampleSeconds.Count >= MAX_SAMPLES)
        {
            HalveSamples();
            _interval *= 2;
        }
    }

    /// <summary>Fügt einen Eintrag zur Chronik hinzu und verwirft bei Bedarf den ältesten.</summary>
    /// <param name="seconds">Zeitpunkt in Sekunden.</param>
    /// <param name="owner">Betroffener Spieler.</param>
    /// <param name="kind">Art des Ereignisses.</param>
    /// <param name="text">Beschreibung des Ereignisses.</param>
    public void Note(double seconds, int owner, ChronicleKind kind, string text)
    {
        _chronicle.Add(new ChronicleEntry(seconds, owner, kind, text));
        if (_chronicle.Count > MAX_ENTRIES)
        {
            _chronicle.RemoveAt(0);
        }
    }

    /// <summary>Liefert unabhängige Arrays mit Messpunkten, Spielerverläufen und Chronik.</summary>
    /// <returns>Kopie des aktuellen Verlaufs.</returns>
    public HistoryView View()
    {
        var players = new PlayerHistory[_owners.Count];
        for (var i = 0; i < players.Length; i++)
        {
            players[i] = new PlayerHistory(
                _owners[i],
                _populations[i].ToArray(),
                _soldiers[i].ToArray(),
                _buildings[i].ToArray(),
                _resources[i].ToArray());
        }

        return new HistoryView(_sampleSeconds.ToArray(), players, _chronicle.ToArray());
    }

    private void RememberPrevious(IReadOnlyList<PlayerOverview> players)
    {
        _previousAges.Clear();
        _previousDefeated.Clear();
        for (var i = 0; i < players.Count; i++)
        {
            _previousAges.Add(players[i].AgeIndex);
            _previousDefeated.Add(players[i].Defeated);
        }
    }

    private void HalveSamples()
    {
        for (var i = _sampleSeconds.Count - 1; i >= 0; i--)
        {
            if (i % 2 == 0)
            {
                continue;
            }

            _sampleSeconds.RemoveAt(i);
            _populations.ForEach(values => values.RemoveAt(i));
            _soldiers.ForEach(values => values.RemoveAt(i));
            _buildings.ForEach(values => values.RemoveAt(i));
            _resources.ForEach(values => values.RemoveAt(i));
        }
    }
}
