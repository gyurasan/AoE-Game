using System.Reflection;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using BuildingType = AoE.Core.Entities.BuildingType;
using CoreVillager = AoE.Core.Entities.Villager;
using Resource = AoE.Core.Entities.Resource;

class Welt
{
    const BindingFlags F = BindingFlags.NonPublic | BindingFlags.Instance;
    static readonly Type T = typeof(RTSGameplayScreen);
    readonly RTSGameplayScreen _screen = new();
    public readonly TileMap Map;
    public readonly Player P1, P2;
    readonly List<Unit> _units;
    double _zeit, _nebel;

    /// <summary>
    /// Die Referenzkarte aller Gruppen (64×64, unskalierte <see cref="MapSettings"/>) —
    /// exakt die Karte, die vor dem Größen-Umbau (2026-10-23) „Standard“ hieß,
    /// damit die Gruppen ihre ursprünglichen Karteninhalte weiter prüfen.
    /// </summary>
    public Welt(float aspect = 1f)
        : this(MapSizes.Dimensions(MapSizes.BaseSide, aspect), MapSettings.Default, MapStyle.Europa) { }

    /// <summary>
    /// Eine Welt in der gewählten Größe (Standard 90², Kontinent 128², World 181²)
    /// mit dem zum Format passenden Seitenverhältnis und (optional) der Landart —
    /// Europa bleibt exakt die alte Karte, Ägypten und Wiking erzeugen ihren Boden.
    /// </summary>
    public Welt(MapSize groesse, float aspect = 1f, MapStyle land = MapStyle.Europa)
        : this(MapSizes.Dimensions(groesse, aspect), MapSettings.ForStyle(land, groesse), land) { }

    private Welt((int Width, int Height) dims, MapSettings settings, MapStyle land)
    {
        P1 = new(0, "P1", "Briten");
        P2 = new(1, "P2", "Azteken");
        Map = new TileMap(dims.Width, dims.Height, 32, settings, land);
        // F1: Wachtürme, Stadtzentren und Burgen schießen - viele Szenarien stehen
        // neben dem Start-Stadtzentrum und würden beschossen. Die Gruppe beschuss
        // schaltet den Beschuss für sich wieder an.
        AgeOfEvolutions.Core.Simulation.GameSimulation.TestBombard = false;
        // Bären und Wölfe der Kartenerzeugung (RT) beißen sonst zufällig in andere Abläufe -
        // etwa die Auto-Antwort in der Kartenmitte. Die Gruppe raubtiere stellt ihre eigenen auf.
        for (int x = 0; x < Map.Width; x++)
            for (int y = 0; y < Map.Height; y++)
                if (Map.GetTile(x, y) is { } t && t.Food.IsPredator())
                {
                    t.Food = FoodSource.None;
                    t.Animal = null;
                    t.ResourceType = null;
                    t.ResourceAmount = 0;
                }
        // (die Listen der Raubtiere räumt UpdatePredators beim ersten Bild selbst auf)
        _units = Map.Units;
        foreach (var u in _units)
            (u.OwnerId == 0 ? P1 : P2).AddUnit(u);
        P1.Resources.Add(Resource.Wood, 1000);   // genug für jeden Ablauf
        Set("tileMap", Map);
        Set("gatherWorld", new TileMapGatherWorld(Map));
        Set("players", new[] { P1, P2 });
        Set("units", _units);
        Map.UpdateFogOfWarForPlayer(0, _units);
        Call("UpdatePopulationLimits");
    }

    /// <summary>
    /// Eine Welt aus einem Spielstand (SV3), so wie LoadContent sie beim Laden aufbaut:
    /// RestoreWorld, dann Spielerlisten, Sammelwelt, Einheitenliste, Sicht und Bevölkerung.
    /// </summary>
    public Welt(SaveGame stand)
    {
        Call("RestoreWorld", stand);
        AgeOfEvolutions.Core.Simulation.GameSimulation.TestBombard = false;    // wie im Hauptbauer (F1)
        Map = (TileMap)Get("tileMap");
        P1 = ((Player[])Get("players"))[0];
        P2 = ((Player[])Get("players"))[1];
        _units = Map.Units;
        // wie LoadContent: auch wer an Bord eines Schiffs ist, zählt zur Bevölkerung
        foreach (var u in _units.Concat(_units.Where(s => s.IsShip).SelectMany(s => s.Passengers)).ToList())
            (u.OwnerId == 0 ? P1 : P2).AddUnit(u);
        Set("gatherWorld", new TileMapGatherWorld(Map));
        Set("units", _units);
        Map.UpdateFogOfWarForPlayer(0, _units);
        Call("UpdatePopulationLimits");
    }

