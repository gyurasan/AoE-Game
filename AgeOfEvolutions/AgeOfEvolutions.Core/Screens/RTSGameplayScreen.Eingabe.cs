using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Inputs;
using AgeOfEvolutions.Core.Simulation;
using AgeOfEvolutions.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Resource = AoE.Core.Entities.Resource;
using Tech = AoE.Core.Economy.Tech;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Ein Schritt je Rastung des Mausrads. Multiplikativ, damit sich das
    // Zoomen über den ganzen Bereich gleich schnell anfühlt — additiv wäre
    // es nah an MIN_ZOOM viel grober als nah an MAX_ZOOM.
    private const float ZOOM_STEP = 1.12f;

    // ScrollWheelValue zählt seit Programmstart hoch. Ohne diesen Startwert
    // ergäbe der erste Frame eine riesige Differenz und würde sofort auf
    // Maximalzoom springen.
    private int previousScrollWheel;

    private bool scrollInitialised;

    private Rectangle selectionRectangle = Rectangle.Empty;

    private Vector2 dragCameraStart;

    private bool isDragging;

    private bool hudPressed;   // links über der Leiste gedrückt: Taste oder Minimap beim Loslassen

    private bool hudRightPressed;   // rechts über der Leiste gedrückt: Abbrechen beim Loslassen

    private const float DRAG_THRESHOLD = 6f;

    // Maus im vorigen Frame. Ein Rechtsklick ist ein Befehl pro Klick, nicht
    // einer pro Frame, in dem die Taste unten ist.
    private MouseState previousMouse;

    private KeyboardState previousKeyboard;

    // Forschungen (P2): je Forschung ihre Taste im ausgewählten Gebäude. Gebäude, Kosten,
    // Dauer, Zeitalter, Name und Wirkung kommen aus AoE.Core (TechRules). Im Stadtzentrum
    // forscht W, denn Q bildet dort Dorfbewohner aus
    private static readonly (Tech Tech, Keys Key)[] Researches =
    {
        (Tech.Loom, Keys.W),
        (Tech.HorseCollar, Keys.Q),
        (Tech.DoubleBitAxe, Keys.Q),
        (Tech.GoldMining, Keys.Q),
        (Tech.Forging, Keys.Q),
        (Tech.Fletching, Keys.W),
        (Tech.ScaleMailArmor, Keys.E),
        (Tech.Masonry, Keys.Q),
        // F17: Q zeigt nach der Maurerkunst die Baukunst; Burg: E = Wehrpflicht
        (Tech.Architecture, Keys.Q),
        (Tech.TreadmillCrane, Keys.W),
        (Tech.Chemistry, Keys.E),
        (Tech.SiegeEngineers, Keys.R),
        (Tech.Conscription, Keys.E),
        // Miliz-Linie (F14) in der Kaserne: alle auf E, denn es gibt immer nur die nächste Stufe
        // (TechProgress.CanStart verlangt den Vorgänger); Q und W bilden dort aus
        (Tech.ManAtArms, Keys.E),
        (Tech.Swordsman, Keys.E),
        (Tech.LongSwordsman, Keys.E),
        // Speer-Linie (F14), ebenfalls in der Kaserne, auf einer eigenen Taste
        (Tech.Pikeman, Keys.R),
        (Tech.Halberdier, Keys.R),
        // Schützen-Linien (F14) im Schießstand: zwei eigene Linien, beide ab der Ritterzeit - darum
        // zwei Tasten; Q und W bilden dort aus
        (Tech.Crossbowman, Keys.E),
        (Tech.HeavyCrossbowman, Keys.E),
        (Tech.EliteSkirmisher, Keys.R),
        // Reiter-Linien (F14) im Stall: Späher auf E, Ritter auf R; Q und W bilden dort aus
        (Tech.LightCavalry, Keys.E),
        (Tech.Cavalier, Keys.R),
        (Tech.Paladin, Keys.R),
        // Kloster (F16): Q bildet dort Mönche aus
        (Tech.Faith, Keys.W),
        (Tech.HerbalMedicine, Keys.E),
        (Tech.Sanctity, Keys.R),
    };

    // Markttasten je Gut, in der Reihenfolge von MarketPrices.Goods: die obere Reihe kauft
    // (Q, W, E), die Reihe darunter verkauft (Y, X, C). A bleibt dem Zeitalter
    private static readonly (Resource Good, Keys Buy, Keys Sell)[] MarketKeys =
    {
        (Resource.Food, Keys.Q, Keys.Y),
        (Resource.Wood, Keys.W, Keys.X),
        (Resource.Stone, Keys.E, Keys.C),
    };

    private Vector2 mouseGridCell;

    /// <summary>
    /// Screen-Eingaben: ESC öffnet das Pausenmenü.
    /// </summary>
    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        if (inputState.IsPauseGame(ControllingPlayer) && !CloseTeamInput())
        {
            // Nicht ExitScreen(): LoadingScreen.Load hat beim Spielstart alle
            // vorherigen Screens beendet, das Hauptmenü existiert also nicht
            // mehr. Ein Schließen hinterließe einen leeren Stack — schwarzes
            // Bild ohne Rückweg. Das Pausenmenü bietet Fortsetzen und einen
            // sauberen Rückweg ins Hauptmenü.
            ScreenManager.AddScreen(_online == null ? new PauseScreen() : new PauseScreen(_watch == null, _watch is { IsAdmin: true } admin ? admin.EndGame : null), ControllingPlayer);
        }
    }

    /// <summary>
    /// Ein kurzer Linksklick an <paramref name="screenPos"/>. Beim Setzen eines
    /// Gebäudes legt er die Baustelle an. Auf einer eigenen Einheit wählt er sie
    /// aus, statt sie wegzuschicken - vorher zog ein Klick zum Auswählen einen
    /// Bauarbeiter vom Bau ab. Ohne Auswahl wählt er das Gebäude darunter aus.
    /// VERTRAG (K5, K5b) - nur mit ausgewählten Einheiten (selectedUnits.Count größer 0):
    /// - Liegt unter dem Klick die Figur eines sichtbaren Gegners (EnemyUnitUnder(worldPos)),
    ///   greift die Auswahl ihn an: Command.AttackUnit. Geprüft gleich nach dem
    ///   Setzen eines Gebäudes, also VOR der eigenen Einheit (K5b, Nutzer 2026-10-11: "Wenn
    ///   einer meiner Leute selektiert ist und ich klicke auf den Gegner, muss dieser
    ///   angegriffen werden" - stand ein eigener Kämpfer davor, wählte der Klick bis K5b ihn
    ///   aus, und man konnte keinen zweiten zu Hilfe schicken).
    /// - Sonst, nach der eigenen Einheit und dem Gebäude ohne Auswahl: liegt unter dem Klick
    ///   ein fremdes Gebäude (BuildingUnder(worldPos) mit OwnerId ungleich 0), greift die
    ///   Auswahl es an: AttackBuilding(selectedUnits, gebäude) - auch bei einem Klick aufs
    ///   Dach, das über die Grundfläche ragt.
    /// Sonst ist er ein Befehl an die Auswahl (IssueCommand).
    /// </summary>
    private void LeftClick(Vector2 screenPos)
    {
        var worldPos = ScreenToWorld(screenPos);
        var gridPos = WorldToGrid(worldPos);
        if (placing != null)
            PlaceBuilding(placing.Value, gridPos);
        else if (selectedUnits.Count > 0 && EnemyUnitUnder(worldPos) is { } enemy)
            // Mit ausgewählten Einheiten: ein Klick auf die Figur eines sichtbaren
            // Gegners schickt die Auswahl gegen ihn - auch wenn ein eigener
            // Kämpfer davor steht (K5b). Ausgewählte Mönche bekehren ihn (F16).
            Issue(new Command.AttackUnit(0, SelectedIds(), enemy.NetId));
        else if (OwnUnitAt(worldPos) is { Type: UnitType.TransportShip } && selectedUnits.Any(u => !u.IsShip))
            // B2 (Nutzer 2026-11-08): Linksklick auf das eigene Transportschiff mit
            // ausgewählten Landeinheiten (Dorfbewohner, Soldaten) = sie steigen ein
            // (IssueCommand → BoardUnits), statt das Schiff auszuwählen. Ohne
            // Auswahl an Landeinheiten bleibt der Linksklick die Schiffswahl.
            IssueCommand(gridPos);
        else if (HealPatientUnder(worldPos) is { } patient)
            // F16: mit ausgewählten Mönchen ist der Klick auf eine eigene verwundete Einheit
            // ein Heilauftrag statt der Auswahl - wie der Klick aufs Transportschiff (B2).
            // Die übrigen Ausgewählten behalten ihren Auftrag.
            Issue(new Command.Heal(0, Ids(SelectedMonks()), patient.NetId));
        else if (OwnUnitAt(worldPos) != null)
            SelectSingleUnit(worldPos);
        else if (selectedUnits.Count == 0 && BuildingUnder(worldPos) is { } building)
            // Ist keine Einheit ausgewählt und liegt unter dem Klick ein Gebäude,
            // wählt der Linksklick es aus; mit Dorfbewohnern bleibt er ein Befehl
            SelectBuilding(building);
        else if (selectedUnits.Count > 0 && BuildingUnder(worldPos) is { } foreign && !sim.Allied(foreign.OwnerId, 0))
            // Sonst ein Klick auf ein fremdes Gebäude (auch aufs Dach): die
            // Auswahl greift es an
            Issue(new Command.AttackBuilding(0, SelectedIds(), foreign.NetId));
        else if (RepairTargetUnder(worldPos) is { } damaged)
            // Auch der Klick aufs Dach repariert (Nutzer 2026-12-26) - die Kachel dahinter wäre ein Laufbefehl
            IssueCommand(new Vector2(damaged.X, damaged.Y));
        else
            // Ein Klick auf die Krone über der Baumkachel gilt dem Baum (TreeClickCell)
            IssueCommand(TreeClickCell(gridPos));

        // Der Befehl galt nur der gewählten Gruppe: jetzt ist wieder die ganze Auswahl aktiv.
        // Bleibt der Setzmodus an (Platz abgelehnt), bleibt auch die Gruppe.
        if (placing == null)
            RestoreSelection();
    }

    private static readonly Keys[] FilterKeys =
    {
        Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5,
        Keys.D6, Keys.D7, Keys.D8, Keys.D9, Keys.D0,
    };
}
