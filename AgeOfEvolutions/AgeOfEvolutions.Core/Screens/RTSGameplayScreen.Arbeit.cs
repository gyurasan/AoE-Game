using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework.Graphics;
using Resource = AoE.Core.Entities.Resource;
using UnitState = AoE.Core.Entities.UnitState;
using CoreVillager = AoE.Core.Entities.Villager;
using GatherPhase = AoE.Core.Economy.GatherPhase;
using Age = AoE.Core.Economy.Age;

namespace AgeOfEvolutions.Core.Screens;

// Arbeitsbewegungen der Dorfbewohner (AR1; Nutzer 2026-11-27: „die Dorfbewohner ihre Arme sich
// nicht bewegen sondern nur das werkzeug. Das ist unrealistisch … Er bewegt sich ja anders wenn
// er steine oder gold abbaut als wenn getreide abgebaut wird oder holz gehackt“). Bis AR1 stand
// die Figur still, und nur das Werkzeug drehte sich um die Faust (DrawTool). Jetzt zeigt jede
// Arbeit eine eigene Bilderfolge aus tools/bilder/arbeit.py, in der Rumpf, beide Arme und das
// Werkzeug zusammen gehen: Axthieb über die Schulter, Spitzhacke über den Kopf, tief gebeugt
// mit der Sichel, Pflücken mit beiden Händen, kurze Hammerschläge, Angel mit beiden Händen.
// Die Bilder liegen auf einer größeren Leinwand im Maßstab des Standbilds, waagerecht um die
// Figurenmitte und mit den Füßen an der Unterkante - gezeichnet wird wie bei den Schlagbildern
// der Soldaten. Fehlt eine Folge, schwingt wie bisher nur das Werkzeug.
// Seit 2026-12-06 malt Qwen-Image die Bilder neu (tools/bilder/arbeit_malen.py; Nutzer: die Puppen mit
// ausgeschnittenen Armen „unbrauchbar“) - die Puppe aus arbeit.py gibt nur noch Pose und Leinwand vor,
// je Arbeit 6 statt 12 Bilder. Bis alle Arbeiten neu gemalt sind, zählt jede Folge ihre Bilder selbst.
public partial class RTSGameplayScreen
{
    /// <summary>Die Arbeiten mit eigener Bilderfolge (Namen der Bilder in WorkAssets).</summary>
    internal enum Work { Wood, Mine, Harvest, Butcher, Pick, Build, Fish }

    /// <summary>
    /// Wie die Bilder einer Arbeit heißen: dorfbewohner_&lt;name&gt;1, _&lt;name&gt;2 … im Ordner des
    /// Standbilds (Einheiten/ für die Dunkle Zeit, Einheiten/feudal/ usw.), je _blau und _rot.
    /// Die Namen sind die Arbeiten in tools/bilder/arbeit.json.
    /// </summary>
    private static readonly Dictionary<Work, string> WorkAssets = new()
    {
        [Work.Wood] = "holz",
        [Work.Mine] = "abbau",
        [Work.Harvest] = "ernte",
        [Work.Butcher] = "schlachten",
        [Work.Pick] = "pfluecken",
        [Work.Build] = "bauen",
        [Work.Fish] = "angeln",
    };

    /// <summary>
    /// Höchstens so viele Bilder je Arbeit. Die Puppenbilder aus arbeit.py hatten 12 (arbeit.json
    /// "bilder"); die mit Qwen-Image neu gemalten Folgen (arbeit_malen.py, Nutzer 2026-12-06) haben 6
    /// - eine Arbeit zeigt so viele, wie lückenlos ab Bild 1 da sind. Bild 0 ist der Treffer.
    /// </summary>
    internal const int WORK_FRAMES_MAX = 12;

    /// <summary>Weniger Bilder sind keine Bewegung - dann schwingt wie früher nur das Werkzeug.</summary>
    internal const int WORK_FRAMES_MIN = 2;

    // Arbeitsfolgen je Zeitalter, Spieler und Arbeit - nur, wo mindestens WORK_FRAMES_MIN Bilder da sind
    private readonly Dictionary<(Age Age, int Owner, Work Work), Texture2D[]> _villagerWork = new();

