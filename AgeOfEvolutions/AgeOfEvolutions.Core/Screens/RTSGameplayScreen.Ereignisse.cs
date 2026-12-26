using AgeOfEvolutions.Core.Audio;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Core.Simulation;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Nach jedem Simulationsschritt: erst altern die Effekte (Pfeile, Einstürze, erlegte Wölfe),
    /// dann kommen die neuen aus den Ereignissen dazu - ein eben abgeschossener Pfeil altert so
    /// wie bisher erst im nächsten Bild.
    /// </summary>
    internal void PresentStep(float dt)
    {
        UpdateFallen(dt);
        UpdateEffects(dt);
        PresentSimEvents();
    }

    /// <summary>
    /// Stellt alle gemeldeten Ereignisse dar, in der Reihenfolge, in der sie kamen, und leert
    /// die Liste: Meldung in der Leiste, Klang, Angriffswarnung samt Minikartenkreis (nur
    /// Spieler 0), Einsturz, Auswahl, Pfeile und Steine, erlegte Wölfe, Ende des Setzmodus,
    /// Spielende.
    /// </summary>
    internal void PresentSimEvents()
    {
        if (sim._simEvents.Count == 0)
            return;
        var batch = sim._simEvents.ToArray();
        sim._simEvents.Clear();
        foreach (var e in batch)
        {
            switch (e)
            {
                case SimEvent.HudMessage m:
                    ShowHudMessage(m.Text);
                    break;
                case SimEvent.Sound s:
                    PlaySound(s.Name, s.WorldPos);
                    break;
                case SimEvent.DamageTaken d when d.Owner == 0:
                    // Die Ansicht gehört Spieler 0: Warnung und Ort für die Minikarte (AM1)
                    if (!d.ByAnimal)
                    {
                        RaiseUnderAttack(d.Time);
                        // Die Angriffsmusik läuft, solange Treffer kommen (GameMusic.NotifyHit)
                        _music.NotifyHit(d.Time);
                    }
                    _attackAlerts.Report(d.WorldPos.X / tileMap.TileSize, d.WorldPos.Y / tileMap.TileSize, d.Time);
                    break;
                case SimEvent.BuildingDestroyed b:
                    // Es stürzt sichtbar ein: Staub, dann Trümmer (A2); war es ausgewählt, ist
                    // nichts mehr ausgewählt
                    StartCollapse(b.Building);
                    if (selectedBuilding == b.Building)
                        selectedBuilding = null;
                    break;
                case SimEvent.UnitRemoved r:
                    Deselect(r.Unit);
                    break;
                case SimEvent.UnitConverted c:
                    Deselect(c.Unit);
                    break;
                case SimEvent.UnitBoarded bo:
                    Deselect(bo.Unit);
                    _unitMotion.Remove(bo.Unit);
                    break;
                case SimEvent.Projectile p:
                    _arrows.Add(new Arrow
                    {
                        From = p.From,
                        To = p.To,
                        Flight = p.Flight,
                        Fletched = p.Fletched,
                        Stone = p.Stone,
                    });
                    break;
                case SimEvent.PredatorFell f:
                    AddFallen(f.Kind, f.X, f.Y, f.Animal);
                    break;
                case SimEvent.BuildingPlaced pl:
                    // Nach einem Mauerstück bleibt der Setzmodus an, damit der Spieler
                    // mit weiteren Klicks eine Mauerreihe legt; nach jedem anderen
                    // Gebäude wird er wie bisher ausgeschaltet (nur Spieler 0 setzt).
                    if (pl.Owner == 0 && pl.Type != BuildingType.PalisadeWall && pl.Type != BuildingType.StoneWall)
                        placing = null;
                    break;
                case SimEvent.GameOver g:
                    ShowGameOver(g.Winner, g.Loser);
                    break;
            }
        }
    }

    /// <summary>Einspieler, Meldung und Abschlussbildschirm, wenn das Spiel entschieden ist.</summary>
    private void ShowGameOver(int? winnerId, int loser)
    {
        // Musik: der Sieg- bzw. Niederlage-Einspieler unterbricht das laufende Lied
        // (docs/Musikliste.md, optional). Fehlt die Datei, bleibt es still.
        _music.PlayEinspieler(winnerId == 0 ? GameMusic.SIEG : GameMusic.NIEDERLAGE, GameMusicVolume());

        try
        {
            ShowHudMessage(winnerId is { } winner
                ? Lang.F("{0} hat verloren - {1} gewonnen!", sim.PlayerLabel(loser), sim.PlayerLabel(winner))
                : Lang.T("Du hast verloren"));
            ScreenManager?.AddScreen(EndScreen(winnerId), null);
        }
        catch (System.Exception ex)
        {
            // Headless-Tests haben keinen ScreenManager — die Regel selbst
            // hat schon funktioniert; nur die Anzeige fehlt.
            System.Diagnostics.Debug.WriteLine($"[CheckDefeat] Anzeige fehlte: {ex.Message}");
        }
    }
}
