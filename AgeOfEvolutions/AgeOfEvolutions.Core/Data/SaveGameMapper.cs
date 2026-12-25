using AgeOfEvolutions.Core.Localization;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using AoE.Core.Economy;
using Microsoft.Xna.Framework;
using Resource = AoE.Core.Entities.Resource;
using CorePosition = AoE.Core.Entities.Position;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Übersetzt zwischen der laufenden Welt (Karte, Spieler, Einheiten, Gebäude) und einem
/// <see cref="SaveGame"/>. Ohne Grafik und ohne Spielbildschirm - Kamera, Spielzeit und KI
/// trägt RTSGameplayScreen.CaptureSave selbst ein.
/// </summary>
public static class SaveGameMapper
{
    /// <summary>
    /// Hält die Welt in einem Spielstand fest. Ändert nichts an der Welt.
    /// VERTRAG:
    /// - Version = SaveGame.CURRENT_VERSION, MapSize = <paramref name="mapSize"/>,
    ///   MapStyle = map.Style, Width, Height
    ///   und TileSize von <paramref name="map"/>. SavedAt, GameSeconds, AnimationTime, Kamera
    ///   und KI bleiben auf ihren Standardwerten (die setzt der Spielbildschirm).
    /// - Players: alle aus <paramref name="players"/> (zwei bis Player.MAX_PLAYERS) in dieser Reihenfolge:
    ///   Id, Name, Civilization; Food, Wood, Gold, Stone aus player.Resources[...];
    ///   Ages = player.Ages.ToState(); Techs = player.Techs.ToState();
    ///   Explored = map.ExploredMask(player.Id).
    /// - Tiles: Width · Height Einträge, Index y · Width + x, je Kachel map.GetTile(x, y) mit
    ///   Type, GroundType (G15), Walkable, Buildable, ResourceType, ResourceAmount,
    ///   ResourceStart (R2), Food, Wear,
    ///   Farm, FarmRegrow, FarmFood, FarmCol, FarmRow, FarmSize, RoadLevel und
    ///   Animal: null, wenn tile.Animal null ist,
    ///   sonst ein AnimalSave mit allen neun Werten des Tiers (Look, FacingLeft, WanderTimer,
    ///   FromX, FromY, Glide, Slaughtered, Health, AttackCooldown - nicht Strike).
    /// - Buildings: je Gebäude aus map.Buildings in dieser Reihenfolge: X, Y, Type,
    ///   Size = Width, OwnerId, Health, Construction = building.Construction?.ToState(),
    ///   Training = building.Training.ToState(), Research = building.Research.ToState().
    /// - Units: je Einheit aus map.Units in dieser Reihenfolge: Id, Type, OwnerId,
    ///   X/Y = Position, TargetX/TargetY = TargetPosition, Path als neue Liste von
    ///   PointSave(p.X, p.Y), Pace, State, Health, AttackTimer, Job = unit.Job?.ToState();
    ///   BuildSite und AttackTarget = Index des Gebäudes in map.Buildings (IndexOf), UnitTarget =
    ///   Index der Einheit in map.Units - jeweils null, wenn kein Ziel gesetzt ist oder es nicht
    ///   (mehr) in der Liste steht; AutoTarget; HealTarget = Index von unit.HealTarget in map.Units
    ///   (Mönch, F16; null wie oben), ConvertTarget ebenso, ConvertTime, ConvertNeed, RestTimer,
    ///   RelicGoal = Index von unit.RelicGoal in map.Relics; UnloadX/UnloadY = UnloadAt des Schiffs oder null;
    ///   ResumeJob = unit.ResumeJob?.ToState(), ResumeSite = Index von unit.ResumeSite in
    ///   map.Buildings (IndexOf, null wie oben) - die Arbeit vor einer Flucht. Den Fluchtzustand
    ///   selbst (Fleeing, FleeFrom, ...) trägt der Spielbildschirm nach (CaptureFlee).
    ///   Danach die Passagiere aller Schiffe (Unit.Passengers, nicht in map.Units), je Schiff in
    ///   dessen Reihenfolge, mit denselben Werten und Aboard = Index des Schiffs.
    /// - Relics (F16): je Reliquie aus map.Relics in dieser Reihenfolge X, Y, Carrier = Index des
    ///   Trägers in save.Units (auch an Bord), Home = Index des Klosters in map.Buildings, sonst null.
    /// - Market = map.Market.ToState() (F8).
    /// </summary>
    /// <exception cref="ArgumentNullException">map, players oder ein Spieler darin ist null.</exception>
    public static SaveGame Capture(TileMap map, IReadOnlyList<Player> players, MapSize mapSize)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(players);
        foreach (Player player in players)
            ArgumentNullException.ThrowIfNull(player);

