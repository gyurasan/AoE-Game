using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using CorePosition = AoE.Core.Entities.Position;
using GatherJob = AoE.Core.Economy.GatherJob;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Befehl an die Auswahl (kurzer Linksklick). Dorfbewohner auf eine eigene
    /// Baustelle helfen bauen, auf eine Ressource bekommen sie einen
    /// Sammelauftrag; alles andere ist ein Laufbefehl. Jeder Befehl beendet,
    /// was die Einheit vorher tat.
    /// </summary>
    private void IssueCommand(Vector2 gridPos)
    {
        // Menschliche UI-Ebene: die Auswahl gehört zu Spieler 0, deshalb
        // genau dieselben Einheiten, die gerade ausgewählt sind.
        var sel = new List<Unit>();
        foreach (var u in selectedUnits)
        {
            if (u.OwnerId == 0) sel.Add(u);
        }
        if (sel.Count == 0)
        {
            sel.AddRange(selectedUnits);    // Fallback: keine eigenen Einheiten — alle nehmen
        }
        IssueCommand(0, sel, gridPos);
    }

    /// <summary>
    /// Setzt um, was der Sammelauftrag als Nächstes verlangt: zum Ziel
    /// laufen, sammeln oder — ist er erledigt — untätig werden.
    /// </summary>
    internal void FollowJob(Unit unit)
    {
        // Fischerboote fahren auf dem Wasser zum Schwarm und zum Hafen (RTSGameplayScreen.Fischerboote)
        if (unit.IsShip)
        {
            FollowBoatJob(unit);
            return;
        }
        var job = unit.Job;
        switch (job.Phase)
        {
            case GatherPhase.Gathering:
                unit.State = UnitState.Gathering;
                break;

            case GatherPhase.ToDropOff:
                // abgeliefert wird direkt vor der Tür
                var door = DropOffStand(job.DropOff.Value, unit);
                unit.TargetPosition = door;
                unit.Path = tileMap.FindPath(unit.Position, door);
                // Schon in der Kachel der Tür: die letzten Pixel direkt. Sonst heißt
                // ein leerer Weg, dass die Tür nicht erreichbar ist
                if (unit.Path.Count == 0 && WorldToGrid(unit.Position) == WorldToGrid(door)
                    && Vector2.Distance(unit.Position, door) >= 2f)
                    unit.Path = new List<Vector2> { door };
                if (unit.Path.Count > 0)
                {
                    unit.State = UnitState.Returning;
                }
                else if (WorldToGrid(unit.Position) == WorldToGrid(door))
                {
                    ArriveWithJob(unit);
                }
                else
                {
                    job.Unreachable();
                    FollowJob(unit);
                }
                break;

            case GatherPhase.ToSource:
                var stand = StandCell(job.Destination.Value, unit.Position);
                if (stand == null)
                {
                    job.Unreachable();
                    FollowJob(unit);
                    break;
                }

                var cellVector = stand.Value;
                // Der Arbeitsstandpunkt: auf der Kachel der Quelle (Feld, Tier) die
                // Kachelmitte wie bisher; sonst eine halbe Kachel von der Quellenmitte
                // entfernt — näher als die frühere volle Kachel.
                var standPoint = WorkStandPoint(cellVector, new Vector2(job.Destination.Value.X, job.Destination.Value.Y));
                unit.TargetPosition = standPoint;
                unit.Path = tileMap.FindPath(unit.Position, standPoint);
                var here = WorldToGrid(unit.Position);
                if (unit.Path.Count == 0 && here != cellVector && here != WorldToGrid(standPoint)
                    && StandCellIn(job.Destination.Value, unit.Position,
                                   tileMap.WalkReach(new Point((int)here.X, (int)here.Y), int.MaxValue)) is { } other)
                {
                    // Die bevorzugte Kachel neben der Quelle ist zu Fuß nicht erreichbar (Ufer hinter einem Haus):
                    // eine andere daneben, zu der er kommt (Partie 2026-12-25: 56 standen untätig neben dem Fisch)
                    cellVector = other;
                    standPoint = WorkStandPoint(cellVector, new Vector2(job.Destination.Value.X, job.Destination.Value.Y));
                    unit.TargetPosition = standPoint;
                    unit.Path = tileMap.FindPath(unit.Position, standPoint);
                }

                if (unit.Path.Count > 0)
                {
                    unit.State = UnitState.Moving;
                }
                else if (WorldToGrid(unit.Position) == cellVector
                         || WorldToGrid(unit.Position) == WorldToGrid(standPoint))
                {
                    // Schon auf der richtigen Kachel oder in der des Arbeitspunkts (schräg
                    // zur Quelle liegt er auf der Ecke zur Nachbarkachel - der leere Weg
                    // heißt dann nicht „unerreichbar"): die letzten Pixel direkt,
                    // sonst beginnt die Arbeit sofort.
                    if (Vector2.Distance(unit.Position, standPoint) >= 2f)
                        unit.Path = new List<Vector2> { standPoint };
                    else
                        ArriveWithJob(unit);
                    if (unit.Path.Count > 0)
                        unit.State = UnitState.Moving;
                }
                else
                {
                    job.Unreachable();
                    FollowJob(unit);
                }
                break;

            default:
                unit.Job = null;
                unit.State = UnitState.Idle;
                break;
        }
    }

    /// <summary>
    /// Die Einheit hat das Ziel ihres Sammelauftrags erreicht. An der
    /// Abgabestelle wird die volle Traglast gutgeschrieben — die frühere
    /// Kürzung auf 70 % kennt AoE nicht.
    /// </summary>
    private void ArriveWithJob(Unit unit)
    {
        NoteDelivery(unit);   // Arbeitswege: vor Arrive, danach kennt der Auftrag die Abgabestelle nicht mehr
        int delivered = unit.Job.Arrive(GatherWorldFor(unit));
        if (delivered > 0)
            PlayerOf(unit).Resources.Add(unit.Job.Resource, delivered);
        FollowJob(unit);
    }

    /// <summary>
    /// Schickt die ausgewählten Dorfbewohner an das frisch angelegte Feld: jeder
    /// bekommt seine eigene Kachel (je Feldkachel ein Bauer, Nutzer 2026-11-01),
    /// die Mitte zuerst, dann die ihr nächsten; danach nimmt er - über den üblichen
    /// Sammelauftrag - die nächste freie volle Kachel. Wie bei jeder anderen
    /// Nahrungsquelle bleibt die mitgebrachte Traglast erhalten. Wer keine Kachel
    /// mehr bekommt, geht wie bei einem Klick aufs volle Feld (IssueCommand).
    /// </summary>
    private void HarvestFarm(int x, int y, List<Unit> villagers)
    {
        var rest = new List<Unit>();
        foreach (var v in villagers)
        {
            // Mitte des Felds zuerst, garantiert Getreide
            if (tileMap.FreeFarmTile(x + 1, y + 1, v, GatherJob.SEARCH_RADIUS) is not { } free)
            {
                rest.Add(v);
                continue;
            }
            var source = new CorePosition(free.X, free.Y);
            if (v.Job != null && v.Job.Resource == Resource.Food)
                v.Job = new GatherJob(v.OwnerId, Resource.Food, source, v.Job.Carrying);
            else
                v.Job = new GatherJob(v.OwnerId, Resource.Food, source);
            FollowJob(v);
        }
        if (rest.Count > 0)
            IssueCommand(rest[0].OwnerId, rest, new Vector2(x + 1, y + 1));
    }

    /// <summary>
    /// Synchronisiert die Wild-Reservierungen mit der Realität: ein Schaf
    /// bzw. Reh bleibt reserviert, nur solange ein eigener Dorfbewohner es
    /// gerade erntet bzw. jagt (Phase <c>Gathering</c>); sonst wird es frei,
    /// damit es wieder wandern kann.
    /// </summary>
    private void UpdateSheepClaims()
    {
        // Schafe und Rehe, die gerade ein eigener Dorfbewohner erntet bzw.
        // jagt — das ist die einzige Reservierung, die zählen soll. Ein Tier
        // gehört für die ganze Zeit zu einem Auftrag, in dem es die Quelle
        // ist (ToSource hinlaufen, Gathering sammeln, ToDropOff abliefern) —
        // nicht nur, wenn der Dörfler gerade am Tier steht.
        var aktiv = new HashSet<(int x, int y)>();
        foreach (var u in units)
        {
            var job = u.Job;
            if (job == null) continue;
            if (job.Phase == GatherPhase.Done) continue;
            if (job.Resource != Resource.Food) continue;
            var srct = tileMap.GetTile(job.Source.X, job.Source.Y);
            var food = srct?.Food;
            if (food is not { } wild || !wild.IsWild()) continue;
            // F11: Ein Sammelauftrag auf ein lebendes Reh oder Wildschwein (aus einem
            // alten Spielstand) ist gegenstandslos - die Ernte öffnet erst das Aas.
            // Der Dorfbewohner fällt auf Untätig zurück und sucht sich neues Werk.
            if (wild.MustBeKilled() && srct.Animal is not { Slaughtered: true })
            {
                u.Job = null;
                u.State = UnitState.Idle;
                continue;
            }
            aktiv.Add((job.Source.X, job.Source.Y));
            // Wer schon daran sammelt, hat das Tier geschlachtet: ab jetzt Fleisch
            if (job.Phase == GatherPhase.Gathering)
                tileMap.Slaughter(job.Source.X, job.Source.Y);
        }
        tileMap.SyncSheepClaims(aktiv);
    }
}