    /// <summary>Wert einer privaten Eigenschaft des Spielbildschirms (ZoomScale, FreeHeight).</summary>
    public object Prop(string name) => Wert(name);

    /// <summary>Wert einer Konstante des Spielbildschirms (HUD_TOP_HEIGHT).</summary>
    public static object Konstante(string name) => (SpielTyp.Beide.GetField(name, BindingFlags.NonPublic | BindingFlags.Static)
        ?? throw new InvalidOperationException($"Konstante RTSGameplayScreen.{name} nicht gefunden - umbenannt?"))
        .GetValue(null);

    // Seit C4b; fehlt sie, laufen die übrigen Gruppen trotzdem - die Gruppe
    // zeitalter verlangt sie ausdrücklich
    static readonly MethodInfo UpdateAges = SpielTyp.Beide.GetMethod("UpdateAges", F);
    // Seit P2: die Forschungen in den Gebäuden
    static readonly MethodInfo UpdateResearch = SpielTyp.Beide.GetMethod("UpdateResearch", F);

    /// <summary>Feldwert des Spielbildschirms oder seiner Simulation (Etappe 1b), ohne Darstellen.</summary>
    public object Wert(string name) => SpielTyp.Lies(_screen, name);

    public void Set(string name, object wert) => SpielTyp.Schreib(_screen, name, wert);

    /// <summary>Feldwert des Spielbildschirms - nachdem die gemeldeten Ereignisse dargestellt sind
    /// (Etappe 1: Meldungen, Klänge, Auswahl kommen als SimEvent).</summary>
    public object Get(string name)
    {
        Darstellen();
        return Wert(name);
    }

    /// <summary>
    /// Stellt dar, was die Spielregeln gemeldet haben (PresentSimEvents) - wie das Spiel
    /// nach der Eingabe und nach jedem Schritt. Danach stimmen hudMessage, SoundLog,
    /// Auswahl, Pfeile und Setzmodus.
    /// </summary>
    public void Darstellen() => Roh("PresentSimEvents");

    public RTSGameplayScreen Screen => _screen;

    /// <summary>Die Befehlstasten, wie LayoutButtons sie zuletzt angelegt hat.</summary>
    public List<(string Label, Rectangle Rect)> Tasten()
        => ((System.Collections.IEnumerable)Get("_buttons")).Cast<object>()
            .Select(b => ((string)b.GetType().GetField("Label").GetValue(b),
                          (Rectangle)b.GetType().GetField("Rect").GetValue(b)))
            .ToList();

    /// <summary>Die Befehlstasten mit ihrem vollständigen Namen für die Filterprüfung.</summary>
    public List<(string Label, string Name, string Hotkey, Rectangle Rect)> TastenDetails()
        => ((System.Collections.IEnumerable)Get("_buttons")).Cast<object>()
            .Select(b => (Label: (string)b.GetType().GetField("Label").GetValue(b),
                          Name: (string)b.GetType().GetField("Name").GetValue(b),
                          Hotkey: (string)b.GetType().GetField("Hotkey")?.GetValue(b),
                          Rect: (Rectangle)b.GetType().GetField("Rect").GetValue(b)))
            .ToList();

    /// <summary>
    /// Linksklick auf einen Bildschirmpunkt, so wie das Spiel ihn sieht: ein Bild
    /// mit gedrückter, eines mit losgelassener Taste durch HandleRtsInput.
    /// </summary>
    public void Klick(Point p)
    {
        var gt = new GameTime(TimeSpan.FromSeconds(_zeit), TimeSpan.FromSeconds(1.0 / 60));
        foreach (var taste in new[] { ButtonState.Pressed, ButtonState.Released })
            Call("HandleRtsInput", gt, new KeyboardState(),
                 new MouseState(p.X, p.Y, 0, taste, ButtonState.Released, ButtonState.Released,
                                ButtonState.Released, ButtonState.Released));
    }

