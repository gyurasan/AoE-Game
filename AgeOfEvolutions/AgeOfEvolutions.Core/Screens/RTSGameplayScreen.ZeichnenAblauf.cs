using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using BuildingRules = AoE.Core.Economy.BuildingRules;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    public override void Draw(GameTime gameTime)
    {
        MeasureDraw();
        var drawWatch = System.Diagnostics.Stopwatch.StartNew();
        spriteBatch = ScreenManager.SpriteBatch;
        // Jahreszeiten (JZ6/JZ7): das Aussehen dieses Bilds und ein paar wartende Auflagen
        _look = CurrentSeasonLook;
        BuildSeasonOverlays();

        // Clear background — alles VOR der Karte (außerhalb ihrer Flächen,
        // an den Leistenrändern) bleibt schwarz. Die Karte selbst malt ihren
        // Boden drüber.
        graphicsDevice.Clear(Color.Black);

        // Deliberately drawn without ScreenManager.GlobalTransformation: this screen
        // renders in raw backbuffer space so that mouse coordinates and drawn pixels
        // line up for unit selection.
        // Der Boden kommt zuerst: Gras, Sand und Wasser aus dem Bodenshader, dann in
        // einem eigenen Durchgang mit wiederholender Abtastung die Felder - siehe
        // DrawGround. Ohne Shader zeichnet DrawGround alles Kachel für Kachel
        if (GroundShaded)
        {
            DrawGroundShaded(spriteBatch);
            // Jahreszeiten (JZ6): Gras getönt, dann Laub, Schnee und Eis - unter den Wegen, die
            // bleiben geräumt, und unter den Feldern (die bekommen ihren Schnee in DrawGround)
            DrawSeasonGround(spriteBatch);
            // Die Wege als eigener Durchgang über dem Boden (C16)
            DrawRoads(spriteBatch);
            // Die Türwege unter den Gebäuden bis zu den Türen (T16)
            DrawDoorRoad(spriteBatch);
        }
        DrawTopFog(spriteBatch);
        spriteBatch.Begin(samplerState: SamplerState.LinearWrap);
        DrawGround(spriteBatch);
        spriteBatch.End();
        // Der Weizen im Wind über dem Acker, den DrawGround gezeichnet hat.
        if (_wheatEffect != null && _soilTex != null && _wheatTex != null)
            DrawWheat(spriteBatch);

        // Schlagschatten (C7): Haufen und stehende Objekte legen ihre Schatten in einen
        // eigenen Batch, der vor ihnen auf den Bildschirm kommt - so liegen alle Schatten
        // am Boden, auch die nach hinten fallenden unter dem, was dahinter steht
        BeginCastShadows();
        spriteBatch.Begin();

        // Draw tilemap (Boden, Nahrungskacheln, Felder)
        DrawTileMap(spriteBatch);

        // Erlegte Wölfe sinken zu Boden und verblassen (RT)
        DrawFallen(spriteBatch);

        // Tiefenschicht: Bäume, lebende Tiere, Gebäude und Figuren in einem
        // sortierten Zug - wessen Sohle weiter unten im Bild steht, überdeckt,
        // was weiter oben steht (Haufen und Fleisch liegen flach in DrawTileMap)
        DrawUnits(spriteBatch);
        EndCastShadows();

        // Pfeile im Flug über allem, was steht (A3)
        DrawArrows(spriteBatch);
        // Fallender Schnee und Laub (JZ9), unter dem Nebel
        DrawWeather(spriteBatch);

        // Nebel über Karte und Einheiten, unter Auswahlrahmen und Leisten.
        // Eigener linear-gesampelter Batch (fließende/gerundete Nebelkante) —
        // daher die Leisten/Selektion-Draws danach erst wieder im äußeren,
        // Punkt-gesampelten Deferred-Batch.
        spriteBatch.End();
        DrawFog(spriteBatch);
        spriteBatch.Begin();

        // Beim Setzen eines Gebäudes: Grundfläche unter dem Mauszeiger, grün wenn frei
        if (IsWallType(placing))
            DrawWallGhost(spriteBatch, placing.Value);
        else if (placing != null)
        {
            int size = BuildingRules.SizeOf(placing.Value);
            var ghost = TileScreenRect((int)mouseGridCell.X, (int)mouseGridCell.Y, size, size);
            var ghostColor = CanPlace(placing.Value, mouseGridCell) ? new Color(60, 200, 60) : new Color(220, 50, 40);
            spriteBatch.Draw(px, ghost, ghostColor * 0.4f);
        }

        // Draw selection rectangle
        if (selectionRectangle.Width > 0 && selectionRectangle.Height > 0)
        {
            spriteBatch.Draw(tileTexture, selectionRectangle, new Color(255, 255, 255, 100));
        }

        // Draw UI
        DrawUI(spriteBatch);
        DrawTeam(spriteBatch);
        DrawKickoff(spriteBatch);
        DrawLost(spriteBatch);

        spriteBatch.End();

        // Fade the screen in/out while transitioning.
        if (TransitionPosition > 0)
            ScreenManager.FadeBackBufferToBlack(1f - TransitionAlpha);
        MeasureDrawTime(drawWatch.Elapsed.TotalMilliseconds);
    }
}
