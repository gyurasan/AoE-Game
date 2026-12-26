using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // --- RT3 Bilder -------------------------------------------------------------------

    // Bären und Wölfe aus tools/bilder (Gruppen tiere, fleisch; Lauf- und Angriffsphasen aus
    // tieranim.py, Gruppe tieranim), nach rechts blickend. Ihre Breite als Anteil an der Kachel wie
    // bei den übrigen Tieren - ein Bär ist breiter als eine Kachel, ein Wolf so breit wie ein Reh
    private static readonly string[] BearAssets = { "Tiere/baer", "Tiere/baer2" };
    private static readonly string[] WolfAssets = { "Tiere/wolf", "Tiere/wolf2" };
    private const float BEAR_WIDTH = 1.3f;
    private const float WOLF_WIDTH = 1.0f;
    // Wüstentiere auf Ägypten (WT): das Krokodil ist lang und flach, die Schlange so breit wie ein Wolf
    private static readonly string[] CrocodileAssets = { "Tiere/krokodil", "Tiere/krokodil2" };
    private static readonly string[] SnakeAssets = { "Tiere/schlange", "Tiere/schlange2" };
    // Leopard (LE): Körperbau, Breite und Schritt wie der Wolf
    private static readonly string[] LeopardAssets = { "Tiere/leopard", "Tiere/leopard2" };
    private Texture2D[] _leopardSprites = Array.Empty<Texture2D>();
    private const float CROCODILE_WIDTH = 1.5f;
    private const float SNAKE_WIDTH = 1.0f;
    // Schrittlänge in Welteinheiten (wie Gait.VILLAGER_STRIDE): so weit kommt das Tier, während eine
    // Pfote am Boden steht - aus der Ausgabe von tieranim.py ("Schritt ... Bildbreiten" mal Bildbreite:
    // Bär 0,165 * 1,3 * 32, Wolf 0,177 bis 0,197 * 32). So rutschen die Pfoten nicht über das Gras
    private const float BEAR_STRIDE = 6.85f;
    private const float WOLF_STRIDE = 6.0f;
    // WT: Krokodil wie der Bär - tieranim.py meldet Schritt 90 px = 0,092 bis 0,094 Bildbreiten, mal
    // CROCODILE_WIDTH 1,5 mal Kachel 32. Schlange: ein Kriechzyklus (8 Bilder, 2 * Stride) schiebt die Welle
    // um eine Wellenlänge zurück - 0,7 Körperlängen (schlangenanim.json "welle") mal SNAKE_WIDTH 1,0 mal 32
    private const float CROCODILE_STRIDE = 4.5f;
    private const float SNAKE_STRIDE = 11.2f;
    // Wildschwein (F11): dasselbe Maß wie beim Bär - tieranim.py meldet Schritt 130 px bei
    // 900 px Figur (0,144 Bildbreiten) mal BOAR_WIDTH 0,85 mal Kachel 32
    private const float BOAR_STRIDE = 3.9f;
    // Rind (RI) und Leopard (LE), ebenso aus tieranim.py: Rind 0,115 mal CATTLE_WIDTH 1,3 mal 32,
    // Leopard 0,136 mal WOLF_WIDTH 1,0 mal 32
    private const float CATTLE_STRIDE = 4.8f;
    private const float LEOPARD_STRIDE = 4.4f;
    private Texture2D[] _bearSprites = Array.Empty<Texture2D>();
    private Texture2D[] _wolfSprites = Array.Empty<Texture2D>();
    private Texture2D _bearMeat;
    private Texture2D[] _crocodileSprites = Array.Empty<Texture2D>();
    private Texture2D[] _snakeSprites = Array.Empty<Texture2D>();
    private Texture2D _crocodileMeat;
    // Angriffsphasen je Standbild (Tiere/<name>_angriff1 bis _angriff8 aus tieranim.py), auf einer
    // größeren Leinwand im Maßstab des Standbilds - Sprung und Aufrichten ragen über es hinaus
    private readonly Dictionary<Texture2D, Texture2D[]> _animalAttack = new();
    private const int PREDATOR_ATTACK_FRAMES = 8;
    // So viele Sekunden vor dem nächsten Schlag holt ein Raubtier aus, wenn ein Opfer in Reichweite steht
    private const float PREDATOR_WINDUP_SECONDS = 0.3f;

    /// <summary>
    /// Lädt die Bilder der Raubtiere; LoadContent ruft es nach den Laufbildern der übrigen Tiere.
    /// Fehlt ein Bild, zeichnet das Spiel das Tier nicht bzw. ohne Lauf- oder Angriffsphasen.
    /// VERTRAG: _bearSprites = BearAssets.Select(LoadOptional).Where(t =&gt; t != null).ToArray(),
    /// _wolfSprites ebenso aus WolfAssets; _bearMeat = LoadOptional("Tiere/fleisch_baer"). Für jedes
    /// asset aus BearAssets und dann WolfAssets mit stand = LoadOptional(asset) nicht null: gibt es
    /// LoadOptional(asset + "_lauf" + i) für alle i von 1 bis Gait.WALK_FRAMES, dann
    /// _animalWalk[stand] = diese Bilder in dieser Reihenfolge; gibt es LoadOptional(asset +
    /// "_angriff" + i) für alle i von 1 bis PREDATOR_ATTACK_FRAMES, dann _animalAttack[stand] = diese.
    /// </summary>
    private void LoadPredatorSprites()
    {
        _bearSprites = BearAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _wolfSprites = WolfAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _bearMeat = LoadOptional("Tiere/fleisch_baer");
        _leopardSprites = LeopardAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        if (_leopardSprites.Length == 0)
            _leopardSprites = _wolfSprites;   // fehlen seine Bilder, das des Wolfs - sonst bisse er unsichtbar
        _crocodileSprites = CrocodileAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _snakeSprites = SnakeAssets.Select(LoadOptional).Where(t => t != null).ToArray();
        _crocodileMeat = LoadOptional("Tiere/fleisch_krokodil");
        // F11: Wildschweine gehen wie die Raubtiere in acht Phasen und greifen in acht an -
        // erst wenn alle acht Laufbilder da sind, verdrängen sie die alten zwei Laufbilder
        // (vierer-Eintrag aus LoadContent); fehlen sie, bleibt der alte Wechsel erhalten.
        foreach (string asset in BearAssets.Concat(WolfAssets).Concat(CrocodileAssets).Concat(SnakeAssets).Concat(BoarAssets).Concat(CattleAssets).Concat(LeopardAssets))
        {
            if (LoadOptional(asset) is not { } stand)
                continue;
            var lauf = Enumerable.Range(1, Gait.WALK_FRAMES).Select(i => LoadOptional(asset + "_lauf" + i)).ToArray();
            if (lauf.All(t => t != null))
                _animalWalk[stand] = lauf;
            var angriff = Enumerable.Range(1, PREDATOR_ATTACK_FRAMES).Select(i =>
                CattleAssets.Contains(asset) ? null : LoadOptional(asset + "_angriff" + i)).ToArray();   // Rinder greifen nie an
            if (angriff.All(t => t != null))
                _animalAttack[stand] = angriff;
        }
    }

    /// <summary>
    /// Welches Laufbild ein Raubtier zeigt (RT): die acht Phasen aus tieranim.py nach der weich
    /// gegangenen Strecke seines Schritts - so setzt es die Pfoten, ohne dass sie über den Boden
    /// rutschen; -1, solange es steht.
    /// VERTRAG: -1, wenn tile.Animal null ist oder Glide kleiner oder gleich 0. Sonst schritt =
    /// tileMap.TileSize * Länge von (FromX, FromY) (diagonal länger), gelaufen = Gait.Ease(1 -
    /// Glide / TileMap.WILD_STEP_SECONDS, auf 0 bis 1 begrenzt) * schritt; Ergebnis
    /// Gait.WalkFrame(gelaufen, Bär: BEAR_STRIDE, Wildschwein: BOAR_STRIDE, sonst WOLF_STRIDE,
    /// Gait.WALK_FRAMES).
    /// </summary>
    private int PredatorWalkFrame(Data.Tile tile)
    {
        var tier = tile.Animal;
        if (tier is null || tier.Glide <= 0f)
            return -1;
        float schritt = tileMap.TileSize * MathF.Sqrt(tier.FromX * tier.FromX + tier.FromY * tier.FromY);
        float gelaufen = Gait.Ease(1f - MathHelper.Clamp(tier.Glide / TileMap.WILD_STEP_SECONDS, 0f, 1f)) * schritt;
        float stride = tile.Food switch
        {
            FoodSource.Bear => BEAR_STRIDE,
            FoodSource.Crocodile => CROCODILE_STRIDE,
            FoodSource.Snake => SNAKE_STRIDE,
            FoodSource.Boar => BOAR_STRIDE,
            FoodSource.Cattle => CATTLE_STRIDE,
            FoodSource.Leopard => LEOPARD_STRIDE,
            _ => WOLF_STRIDE,
        };
        return Gait.WalkFrame(gelaufen, stride, Gait.WALK_FRAMES);
    }

    /// <summary>
    /// Welche Angriffsphase (0 bis 7) ein Raubtier zeigt, oder -1 für sein Stand- oder Laufbild.
    /// Die Phasen aus tieranim.py: der Wolf duckt sich (0, 1), springt (2), beißt zu (3), fasst
    /// nach (4) und nimmt zurück (5 bis 7); der Bär richtet sich auf (0, 1), hebt die Pranke (2),
    /// schlägt zu (3, 4) und nimmt zurück. Wie bei den Soldaten (AttackTimeline) trifft der Biss
    /// genau mit dem Schlag (TileMap.UpdatePredators): danach laufen die Phasen 3 bis 7 über
    /// PREDATOR_STRIKE_SECONDS ab; steht ein Opfer in Reichweite (Engaged), holt das Tier in den
    /// letzten PREDATOR_WINDUP_SECONDS vor dem nächsten Schlag mit 0 bis 2 aus. Den ersten Schlag
    /// gegen jemanden, der eben herankommt, führt es ohne Ausholen.
    /// VERTRAG: tier.Strike größer 0: t = 1 - Strike / TileMap.PREDATOR_STRIKE_SECONDS auf 0 bis 1
    /// begrenzt, Phase 3 + Math.Min(4, (int)(t * 5)). Sonst, wenn tier.Engaged, Glide gleich 0 und
    /// AttackCooldown größer 0 und kleiner PREDATOR_WINDUP_SECONDS: w = 1 - AttackCooldown /
    /// PREDATOR_WINDUP_SECONDS, Phase Math.Min(2, (int)(w * 3)). Sonst -1.
    /// </summary>
    private int PredatorAttackFrame(WildAnimal tier)
    {
        if (tier.Strike > 0f)
        {
            float t = Math.Clamp(1f - tier.Strike / TileMap.PREDATOR_STRIKE_SECONDS, 0f, 1f);
            return 3 + Math.Min(4, (int)(t * 5));
        }
        if (tier.Engaged && tier.Glide == 0f && tier.AttackCooldown > 0f && tier.AttackCooldown < PREDATOR_WINDUP_SECONDS)
        {
            float w = 1f - tier.AttackCooldown / PREDATOR_WINDUP_SECONDS;
            return Math.Min(2, (int)(w * 3));
        }
        return -1;
    }

    /// <summary>
    /// Ein erlegter Wolf, der zu Boden sinkt und verblasst: sein Bild, wo seine Pfoten standen
    /// (Weltpixel), seine Kachel, Blickrichtung, Breite in Weltpixeln und Alter in Sekunden.
    /// </summary>
    private struct FallenAnimal
    {
        public Texture2D Sprite;
        public Vector2 Foot;
        public int X, Y;
        public bool FacingLeft;
        public float Width;
        public float Age;
    }
    private readonly List<FallenAnimal> _fallen = new();
    /// <summary>Sekunden, in denen ein erlegter Wolf zu Boden sinkt, und danach, bis er verblasst ist.</summary>
    private const float FALL_SECONDS = 0.4f;
    private const float FADE_SECONDS = 1.2f;

    /// <summary>
    /// Ein Wolf ist eben auf (x, y) erlegt worden - er soll nicht einfach verschwinden.
    /// VERTRAG: nichts, wenn animal null oder _wolfSprites leer ist. Sonst _fallen.Add(new
    /// FallenAnimal { Sprite = _wolfSprites[animal.Look % _wolfSprites.Length], Foot = PreyCenter(x, y)
    /// + new Vector2(0, tileMap.TileSize / 4f), X = x, Y = y, FacingLeft = animal.FacingLeft,
    /// Width = WOLF_WIDTH * tileMap.TileSize, Age = 0f }).
    /// </summary>
    private void AddFallen(FoodSource kind, int x, int y, WildAnimal animal)
    {
        // WT: die Schlange sinkt mit ihrem eigenen Bild und ihrer Breite, sonst wie der Wolf.
        Texture2D[] sprites = kind switch
        {
            FoodSource.Snake => _snakeSprites,
            FoodSource.Leopard => _leopardSprites,
            _ => _wolfSprites,
        };
        if (animal is null || sprites.Length == 0)
            return;
        _fallen.Add(new FallenAnimal
        {
            Sprite = sprites[animal.Look % sprites.Length],
            Foot = sim.PreyCenter(x, y) + new Vector2(0, tileMap.TileSize / 4f),
            X = x,
            Y = y,
            FacingLeft = animal.FacingLeft,
            Width = (kind == FoodSource.Snake ? SNAKE_WIDTH : WOLF_WIDTH) * tileMap.TileSize,
            Age = 0f
        });
    }

    /// <summary>
    /// Die erlegten Wölfe altern; UpdateUnits ruft es direkt nach UpdatePredators.
    /// VERTRAG: für jeden Eintrag von _fallen Age += dt (es ist ein struct: den Eintrag per Index
    /// lesen, ändern und zurückschreiben); danach alle mit Age größer oder gleich
    /// FALL_SECONDS + FADE_SECONDS aus _fallen entfernen.
    /// </summary>
    internal void UpdateFallen(float dt)
    {
        for (int i = 0; i < _fallen.Count; i++)
        {
            var f = _fallen[i];
            f.Age += dt;
            _fallen[i] = f;
        }
        _fallen.RemoveAll(f => f.Age >= FALL_SECONDS + FADE_SECONDS);
    }

    /// <summary>
    /// Zeichnet die erlegten Wölfe, die Spieler 0 gerade sieht: sie sinken in FALL_SECONDS zu
    /// Boden (werden flacher, neigen sich und dunkeln nach) und verblassen dann in FADE_SECONDS.
    /// Draw ruft es direkt nach DrawTileMap - sie liegen am Boden, ohne Schlagschatten.
    /// VERTRAG: für jedes f aus _fallen mit tileMap.IsTileVisible(f.X, f.Y, 0):
    /// sink = Math.Min(1f, f.Age / FALL_SECONDS); alpha = 1f - Math.Clamp((f.Age - FALL_SECONDS) /
    /// FADE_SECONDS, 0f, 1f); foot = WorldToScreen(f.Foot); width = f.Width * cameraZoom; height =
    /// width * f.Sprite.Height / f.Sprite.Width * (1f - 0.55f * sink); shade = 1f - 0.35f * sink;
    /// spriteBatch.Draw(f.Sprite, new Rectangle((int)foot.X, (int)foot.Y, (int)width, (int)height),
    /// null, new Color(shade, shade, shade) * alpha, 0.35f * sink * (f.FacingLeft ? -1f : 1f),
    /// new Vector2(f.Sprite.Width / 2f, f.Sprite.Height), f.FacingLeft ?
    /// SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f) - der Ursprung unten in der Mitte
    /// des Bilds liegt auf foot.
    /// </summary>
    private void DrawFallen(SpriteBatch spriteBatch)
    {
        foreach (var f in _fallen)
        {
            if (!tileMap.IsTileVisible(f.X, f.Y, 0))
                continue;
            float sink = Math.Min(1f, f.Age / FALL_SECONDS);
            float alpha = 1f - Math.Clamp((f.Age - FALL_SECONDS) / FADE_SECONDS, 0f, 1f);
            Vector2 foot = WorldToScreen(f.Foot);
            float width = f.Width * cameraZoom;
            float height = width * f.Sprite.Height / f.Sprite.Width * (1f - 0.55f * sink);
            float shade = 1f - 0.35f * sink;
            spriteBatch.Draw(f.Sprite, new Rectangle((int)foot.X, (int)foot.Y, (int)width, (int)height),
                null, new Color(shade, shade, shade) * alpha, 0.35f * sink * (f.FacingLeft ? -1f : 1f),
                new Vector2(f.Sprite.Width / 2f, f.Sprite.Height),
                f.FacingLeft ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }
    }

    /// <summary>
    /// Lebensbalken über einem verwundeten Raubtier, wie bei den Einheiten, aber rot - es ist
    /// keine eigene Figur. DrawAnimal ruft es am Ende mit dem Zielrechteck des Tierbilds.
    /// VERTRAG: nichts, wenn tile.Food.MustBeKilled() nicht gilt, tile.Animal null ist, Slaughtered
    /// gilt, Health kleiner oder gleich 0 ist oder Health mindestens tileMap.PredatorMaxHealth(tile.Food).
    /// Sonst barHeight = Math.Max(3, (int)(3 * cameraZoom)); barWidth = Math.Max(8, target.Width / 2);
    /// bar = new Rectangle(target.Center.X - barWidth / 2, target.Y - barHeight - 2, barWidth,
    /// barHeight); spriteBatch.Draw(px, bar, new Color(20, 20, 20)); dann der Anteil Health /
    /// (float)PredatorMaxHealth als Rechteck von bar.X mit Breite (int)(barWidth * Anteil) und Höhe
    /// barHeight in new Color(200, 50, 40).
    /// </summary>
    private void DrawPredatorHealth(SpriteBatch spriteBatch, Data.Tile tile, Rectangle target)
    {
        if (!tile.Food.MustBeKilled()   // F11: auch verwundete Rehe und Wildschweine zeigen den Balken
            || tile.Animal is null
            || tile.Animal.Slaughtered
            || tile.Animal.Health <= 0
            || tile.Animal.Health >= tileMap.PredatorMaxHealth(tile.Food))
            return;
        int barHeight = Math.Max(3, (int)(3 * cameraZoom));
        int barWidth = Math.Max(8, target.Width / 2);
        Rectangle bar = new(target.Center.X - barWidth / 2, target.Y - barHeight - 2, barWidth, barHeight);
        spriteBatch.Draw(px, bar, new Color(20, 20, 20));
        float anteil = tile.Animal.Health / (float)tileMap.PredatorMaxHealth(tile.Food);
        spriteBatch.Draw(px, new Rectangle(bar.X, bar.Y, (int)(barWidth * anteil), barHeight), new Color(200, 50, 40));
    }
}
