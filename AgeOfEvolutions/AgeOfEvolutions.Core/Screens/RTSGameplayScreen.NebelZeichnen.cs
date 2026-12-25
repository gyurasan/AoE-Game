using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    /// <summary>
    /// Nebel des Krieges für Spieler 0: nie Gesehenes unter ziehendem Nebel (Effects/Nebel,
    /// Nutzer 2026-12-13: „können wir den Teil als animierten Nebel darstellen?“; ohne den
    /// Shader schwarz wie früher), einmal Gesehenes abgedunkelt – dort zeigt die Karte den
    /// letzten bekannten Stand.
    /// Weiche, fließende Kante + abgerundete Ecken (Nutzer 2026-10-11): 1-Farb-
    /// Textur pro Kachel wird GPU-bilinear hochskaliert – die weiche Mischzone
    /// liegt dabei auf der Kachel selbst (nicht auf dem schwarzen Bereich).
    /// VERTRAG mit Effects/Nebel: Maske r = nie entdeckt, g = gerade nicht sichtbar (beide
    /// weichgezeichnet), Parameter MapTiles, Time = animationTime, Drift = Wind.Direction,
    /// Darken = FOG_DARKEN, NoiseTexture; danach ReleaseTextureUnits.
    /// </summary>
    private void DrawFog(SpriteBatch spriteBatch)
    {
        int tw = tileMap.Width, th = tileMap.Height;
        int mw = tw, mh = th;   // 1 Pixel pro Kachel – die Weichheit kommt aus
                                // der geglätteten Maske + dem linearen Sampler

        if (_fogMask == null || _fogMask.Width != mw || _fogMask.Height != mh)
        {
            _fogMask?.Dispose();
            _fogMask = new Texture2D(graphicsDevice, mw, mh);
            _fogMaskBuf = new Color[mw * mh];
            _fogMaskState = null;
        }

        // Masken: nie entdeckt (r) und gerade nicht sichtbar (g), je 0 oder 1 je Kachel.
        // Der Gauß-Weichzug rundet alle Kanten/Ecken, dadurch
        // ist kein hartes Rechteck mehr sichtbar (Nutzer 2026-10-11:
        // „Übergang fließender ins Schwarze, Ecken runder").
        // Nur bei neuem Stand der Sicht (FOG_INTERVAL): auf einer großen Karte kostete die Maske
        // sonst in jedem Bild rund ein Drittel der Zeichenzeit
        bool drifting = _fogEffect != null;
        var state = (tileMap, tileMap.FogVersion, Data.TileMap.TestNoFog, drifting);
        if (_fogMaskState != state)
        {
            _fogMaskState = state;
            BuildFogMaskBlur();
            for (int i = 0; i < mw * mh; i++)
                _fogMaskBuf[i] = drifting
                    ? new Color((int)(_fogBlur[i] * 255f + 0.5f), (int)(_fogDarkBlur[i] * 255f + 0.5f), 0, 255)
                    // ohne Shader wie früher: 0 sichtbar, FOG_DARKEN bekannt, 1 nie entdeckt
                    : new Color(0, 0, 0, (int)((FOG_DARKEN * _fogDarkBlur[i] + (1f - FOG_DARKEN) * _fogBlur[i]) * 255f));
            _fogMask.SetData(_fogMaskBuf);
        }

        var mapRect = MapRectWithMargin;
        if (!mapRect.Intersects(screenBounds)) return;

        if (drifting)
        {
            SetFogParameters(new Vector2(tw, th));
            spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend,
                              SamplerState.LinearClamp, null, null, _fogEffect);
            spriteBatch.Draw(_fogMask, mapRect, SourceWithMargin(_fogMask), Color.White);
            spriteBatch.End();
            ReleaseTextureUnits();
            return;
        }

        // Eigener Batch mit linearem Sampler: so interpoliert die GPU über jede
        // Grenze hinweg → fließender Übergang + runde Ecken. (Eigene Begin/End,
        // dasselbe Muster wie DrawWheat/DrawGround; der Nebel ist semi-transparent
        // und deckt die darunter schon gezeichneten Karte+Einheiten ab.)
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend,
                          SamplerState.LinearClamp, null, null, null);
        spriteBatch.Draw(_fogMask, mapRect, SourceWithMargin(_fogMask), Color.White);
        spriteBatch.End();
    }

    private void SetFogParameters(Vector2 tiles)
    {
        // eigenes, weiches Rauschen: nur die groben Oktaven, keine feine Körnung
        _fogNoise ??= BuildNoiseTexture(graphicsDevice, finestCells: 16, seed: 4712, blur: 5);
        var p = _fogEffect.Parameters;
        p["MapTiles"]?.SetValue(tiles);
        p["Time"]?.SetValue(animationTime);
        p["Drift"]?.SetValue(Wind.Direction);
        p["Darken"]?.SetValue(FOG_DARKEN);
        p["NoiseTexture"]?.SetValue(_fogNoise);
    }

    private Texture2D _topFogMask;   // oben Nebel (r = 1), unten keiner

    /// <summary>
    /// Der Nebelstreifen über dem oberen Kartenrand, der nie aufgedeckt wird (Nutzer 2026-12-25: „ein Teil des Nebels
    /// der nie sichtbar wird statt schwarz“). Er läuft in der obersten Kachelreihe weich aus und liegt über dem Boden,
    /// aber unter Gebäuden und Bäumen: deren Spitzen ragen hinein und bleiben sichtbar. Ohne Shader nichts.
    /// </summary>
    private void DrawTopFog(SpriteBatch spriteBatch)
    {
        if (_fogEffect == null) return;
        // Drei Reihen der Karte dazu: dort läuft auch der Schatten aus, den der Nebel wirft
        const int rows = MAP_TOP_MARGIN + 3;
        var rect = TileScreenRect(0, -MAP_TOP_MARGIN, tileMap.Width, rows);
        if (!rect.Intersects(screenBounds)) return;
        if (_topFogMask == null)
        {
            _topFogMask = new Texture2D(graphicsDevice, 1, rows);
            _topFogMask.SetData(Enumerable.Range(0, rows).Select(y => new Color(y < MAP_TOP_MARGIN ? 255 : 0, 0, 0, 255)).ToArray());
        }
        SetFogParameters(new Vector2(tileMap.Width, rows));
        spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, SamplerState.LinearClamp, null, null, _fogEffect);
        spriteBatch.Draw(_topFogMask, rect, Color.White);
        spriteBatch.End();
        ReleaseTextureUnits();
    }

    /// <summary>So stark dunkelt der Nebel des Krieges bekanntes, gerade nicht sichtbares Land ab.</summary>
    internal const float FOG_DARKEN = 0.43f;

    /// <summary>
    /// Macht aus den harten pro-Kachel-Masken weiche, fließende Grenzen: _fogBlur = nie
    /// entdeckt (1) oder nicht, _fogDarkBlur = gerade nicht sichtbar (1, auch wo nie entdeckt)
    /// oder sichtbar (0). Ein separabler Gauß-Blauf (Kern 1,4,6,4,1, einmal waagrecht + einmal
    /// senkrecht) glättet jede Kante. So "fließt" der Nebel in die bekannte Fläche hinein und
    /// die Kachel-Ecken werden zu sanften Rundungen (Nutzer 2026-10-11).
    /// </summary>
    private void BuildFogMaskBlur()
    {
        int tw = tileMap.Width, th = tileMap.Height, n = tw * th;
        if (_fogRaw  == null || _fogRaw.Length   != n) _fogRaw  = new float[n];
        if (_fogBlur == null || _fogBlur.Length  != n) _fogBlur = new float[n];
        if (_fogTemp == null || _fogTemp.Length  != n) _fogTemp = new float[n];
        if (_fogDarkRaw == null || _fogDarkRaw.Length != n) _fogDarkRaw = new float[n];
        if (_fogDarkBlur == null || _fogDarkBlur.Length != n) _fogDarkBlur = new float[n];

        // 1) Quelle befragen
        for (int y = 0; y < th; y++)
            for (int x = 0; x < tw; x++)
            {
                bool explored = tileMap.IsTileExplored(x, y, 0);
                _fogRaw[y * tw + x] = explored ? 0f : 1f;
                _fogDarkRaw[y * tw + x] = explored && tileMap.IsTileVisible(x, y, 0) ? 0f : 1f;
            }
        BlurFog(_fogRaw, _fogBlur);
        BlurFog(_fogDarkRaw, _fogDarkBlur);
    }

    /// <summary>Gauß 1,4,6,4,1 waagerecht und senkrecht von src nach dst (über _fogTemp).</summary>
    private void BlurFog(float[] src, float[] dst)
    {
        int tw = tileMap.Width, th = tileMap.Height;

        // 2) waagerechter Gauss-Pass (Kern 1,4,6,4,1, /16)  -> _fogTemp
        float[] w = { 1f, 4f, 6f, 4f, 1f };
        float inv = 1f / 16f;
        for (int y = 0; y < th; y++)
        {
            for (int x = 0; x < tw; x++)
            {
                float acc = 0f;
                for (int k = -2; k <= 2; k++)
                {
                    int xx = x + k;
                    if (xx < 0) xx = 0; else if (xx >= tw) xx = tw - 1;
                    acc += w[k + 2] * src[y * tw + xx];
                }
                _fogTemp[y * tw + x] = acc * inv;
            }
        }

        // 3) senkrechter Gauss-Pass auf _fogTemp -> _fogBlur
        for (int x = 0; x < tw; x++)
        {
            for (int y = 0; y < th; y++)
            {
                float acc = 0f;
                for (int k = -2; k <= 2; k++)
                {
                    int yy = y + k;
                    if (yy < 0) yy = 0; else if (yy >= th) yy = th - 1;
                    acc += w[k + 2] * _fogTemp[yy * tw + x];
                }
                dst[y * tw + x] = acc * inv;
            }
        }
    }

    // Der Stand, aus dem _fogMask gebaut ist; null: noch keiner
    private (Data.TileMap Map, int Version, bool NoFog, bool Drifting)? _fogMaskState;

    private float[]   _fogBlur;

    private float[]   _fogTemp;

    private float[]   _fogDarkBlur;
}
