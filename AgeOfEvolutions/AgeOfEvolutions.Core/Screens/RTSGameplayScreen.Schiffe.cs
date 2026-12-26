using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Simulation;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    private readonly Dictionary<(UnitType Unit, int Owner), Texture2D> _shipSprites = new();

    /// <summary>Lädt die Schiffsbilder je Spielerfarbe; fehlt eines, zeichnet DrawShip einen
    /// einfachen Rumpf mit Segel.</summary>
    private void LoadShipSprites()
    {
        foreach (var (owner, colour) in new[] { (0, "_blau"), (1, "_rot") })
            foreach (var (unit, asset, _, _) in GameSimulation.ShipSprites)
                if (LoadOptional(asset + colour) is { } tex)
                    _shipSprites[(unit, owner)] = tex;
    }

    // --- Zeichnen -------------------------------------------------------------------------

    /// <summary>
    /// Ein Schiff in der Tiefenschicht: das Bild so lang wie ShipLength, der Kiel unter der
    /// Wasserlinie abgeschnitten, schaukelnd; nach links gespiegelt, wenn es nach links fährt.
    /// Ohne Bild ein brauner Rumpf mit hellem Segel in der Spielerfarbe.
    /// </summary>
    private void DrawShip(SpriteBatch spriteBatch, Unit unit, Vector2 screenPos, bool hover)
    {
        float phase = (unit.Id.GetHashCode() & 255) * 0.05f;
        float bob = MathF.Sin(animationTime * 1.7f + phase);
        float tilt = MathF.Sin(animationTime * 1.3f + phase * 1.7f) * 0.03f;
        bool left = _unitMotion.TryGetValue(unit, out var motion) && motion.FacingLeft;
        float length = GameSimulation.ShipLength(unit.Type);
        var keel = screenPos + new Vector2(0f, (GameSimulation.SHIP_DRAFT + bob * 1.2f) * cameraZoom);

        // Bugwelle: zwei helle Striche am Rumpf, solange es fährt
        if (unit.Path.Count > 0)
        {
            int foam = Math.Max(1, (int)(2 * cameraZoom));
            float half = length * 0.5f * cameraZoom;
            spriteBatch.Draw(px, new Rectangle((int)(keel.X - half), (int)keel.Y - foam, (int)(half * 2), foam), Color.White * 0.35f);
        }

        if (_shipSprites.TryGetValue((unit.Type, unit.OwnerId), out var tex))
        {
            int visible = (int)(tex.Height * GameSimulation.SHIP_ABOVE_WATER);
            var source = new Rectangle(0, 0, tex.Width, visible);
            var origin = new Vector2(tex.Width / 2f, visible);
            float scale = length * cameraZoom / tex.Width;
            var flip = left ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            spriteBatch.Draw(tex, keel, source, Color.White, tilt, origin, scale, flip, 0f);
            if (hover)
                spriteBatch.Draw(tex, keel, source, HoverLift, tilt, origin, scale, flip, 0f);
            return;
        }

        // Ersatz ohne Bild: Rumpf, Mast, Segel
        float w = length * cameraZoom, h = length * 0.18f * cameraZoom;
        var hull = new Rectangle((int)(keel.X - w / 2), (int)(keel.Y - h), (int)w, (int)h);
        spriteBatch.Draw(px, hull, hover ? new Color(150, 100, 60) : new Color(110, 70, 40));
        var sailColor = Data.PlayerColours.Of(players[unit.OwnerId].Colour);
        float sh = length * 0.45f * cameraZoom, sw = length * 0.4f * cameraZoom;
        spriteBatch.Draw(px, new Rectangle((int)(keel.X - 1), (int)(hull.Y - sh - 4 * cameraZoom), Math.Max(1, (int)(2 * cameraZoom)), (int)(sh + 4 * cameraZoom)), new Color(70, 45, 25));
        spriteBatch.Draw(px, new Rectangle((int)(keel.X - sw / 2), (int)(hull.Y - sh), (int)sw, (int)(sh * 0.8f)), sailColor);
    }
}
