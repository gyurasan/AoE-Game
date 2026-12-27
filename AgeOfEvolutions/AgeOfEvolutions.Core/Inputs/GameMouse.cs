using System;
using System.IO;
using System.Runtime.InteropServices;
using AgeOfEvolutions.Core.Diagnostics;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;

namespace AgeOfEvolutions.Core.Inputs;

/// <summary>
/// Liest die Maus für das ganze Spiel - nie Mouse.GetState() direkt (GameMouseTests prüft das).
/// Auf dem Mac stimmt MonoGames Mausposition im Vollbild nicht: MonoGame 3.8.6.1 (DesktopGL,
/// Mouse.SDL.cs) rechnet „globale Position minus ClientBounds.X/Y“, und SDL meldet als Lage eines
/// Vollbildfensters immer den Ursprung des Bildschirms. Auf einem MacBook mit Notch legt macOS den
/// Vollbildinhalt aber unter die Notch (Bildschirm 1728×1117 Punkte, Fenster 1728×1084 bei y = 33) -
/// jeder Klick landete 33 Punkte tiefer als der Zeiger. Liegt der Zeiger über dem Fenster, gilt darum
/// die Lage, die SDL selbst aus den Mausereignissen relativ zum Fenster bestimmt; außerhalb bleibt
/// MonoGames Wert, der dort auch negativ wird (das Kantenscrollen hängt daran). Unter Windows
/// (WindowsDX) und Linux bleibt es bei Mouse.GetState().
/// </summary>
public static class GameMouse
{
    public static MouseState GetState()
    {
        var state = Mouse.GetState();
        return OperatingSystem.IsMacOS() ? InWindow(state, SdlMouse.PositionInWindow()) : state;
    }

    /// <summary>MonoGames Mausstatus mit der Lage im Fenster, sofern SDL eine kennt; Tasten und Mausrad bleiben.</summary>
    internal static MouseState InWindow(MouseState state, Point? inWindow) =>
        inWindow is not { } p
            ? state
            : new MouseState(p.X, p.Y, state.ScrollWheelValue, state.LeftButton, state.MiddleButton,
                state.RightButton, state.XButton1, state.XButton2, state.HorizontalScrollWheelValue);

    /// <summary>
    /// Die Lage des Zeigers im Spielfenster, wie SDL sie kennt - null, wenn der Zeiger nicht über dem
    /// Fenster liegt oder SDL nicht zu laden ist. SDL ist die Bibliothek, die MonoGame DesktopGL schon
    /// geladen hat; gesucht wird sie in derselben Reihenfolge wie dort (FuncLoader.LoadLibraryExt).
    /// </summary>
    private static class SdlMouse
    {
        private const string LIBRARY = "libSDL2-2.0.0.dylib";

        private delegate IntPtr GetMouseFocus();
        private delegate uint GetMouseState(out int x, out int y);

        private static bool _loaded;
        private static GetMouseFocus? _focus;
        private static GetMouseState? _state;

        public static Point? PositionInWindow()
        {
            if (!_loaded)
                Load();
            if (_focus == null || _state == null)
                return null;
            var window = Mouse.WindowHandle;
            if (window == IntPtr.Zero || _focus() != window)
                return null;
            _state(out int x, out int y);
            return new Point(x, y);
        }

        private static void Load()
        {
            _loaded = true;
            string dir = AppContext.BaseDirectory;
            foreach (var path in new[]
                     {
                         Path.Combine(dir, LIBRARY),
                         Path.Combine(dir, "..", "Frameworks", LIBRARY),
                         Path.Combine(dir, "runtimes", "osx", "native", LIBRARY),
                         LIBRARY,
                     })
            {
                if (!NativeLibrary.TryLoad(path, out var lib))
                    continue;
                if (NativeLibrary.TryGetExport(lib, "SDL_GetMouseFocus", out var focus)
                    && NativeLibrary.TryGetExport(lib, "SDL_GetMouseState", out var state))
                {
                    _focus = Marshal.GetDelegateForFunctionPointer<GetMouseFocus>(focus);
                    _state = Marshal.GetDelegateForFunctionPointer<GetMouseState>(state);
                    return;
                }
            }
            GameLog.Warn("GameMouse: " + LIBRARY + " not found, mouse position stays as MonoGame reports it");
        }
    }
}
