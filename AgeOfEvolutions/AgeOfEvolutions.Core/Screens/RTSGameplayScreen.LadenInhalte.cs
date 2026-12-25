using System;
using System.Linq;
using AgeOfEvolutions.Core.Audio;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Audio;
using Microsoft.Xna.Framework.Graphics;
using Age = AoE.Core.Economy.Age;
using SeasonClock = AoE.Core.World.SeasonClock;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// The world is built here rather than in the constructor, because the
    /// GraphicsDevice is only reachable once the ScreenManager has adopted us.
    /// </summary>
    public override void LoadContent()
    {
        base.LoadContent();

        // Einstellungen aus dem Hauptmenü übernehmen (KI, Startkapital, Tempos,
        // Abstände, Kamera, Ton). Ohne ScreenManager (headless-Tools) bleiben
        // die Defaults, also exakt das bisherige Verhalten.
        ApplyStoredGameSettings();

        graphicsDevice = ScreenManager.GraphicsDevice;
        screenBounds = new Rectangle(0, 0, graphicsDevice.PresentationParameters.BackBufferWidth,
                                          graphicsDevice.PresentationParameters.BackBufferHeight);

        // Initialize game — die Karte nimmt das Seitenverhältnis des
        // BILDSCHIRMS an (Fensterbreite / Fensterhöhe), bei jeder Kartengröße
        // die gleiche Fläche wie früher. Die Menüleisten fliegen NICHT in die
        // Rechnung ein (User-Entscheidung 2026-10-11); die Kamera hält die
        // Karte trotzdem zwischen ihnen (ClampCamera).
        float aspect = (float)screenBounds.Width / Math.Max(1, screenBounds.Height);
        var mapDims = MapSizes.Dimensions(_mapSize, aspect);
        if (_loadedSave != null)
        {
            // Spiel laden: die gespeicherte Welt statt einer neuen Karte
            RestoreWorld(_loadedSave);
        }
        else
        {
            tileMap = new TileMap(mapDims.Width, mapDims.Height, 32, MapSettings.ForStyle(_mapStyle, _mapSize), _mapStyle, _playerCount);
            tileMap.PlaceRelics();   // F16: nur auf einer neuen Karte, sonst kommen sie aus dem Spielstand
            players = Enumerable.Range(0, _playerCount)
                .Select(i => new Data.Player(i, $"Player {i + 1}", Civilizations[i % Civilizations.Length], _capital))
                .ToArray();
            // Jahreszeiten (JZ2): ein neues Spiel nach der Einstellung, Beginn im Frühling
            tileMap.StartSeasons(SeasonClock.FromMinutes(_seasonYearMinutes), 0);
        }
        gatherWorld = new TileMapGatherWorld(tileMap);

        // Add units from tilemap
        units = tileMap.Units;

        // Assign units to players
        foreach (var unit in units.Concat(units.Where(u => u.IsShip).SelectMany(u => u.Passengers)).ToList())
        {
            PlayerById(unit.OwnerId).AddUnit(unit);
        }

        // Bevölkerungsgrenze gleich aus den Startgebäuden rechnen
        UpdatePopulationLimits();

        // Eingebaute KI als Gegner aktivieren — Solo-Spiel bekommt automatisch
        // seine spielenden Gegner (Owner ab 1). Die KI tickt im Update-Loop
        // (0,5 s) und benutzt dieselben owner-generic Screen-Methoden wie der
        // Mensch. Externe Steuerungen (REST, Netzwerk) steuern über
        // EnqueueOrder die denselben Pfad nehmen.
        if (AiEnabled)
        {
            if (BothSidesAi)
            {
                // Beide Seiten KI — für das Testen von Aggressivität und
                /// Erkundung: je eine <c>EconomyAi</c> pro Owner.
                for (int owner = 0; owner < players.Length; owner++)
                    if (!players[owner].Defeated) ActivateAi(new AoE.Core.Ai.EconomyAi(_aiProfile), owner);
                System.Diagnostics.Debug.WriteLine($"[AI] Alle {players.Length} Seiten KI aktiv.");
            }
            else
            {
                for (int owner = 1; owner < players.Length; owner++)
                    if (!players[owner].Defeated) ActivateAi(new AoE.Core.Ai.EconomyAi(_aiProfile), owner);
                System.Diagnostics.Debug.WriteLine($"[AI] Eingebaute Wirtschaft-KI für {players.Length - 1} Gegner aktiv.");
            }
        }

        // Create placeholder textures
        tileTexture = CreateTexture(graphicsDevice, 32, 32, Color.Green);
        BuildAoETextures();

        // Alarm beim Angriff: fehlt die Sound-Datei, läuft die Warnung stumm
        // (rotes Blinken bleibt) — ein fehlendes Asset darf das Spiel nicht
        // beim Start umbringen.
        try
        {
            _alarmSound = ScreenManager.Game.Content.Load<SoundEffect>("Sounds/Alarm");
            _underAttackSoundReady = true;
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
            _alarmSound = null;
            _underAttackSoundReady = false;
        }

        // Geräusche der Spielwelt aus tools/klang; was fehlt, bleibt stumm
        _sounds = new SoundBoard();
        int loadedSounds = _sounds.Load(ScreenManager.Game.Content);
        Console.WriteLine($"[Klang] {loadedSounds} von {SoundBoard.Names.Length * SoundBoard.VARIANTS} Geräuschvarianten geladen");

        // Gesamtlautstärke der Weltgeräusche (Menü-Option „Sound"); die
        // Angriffswarnung spielt über _alarmSound und bleibt voll.
        _sounds.MasterVolume = _soundVolume;

        // Musik im Spiel: das Standardstück der Karte und des Start-Zeitalters (GameMusic,
        // docs/Musikliste.md); es wechselt mit dem Aufstieg und bei Angriffen, blendet von 0 ein
        _music.Start(ScreenManager.Game.Content, 0f, _mapStyle, player1.Ages.Current);

        // Symbole der Befehlstasten nach dem Namen der Einheit: dieselbe Taste
        // Q heißt je Gebäude etwas anderes (Dorfbewohner, Miliz, Bogenschütze,
        // Späher); fehlt eines, bleibt die Taste ohne Symbol
        foreach (var (name, asset) in NameIcons)
        {
            if (LoadOptional(asset) is { } nameIcon)
                _nameIcons[name] = nameIcon;
        }

        // Symbole der Befehlstasten; fehlt eines, zeigt die Taste wie bisher
        // ihren Namen
        foreach (var (label, asset) in ButtonIcons)
        {
            try
            {
                _buttonIcons[label] = ScreenManager.Game.Content.Load<Texture2D>(asset);
            }
            catch (Microsoft.Xna.Framework.Content.ContentLoadException)
            {
            }
        }

        // Dorfbewohner-Sprites je Zeitalter und Spielerfarbe. Die
        // Dunkle Zeit trägt die Grundkleidung unter Einheiten/, spätere Zeitalter ihre
        // eigene, sonst die des Zeitalters davor; fehlt das Sprite ganz, zeichnet
        // DrawUnits die Figur wie bisher selbst
        foreach (var (owner, colour) in new[] { (0, "_blau"), (1, "_rot") })
        {
            var stand = LoadOptional("Einheiten/dorfbewohner" + colour);
            var walk = VillagerWalkCycle(stand, "Einheiten/", colour);
            // Arbeitsbewegungen (AR1) wie die Gehphasen aus dem Ordner des Standbilds
            var work = VillagerWorkCycles(stand, "Einheiten/", colour);
            for (int age = 0; age < AgeFolders.Length; age++)
            {
                string folder = "Einheiten/" + AgeFolders[age] + "/";
                if (LoadOptional(folder + "dorfbewohner" + colour) is { } dressed)
                {
                    stand = dressed;
                    walk = VillagerWalkCycle(dressed, folder, colour);
                    work = VillagerWorkCycles(dressed, folder, colour);
                }
                if (stand != null)
                    _villagerSprites[((Age)age, owner)] = stand;
                if (walk != null)
                    _villagerWalk[((Age)age, owner)] = walk;
                foreach (var (kind, frames) in work)
                    _villagerWork[((Age)age, owner, kind)] = frames;
            }
        }

        foreach (var (tool, style) in ToolStyles)
        {
            if (LoadOptional(style.Asset) is { } tex)
            {
                _toolSprites[tool] = tex;
                _toolGrips[tool] = ToolGrip(tex);
            }
        }

        // Pfeilbilder (A4): der einfache und der nach „Befiederte Pfeile“
        _arrowPlain = LoadOptional("Effekte/pfeil");
        _arrowFletched = LoadOptional("Effekte/pfeil_befiedert");

        _grassTex = LoadOptional("Boden/gras");
        _sandTex = LoadOptional("Boden/sand");
        _sandDuneTex = LoadOptional("Boden/sand_duene");
        _sandGravelTex = LoadOptional("Boden/sand_kies");
        _road1Tex = LoadOptional("Boden/weg_feudal");
        _road2Tex = LoadOptional("Boden/weg_ritter");
        _road3Tex = LoadOptional("Boden/weg_imperial");
        _dryGrassTex = LoadOptional("Boden/gras_trocken");
        _lushGrassTex = LoadOptional("Boden/gras_dunkel");
        _flowerGrassTex = LoadOptional("Boden/gras_blumen");
        _tallGrassTex = LoadOptional("Boden/gras_hoch");
        _bareEarthTex = LoadOptional("Boden/erde_trocken");
        // Jede Landart hat ihr eigenes Feld (Nutzer 2026-12-23): Flechtzaun mit Mohn und Kornblumen in Europa,
        // Lehmmauer und Wassergräben in Ägypten, Trockenmauer auf der Wikinger-Karte (tools/bilder, Gruppe felder_karten)
        string field = _mapStyle switch { MapStyle.Egypten => "_aegypten", MapStyle.Wiking => "_wiking", _ => "" };
        _soilTex = LoadOptional("Felder/acker" + field);
        _soilSnowTex = _mapStyle == MapStyle.Egypten ? null : LoadOptional("Felder/acker_schnee" + field);
        _snowTex = LoadOptional("Boden/schnee");
        _iceTex = LoadOptional("Boden/eis");
        _leafTex = LoadOptional("Boden/laub");
        _slushTex = LoadOptional("Boden/schneematsch");
        _wheatTex = LoadOptional("Felder/weizen" + field);
        _waterGroundTex = LoadOptional("Boden/wasser");
        try
        {
            _groundEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Boden");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        try
        {
            _wheatEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Weizen");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        try
        {
            _roadEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Wege");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        try
        {
            _seasonEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Jahreszeit");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        try
        {
            _teamEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Spielerfarbe");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        try
        {
            _fogEffect = ScreenManager.Game.Content.Load<Effect>("Effects/Nebel");
        }
        catch (Microsoft.Xna.Framework.Content.ContentLoadException)
        {
        }
        if (_groundEffect != null && _grassTex != null && _sandTex != null)
        {
            _groundNoise = BuildNoiseTexture(graphicsDevice);
            _groundControl = BuildGroundControl(graphicsDevice);
            _groundLive = new Texture2D(graphicsDevice, tileMap.Width, tileMap.Height);
            _roadMap = new Texture2D(graphicsDevice, tileMap.Width, tileMap.Height);
            // Seen, die im Winter ganz zufrieren (JZ6) - das Wasser ändert sich im Spiel nicht
            _lakeTiles = tileMap.FreezingLakeTiles();
            _lakeMap = new Texture2D(graphicsDevice, tileMap.Width, tileMap.Height);
            _lakeMap.SetData(_lakeTiles.Select(l => l ? Color.White : Color.Black).ToArray());
            // Zu Spielbeginn und nach dem Laden ist der ganze Boden bekannt, auch im Nebel -
            // das Lebendbild legt UpdateGroundMemory an
            RefreshGroundLive(true);
        }
        // Je Eintrag ein Tupel (Bild, Höhe, Nadelbaum); fehlt ein Bild, fällt nur diese Baumart weg.
        // Ägypten: die Palmen statt der europäischen Baumarten (PalmAssets), mit Fällstufen wie
        // jeder andere Baum; fehlen alle Palmenbilder, bleibt der europäische Bestand als Ersatz.
        (Texture2D Tex, string Asset, float Height, bool Conifer)[] LoadTrees((string Asset, float Height, bool Conifer)[] assets)
            => assets.Select(a => (Tex: LoadOptional(a.Asset), a.Asset, a.Height, a.Conifer))
                     .Where(t => t.Tex != null)
                     .ToArray();
        var trees = _mapStyle == MapStyle.Egypten ? LoadTrees(PalmAssets) : Array.Empty<(Texture2D Tex, string Asset, float Height, bool Conifer)>();
        if (trees.Length == 0)
            trees = LoadTrees(TreeAssets);
        _treeSprites = trees.Select(t => (t.Tex, t.Height, t.Conifer)).ToArray();
        _treeFellSprites = trees.Select(t => FellStageSuffixes.Select(s => LoadOptional(t.Asset + s)).ToArray()).ToArray();
        // Jahreszeiten (JZ7): kahle Laubbäume und Beerenbüsche für den Winter, Symbole (JZ9)
        LoadSeasonSprites(trees);
        LoadSeasonIcons();
        // Leistenbilder je Zeitalter laden; fehlt eines, bleibt die Leiste in diesem Zeitalter braun
        for (var i = 0; i < PanelAssets.Length; i++)
            _panelTex[i] = LoadOptional(PanelAssets[i]);
        LoadTopBarTrim();
        for (int i = 0; i < ResourceIcons.Length; i++)
            _resourceIconTex[i] = LoadOptional(ResourceIcons[i].Asset);

        _tuftSprites = TuftAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        BuildTuftAtlas();
        _berrySprites = BerryAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _stoneSprites = LoadPileSprites(StoneAssets);
        _goldSprites = LoadPileSprites(GoldAssets);
        _sheepSprites = SheepAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _deerSprites = DeerAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _rabbitSprites = RabbitAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _boarSprites = BoarAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _cattleSprites = CattleAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _sheepMeat = LoadOptional("Tiere/fleisch_schaf");
        _deerMeat = LoadOptional("Tiere/fleisch_reh");
        _rabbitMeat = LoadOptional("Tiere/fleisch_kaninchen");
        _boarMeat = LoadOptional("Tiere/fleisch_wildschwein");
        _cattleMeat = LoadOptional("Tiere/fleisch_rind");
        // F11: Aasstufen (nur die verderbenden Arten) und die Sprünge des fliehenden Rehs
        foreach (var (food, asset) in new (FoodSource Food, string Asset)[]
        {
            (FoodSource.Deer, "Tiere/fleisch_reh"),
            (FoodSource.Boar, "Tiere/fleisch_wildschwein"),
            (FoodSource.Bear, "Tiere/fleisch_baer"),
            (FoodSource.Crocodile, "Tiere/fleisch_krokodil"),
            (FoodSource.Cattle, "Tiere/fleisch_rind"),
        })
        {
            var stages = new[] { LoadOptional(asset + "_75"), LoadOptional(asset + "_50"), LoadOptional(asset + "_25") };
            if (stages.All(t => t != null))
                _meatStages[food] = stages;
        }
        _deerFlee1 = LoadOptional("Tiere/reh_flucht1");
        _deerFlee2 = LoadOptional("Tiere/reh_flucht2");
        // Laufbilder nur, wenn beide da sind - sonst gleitet das Tier wie bisher
        foreach (var asset in SheepAssets.Concat(DeerAssets).Concat(RabbitAssets).Concat(BoarAssets))
        {
            if (LoadOptional(asset) is { } stand && LoadOptional(asset + "_lauf1") is { } lauf1
                && LoadOptional(asset + "_lauf2") is { } lauf2)
                _animalWalk[stand] = new[] { lauf1, stand, lauf2, stand };
        }
        // Bären und Wölfe: Stand-, Lauf- und Angriffsbilder, das Fleisch des Bären (RT)
        LoadPredatorSprites();

        // Gebäude-Sprites je Zeitalter und Spielerfarbe. Fehlt das Bild eines
        // Zeitalters, gilt das des Zeitalters davor, zuletzt das zeitlose unter
        // Gebaeude/; fehlt auch das, zeichnet DrawBuilding das Gebäude wie bisher
        // selbst
        foreach (var (owner, colour) in new[] { (0, "_blau"), (1, "_rot") })
        {
            foreach (var (type, asset) in BuildingSprites)
            {
                var sprite = LoadBuildingSprite(asset, colour);
                Texture2D egypt = null;
                for (int age = 0; age < AgeFolders.Length; age++)
                {
                    sprite = LoadBuildingSprite(AgeAsset(asset, age), colour, quiet: true) ?? sprite;
                    // Ägypten (AG): der ägyptische Satz geht vor - fehlt dort ein Bild, gilt das ägyptische
                    // des Zeitalters davor, zuletzt das europäische
                    if (_mapStyle == MapStyle.Egypten)
                        egypt = LoadBuildingSprite(EgyptAsset(asset, age), colour, quiet: true) ?? egypt;
                    if ((egypt ?? sprite) != null)
                        _buildingSprites[(type, (Age)age, owner)] = egypt ?? sprite;
                }
            }
            var bare = LoadBuildingSprite("Gebaeude/muehle_ohne", colour);
            Texture2D egyptBare = null;
            for (int age = 0; age < AgeFolders.Length; age++)
            {
                bare = LoadBuildingSprite(AgeAsset("Gebaeude/muehle_ohne", age), colour, quiet: true) ?? bare;
                // Ägypten (AG): kein europäisches Flügelkreuz vor dem ägyptischen Kornspeicher - nur ein
                // ägyptisches Bild ohne Flügel bekommt eins
                if (_mapStyle == MapStyle.Egypten)
                {
                    egyptBare = LoadBuildingSprite(EgyptAsset("Gebaeude/muehle_ohne", age), colour, quiet: true) ?? egyptBare;
                    if (egyptBare != null)
                        _millBare[((Age)age, owner)] = egyptBare;
                }
                else if (bare != null)
                    _millBare[((Age)age, owner)] = bare;
            }
        }
        _millSails = LoadOptional("Gebaeude/muehle_fluegel");
        // Mauern: 16 Bilder je Art und Zeitalter, nach den Nachbarn
        LoadWallSprites();

        // Soldaten (P1): Standbild je Einheit und Spielerfarbe (wie bei den
        // Gebäuden _blau für Spieler 0, _rot für Spieler 1); Laufbilder nur,
        // wenn beide da sind - sonst gleitet die Figur wie ein Dorfbewohner
        foreach (var (owner, colour) in new[] { (0, "_blau"), (1, "_rot") })
        {
            foreach (var (unit, stage, asset) in SoldierFigures())
            {
                if (LoadOptional(asset + colour) is { } stand)
                {
                    _unitSprites[(unit, stage, owner)] = stand;
                    // Gehphasen der Soldaten (C4m): acht Laufbilder, wenn alle da sind -
                    // sonst gleitet die Figur wie ein Dorfbewohner
                    if (LoadWalk(asset, colour) is { } walk)
                        _unitWalk[(unit, stage, owner)] = walk;
                    // Schlagphasen der Soldaten (C4n): acht Bilder, wenn alle da sind -
                    // sonst schlägt die Figur wie bisher mit dem ganzen Körper aus
                    if (LoadAttack(asset, colour) is { } attack)
                        _unitAttack[(unit, stage, owner)] = attack;
                }
            }
        }
        // Mönch mit Reliquie, Reliquie am Boden (RTSGameplayScreen.KlosterBilder)
        LoadMonasterySprites();
        // Transport- und Kriegsschiff (RTSGameplayScreen.Schiffe)
        LoadShipSprites();
        // Rammbock, Katapult, Tribok und ihre Steine (RTSGameplayScreen.Belagerung)
        LoadSiegeSprites();
        // Die dritten bis achten Spieler nehmen die blauen Bilder und färben sie beim Zeichnen um
        ShareBlueSprites();
        // Ägyptische Kleidung der Menschen auf der Ägypten-Karte, nach allen ihren Bildern
        LoadEgyptClothes();
        // Winterkleidung der Dorfbewohner und Soldaten (JZ7), nach allen ihren Bildern
        LoadWinterClothes();

        // Start the camera on player 1's town center instead of the map corner.
        // Startzoom wie die Zoomgrenzen an der Fensterhöhe ausgerichtet; die
        // Kartenmitte (Mittenpunkt des freien Bereichs zwischen den Leisten)
        // liegt in Weltkoordinaten bei bildschirm / (2 * zoom).
        cameraZoom = ZoomScale;
        _appliedZoomScale = cameraZoom;
        var startCell = tileMap.StartPosition(0);
        var start = tileMap.GridToWorld(new Vector2(startCell.x, startCell.y));
        cameraPosition = new Vector2(screenBounds.Width / (2f * cameraZoom),
                                     HUD_TOP_HEIGHT / cameraZoom + FreeHeight / (2f * cameraZoom)) - start;
        ClampCamera();

        // Spiel laden: die gespeicherte Kamera statt des Startblicks
        if (_loadedSave != null)
            RestoreCamera(_loadedSave);

        // Testmodus (--test): so weit heraus, dass die Karte das Fenster gerade
        // füllt (FillZoom), auch bei großen Karten. Nebel bleibt per TileMap.TestNoFog aus.
        if (Data.TileMap.TestNoFog)
        {
            _testFit = FillZoom;
            cameraZoom = Math.Max(0.05f, _testFit);
            _appliedZoomScale = ZoomScale;   // SyncZoomToWindow nicht erneut skalieren
            cameraPosition = Vector2.Zero;
            ClampCamera();
        }

        // Sicht gleich zu Beginn rechnen, sonst wäre der erste Frame schwarz
        tileMap.UpdateFogOfWarForPlayer(0, units);
    }
}