    /// <summary>
    /// Ruft eine Methode des Spielbildschirms und stellt danach dar, was sie gemeldet hat
    /// (siehe <see cref="Darstellen"/>) - so sieht der Ablauf denselben Zustand wie bisher.
    /// </summary>
    public object Call(string name, params object[] args)
    {
        var ergebnis = Roh(name, args);
        Darstellen();
        return ergebnis;
    }

    /// <summary>Ruft eine Methode des Spielbildschirms, ohne die gemeldeten Ereignisse darzustellen.</summary>
    object Roh(string name, params object[] args)
    {
        // Methode nach Name UND Argumentanzahl auflösen: RTSGameplayScreen
        // hat seit der KI-Schnittstelle teils mehrere Overloads desselben Namens
        // (z. B. CanPlace/PlaceBuilding mit und ohne ownerId). GetMethod(name)
        // wirft bei mehreren Namens-Treffern AmbiguousMatchException.
        // Seit Etappe 1b mit Rückfall auf die Simulation (SpielTyp.Rufe)
        return SpielTyp.Rufe(_screen, name, args);
    }

    public IEnumerable<Unit> Dorfbewohner() => _units.Where(u => u.OwnerId == 0 && u.Core is CoreVillager);

    /// <summary>Die KI-Brücke des Spiels für <paramref name="owner"/> - wie AiAgent sie anlegt (F8).</summary>
    public AgeOfEvolutions.Core.AI.AiBridge KiBruecke(int owner) => new(SpielTyp.SimVon(_screen)) { Owner = owner };

    /// <summary>Die HTTP-Schnittstelle (AiApiServer) vor dieser Welt.</summary>
    public AgeOfEvolutions.Core.AI.AiApiServer Api(int port) => new(_screen, port);

    /// <summary>Der Spielbildschirm selbst - für öffentliche Methoden wie Update.</summary>
    public RTSGameplayScreen Bildschirm => _screen;

    public List<Unit> Auswahl() => (List<Unit>)Wert("selectedUnits");

    public void Waehle(List<Unit> auswahl)
    {
        // Eine gewählte Gruppe zuerst aufheben, sonst bliebe die alte ganze Auswahl liegen
        Call("ClearSelection");
        var sel = Auswahl();
        sel.Clear();
        foreach (var u in auswahl)
        {
            u.IsSelected = true;
            sel.Add(u);
        }
        // Wie im Spiel: Einheiten und Gebäude sind nie zugleich ausgewählt (B1)
        if (auswahl.Count > 0)
            Set("selectedBuilding", null);
    }

    /// <summary>Kurzer Linksklick auf einen Weltpunkt — Kamera und Zoom werden
    /// mit umgerechnet (ScreenToWorld ist die Umkehrung).</summary>
    public void Linksklick(Vector2 welt)
    {
        // ScreenToWorld(p) = p / zoom - kamera: Bildschirm- und Weltkoordinaten
        // unterscheiden sich um Kamera und Zoom. ClampCamera kann die Kamera
        // verschieben (z. B. wenn screenBounds breiter ist als die Karte —
        // Formationstasten, 2026-11-15), deshalb Weltpunkt nach Bildschirm
        // umrechnen: (welt + kamera) * zoom.
        var kamera = (Vector2)Wert("cameraPosition");
        float zoom = (float)Wert("cameraZoom");
        Call("LeftClick", new Vector2((welt.X + kamera.X) * zoom, (welt.Y + kamera.Y) * zoom));
    }

    /// <summary>
    /// Ein Bauplatz, auf den das Gebäude passt, möglichst <paramref name="abstand"/>
    /// Kacheln vom Dorfbewohner. Optional mit Wald im Umkreis, oder höchstens
    /// <paramref name="hoechstens"/> Kacheln von einem anderen Bauplatz.
    /// </summary>
    public Vector2 Bauplatz(BuildingType typ, Unit von, float abstand, int waldImUmkreis = 0,
                            Vector2? nahAn = null, float hoechstens = 0)
    {
        var start = Map.WorldToGrid(von.Position);
        var kandidaten = new List<Vector2>();
        // ganze Karte abtasten - die Startplätze sind zufällig (SZ1), der
        // erkundete Streifen um sie herum kann bis an den rechten Rand reichen
        for (int x = 0; x < Map.Width; x++)
        for (int y = 0; y < Map.Height; y++)
        {
            var c = new Vector2(x, y);
            if (!(bool)Call("CanPlace", typ, c))
                continue;
            if (nahAn != null && (Vector2.Distance(c, nahAn.Value) > hoechstens || Vector2.Distance(c, nahAn.Value) < 3))
                continue;
            if (waldImUmkreis > 0 && !Umkreis(x, y, waldImUmkreis).Any(t => t?.ResourceType == Resource.Wood && t.ResourceAmount > 0))
                continue;
            kandidaten.Add(c);
        }
        if (kandidaten.Count == 0)
            throw new InvalidOperationException($"kein Bauplatz für {typ} gefunden");
        return kandidaten.OrderBy(c => Math.Abs(Vector2.Distance(c, start) - abstand)).First();
    }