        // Index eines Gebäudes bzw. einer Einheit in der Liste, null wenn nicht gefunden.
        int? IndexOf<T>(List<T> list, T item)
            => item is null ? null : (int?)(list.IndexOf(item) >= 0 ? list.IndexOf(item) : null);

        SaveGame save = new()
        {
            Version = SaveGame.CURRENT_VERSION,
            MapSize = mapSize,
            MapStyle = map.Style,
            Width = map.Width,
            Height = map.Height,
            TileSize = map.TileSize,
            NextNetId = map.NextNetId,
            Market = map.Market.ToState(),
        };

        // Spieler in fester Reihenfolge, Index = OwnerId.
        foreach (Player player in players)
            save.Players.Add(new PlayerSave
            {
                Id = player.Id,
                Name = player.Name,
                Civilization = player.Civilization,
                Defeated = player.Defeated,
                Food = player.Resources[Resource.Food],
                Wood = player.Resources[Resource.Wood],
                Gold = player.Resources[Resource.Gold],
                Stone = player.Resources[Resource.Stone],
                Ages = player.Ages.ToState(),
                Techs = player.Techs.ToState(),
                Explored = map.ExploredMask(player.Id),
            });

        // Kacheln: äußere Schleife y, innere x, Index y · Width + x.
        for (int y = 0; y < map.Height; y++)
        {
            for (int x = 0; x < map.Width; x++)
            {
                Tile tile = map.GetTile(x, y);
                save.Tiles.Add(new TileSave
                {
                    Type = tile.Type,
                    GroundType = tile.GroundType,
                    Walkable = tile.Walkable,
                    Buildable = tile.Buildable,
                    ResourceType = tile.ResourceType,
                    ResourceAmount = tile.ResourceAmount,
                    ResourceStart = tile.ResourceStart,
                    Food = tile.Food,
                    Animal = tile.Animal is null ? null : new AnimalSave
                    {
                        NetId = tile.Animal.NetId,
                        Look = tile.Animal.Look,
                        FacingLeft = tile.Animal.FacingLeft,
                        WanderTimer = tile.Animal.WanderTimer,
                        FromX = tile.Animal.FromX,
                        FromY = tile.Animal.FromY,
                        Glide = tile.Animal.Glide,
                        Slaughtered = tile.Animal.Slaughtered,
                        Health = tile.Animal.Health,
                        AttackCooldown = tile.Animal.AttackCooldown,
                    },
                    Wear = tile.Wear,
                    Farm = tile.Farm,
                    FarmRegrow = tile.FarmRegrow,
                    FarmFood = tile.FarmFood,
                    FarmCol = tile.FarmCol,
                    FarmRow = tile.FarmRow,
                    FarmSize = tile.FarmSize,
                    RoadLevel = tile.RoadLevel,
                });
            }
        }

        // Gebäude in der Reihenfolge von map.Buildings.
        foreach (Building building in map.Buildings)
        {
            save.Buildings.Add(new BuildingSave
            {
                X = building.X,
                Y = building.Y,
                Type = building.Type,
                Size = building.Width,
                OwnerId = building.OwnerId,
                Health = building.Health,
                NetId = building.NetId,
                Construction = building.Construction?.ToState(),
                Repair = building.Repair?.ToState(),
                Training = building.Training.ToState(),
                Research = building.Research.ToState(),
            });
        }

