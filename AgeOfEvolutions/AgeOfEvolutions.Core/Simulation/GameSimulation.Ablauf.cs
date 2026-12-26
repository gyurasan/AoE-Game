using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;

namespace AgeOfEvolutions.Core.Simulation;

public sealed partial class GameSimulation
{
    // ------------------------------------------------------------------
    // KI-Steuerung. Es dürfen pro Spieler (owner 0 oder 1) KI-Instanzen
    // ticken — typischerweise eine pro Seite, wenn beide Seiten KI gespielt
    // werden; alternativ nur eine (z. B. nur owner 1 als Gegner).
    //
    // Jede Instanz tickt im Update-Loop; alle Befehle laufen damit im
    // Spiel-Faden. Externe Anweisungen (REST-API, Skript) steuern über
    // EnqueueOrder dieselbe Schlange, die auch die eingebaute KI benutzt.
    // ------------------------------------------------------------------
    internal readonly Dictionary<int, AgeOfEvolutions.Core.AI.AiAgent> _agents = new();

    internal readonly Queue<System.Action> _orderQueue = new();

    /// <summary>
    /// Eine Handlung in den Spiel-Faden einreihen. Thread-sicher — wird im
    /// nächsten <see cref="Screens.RTSGameplayScreen.Update"/>-Frame ausgeführt, wo sie dieselbe
    /// owner-generic Schnittstelle nimmt wie der Mensch. So steuern die
    /// eingebauten KI-Instanzen und externe REST-KIs über denselben Mechanismus.
    /// </summary>
    public void EnqueueOrder(System.Action order)
    {
        if (order == null) return;
        lock (_orderQueue) _orderQueue.Enqueue(order);
    }

    /// <summary>
    /// Die eingebaute KI für <paramref name="owner"/> einschalten (oder
    /// aus — <c>ai = null</c>). Läuft die Methode für denselben Owner ein
    /// zweites Mal, ersetzt die zweite Instanz die erste.
    /// </summary>
    public void ActivateAi(AoE.Core.Ai.IAi ai, int owner = 1, float tickInterval = 0.5f)
    {
        if (ai == null)
        {
            _agents.Remove(owner);
            return;
        }
        _agents[owner] = new AgeOfEvolutions.Core.AI.AiAgent(this, ai, owner, tickInterval);
        // Beim Laden stehen die Agenten erst jetzt und RestoreWorld konnte ihr
        // gespeichertes Lagebild noch nicht setzen. Nur EconomyAi merkt sich das
        // zuletzt gesehene Heer für die Konter-Ausbildung.
        if (_restored is not null
            && ai is AoE.Core.Ai.EconomyAi economy
            && owner < _restored.Players.Count)
            economy.Seen = _restored.Players[owner].AiSeen;
    }

    /// <summary>
    /// Alle wartenden Orders in Ausführung ausführen. Läuft nur im
    /// Update-Frame — von anderen Fäden nur über <see cref="EnqueueOrder"/>
    /// einreichen, nicht direkt hier rufen.
    /// </summary>
    internal void DrainOrders()
    {
        List<System.Action> snapshot;
        lock (_orderQueue)
        {
            if (_orderQueue.Count == 0) return;
            snapshot = new List<System.Action>(_orderQueue);
            while (_orderQueue.TryDequeue(out _)) { }
        }

        foreach (var order in snapshot)
        {
            try
            {
                order();
            }
            catch (System.Exception ex)
            {
                // Ein Fehler in einer einzelnen Order darf den Spiel-Faden
                // nicht abreißen; die nächste Order läuft weiter.
                System.Diagnostics.Debug.WriteLine($"[AI-Order] {ex.GetType().Name}: {ex.Message}");
            }
        }
    }

    // Der Spielstand, aus dem die Welt stammt (RestoreWorldState), oder null bei einem neuen Spiel
    internal SaveGame _restored;

    // Nebel des Krieges: die Sicht wird nicht jeden Frame neu gerechnet –
    // Einheiten bewegen sich langsam, viermal pro Sekunde genügt
    internal float fogTimer;

    internal const float FOG_INTERVAL = 0.25f;

    /// <summary>
    /// Ein Schritt der Welt um <paramref name="dt"/> Sekunden: Einheiten, Ausbildung, Bau, Natur, Nebel,
    /// Befehle und KI. Was dabei für die Darstellung anfällt, liegt danach als <see cref="SimEvent"/> bereit.
    /// </summary>
    public void Step(float dt)
    {
        UpdateUnits(dt);
        UpdatePopulationLimits();
        // Niederlage: Wen die Regel trifft, der scheidet aus; der Letzte gewinnt. Die Prüfung läuft,
        // sobald Bevölkerungszähler und Gebäudelisten aktuell sind.
        CheckDefeat();
        UpdateTraining(dt);
        UpdateResearch(dt);
        UpdateAges(dt);
        UpdateConstruction(dt);
        UpdateRepair(dt);
        UpdateDeviceRepair(dt);   // F15: Belagerungsgeräte
        tileMap.RegrowCrop(dt);
        tileMap.Market.Update(dt);   // Kurse kehren langsam zurück (F8)
        UpdateSheepClaims();    // Reservierung = der einzige Dorfbewohner, der gerade erntet
        tileMap.UpdateSheep(dt);
        // F11: Rehe fliehen vor Einheiten (braucht die Einheitenliste), Wildschweine
        // takten seit F11 in UpdatePredators (sie schlagen zu und verfolgen), Aas verdirbt.
        tileMap.UpdateDeer(dt, units);
        tileMap.UpdateRabbits(dt);
        tileMap.UpdateSpoilage(dt);
        tileMap.RegrowRoads(dt);
        _gameSeconds += dt;
        UpdateSeasons();

        // Nebel des Krieges: die Sicht aller Spieler im Takt FOG_INTERVAL neu rechnen. Auch jeder
        // KI-Gegner braucht seine eigene Sicht, sonst könnte er nie gezielt sammeln.
        fogTimer -= dt;
        if (fogTimer <= 0f)
        {
            fogTimer = FOG_INTERVAL;
            for (int owner = 0; owner < players.Length; owner++)
                tileMap.UpdateFogOfWarForPlayer(owner, units);
        }

        // Befehle aus der Schlange (KI, REST-Schnittstelle, Skripte), jeder als geschlossener Block
        DrainOrders();
        // Die eingebauten KI-Instanzen, je eine pro Spieler, ticken auf ihrem eigenen Rhythmus
        foreach (var agent in _agents.Values)
            agent.Tick(dt);
    }
}
