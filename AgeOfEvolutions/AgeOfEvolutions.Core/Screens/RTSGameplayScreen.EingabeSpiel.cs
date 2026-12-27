using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using AgeOfEvolutions.Core.Inputs;
using AgeOfEvolutions.Core.Simulation;
using BuildingType = AoE.Core.Entities.BuildingType;
using TechRules = AoE.Core.Economy.TechRules;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Eingabe eines Bildes. Ohne Angabe liest die Methode Tastatur und Maus
    /// selbst; tools/spielablauf übergibt beide, um Klicks nachzustellen.
    /// </summary>
    private void HandleRtsInput(GameTime gameTime, KeyboardState? keyboardInput = null,
                                MouseState? mouseInput = null)
    {
        var keyboard = keyboardInput ?? Keyboard.GetState();
        var mouse = mouseInput ?? GameMouse.GetState();

        MoveView(keyboard, mouse, (float)gameTime.ElapsedGameTime.TotalSeconds);

        if (keyboard.IsKeyDown(Keys.OemPeriod) && previousKeyboard.IsKeyUp(Keys.OemPeriod))
            SelectNextIdleVillager();

        // Q: Einheit im ausgewählten Gebäude ausbilden, einmal je Tastendruck.
        // Die Taste gehört dem ausgewählten Gebäude (Products); ist keines
        // ausgewählt, bildet Q wie bisher im Stadtzentrum den Dorfbewohner aus.
        foreach (var entry in GameSimulation.Products)
        {
            var key = ProductKeys[entry.Unit];
            if (!keyboard.IsKeyDown(key) || !previousKeyboard.IsKeyUp(key))
                continue;
            if (selectedBuilding != null && selectedBuilding.Core.BuildingType == entry.Building)
                Train(selectedBuilding, entry.Unit);
        }
        if (keyboard.IsKeyDown(Keys.Q) && previousKeyboard.IsKeyUp(Keys.Q) && selectedBuilding == null)
            TrainVillager();

        // Forschungen (P2): wie die Products darüber, aber nur mit ausgewähltem
        // Gebäude, das die Forschung trägt (TechRules.BuildingOf)
        foreach (var (tech, key) in Researches)
        {
            if (!keyboard.IsKeyDown(key) || !previousKeyboard.IsKeyUp(key))
                continue;
            if (selectedBuilding != null && selectedBuilding.Core.BuildingType == TechRules.BuildingOf(tech))
                Research(selectedBuilding, tech);
        }

        // Markt (F8): mit ausgewähltem Markt kaufen Q, W, E je 100 Nahrung, Holz, Stein,
        // Y, X, C verkaufen sie; mit Shift TRADE_BATCH Lose auf einmal
        if (selectedBuilding is { Core.BuildingType: BuildingType.Market })
        {
            int lots = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift) ? TRADE_BATCH : 1;
            foreach (var (good, buyKey, sellKey) in MarketKeys)
            {
                if (keyboard.IsKeyDown(buyKey) && previousKeyboard.IsKeyUp(buyKey))
                    TradeAtMarket(selectedBuilding, good, true, lots);
                if (keyboard.IsKeyDown(sellKey) && previousKeyboard.IsKeyUp(sellKey))
                    TradeAtMarket(selectedBuilding, good, false, lots);
            }
        }

        // Auswahl-Filter: D1-D9 und D0 wählen in einer gemischten Auswahl die
        // entsprechende Einheitenart. Dieselbe Reihenfolge und derselbe Tastenkürzel
        // steht auf den Filter-Tasten in der unteren Leiste.
        var selectedTypes = (_fullSelection ?? selectedUnits).Select(u => u.Type).Distinct()
            .OrderBy(t => (int)t).Take(FilterKeys.Length).ToList();
        if (selectedTypes.Count >= 2)
            for (int i = 0; i < selectedTypes.Count; i++)
            {
                var key = FilterKeys[i];
                if (!keyboard.IsKeyDown(key) || !previousKeyboard.IsKeyUp(key))
                    continue;
                // Mit Umschalt kommt die Gruppe aus der Auswahl heraus
                if (keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift))
                    RemoveGroup(selectedTypes[i]);
                else
                    SelectOnlyType(selectedTypes[i]);
            }

        // A: Aufstieg ins nächste Zeitalter, ebenfalls im Stadtzentrum
        if (keyboard.IsKeyDown(Keys.A) && previousKeyboard.IsKeyUp(Keys.A))
            AdvanceAge();

        // Abriss (Bugliste 2026-12-20): Entf oder die Rücktaste (Mac: „delete“) reißt das ausgewählte
        // eigene Gebäude ab; die Hälfte der verbauten Kosten kommt zurück (DemolishBuilding)
        if (selectedBuilding != null
            && (keyboard.IsKeyDown(Keys.Delete) && previousKeyboard.IsKeyUp(Keys.Delete)
                || keyboard.IsKeyDown(Keys.Back) && previousKeyboard.IsKeyUp(Keys.Back)))
            Demolish(selectedBuilding);

        // F15: S baut aufgestellte Triboks der Auswahl ab und aufgebaute auf —
        // nur wenn überhaupt ein Tribok ausgewählt ist, sonst gehört S wie bisher
        // dem Baumenü (Schießstand).
        if (keyboard.IsKeyDown(Keys.S) && previousKeyboard.IsKeyUp(Keys.S)
            && selectedBuilding == null && TryToggleSiegeDeploy())
        { }

        // Baumenü: H Haus, M Mühle, F Holzfällerlager, B Bergbaulager, G Farm,
        // ab der Feudalzeit T Wachturm. Die Gebäude der zweiten Reihe ebenso,
        // je mit dem Buchstaben ihrer Taste (BuildMenu).
        // Dieselbe Taste noch einmal schaltet den Setzmodus aus; identisch
        // erledigen die quadratischen Befehlstasten in der unteren Leiste.
        // Solange ein Gebäude ausgewählt ist, gehören die Buchstaben seinen
        // Ausbildungstasten (Products) - die Bautasten schalten keinen Setzmodus ein
        if (selectedBuilding == null)
        {
            foreach (var entry in BuildMenu)
            {
                if (!keyboard.IsKeyDown(entry.Key) || !previousKeyboard.IsKeyUp(entry.Key))
                    continue;
                TogglePlacing(entry.Type);
            }
        }

        // Maus: rechts markieren (Klick oder Rahmen), links gedrückt halten und
        // ziehen verschiebt die Karte, ein kurzer Linksklick ist ein Befehl.
        // ScreenToWorld ist die Umkehrung von WorldToScreen (pos / zoom - kamera).
        var mousePos = new Vector2(mouse.X, mouse.Y);
        var mouseGridPos = WorldToGrid(ScreenToWorld(mousePos));
        mouseGridCell = mouseGridPos;

        // C17: Was der Linksklick unter dem Zeiger täte - dieselbe Prüfung, nur ohne
        // zu handeln. Die Zeichenschicht hellt das Ziel dadurch leicht auf. Über der
        // Leiste und im Setzmodus hebt der Zeiger nichts.
        _hover = placing != null || IsOverHud(mouse.Position)
            ? default
            : HoverUnder(ScreenToWorld(mousePos));

        // Beim Setzen eines Gebäudes bricht ein Rechtsklick ab, statt zu markieren
        if (placing != null && mouse.RightButton == ButtonState.Pressed
            && previousMouse.RightButton == ButtonState.Released)
        {
            placing = null;
            _wallStart = null;
            previousMouse = mouse;
            previousKeyboard = keyboard;
            return;
        }

        // Shift beim Loslassen: ein Klick auf ein Warteschlangen-Feld oder ein Rechtsklick
        // auf die Ausbildungstaste bricht CANCEL_BATCH Ausbildungen ab statt einer
        bool shift = keyboard.IsKeyDown(Keys.LeftShift) || keyboard.IsKeyDown(Keys.RightShift);

        // Rechts über der Leiste: markiert nichts; beim Loslassen über der Leiste bricht er
        // auf einer Ausbildungstaste oder einem Warteschlangen-Feld ab (HandleHudRightClick)
        if (mouse.RightButton == ButtonState.Pressed && previousMouse.RightButton == ButtonState.Released
            && IsOverHud(mouse.Position))
        {
            hudRightPressed = true;
        }
        else if (mouse.RightButton == ButtonState.Released && hudRightPressed)
        {
            hudRightPressed = false;
            if (IsOverHud(mouse.Position))
                HandleHudRightClick(mouse.Position, shift);
        }

        // Rechts: markieren
        if (mouse.RightButton == ButtonState.Pressed)
        {
            if (!selectionStart.HasValue && previousMouse.RightButton == ButtonState.Released
                && !IsOverHud(mouse.Position))
            {
                selectionStart = mousePos;
            }

            if (selectionStart.HasValue)
            {
                var minX = Math.Min(selectionStart.Value.X, mousePos.X);
                var minY = Math.Min(selectionStart.Value.Y, mousePos.Y);
                var width = Math.Abs(mousePos.X - selectionStart.Value.X);
                var height = Math.Abs(mousePos.Y - selectionStart.Value.Y);
                selectionRectangle = new Rectangle((int)minX, (int)minY, (int)width, (int)height);
            }
        }
        else if (selectionStart.HasValue)
        {
            if (selectionRectangle.Width > 5 && selectionRectangle.Height > 5)
            {
                // Rahmen: alle eigenen Einheiten darin
                var worldSelection = new Rectangle(
                    (int)(selectionRectangle.X / cameraZoom - cameraPosition.X),
                    (int)(selectionRectangle.Y / cameraZoom - cameraPosition.Y),
                    (int)(selectionRectangle.Width / cameraZoom),
                    (int)(selectionRectangle.Height / cameraZoom));
                SelectUnitsInRectangle(worldSelection, shift);
            }
            else
            {
                // Einzelklick: die Einheit darunter – oder niemand; mit Umschalt kommt sie dazu
                SelectSingleUnit(ScreenToWorld(mousePos), shift);
            }

            selectionStart = null;
            selectionRectangle = Rectangle.Empty;
        }

        // Links: gedrückt halten und ziehen verschiebt die Karte. Über der Leiste
        // beginnt kein Ziehen - dort merkt sich hudPressed den Druck, damit das
        // Loslassen die Taste oder die Minimap auslöst.
        if (mouse.LeftButton == ButtonState.Pressed)
        {
            if (!dragStart.HasValue && !hudPressed && previousMouse.LeftButton == ButtonState.Released)
            {
                if (IsOverHud(mouse.Position))
                {
                    hudPressed = true;
                }
                else if (IsWallType(placing))
                {
                    // Mauer: hier beginnt sie, das Loslassen legt das Ende fest - die Karte bleibt stehen
                    _wallStart = mouseGridPos;
                }
                else
                {
                    dragStart = mousePos;
                    dragCameraStart = cameraPosition;
                    isDragging = false;
                }
            }

            if (dragStart.HasValue)
            {
                var offset = mousePos - dragStart.Value;
                if (!isDragging && offset.Length() > DRAG_THRESHOLD)
                    isDragging = true;

                if (isDragging)
                {
                    // Die Karte folgt dem Zeiger: WorldToScreen = (welt + kamera) * zoom
                    cameraPosition = dragCameraStart + offset / cameraZoom;
                    ClampCamera();
                }
            }
        }
        else if (_wallStart is { } wallFrom)
        {
            // Über der Leiste losgelassen: doch keine Mauer
            if (IsWallType(placing) && !IsOverHud(mouse.Position))
                PlaceWall(placing.Value, wallFrom, mouseGridPos);
            _wallStart = null;
        }
        else if (hudPressed)
        {
            // Über der Leiste gedrückt und losgelassen: Taste oder Minimap. Bis
            // 2026-10-03 kam dieser Klick nie an - das Loslassen wurde nur
            // ausgewertet, wenn auf der Karte ein Ziehen begonnen hatte.
            hudPressed = false;
            if (IsOverHud(mouse.Position))
                HandleHudButtons(mouse.Position, shift);
        }
        else if (dragStart.HasValue)
        {
            // Losgelassen ohne zu ziehen: ein Klick auf die Karte
            // Umschalt und Klick auf eine eigene Einheit nimmt sie zur Auswahl dazu
            if (!isDragging && !IsOverHud(mouse.Position))
            {
                if (shift && placing == null && OwnUnitAt(ScreenToWorld(mousePos)) != null)
                    SelectSingleUnit(ScreenToWorld(mousePos), true);
                else
                    LeftClick(mousePos);
            }

            dragStart = null;
            isDragging = false;
        }
        previousMouse = mouse;
        previousKeyboard = keyboard;
    }

    /// <summary>Kamera und Zoom aus Tasten, Bildrand und Mausrad.</summary>
    private void MoveView(KeyboardState keyboard, MouseState mouse, float dt)
    {
        // Kamera schwenken: Pfeiltasten und Bildrand
        PanCamera(keyboard, mouse, dt);

        // Zoom
        if (keyboard.IsKeyDown(Keys.OemPlus))
            cameraZoom = Math.Min(cameraZoom + 0.1f, MaxZoom);
        if (keyboard.IsKeyDown(Keys.OemMinus))
            cameraZoom = Math.Max(cameraZoom - 0.1f, MinZoom);

        // Zoom mit dem Mausrad — auf den Cursor zu, nicht auf die Bildmitte.
        // Der Weltpunkt unter dem Zeiger bleibt dabei an Ort und Stelle, so
        // wie man es von Karten kennt.
        if (!scrollInitialised)
        {
            previousScrollWheel = mouse.ScrollWheelValue;
            scrollInitialised = true;
        }

        int wheelDelta = mouse.ScrollWheelValue - previousScrollWheel;
        previousScrollWheel = mouse.ScrollWheelValue;

        if (wheelDelta != 0)
            ZoomAt(new Vector2(mouse.X, mouse.Y), wheelDelta > 0 ? ZOOM_STEP : 1f / ZOOM_STEP);

        // Nach einer Änderung der Fenstergröße können die Grenzen enger sein
        cameraZoom = MathHelper.Clamp(cameraZoom, MinZoom, MaxZoom);

        // Egal ob per Tastatur geschwenkt, per Tastatur oder Mausrad gezoomt:
        // danach darf der Ausschnitt nicht über den Kartenrand hinausragen.
        ClampCamera();
    }
}
