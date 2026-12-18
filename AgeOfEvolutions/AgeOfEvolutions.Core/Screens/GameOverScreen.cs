using System;
using AgeOfEvolutions.Core.Inputs;
using AgeOfEvolutions.Core.Localization;
using AgeOfEvolutions.Screens;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;

namespace AgeOfEvolutions.Core.Screens;

/// <summary>
/// Bildschirm am Spielende: zeigt ein gemaltes Bild für Sieg oder Niederlage
/// (Qwen-Image, bilder.json: endbild), darüber wer gewonnen hat, und führt per
/// Enter oder Klick zurück ins Hauptmenü. RTSGameplayScreen zeigt ihn, sobald
/// ein Spieler sein Stadtzentrum verloren hat.
/// </summary>
public class GameOverScreen : GameScreen
{
    private readonly string title;
    private readonly string detail;
    private ContentManager content;
    private Texture2D picture;
    private bool clickArmed;

    /// <summary>Hat der Spieler vor dem Bildschirm gewonnen?</summary>
    internal bool Victory { get; }

    public GameOverScreen(string title, string detail, bool victory)
    {
        this.title = string.IsNullOrEmpty(title) ? Lang.T("Spiel beendet") : title;
        this.detail = detail ?? string.Empty;
        Victory = victory;
        TransitionOnTime = TimeSpan.FromSeconds(1.5);
        TransitionOffTime = TimeSpan.FromSeconds(0.4);
    }

    internal static string PictureAsset(bool victory)
    {
        return victory ? "Backgrounds/sieg" : "Backgrounds/niederlage";
    }

    public override void LoadContent()
    {
        content ??= new ContentManager(ScreenManager.Game.Services, "Content");
        try
        {
            picture = content.Load<Texture2D>(PictureAsset(Victory));
        }
        catch (ContentLoadException)
        {
            // Fehlt das Bild, bleibt die Abdunklung wie früher.
            picture = null;
        }
    }

    public override void UnloadContent()
    {
        content?.Unload();
    }

    internal static Rectangle CoverRect(int textureWidth, int textureHeight, int width, int height)
    {
        // Das Bild im eigenen Seitenverhältnis so groß, dass es das Fenster
        // ganz füllt, mittig; was übersteht, wird abgeschnitten.
        float scale = Math.Max((float)width / textureWidth, (float)height / textureHeight);
        int w = (int)MathF.Ceiling(textureWidth * scale);
        int h = (int)MathF.Ceiling(textureHeight * scale);
        return new Rectangle((width - w) / 2, (height - h) / 2, w, h);
    }

    internal bool ClickCloses(MouseState current, MouseState last, bool fullyVisible)
    {
        // Ein Klick schließt erst beim LOSLASSEN und nur, wenn er begonnen hat,
        // als das Bild ganz eingeblendet war. Sonst würde, wer beim Spielende
        // noch kämpft und klickt, das Bild sofort wegklicken.
        if (current.LeftButton == ButtonState.Pressed && last.LeftButton == ButtonState.Released)
        {
            clickArmed = fullyVisible;
            return false;
        }

        if (current.LeftButton == ButtonState.Released && last.LeftButton == ButtonState.Pressed)
        {
            bool armed = clickArmed;
            clickArmed = false;
            return armed;
        }

        return false;
    }

    public override void HandleInput(GameTime gameTime, InputState inputState)
    {
        if (inputState == null)
            return;

        bool clicked = ClickCloses(inputState.CurrentMouseState, inputState.LastMouseState, TransitionAlpha >= 1f);
        if (clicked || inputState.IsMenuSelect(ControllingPlayer, out _) || inputState.IsMenuCancel(ControllingPlayer, out _))
            ReturnToMainMenu();
    }

    private void ReturnToMainMenu()
    {
        // Wie beim Beenden im Pausenmenü wird das Spiel ganz entladen.
        LoadingScreen.Load(ScreenManager, false, null, new BackgroundScreen(), new MainMenuScreen());
    }

    public override void Draw(GameTime gameTime)
    {
        if (ScreenManager.Font == null)
            return;

        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        int width = ScreenManager.GraphicsDevice.PresentationParameters.BackBufferWidth;
        int height = ScreenManager.GraphicsDevice.PresentationParameters.BackBufferHeight;
        float ui = MenuStyle.UiScale(height);
        float alpha = TransitionAlpha;

        if (picture == null)
            ScreenManager.FadeBackBufferToBlack(alpha * 2f / 3f);

        spriteBatch.Begin();

        if (picture != null)
        {
            spriteBatch.Draw(picture, CoverRect(picture.Width, picture.Height, width, height), Color.White * alpha);

            // Zwei weiche Schatten, damit die Schrift auf dem hellen Himmel lesbar ist.
            DrawShade(0, (int)(height * 0.42f), 0.7f * alpha, 0f);
            DrawShade((int)(height * 0.86f), height, 0f, 0.7f * alpha);
        }

        float titleHeight = 120 * ui;
        titleHeight = FitHeight(title, titleHeight, width * 0.9f);
        MenuStyle.DrawText(ScreenManager, title, new Vector2(width / 2f, 140 * ui), titleHeight,
            Victory ? MenuStyle.Gold : new Color(226, 140, 110), alpha, Math.Max(2, (int)(4 * ui)));

        if (!string.IsNullOrEmpty(detail))
        {
            float detailHeight = FitHeight(detail, 44 * ui, width * 0.9f);
            MenuStyle.DrawText(ScreenManager, detail, new Vector2(width / 2f, 240 * ui), detailHeight,
                new Color(240, 232, 214), alpha, Math.Max(1, (int)(2 * ui)));
        }

        string hint = Lang.T("Enter oder Klick - zurück zum Menü");
        MenuStyle.DrawText(ScreenManager, hint, new Vector2(width / 2f, height - 44 * ui), 30 * ui,
            new Color(220, 210, 190), alpha, Math.Max(1, (int)(2 * ui)));

        spriteBatch.End();
    }

    private float FitHeight(string text, float pixelHeight, float maxWidth)
    {
        float textWidth = MenuStyle.TextWidth(ScreenManager, text, pixelHeight);
        if (textWidth <= maxWidth)
            return pixelHeight;
        return pixelHeight * maxWidth / textWidth;
    }

    private void DrawShade(int top, int bottom, float alphaTop, float alphaBottom)
    {
        // Senkrechter Verlauf in Schwarz über die ganze Fensterbreite.
        int width = ScreenManager.GraphicsDevice.PresentationParameters.BackBufferWidth;
        SpriteBatch spriteBatch = ScreenManager.SpriteBatch;
        for (int y = top; y < bottom; y++)
        {
            float t = (y - top) / (float)Math.Max(1, bottom - top - 1);
            spriteBatch.Draw(ScreenManager.WhitePixel, new Rectangle(0, y, width, 1),
                Color.Black * MathHelper.Lerp(alphaTop, alphaBottom, t));
        }
    }
}