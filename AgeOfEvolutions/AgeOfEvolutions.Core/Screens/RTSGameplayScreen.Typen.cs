using System;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BuildingType = AoE.Core.Entities.BuildingType;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Befehlstasten in der unteren Leiste: Lage wird erst gezeichnet einmal
    // berechnet (LayoutButtons) und bleibt so im Update-Loop stabil — nur der
    // Hintergrund wird neu gezogen, der Zustand nicht.
    private struct CommandButton
    {
        public Rectangle Rect;
        public string Label;     // kurze Kennung (Q, H, M, F, B, G, .)
        public string? Hotkey;   // sichtbares Tastenkürzel; null für reine Namens- und Formationstasten
        public string Name;      // vollständiger Name, unten auf der Taste
        public string Hint;      // Kosten/Status-Zeile im Tooltip/Bereich
        public BuildingType? Type; // gesetzt, gold, solange dieses Gebäude platziert wird
            public Action Action;
        public Action ShiftAction; // Umschalt+Linksklick statt Action, oder null
        public Action<int> RightAction; // Rechtsklick mit Anzahl (1, mit Shift CANCEL_BATCH), oder null
        public Texture2D Icon;     // Symbol aus Content/Icons, oder null
        public Action<int> BatchAction; // Linksklick mit Anzahl (1, mit Shift TRADE_BATCH) statt Action, oder null
        public Func<string> LiveHint;   // Hinweis, der sich laufend ändert (Kurse am Markt) statt Hint, oder null
        public int TradeArrow;          // Markttasten (F8): 1 kaufen (Pfeil hoch), -1 verkaufen (Pfeil runter), sonst 0
        public bool IconOnDark;         // Symbol ohne eigenen Hintergrund (Rohstoffsymbol): dunkles Feld dahinter
        public AoE.Core.Ai.FormationLayout? Formation; // Formationstaste (Angriff/Verteidigung): gold, solange sie gewählt ist
    }

    /// <summary>
    /// Ein Feld der Warteschlange in der Leiste (QueueSlots): ein Lauf gleicher Einheiten
    /// an den Stellen First bis Last der Warteschlange des ausgewählten Gebäudes.
    /// </summary>
    private readonly record struct QueueSlot(Rectangle Rect, UnitType Unit, int First, int Last)
    {
        public int Count => Last - First + 1;
    }

    // Werkzeuge der Dorfbewohner (tools/bilder, Gruppe werkzeuge): waagerecht,
    // Griff links, Kopf rechts, Schneide unten. DrawTool dreht sie um die Faust.
    // Winkel in Bogenmaß für eine nach rechts blickende Figur: 0 zeigt nach vorn,
    // negativ nach oben. Länge als Anteil an der Figurenhöhe, Rate in Schlägen
    // je Sekunde.
    private enum Tool { Hoe, Axe, Pickaxe, Hammer, Sickle, Rod }

    private readonly record struct ToolStyle(string Asset, float Length, float Raised, float Strike, float Rate);

    // Bewegung je Einheit, aus der Lage zwischen zwei Updates abgeleitet - die
    // Einheit selbst speichert weder Blickrichtung noch Tempo
    private struct UnitMotion
    {
        public Vector2 Last;       // Lage im letzten Update
        public bool FacingLeft;    // zuletzt nach links gelaufen
        public float MovingFor;    // gilt noch so viele Sekunden als in Bewegung
        public float Walked;       // gelaufene Strecke in Welteinheiten - Takt der Laufbilder
    }

    // ====================================================================
    // AoE1-artiges Rendering: prozedurale Pixel-Art-Texturen
    // ====================================================================

    // --- Kleine Pixel-Helfer -------------------------------------------

    private class TextureBuilder
    {
        public readonly int W, H;
        public Color[] P;
        public TextureBuilder(int w, int h) { W = w; H = h; P = new Color[w * h]; }
        public TextureBuilder Set(int x, int y, Color c)
        {
            if (x >= 0 && y >= 0 && x < W && y < H) P[y * W + x] = c;
            return this;
        }
        public void FillRect(int x, int y, int w, int h, Color c)
        {
            for (int i = x; i < x + w; i++)
                for (int j = y; j < y + h; j++) Set(i, j, c);
        }
        public void FillCircle(int cx, int cy, int r, Color c)
        {
            for (int j = -r; j <= r; j++)
                for (int i = -r; i <= r; i++)
                    if (i * i + j * j <= r * r) Set(cx + i, cy + j, c);
        }
        public void OutlineRect(int x, int y, int w, int h, Color c)
        {
            FillRect(x, y, w, 1, c);
            FillRect(x, y + h - 1, w, 1, c);
            FillRect(x, y, 1, h, c);
            FillRect(x + w - 1, y, 1, h, c);
        }
        public void Noise(Color baseC, int amount, Random rng, float density = 1f)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (rng.NextDouble() > density) continue;
                    int d = rng.Next(-amount, amount + 1);
                    var c = P[y * W + x];
                    Set(x, y, new Color(
                        (byte)Math.Clamp(c.R + d, 0, 255),
                        (byte)Math.Clamp(c.G + d, 0, 255),
                        (byte)Math.Clamp(c.B + d, 0, 255)));
                }
        }
        public Texture2D Build(GraphicsDevice gd)
        {
            var t = new Texture2D(gd, W, H);
            t.SetData(P);
            return t;
        }
    }

    // Tiefenschicht: die stehenden Objekte (Bäume, lebende Tiere, Gebäude,
    // Figuren) werden in einem gemeinsamen, nach Bildschirm-y (Sohle)
    // sortierten Zug gezeichnet. So verdeckt ein Objekt weiter unten im Bild
    // (größer y), was weiter oben steht, und wird selbst von dem überdeckt,
    // das noch tiefer steht — exakt wie in AoE.
    //
    // Flache Objekte (Stein-/Goldhaufen, Fleisch erlegter Tiere, Felder)
    // gehören NICHT hierher: sie liegen am Boden, man läuft darüber, und sie
    // dürfen nichts verdecken, was hinter ihnen steht. Sie werden im
    // Bodendurchlauf (DrawTileMap) gezeichnet, bevor diese Schicht kommt.
    //
    // Die Liste wird je Frame neu gefüllt, sortiert und abgearbeitet.
    private struct DepthEntry
    {
        public float Depth;   // Bildschirm-y der Sohle (weiter unten = später)
        public int Kind;      // TREE=0, ANIMAL=2, BUILDING=3, UNIT=4, Reliquie 8 (F16)
        public int Seq;       // Reihenfolge des Eintragens: entscheidet bei gleicher Sohle und Art
        public int X;         // Kachel-x (TREE, ANIMAL) oder -
        public int Y;         // Kachel-y (TREE, ANIMAL) oder -
        public int Spot;      // Baum: Index in TreeSpots
        public Data.Building Building;
        public Unit Unit;
        public Data.Tile Tile;
        public Collapse Collapse;   // Einsturz (A2)
    }
}
