using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private Color[] _groundLiveData;

    /// <summary>
    /// Der Boden, wie Spieler 0 ihn zuletzt gesehen hat (G14): überträgt den Zustand der Karte
    /// ins Lebendbild (_groundLiveData), aber nur für Kacheln, die er gerade sieht. Im Nebel
    /// bleibt der zuletzt gesehene Stand - ein Trampelpfad, den dort ein unsichtbarer Gegner
    /// austritt, ein Weg, den er anlegt, oder ein Tier, das durchs hohe Gras zieht, zeigt sich
    /// erst, wenn wieder jemand hinsieht.
    /// VERTRAG: _groundLiveData = new Color[tileMap.Width * tileMap.Height], falls null oder
    /// kürzer. Dann für jede Kachel (x, y), falls all oder tileMap.IsTileVisible(x, y, 0): der
    /// Eintrag y * tileMap.Width + x = new Color(rot, grün, blau, alpha) mit rot = 0 ohne
    /// Trampelpfad (!tile.IsPath) - einzelne Tritte sieht man nicht -, mit Pfad 1 (immer
    /// gleich, G15), auf einer Wegkachel (RoadDrawnAt) mit Pfad 0.35f - dort nur
    /// niedergetretenes Gras, keine nackte Erde, die Kante zeichnet der Weg selbst (C16);
    /// grün = 1, wenn Type oder GroundType TileType.Forest ist - der Waldboden bleibt, wenn die
    /// Bäume gefällt sind (G15) -, sonst 0;
    /// blau = 1 bei einem Fischschwarm mit Nahrung (Food == FoodSource.Fish und ResourceAmount
    /// &gt; 0), sonst 0; alpha = TallGrassAt(x, y). Ebenso die Wegkarte (C16): _roadMapData wird
    /// angelegt wie _groundLiveData, Eintrag = new Color(RoadDrawnAt(x, y) ? 1f : 0f, Gebäude auf
    /// der Kachel ? 1f : 0f, 0f, 1f). Alle anderen Einträge bleiben unverändert.
    /// </summary>
    internal void UpdateGroundMemory(bool all)
    {
        // Das Lebendbild anlegen, falls es fehlt (ohne Grafik, etwa in tools/spielablauf) oder zu klein ist
        if (_groundLiveData == null || _groundLiveData.Length < tileMap.Width * tileMap.Height)
            _groundLiveData = new Color[tileMap.Width * tileMap.Height];
        // Die Wegkarte wie das Lebendbild anlegen (C16)
        if (_roadMapData == null || _roadMapData.Length < tileMap.Width * tileMap.Height)
            _roadMapData = new Color[tileMap.Width * tileMap.Height];
        int w = tileMap.Width;
        for (int y = 0; y < tileMap.Height; y++)
        {
            for (int x = 0; x < w; x++)
            {
                // Im Nebel bleibt der zuletzt gesehene Stand, außer all (Spielbeginn)
                if (!all && !tileMap.IsTileVisible(x, y, 0))
                    continue;
                var tile = tileMap.GetTile(x, y);
                bool fish = tile.Food == FoodSource.Fish && tile.ResourceAmount > 0;
                bool road = sim.RoadDrawnAt(x, y);
                // Rot: ein Trampelpfad (IsPath), immer gleich - einzelne Tritte
                // sieht man nicht -, unter einem Weg 0.35 (niedergetretenes Gras);
                // Grün: Waldboden, auch wenn die Bäume gefällt sind (G15);
                // Blau: Fischschwarm mit Nahrung, Alpha: das hohe Gras
                float path = tile.IsPath ? (road ? 0.35f : 1f) : 0f;
                bool forest = tile.Type == TileType.Forest || tile.GroundType == TileType.Forest;
                _groundLiveData[y * w + x] = new Color(path, forest ? 1f : 0f, fish ? 1f : 0f, TallGrassAt(x, y));
                // Wegkarte (C16): rot Weg, grün Gebäude
                _roadMapData[y * w + x] = new Color(road ? 1f : 0f, string.IsNullOrEmpty(tile.Building) ? 0f : 1f, 0f, 1f);
            }
        }
    }

    /// <summary>
    /// Wie hoch Spieler 0 das Gras auf Kachel (x, y) zuletzt gesehen hat (G14), 0 bis 1 - so
    /// ändern sich die Büschel im Nebel nicht, wenn dort ein unsichtbares Tier steht oder
    /// jemand einen Pfad austritt.
    /// VERTRAG: außerhalb der Karte 0; ohne Lebendbild (_groundLiveData null - kein
    /// Bodenshader) TallGrassAt(x, y); sonst der Alphawert des Eintrags
    /// y * tileMap.Width + x geteilt durch 255f.
    /// </summary>
    internal float SeenTallGrassAt(int x, int y)
    {
        // Außerhalb der Karte: kein Gras
        if (x < 0 || y < 0 || x >= tileMap.Width || y >= tileMap.Height)
            return 0f;
        // Ohne Lebendbild (kein Bodenshader) wie bisher
        if (_groundLiveData == null)
            return TallGrassAt(x, y);
        // Der Alphawert des zuletzt gesehenen Stands
        return _groundLiveData[y * tileMap.Width + x].A / 255f;
    }

    /// <summary>
    /// Lädt den Boden, wie Spieler 0 ihn zuletzt gesehen hat (UpdateGroundMemory, G14), ins
    /// Lebendbild des Bodenshaders: rot ein Trampelpfad (Tile.IsPath), grün Waldboden, blau ein
    /// Fischschwarm, alpha das hohe Gras. all: auch die Kacheln im Nebel (Spielbeginn).
    /// </summary>
    private void RefreshGroundLive(bool all = false)
    {
        UpdateGroundMemory(all);
        _groundLive.SetData(_groundLiveData);
        _roadMap?.SetData(RoadDrawData());
    }
}