    /// <summary>Eine begehbare, freie Kachel etwa <paramref name="abstand"/> Kacheln vom Dorfbewohner.</summary>
    public Vector2 FreieKachel(Unit von, float abstand)
    {
        var start = Map.WorldToGrid(von.Position);
        return Enumerable.Range(0, Map.Width).SelectMany(x => Enumerable.Range(0, Map.Height).Select(y => new Vector2(x, y)))
            .Where(c => Map.IsWalkable((int)c.X, (int)c.Y) && Map.GetTile((int)c.X, (int)c.Y).ResourceType == null
                        && !_units.Any(u => Map.WorldToGrid(u.Position) == c))
            .OrderBy(c => Math.Abs(Vector2.Distance(c, start) - abstand))
            .First();
    }

    IEnumerable<Tile> Umkreis(int x, int y, int r)
    {
        for (int dx = -r; dx <= r; dx++)
            for (int dy = -r; dy <= r; dy++)
                yield return Map.GetTile(x + dx, y + dy);
    }

    /// <summary>
    /// Lässt die Spielschleife laufen, bis die Bedingung gilt, höchstens
    /// <paramref name="sekunden"/> lang. Rückgabe: vergangene Zeit.
    /// </summary>
    /// <summary>Ob LaufeBis wie das Spiel auch die Sicht von Spieler 1 rechnet (Standard). Aus nur für Abläufe,
    /// in denen der Gegner nichts von selbst tun soll.</summary>
    public bool SichtSpieler1 { get; set; } = true;

    /// <summary>Die Schrittweite von <see cref="LaufeBis"/>: ein Bild, mit dem Schalter dt=0.05 der Takt des Servers.</summary>
    public static float Dt { get; set; } = 1f / 60f;

    public float LaufeBis(Func<bool> bedingung, float sekunden)
    {
        float dt = Dt;
        int bilder = 0;
        while (bilder * dt < sekunden)
        {
            _zeit += dt;
            bilder++;
            Roh("UpdateUnits", dt);
            Roh("UpdatePopulationLimits");
            Roh("UpdateTraining", dt);
            if (UpdateResearch != null) Roh("UpdateResearch", dt);
            if (UpdateAges != null) Roh("UpdateAges", dt);
            Roh("UpdateConstruction", dt);
            Roh("UpdateRepair", dt);
            Roh("UpdateDeviceRepair", dt);   // F15: Reparatur der Belagerungsgeräte
            Roh("UpdateSheepClaims");
            Map.RegrowCrop(dt);
            Map.UpdateSheep(dt);
            Map.UpdateDeer(dt, _units);   // F11: Rehe fliehen vor Einheiten
            Map.UpdateRabbits(dt);
            Map.UpdateSpoilage(dt);       // F11: erlegtes Wild verdirbt
            Map.RegrowRoads(dt);          // Wege ins Leere wachsen zu
            Map.Market.Update(dt);   // Kurse am Markt kehren zurück (F8)
            _nebel -= dt;
            if (_nebel <= 0)
            {
                _nebel = 0.25;
                Map.UpdateFogOfWarForPlayer(0, _units);
                // Wie das Spiel (RTSGameplayScreen.Ablauf) auch die Sicht von Spieler 1: befohlene Angreifer
                // verfolgen nur, was ihr Besitzer sieht (Bugliste 2026-12-19, 10)
                if (SichtSpieler1)
                    Map.UpdateFogOfWarForPlayer(1, _units);
            }
            // Wie Update im Spiel: Effekte altern, dann das Gemeldete darstellen (Etappe 1)
            Roh("PresentStep", dt);
            if (bedingung())
                break;
        }
        return bilder * dt;
    }
}