    /// <summary>
    /// Die Arbeitsfolgen zum Dorfbewohner-Standbild stand aus seinem Ordner folder: je Arbeit
    /// folder + "dorfbewohner_" + WorkAssets[work] + (1, 2, …) + colour, bis zum ersten fehlenden
    /// Bild, höchstens WORK_FRAMES_MAX. Eine Arbeit mit weniger als WORK_FRAMES_MIN Bildern fehlt
    /// ganz; ist stand null, fehlen alle. Wie bei den Gehphasen nur aus dem Ordner des Standbilds -
    /// Bilder eines anderen Zeitalters passen nicht zur Kleidung.
    /// </summary>
    private Dictionary<Work, Texture2D[]> VillagerWorkCycles(Texture2D stand, string folder, string colour)
    {
        var cycles = new Dictionary<Work, Texture2D[]>();
        if (stand == null)
            return cycles;
        foreach (var (work, name) in WorkAssets)
        {
            var frames = new List<Texture2D>();
            while (frames.Count < WORK_FRAMES_MAX
                   && LoadOptional(folder + "dorfbewohner_" + name + (frames.Count + 1) + colour) is { } frame)
                frames.Add(frame);
            if (frames.Count >= WORK_FRAMES_MIN)
                cycles[work] = frames.ToArray();
        }
        return cycles;
    }

    /// <summary>
    /// Welche Arbeitsbewegung gehört zu diesem Zustand?
    /// VERTRAG: state Building: Build (Hammer). state Attacking: Wood - er schlägt mit der Axt zu
    /// wie in ToolFor. Sonst nach dem Rohstoff resource, den er gerade sammelt (null: er sammelt
    /// nicht, Ergebnis null): Wood - Wood; Stone und Gold - Mine; Food nach der Quelle food:
    /// Farm - Harvest, Berries - Pick, Fish - Fish, ein Tier (FoodSource.IsWild) - Butcher,
    /// jede andere Quelle null.
    /// </summary>
    internal static Work? WorkKind(UnitState state, Resource? resource, FoodSource food)
    {
        if (state == UnitState.Building)
            return Work.Build;
        if (state == UnitState.Attacking)
            return Work.Wood;
        return resource switch
        {
            Resource.Wood => Work.Wood,
            Resource.Stone or Resource.Gold => Work.Mine,
            Resource.Food => food switch
            {
                FoodSource.Farm => Work.Harvest,
                FoodSource.Berries => Work.Pick,
                FoodSource.Fish => Work.Fish,
                _ when food.IsWild() => Work.Butcher,
                _ => null,
            },
            _ => null,
        };
    }

    /// <summary>
    /// Die Arbeitsbewegung eines Dorfbewohners: null für jede andere Einheit; sonst WorkKind mit
    /// seinem Zustand, dem Rohstoff seines Auftrags in der Sammelphase (sonst null) und der
    /// Nahrungsquelle auf der Kachel des Auftrags.
    /// </summary>
    private Work? WorkFor(Unit unit)
    {
        if (unit.Core is not CoreVillager)
            return null;
        Resource? resource = null;
        var food = FoodSource.None;
        if (unit.Job is { Phase: GatherPhase.Gathering } job)
        {
            resource = job.Resource;
            food = tileMap.GetTile(job.Source.X, job.Source.Y)?.Food ?? FoodSource.None;
        }
        return WorkKind(unit.State, resource, food);
    }

    /// <summary>
    /// Welches Arbeitsbild zur Animationszeit t gehört, bei rate Schlägen je Sekunde und frames
    /// Bildern: frames Bilder gleichmäßig über einen Takt, Bild 0 ab dem Aufschlag - genau dort,
    /// wo StrikeLanded das Werkzeug klingen lässt (t * rate erreicht eine ganze Zahl).
    /// VERTRAG: der Anteil p = t * rate - MathF.Floor(t * rate) (0 bis unter 1, auch für negative
    /// t); Ergebnis (int)(p * frames), höchstens frames - 1.
    /// </summary>
    internal static int WorkFrame(float t, float rate, int frames)
    {
        float beats = t * rate;
        float p = beats - MathF.Floor(beats);
        return Math.Min(frames - 1, (int)(p * frames));
    }
}
