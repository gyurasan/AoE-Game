using System;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private const float SHEEP_WIDTH = 0.8f;

    private const float DEER_WIDTH = 0.95f;

    private const float RABBIT_WIDTH = 0.45f;

    private const float BOAR_WIDTH = 0.85f;

    private const float CATTLE_WIDTH = 1.3f;

    private const int WALK_CYCLES_PER_STEP = 2;   // Doppelschritte der Beine je Kachelschritt

    private Texture2D[] _deerFallback;    // das gezeichnete Reh, wenn Tiere/reh* fehlen

    /// <summary>
    /// Die Bilder für Schafe, Rehe, Kaninchen und Wildschweine: die freigestellten Sprites aus Tiere/,
    /// für Rehe ohne Bild das gezeichnete Reh (BuildDeerTexture). Leer heißt:
    /// das Schaf zeichnet DrawTileMap wie bisher als Kachelbild.
    /// </summary>
    private Texture2D[] AnimalSprites(FoodSource food) => food switch
    {
        FoodSource.Sheep => _sheepSprites,
        FoodSource.Deer => _deerSprites.Length > 0 ? _deerSprites
                         : _deerFallback ??= new[] { BuildDeerTextureCached() },
        FoodSource.Rabbit => _rabbitSprites,
        FoodSource.Boar => _boarSprites,
        FoodSource.Bear => _bearSprites,
        FoodSource.Wolf => _wolfSprites,
        FoodSource.Crocodile => _crocodileSprites,
        FoodSource.Snake => _snakeSprites,
        FoodSource.Leopard => _leopardSprites,
        // RI: fehlen die Rinderbilder, das Wildschwein - sonst wäre das Tier unsichtbar
        FoodSource.Cattle => _cattleSprites.Length > 0 ? _cattleSprites : _boarSprites,
        _ => Array.Empty<Texture2D>(),
    };

    /// <summary>
    /// Liegt auf der Kachel ein erlegtes Tier? Dann liegt nur noch sein
    /// Fleisch flach am Boden (DrawAnimal zeichnet es ruhig an der Stelle,
    /// mit Körper-Fallback, falls kein Fleischbild da ist) und gehört in den
    /// Bodendurchlauf (DrawTileMap), nicht in die Tiefenschicht — wie ein
    /// Haufen verdeckt es nichts, was hinter ihm steht. Sichtbar wie im
    /// Nebel: im Dunst, wenn die Kachel bekannt ist (so wie Beerenbüsche).
    /// </summary>
    private bool MeatOnGround(Data.Tile tile, int x, int y)
    {
        if (AnimalSprites(tile.Food).Length <= 0) return false;
        if (!(tile.Animal is { Slaughtered: true })) return false;
        return tileMap.IsTileVisible(x, y, 0)
               || tileMap.IsTileExplored(x, y, 0);
    }

    /// <summary>
    /// Wo die Hufe des Tiers auf Kachel (x, y) stehen, in Bildschirmpunkten: im unteren Teil
    /// der Kachel, versetzt nach WildAnimal.Look, dazu der Teil des Schritts von der alten
    /// Kachel her, der noch fehlt - weich angefahren und abgebremst (Gait.Ease). DrawAnimal
    /// zeichnet dort, die Tiefenschicht (DrawUnits) sortiert danach.
    /// </summary>
    private Vector2 AnimalFoot(Data.Tile tile, int x, int y)
    {
        var tier = tile.Animal ?? new Data.WildAnimal();
        var tileRect = TileScreenRect(x, y);
        int jx = ((tier.Look >> 8) % 9 - 4) * tileRect.Width / 32;
        int jy = ((tier.Look >> 12) % 7 - 3) * tileRect.Width / 32;
        float rest = MathHelper.Clamp(tier.Glide / TileMap.WILD_STEP_SECONDS, 0f, 1f);
        float left = 1f - Gait.Ease(1f - rest);
        return new Vector2(tileRect.Center.X + jx + tier.FromX * left * tileRect.Width,
                           tileRect.Bottom - tileRect.Height / 4 + jy + tier.FromY * left * tileRect.Height);
    }

    /// <summary>
    /// Ein Schaf oder Reh als Sprite in der Zeilenschicht, wie Bäume und Haufen:
    /// es steht mit den Hufen im unteren Teil seiner Kachel, Bild und Versatz
    /// kommen aus WildAnimal.Look und bleiben beim Wandern gleich. Es blickt in
    /// Laufrichtung (die Bilder sind nach rechts gemalt und werden gespiegelt)
    /// und läuft jeden Schritt sichtbar von der alten zur neuen Kachel, weich
    /// angefahren und abgebremst (Gait.Ease): es
    /// setzt dabei die Beine (Laufbilder im Wechsel, WalkPhase) und wippt
    /// leicht. Ein weicher Schatten verankert es auf dem Gras. Ein
    /// geschlachtetes Tier (WildAnimal.Slaughtered) zeigt nur noch sein Fleisch.
    /// Bären und Wölfe (RT) gehen in acht Phasen (PredatorWalkFrame, das Wippen steckt
    /// schon in den Bildern) und greifen in acht an (PredatorAttackFrame) - deren Bilder
    /// sind größer als das Standbild, im selben Maßstab, die Pfoten an derselben Stelle.
    /// </summary>
    private void DrawAnimal(SpriteBatch spriteBatch, Data.Tile tile, int x, int y, Texture2D[] sprites, bool hover = false)
    {
        var tier = tile.Animal ?? new Data.WildAnimal();
        var tileRect = TileScreenRect(x, y);
        // Geschlachtet: nur noch das Fleisch, ruhig an seiner Stelle
        var meat = tile.Food switch
        {
            FoodSource.Deer => _deerMeat,
            FoodSource.Rabbit => _rabbitMeat,
            FoodSource.Boar => _boarMeat,
            FoodSource.Bear => _bearMeat,
            FoodSource.Crocodile => _crocodileMeat,
            FoodSource.Cattle => _cattleMeat ?? _boarMeat,
            _ => _sheepMeat,
        };
        bool butchered = tier.Slaughtered && meat != null;
        // F11: Das Aas schrumpft mit dem Verderb in Stufen (drei Viertel, Hälfte, Viertel)
        if (butchered && tileMap.MeatStage(x, y) is > 0 and var stage
            && _meatStages.TryGetValue(tile.Food, out var stageTex) && stageTex[stage - 1] is { } shrunk)
            meat = shrunk;
        var stand = butchered ? meat : sprites[tier.Look % sprites.Length];
        var tex = stand;
        // Bär und Wolf (RT): acht Angriffsphasen beim Ausholen und Zuschlagen, sonst acht Laufphasen
        bool predatorGait = !butchered && _animalWalk.TryGetValue(stand, out var gait) && gait.Length == Gait.WALK_FRAMES;
        int attack = butchered ? -1 : PredatorAttackFrame(tier);
        int phase = butchered ? -1 : predatorGait ? PredatorWalkFrame(tile) : WalkPhase(tier.Glide);
        if (attack >= 0 && _animalAttack.TryGetValue(stand, out var attackFrames))
            tex = attackFrames[attack];
        else if (phase >= 0 && _animalWalk.TryGetValue(stand, out var walk))
            tex = walk[phase];
        // F11: Ein fliehendes Reh zeigt den Sprung (reh_flucht1/2) statt der Laufbilder -
        // die Leinwand sitzt im Maßstab des Standbilds, die Hufhöhe stimmt also weiterhin
        if (attack < 0 && !butchered && !predatorGait && tier.Fleeing && tier.Glide > 0f
            && tile.Food == FoodSource.Deer && _deerFlee1 is { } fl1 && _deerFlee2 is { } fl2)
            tex = Gait.Ease(1f - MathHelper.Clamp(tier.Glide / TileMap.WILD_STEP_SECONDS, 0f, 1f)) < 0.5f ? fl1 : fl2;
        int standWidth = (int)(tileRect.Width * tile.Food switch
        {
            FoodSource.Deer => DEER_WIDTH,
            FoodSource.Rabbit => RABBIT_WIDTH,
            FoodSource.Boar => BOAR_WIDTH,
            FoodSource.Bear => BEAR_WIDTH,
            FoodSource.Wolf or FoodSource.Leopard => WOLF_WIDTH,
            FoodSource.Crocodile => CROCODILE_WIDTH,
            FoodSource.Snake => SNAKE_WIDTH,
            FoodSource.Cattle => CATTLE_WIDTH,
            _ => SHEEP_WIDTH,
        });
        // Ein Angriffsbild liegt auf einer größeren Leinwand im Maßstab des Standbilds
        int width = standWidth * tex.Width / stand.Width;
        int height = width * tex.Height / tex.Width;

        float rest = MathHelper.Clamp(tier.Glide / TileMap.WILD_STEP_SECONDS, 0f, 1f);
        float progress = 1f - rest;
        // Die Hufe aus AnimalFoot, rest ist der Teil des Schritts, der noch fehlt.
        var foot = AnimalFoot(tile, x, y);
        // Es wippt im Takt der Beine und nur, solange es Fahrt hat (Bär und Wolf schon im
        // Bild; das fliehende Reh trägt den Sprung im Bild - ein Wippen wäre Doppelarbeit).
        float bob = rest > 0f && !predatorGait && !(tier.Fleeing && tile.Food == FoodSource.Deer)
            ? MathF.Abs(MathF.Sin(Gait.Ease(progress) * MathF.PI * 2f * WALK_CYCLES_PER_STEP)) * 1.5f * cameraZoom * Gait.EaseSpeed(progress) : 0f;

        var target = new Rectangle((int)(foot.X - width / 2f), (int)(foot.Y - height - bob), width, height);
        if (!target.Intersects(screenBounds))
            return;
        // Schlagschatten (C7): am Boden unter den Hufen, er wippt nicht mit
        DrawCastShadow(spriteBatch, tex, new Rectangle(target.X, (int)(foot.Y - height), width, height),
                       tier.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, false);
        spriteBatch.Draw(tex, target, null, Color.White, 0f, Vector2.Zero,
                         tier.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        // C17: hover - dasselbe Bild additiv darüber (Alpha 0)
        if (hover)
            spriteBatch.Draw(tex, target, null, HoverLift, 0f, Vector2.Zero,
                             tier.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        // Lebensbalken eines verwundeten Raubtiers (RT) - über dem Standbild, er springt beim Angriff nicht mit
        int standHeight = standWidth * stand.Height / stand.Width;
        DrawPredatorHealth(spriteBatch, tile, new Rectangle((int)(foot.X - standWidth / 2f), (int)(foot.Y - standHeight - bob), standWidth, standHeight));
    }

    /// <summary>
    /// Welches Laufbild ein Tier zeigt, das noch glide Sekunden unterwegs ist:
    /// 0 bis 3 für Schritt, Stand, Gegenschritt, Stand, WALK_CYCLES_PER_STEP
    /// Durchgänge je Kachelschritt; -1, solange es steht.
    /// </summary>
    private int WalkPhase(float glide)
    {
        if (glide <= 0f) return -1;
        // Die Beine folgen der weich gegangenen Strecke, sonst rutschten sie beim Anfahren und Abbremsen.
        float gelaufen = Gait.Ease(1f - MathHelper.Clamp(glide / TileMap.WILD_STEP_SECONDS, 0f, 1f));
        return Math.Min((int)(gelaufen * WALK_CYCLES_PER_STEP * 4), WALK_CYCLES_PER_STEP * 4 - 1) % 4;
    }
}