        // Einheiten in der Reihenfolge von map.Units; Querverweise als Index.
        foreach (Unit unit in map.Units)
        {
            save.Units.Add(new UnitSave
            {
                Id = unit.Id,
                NetId = unit.NetId,
                Type = unit.Type,
                OwnerId = unit.OwnerId,
                X = unit.Position.X,
                Y = unit.Position.Y,
                TargetX = unit.TargetPosition.X,
                TargetY = unit.TargetPosition.Y,
                Path = unit.Path.Select(p => new PointSave(p.X, p.Y)).ToList(),
                Pace = unit.Pace,
                State = unit.State,
                Health = unit.Health,
                AttackTimer = unit.AttackTimer,
                Job = unit.Job?.ToState(),
                BuildSite = IndexOf(map.Buildings, unit.BuildSite),
                AttackTarget = IndexOf(map.Buildings, unit.AttackTarget),
                UnitTarget = IndexOf(map.Units, unit.UnitTarget),
                AutoTarget = unit.AutoTarget,
                HealTarget = IndexOf(map.Units, unit.HealTarget),   // F16: wen der Mönch heilt
                ConvertTarget = IndexOf(map.Units, unit.ConvertTarget),   // F16: wen er bekehrt
                ConvertTime = unit.ConvertTime,
                ConvertNeed = unit.ConvertNeed,
                RestTimer = unit.RestTimer,
                RelicGoal = IndexOf(map.Relics, unit.RelicGoal),
                UnloadX = unit.UnloadAt?.X,
                UnloadY = unit.UnloadAt?.Y,
                ResumeJob = unit.ResumeJob?.ToState(),
                ResumeSite = IndexOf(map.Buildings, unit.ResumeSite),
                Deployed = unit.Deployed,   // F15: Tribok-Aufbau überlebt das Laden
            });
        }
        // Passagiere an Bord: hinter allen Einheiten der Karte, mit dem Index ihres Schiffs
        var saved = new List<Unit>(map.Units);   // die Einheit zu jedem Eintrag von save.Units
        for (int s = 0; s < map.Units.Count; s++)
        {
            Unit ship = map.Units[s];
            if (!ship.IsShip)
                continue;
            foreach (Unit p in ship.Passengers)
            {
                save.Units.Add(new UnitSave
                {
                    Id = p.Id,
                    NetId = p.NetId,
                    Type = p.Type,
                    OwnerId = p.OwnerId,
                    X = ship.Position.X,
                    Y = ship.Position.Y,
                    TargetX = ship.Position.X,
                    TargetY = ship.Position.Y,
                    State = AoE.Core.Entities.UnitState.Idle,
                    Health = p.Health,
                    RestTimer = p.RestTimer,
                    Aboard = s,
                });
                saved.Add(p);
            }
        }
        // Reliquien (F16): der Träger kann auch an Bord sein
        save.Deliveries = map.DeliveryCounts().ToList();   // Arbeitswege
        save.Relics = map.Relics.Select(r => new RelicSave
        {
            X = r.X,
            Y = r.Y,
            Carrier = IndexOf(saved, r.Carrier),
            Home = IndexOf(map.Buildings, r.Home),
        }).ToList();

