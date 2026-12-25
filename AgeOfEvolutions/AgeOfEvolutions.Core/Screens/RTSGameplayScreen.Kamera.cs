using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // ZoomScale, auf die cameraZoom zuletzt abgestimmt wurde (SyncZoomToWindow)
    private float _appliedZoomScale = 1f;

    private const int EDGE_SCROLL_MARGIN = 8;       // Pixel am Fensterrand

    private Vector2? selectionStart = null;

    // Linke Maustaste: gedrückt halten und ziehen verschiebt die Karte; erst
    // ab DRAG_THRESHOLD Pixeln gilt es als Ziehen, darunter als Klick.
    private Vector2? dragStart;

    /// <summary>
    /// Schwenkt die Kamera per Pfeiltasten und Kantenscrollen (Mauszeiger am
    /// Fensterrand). Die Richtung wird in Bildschirmkoordinaten bestimmt und
    /// bildratenunabhängig über dt umgesetzt; die Division durch cameraZoom
    /// hält die Schwenkgeschwindigkeit auf dem Bildschirm zoomunabhängig.
    /// </summary>
    private void PanCamera(KeyboardState keyboard, MouseState mouse, float dt)
    {
        var dir = Vector2.Zero;

        // Pfeiltasten: Richtung, in die der Ausschnitt wandern soll
        if (keyboard.IsKeyDown(Keys.Left))
            dir.X -= 1;
        if (keyboard.IsKeyDown(Keys.Right))
            dir.X += 1;
        if (keyboard.IsKeyDown(Keys.Up))
            dir.Y -= 1;
        if (keyboard.IsKeyDown(Keys.Down))
            dir.Y += 1;

        // Kantenscrollen: nur wenn der Zeiger im Fenster liegt und keine
        // Auswahl aufgezogen wird oder die Karte gezogen
        bool mouseInWindow = mouse.X >= 0 && mouse.X < screenBounds.Width
                          && mouse.Y >= 0 && mouse.Y < screenBounds.Height;
        if (mouseInWindow && !selectionStart.HasValue && !dragStart.HasValue)
        {
            if (mouse.X < EDGE_SCROLL_MARGIN)
                dir.X -= 1;
            if (mouse.X >= screenBounds.Width - EDGE_SCROLL_MARGIN)
                dir.X += 1;
            if (mouse.Y < EDGE_SCROLL_MARGIN)
                dir.Y -= 1;
            if (mouse.Y >= screenBounds.Height - EDGE_SCROLL_MARGIN)
                dir.Y += 1;
        }

        if (dir != Vector2.Zero)
        {
            dir.Normalize(); // diagonal nicht schneller
            cameraPosition -= dir * _cameraPanSpeed * dt / cameraZoom;
        }
    }

    private readonly float _cameraPanSpeed = CAMERA_PAN_SPEED;

    /// <summary>
    /// Stellt die gespeicherte Kamera ein (LoadContent, nach dem Startblick auf das Stadtzentrum).
    /// VERTRAG: rel = save.RelativeZoom, 1 wenn nicht größer als 0; cameraZoom =
    /// MathHelper.Clamp(rel * ZoomScale, MinZoom, MaxZoom); _appliedZoomScale = ZoomScale;
    /// cameraPosition = new Vector2(screenBounds.Width / (2f * cameraZoom), HUD_TOP_HEIGHT /
    /// cameraZoom + FreeHeight / (2f * cameraZoom)) - new Vector2(save.CameraCenterX,
    /// save.CameraCenterY) - der gespeicherte Weltpunkt liegt wieder in der Mitte des Spielfelds,
    /// auch bei anderer Fenstergröße; zuletzt ClampCamera().
    /// </summary>
    private void RestoreCamera(SaveGame save)
    {
        // Der gespeicherte Weltpunkt liegt wieder in der Mitte des Spielfelds,
        // auch bei anderer Fenstergröße
        float rel = save.RelativeZoom > 0f ? save.RelativeZoom : 1f;
        cameraZoom = MathHelper.Clamp(rel * ZoomScale, MinZoom, MaxZoom);
        _appliedZoomScale = ZoomScale;
        cameraPosition = new Vector2(screenBounds.Width / (2f * cameraZoom),
                                     HUD_TOP_HEIGHT / cameraZoom + FreeHeight / (2f * cameraZoom))
                         - new Vector2(save.CameraCenterX, save.CameraCenterY);
        ClampCamera();
    }

    /// <summary>
    /// Klick in die Minimap: die Kamera mittig über den angeklickten Kartenpunkt.
    /// Umkehrung von MinimapPoint.
    /// </summary>
    private void CenterCameraOnMinimapPoint(Point cursor)
    {
        var r = _minimapRect;
        float gx = MathHelper.Clamp((cursor.X - r.Left) * (float)tileMap.Width / r.Width, 0f, tileMap.Width);
        float gy = MathHelper.Clamp((cursor.Y - r.Top) * (float)tileMap.Height / r.Height, 0f, tileMap.Height);
        var world = new Vector2(gx, gy) * tileMap.TileSize;
        cameraPosition = new Vector2(screenBounds.Width / (2f * cameraZoom),
                                     screenBounds.Height / (2f * cameraZoom)) - world;
        ClampCamera();
    }

    private Vector2 WorldToScreen(Vector2 worldPos)
    {
        return new Vector2(
            (worldPos.X + cameraPosition.X) * cameraZoom,
            (worldPos.Y + cameraPosition.Y) * cameraZoom);
    }

    /// <summary>
    /// Bildschirmrechteck eines Kachelbereichs, aus den Weltecken berechnet – so schließen benachbarte Kacheln bei jedem Zoom lückenlos aneinander und liegen genau dort, wo Maus und Einheiten sie erwarten.
    /// </summary>
    private Rectangle TileScreenRect(int x, int y, int width = 1, int height = 1)
    {
        var topLeft = WorldToScreen(new Vector2(x * tileMap.TileSize, y * tileMap.TileSize));
        var bottomRight = WorldToScreen(new Vector2((x + width) * tileMap.TileSize,
                                                    (y + height) * tileMap.TileSize));
        int left = (int)MathF.Floor(topLeft.X);
        int top = (int)MathF.Floor(topLeft.Y);
        return new Rectangle(left, top,
                             (int)MathF.Floor(bottomRight.X) - left,
                             (int)MathF.Floor(bottomRight.Y) - top);
    }

    /// <summary>
    /// Hält den sichtbaren Ausschnitt innerhalb der Karte.
    ///
    /// Aus <c>WorldToScreen(w) = (w + cameraPosition) * cameraZoom</c> folgt,
    /// dass der sichtbare Weltbereich bei <c>-cameraPosition</c> beginnt und
    /// <c>screenBounds / cameraZoom</c> breit ist. Daraus ergeben sich die
    /// Grenzen unten.
    ///
    /// Ist die Karte kleiner als das Fenster — bei 64×32 = 2048 Pixeln und
    /// Zoom 1 der Normalfall —, wird sie stattdessen zentriert. Ohne das
    /// klebte die Karte in einer Ecke und der Rest blieb leere Fläche.
    /// </summary>
    private void ClampCamera()
    {
        float mapWidth = tileMap.Width * tileMap.TileSize;
        float mapHeight = tileMap.Height * tileMap.TileSize;

        float viewWidth = screenBounds.Width / cameraZoom;

        cameraPosition.X = viewWidth >= mapWidth
            ? (viewWidth - mapWidth) / 2f
            : MathHelper.Clamp(cameraPosition.X, viewWidth - mapWidth, 0f);

        // Sichtbarer Kartenbereich: der freie Streifen ZWISCHEN oberer (Ressourcenanzeige)
        // und unterer (Befehlsleiste) Menüleiste, also die Bildzeilen
        // [HUD_TOP, Height - HUD_BOTTOM]. Welt→Bildschirm: (weltY + camY) * zoom.
        //   - Ist die Karte HÖHER als der Streifen (in Welteinheiten), bleibt sie
        //     zwischen beiden Leisten eingespannt: oben kann die Kartenoberkante
        //     höchstens bei HUD_TOP liegen, unten die Kartenunterkante höchstens
        //     beim Streifenende — der Spieler pans das Spielfeld ab.
        //   - Ist sie KÜRZER, wird sie im Streifen zentriert: oben und unten bleibt
        //     gleich viel freie (schwarze) Fläche.
        // Über der obersten Kachelreihe bleibt Platz für Dächer und Baumkronen (MAP_TOP_MARGIN), sonst
        // verschwänden sie unter der oberen Leiste und ließen sich nie ganz ansehen.
        float stripTop    = HUD_TOP_HEIGHT + MAP_TOP_MARGIN * tileMap.TileSize * cameraZoom;
        float stripBottom = screenBounds.Height - HUD_BOTTOM_HEIGHT;
        float stripHoch   = (stripBottom - stripTop) / cameraZoom;   // freie Höhe, Welteinheiten
        if (mapHeight <= stripHoch)
        {
            float mitte = (stripTop + stripBottom) / 2f;
            cameraPosition.Y = mitte / cameraZoom - mapHeight / 2f;
        }
        else
        {
            // camY so, dass oben Kartenoberkante ≥ HUD_TOP und unten Kartenunterkante
            // ≤ Streifenende gilt:
            //   camY ≤ HUD_TOP / zoom            (Kartenoberkante nicht über der oberen Leiste)
            //   camY ≥ (Streifenende / zoom) - Karte (Kartenunterkante nicht unter der unteren Leiste)
            cameraPosition.Y = MathHelper.Clamp(cameraPosition.Y,
                                                 stripBottom / cameraZoom - mapHeight,
                                                 stripTop / cameraZoom);
        }
    }

    /// <summary>
    /// Hält den sichtbaren Ausschnitt gleich groß, wenn sich die Fensterhöhe
    /// ändert: der Zoom wächst und schrumpft im Verhältnis von ZoomScale. Das
    /// zählt schon beim Start - DesktopGL gibt dem Fenster seine Größe mitunter
    /// erst nach LoadContent, dann begann das Spiel mit Zoom 1 statt 1,25.
    /// </summary>
    private void SyncZoomToWindow()
    {
        float scale = ZoomScale;
        if (scale == _appliedZoomScale)
            return;
        cameraZoom *= scale / _appliedZoomScale;
        _appliedZoomScale = scale;
    }

    /// <summary>
    /// Zoomt um <paramref name="factor"/> auf den Bildschirmpunkt
    /// <paramref name="cursor"/> zu, innerhalb von MinZoom und MaxZoom. Der
    /// Weltpunkt unter dem Zeiger bleibt dabei an Ort und Stelle.
    /// </summary>
    private void ZoomAt(Vector2 cursor, float factor)
    {
        var worldUnderCursor = ScreenToWorld(cursor);
        float newZoom = MathHelper.Clamp(cameraZoom * factor, MinZoom, MaxZoom);
        if (newZoom == cameraZoom)
            return;
        cameraZoom = newZoom;

        // Kamera so nachführen, dass derselbe Weltpunkt wieder unter dem
        // Cursor liegt. Umkehrung von ScreenToWorld:
        //   welt = bildschirm / zoom - kamera
        cameraPosition = cursor / cameraZoom - worldUnderCursor;
    }

    private Vector2 ScreenToWorld(Vector2 screenPos)
    {
        return new Vector2(
            screenPos.X / cameraZoom - cameraPosition.X,
            screenPos.Y / cameraZoom - cameraPosition.Y);
    }

    private Vector2 WorldToGrid(Vector2 worldPos)
    {
        return tileMap.WorldToGrid(worldPos);
    }

    private Vector2 GridToWorld(Vector2 gridPos)
    {
        return tileMap.GridToWorld(gridPos);
    }
}