        return save;
    }

    /// <summary>
    /// Baut die Welt aus einem Spielstand wieder auf.
    /// VERTRAG, in dieser Reihenfolge:
    /// 1. Prüfen: <paramref name="save"/> null → ArgumentNullException. InvalidDataException
    ///    (Meldung deutsch), wenn save.Version nicht SaveGame.CURRENT_VERSION ist, Width oder
    ///    Height nicht größer als 0, save.Players nicht 2 bis Player.MAX_PLAYERS Einträge hat oder
    ///    save.Tiles nicht genau Width · Height.
    /// 2. map = TileMap.CreateBlank(Width, Height, TileSize, MapSettings.ForStyle(save.MapStyle, save.MapSize),
    ///    save.MapStyle) - ohne die Landart läge nach dem Laden Schnee auf Ägypten (Nutzer 2026-12-23).
    /// 3. Kacheln: jede Kachel map.GetTile(x, y) bekommt alle Werte ihres TileSave (Index
    ///    y · Width + x); Animal null bleibt null, sonst ein neues WildAnimal mit den neun
    ///    Werten (Strike bleibt 0; Health höchstens map.PredatorMaxHealth(ts.Food), wenn das größer 0 ist -
    ///    ältere Wildschweine mit 60). GroundType = ts.GroundType ?? ts.Type (ältere Spielstände ohne den Boden
    ///    der Kartenerzeugung, G15). ResourceStart = ts.ResourceStart ?? für Stein
    ///    TileMap.STONE_AMOUNT · 5 / 4, für Gold TileMap.GOLD_AMOUNT · 5 / 4, für Holz
    ///    TileMap.WOOD_AMOUNT (der kleinste Startvorrat), sonst 0 (R2).
    ///    Building bleibt null - das setzt Schritt 5.
    /// 4. Spieler: je PlayerSave new Player(Id, Name, Civilization); danach steht jeder der vier
    ///    Rohstoffe GENAU auf dem gespeicherten Wert (player.Resources.Add(r, gespeichert -
    ///    player.Resources[r]) - der Konstruktor hat schon Startkapital und Volksbonus gebucht);
    ///    Ages.Restore(Ages) und Techs.Restore(Techs), soweit nicht null. Danach (C16)
    ///    map.CurrentRoadLevel = das größere von TileMap.LevelOfAge(Ages.Current) der beiden
    ///    Spieler - sonst entstünden nach dem Laden in der Feudalzeit keine neuen Wege.
    ///    map.Market.Restore(save.Market), soweit nicht null (F8; sonst bleiben die Startkurse).
    /// 5. Gebäude in Listenreihenfolge: map.AddBuilding(X, Y, Type, OwnerId, Size); dann
    ///    TechEffects.ApplyAll(Besitzer.Techs, building.Core) (Besitzer = Spieler mit dieser Id);
    ///    erst danach Health; Construction = Construction.FromState(...) oder null;
    ///    Training.Restore und Research.Restore, soweit nicht null.
    /// 6. Einheiten in Listenreihenfolge: map.AddUnit(Type, 0, 0, OwnerId), dann Id, Position
    ///    (X, Y), TargetPosition, Path (neue Liste von Vector2), Pace, State; dann
    ///    TechEffects.ApplyAll(Besitzer.Techs, unit.Core) und erst danach Health; AttackTimer;
    ///    Job = GatherJob.FromState(us.Job, CoreUnits.CarryCapacity(Type)) oder null; ResumeJob ebenso aus us.ResumeJob. Die Einheiten kommen NICHT in
    ///    player.Units (das macht der Spielbildschirm wie beim neuen Spiel).
    /// 7. Querverweise, erst wenn alle Gebäude und Einheiten stehen: BuildSite und
    ///    AttackTarget = map.Buildings[Index], UnitTarget = map.Units[Index]; null, wenn der
    ///    Index null ist oder außerhalb der Liste liegt. AutoTarget nur mit UnitTarget oder ConvertTarget.
    ///    HealTarget = map.Units[Index] ebenso (Mönch, F16; null bei null oder außerhalb), ConvertTarget
    ///    auch - mit ConvertTime und ConvertNeed, ohne Ziel bleiben beide 0; RestTimer.
    ///    Reliquien (F16), soweit save.Relics nicht null: je Eintrag eine neue Relic in map.Relics mit X
    ///    und Y (auf die Karte begrenzt); Carrier = map.Units[Index], wenn er ein Mönch ohne Reliquie
    ///    ist, und umgekehrt dessen Relic; ohne Träger Home = map.Buildings[Index]. RelicGoal =
    ///    map.Relics[Index], wie oben.
    ///    ResumeSite = map.Buildings[Index] ebenso (null bei null oder außerhalb).
    /// 7b. Passagiere (Aboard = Index eines Schiffs): aus map.Units in die Passagierliste des
    ///    Schiffs, Position = Lage des Schiffs; UnloadAt aus UnloadX/UnloadY.
    /// 8. map.RebuildWildAnimals(); map.RestoreExplored(Id, Explored) je Spieler, danach kennt er die
    ///    Reliquien am Boden auf Erkundetem (UpdateKnownRelics, F16); map.InvalidateNavigation().
    /// Rückgabe: die Karte und die Spieler in der gespeicherten Reihenfolge.
    /// </summary>
    public static (TileMap Map, Player[] Players) RestoreAll(SaveGame save)
    {
        // 1. Prüfen.
        ArgumentNullException.ThrowIfNull(save);
        if (save.Version != SaveGame.CURRENT_VERSION)
            throw new InvalidDataException(Lang.T("Der Spielstand hat eine andere Fassung und kann nicht geladen werden."));
        if (save.Width <= 0 || save.Height <= 0)
            throw new InvalidDataException(Lang.T("Der Spielstand hat eine ungültige Kartenbreite oder -höhe."));
        if (save.Players.Count < 2 || save.Players.Count > Player.MAX_PLAYERS)
            throw new InvalidDataException(Lang.T("Der Spielstand muss zwei bis acht Spieler enthalten."));
        if (save.Tiles.Count != save.Width * save.Height)
            throw new InvalidDataException(Lang.T("Die Anzahl der Kacheln im Spielstand passt nicht zur Kartenbreite und -höhe."));

        // 2. Leere Karte.
        TileMap map = TileMap.CreateBlank(save.Width, save.Height, save.TileSize,
                                          MapSettings.ForStyle(save.MapStyle, save.MapSize), save.MapStyle);

        // 3. Kacheln auffüllen; das Gebäude bleibt null (Schritt 5).
        for (int y = 0; y < save.Height; y++)
        {
            for (int x = 0; x < save.Width; x++)
            {
                TileSave ts = save.Tiles[y * save.Width + x];
                Tile tile = map.GetTile(x, y);
                tile.Type = ts.Type;
                // Ältere Spielstände ohne den Boden der Erzeugung: der Typ (G15).
                tile.GroundType = ts.GroundType ?? ts.Type;
                tile.Walkable = ts.Walkable;
                tile.Buildable = ts.Buildable;
                tile.ResourceType = ts.ResourceType;
                tile.ResourceAmount = ts.ResourceAmount;
                // Ältere Spielstände ohne Startvorrat (R2): für Stein und Gold der mittlere
                // Startvorrat der Kartenerzeugung - frische Haufen zeigen sich damit voll
                // (der kleinste ist vier Fünftel davon), abgetragene ungefähr richtig.
                tile.ResourceStart = ts.ResourceStart ?? ts.ResourceType switch
                {
                    Resource.Stone => TileMap.STONE_AMOUNT * 5 / 4,
                    Resource.Gold => TileMap.GOLD_AMOUNT * 5 / 4,
                    // Holz: der kleinste Startvorrat - ein unberührter Wald steht damit sicher,
                    // erst unter 100 fallen seine Bäume (Fällstufen, Tile.TreeStage)
                    Resource.Wood => TileMap.WOOD_AMOUNT,
                    _ => 0,
                };
                tile.Food = ts.Food;
                tile.Animal = ts.Animal is null ? null : new WildAnimal
                {
                    NetId = ts.Animal.NetId,
                    Look = ts.Animal.Look,
                    FacingLeft = ts.Animal.FacingLeft,
                    WanderTimer = ts.Animal.WanderTimer,
                    FromX = ts.Animal.FromX,
                    FromY = ts.Animal.FromY,
                    Glide = ts.Animal.Glide,
                    Slaughtered = ts.Animal.Slaughtered,
                    // Ältere Spielstände (Wildschwein früher 60, seit 2026-12-17 30): nie über den vollen
                    // Lebenspunkten der Art; Arten ohne Lebenspunkte (PredatorMaxHealth 0) wie gespeichert
                    Health = map.PredatorMaxHealth(ts.Food) > 0 ? Math.Min(ts.Animal.Health, map.PredatorMaxHealth(ts.Food)) : ts.Animal.Health,
                    AttackCooldown = ts.Animal.AttackCooldown,
                };
                tile.Wear = ts.Wear;
                tile.Farm = ts.Farm;
                tile.FarmRegrow = ts.FarmRegrow;
                tile.FarmFood = ts.FarmFood;
                tile.FarmCol = ts.FarmCol;
                tile.FarmRow = ts.FarmRow;
                tile.FarmSize = ts.FarmSize;
                tile.RoadLevel = ts.RoadLevel;
            }
        }

        // 4. Spieler; Rohstoffe exakt auf den gespeicherten Wert setzen.
        Player[] players = save.Players.Select(p => new Player(p.Id, p.Name, p.Civilization) { Defeated = p.Defeated }).ToArray();
        foreach (var watching in players.Where(p => p.Defeated))
            map.RevealTo(watching.Id);
        for (int i = 0; i < players.Length; i++)
        {
            PlayerSave ps = save.Players[i];
            Player player = players[i];
            player.Resources.Add(Resource.Food, ps.Food - player.Resources[Resource.Food]);
            player.Resources.Add(Resource.Wood, ps.Wood - player.Resources[Resource.Wood]);
            player.Resources.Add(Resource.Gold, ps.Gold - player.Resources[Resource.Gold]);
            player.Resources.Add(Resource.Stone, ps.Stone - player.Resources[Resource.Stone]);
            if (ps.Ages is not null)
                player.Ages.Restore(ps.Ages);
            if (ps.Techs is not null)
                player.Techs.Restore(ps.Techs);
        }
        // Die erreichte Weg-Stufe (C16): das höchste Zeitalter aller Spieler.
        map.CurrentRoadLevel = players.Max(p => TileMap.LevelOfAge(p.Ages.Current));
        map.RestoreDeliveries(save.Deliveries);
        // Die Kurse am Markt (F8); ältere Spielstände behalten die Startkurse.
        if (save.Market is not null)
            map.Market.Restore(save.Market);

        // 5. Gebäude in Listenreihenfolge.
        foreach (BuildingSave bs in save.Buildings)
        {
            Player owner = players.FirstOrDefault(p => p.Id == bs.OwnerId)
                ?? throw new InvalidDataException(Lang.T("Der Spielstand enthält ein Gebäude mit unbekanntem Besitzer."));
            Building building = map.AddBuilding(bs.X, bs.Y, bs.Type, bs.OwnerId, bs.Size);
            building.NetId = bs.NetId;   // 0 in älteren Ständen - RepairNetIds vergibt neu
            TechEffects.ApplyAll(owner.Techs, building.Core);
            building.Health = bs.Health;
            building.Construction = bs.Construction is null ? null : Construction.FromState(bs.Construction);
            building.Repair = bs.Repair is null ? null : Repair.FromState(bs.Repair);
            if (bs.Training is not null)
                building.Training.Restore(bs.Training);
            if (bs.Research is not null)
                building.Research.Restore(bs.Research);
        }

        // 6. Einheiten in Listenreihenfolge; nicht in player.Units.
        foreach (UnitSave us in save.Units)
        {
            Player owner = players.FirstOrDefault(p => p.Id == us.OwnerId)
                ?? throw new InvalidDataException(Lang.T("Der Spielstand enthält eine Einheit mit unbekanntem Besitzer."));
            Unit unit = map.AddUnit(us.Type, 0, 0, us.OwnerId);
            unit.Id = us.Id;
            unit.NetId = us.NetId;   // 0 in älteren Ständen - RepairNetIds vergibt neu
            unit.Position = new Vector2(us.X, us.Y);
            unit.TargetPosition = new Vector2(us.TargetX, us.TargetY);
            unit.Path = us.Path is null ? new List<Vector2>() : us.Path.Select(p => new Vector2(p.X, p.Y)).ToList();
            unit.Pace = us.Pace;
            unit.State = us.State;
            TechEffects.ApplyAll(owner.Techs, unit.Core);
            unit.Health = us.Health;
            unit.AttackTimer = us.AttackTimer;
            // Die Traglast folgt aus dem Typ (Fischerboot 15, sonst 10) - sie steht nicht im Stand
            unit.Job = us.Job is null ? null : GatherJob.FromState(us.Job, CoreUnits.CarryCapacity(unit.Type));
            unit.ResumeJob = us.ResumeJob is null ? null : GatherJob.FromState(us.ResumeJob, CoreUnits.CarryCapacity(unit.Type));
            unit.Deployed = us.Deployed;   // F15: alter Stand ohne Feld = abgebaut
            unit.RestTimer = us.RestTimer; // F16
        }

        // 7. Querverweise, erst wenn alle Gebäude und Einheiten stehen. Die Reliquien (F16) zuerst, hier
        // stehen auch die Passagiere noch in map.Units.
        foreach (RelicSave rs in save.Relics ?? new List<RelicSave>())
        {
            Relic relic = new() { X = Math.Clamp(rs.X, 0, map.Width - 1), Y = Math.Clamp(rs.Y, 0, map.Height - 1) };
            Unit carrier = rs.Carrier is int c && c >= 0 && c < map.Units.Count ? map.Units[c] : null;
            if (carrier is { Type: UnitType.Monk, Relic: null })
            {
                relic.Carrier = carrier;
                carrier.Relic = relic;
            }
            else if (rs.Home is int h && h >= 0 && h < map.Buildings.Count)
                relic.Home = map.Buildings[h];
            map.Relics.Add(relic);
        }
        for (int i = 0; i < save.Units.Count; i++)
        {
            UnitSave us = save.Units[i];
            Unit unit = map.Units[i];
            unit.BuildSite = us.BuildSite is null || us.BuildSite < 0 || us.BuildSite >= map.Buildings.Count
                ? null : map.Buildings[us.BuildSite.Value];
            unit.AttackTarget = us.AttackTarget is null || us.AttackTarget < 0 || us.AttackTarget >= map.Buildings.Count
                ? null : map.Buildings[us.AttackTarget.Value];
            unit.UnitTarget = us.UnitTarget is null || us.UnitTarget < 0 || us.UnitTarget >= map.Units.Count
                ? null : map.Units[us.UnitTarget.Value];
            unit.HealTarget = us.HealTarget is null || us.HealTarget < 0 || us.HealTarget >= map.Units.Count
                ? null : map.Units[us.HealTarget.Value];
            unit.ConvertTarget = us.ConvertTarget is null || us.ConvertTarget < 0 || us.ConvertTarget >= map.Units.Count
                ? null : map.Units[us.ConvertTarget.Value];
            unit.ConvertTime = unit.ConvertTarget is null ? 0f : us.ConvertTime;
            unit.ConvertNeed = unit.ConvertTarget is null ? 0f : us.ConvertNeed;
            unit.AutoTarget = (unit.UnitTarget != null || unit.ConvertTarget != null) && us.AutoTarget;
            unit.RelicGoal = us.RelicGoal is null || us.RelicGoal < 0 || us.RelicGoal >= map.Relics.Count
                ? null : map.Relics[us.RelicGoal.Value];
            unit.ResumeSite = us.ResumeSite is null || us.ResumeSite < 0 || us.ResumeSite >= map.Buildings.Count
                ? null : map.Buildings[us.ResumeSite.Value];
            if (us.UnloadX is int ux && us.UnloadY is int uy)
                unit.UnloadAt = new Point(ux, uy);
        }

        // 7b. Passagiere an Bord (Aboard): aus map.Units heraus in die Passagierliste ihres Schiffs
        var aboard = new List<(Unit Passenger, Unit Ship)>();
        for (int i = 0; i < save.Units.Count; i++)
        {
            if (save.Units[i].Aboard is int s && s >= 0 && s < save.Units.Count && map.Units[s].IsShip)
                aboard.Add((map.Units[i], map.Units[s]));
        }
        foreach (var (passenger, ship) in aboard)
        {
            map.Units.Remove(passenger);
            passenger.Position = ship.Position;
            ship.Passengers.Add(passenger);
        }

        // 8. Tiere, Erkundung und Navigation.
        map.RebuildWildAnimals();
        // NetIds (Netzwerkspiel): gespeicherte übernehmen, fehlende und doppelte neu vergeben
        map.RepairNetIds(save.NextNetId);
        for (int i = 0; i < players.Length; i++)
        {
            PlayerSave ps = save.Players[i];
            if (ps.Explored is not null)
                map.RestoreExplored(players[i].Id, ps.Explored);
            map.UpdateKnownRelics(i, explored: true);
        }
        map.InvalidateNavigation();

        return (map, players);
    }

    /// <summary>Wie <see cref="Capture(TileMap, IReadOnlyList{Player}, MapSize)"/> für ein Spiel zu zweit.</summary>
    public static SaveGame Capture(TileMap map, Player player1, Player player2, MapSize mapSize)
        => Capture(map, new[] { player1, player2 }, mapSize);

    /// <summary>Wie <see cref="RestoreAll"/>, liefert aber nur die ersten beiden Spieler.</summary>
    public static (TileMap Map, Player Player1, Player Player2) Restore(SaveGame save)
    {
        var (map, players) = RestoreAll(save);
        return (map, players[0], players[1]);
    }
}
