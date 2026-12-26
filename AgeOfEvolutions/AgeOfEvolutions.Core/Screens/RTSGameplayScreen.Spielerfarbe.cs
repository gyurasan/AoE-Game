using System;
using System.Collections.Generic;
using System.Linq;
using AgeOfEvolutions.Core.Data;
using Microsoft.Xna.Framework.Graphics;

namespace AgeOfEvolutions.Core.Screens;

public partial class RTSGameplayScreen
{
    // Tauscht die Teamfarbe der blauen Bilder (Effects/Spielerfarbe.fx); null: alle ab Spieler 2 bleiben blau
    private Effect _teamEffect;

    // Wessen Farbe der offene Batch gerade zeichnet: 0 = Bilder, wie sie sind
    private int _teamDrawn;

    /// <summary>
    /// Spieler mit einer Farbe ab <see cref="PlayerColours.FIRST_RECOLOURED"/> zeichnen mit den blauen Bildern.
    /// Nach allen Bildern aufrufen, vor der Winter- und Landeskleidung - die sucht zu jedem Bild ihres.
    /// </summary>
    private void ShareBlueSprites()
    {
        void Share<TKey, T>(Dictionary<TKey, T> sprites, Func<TKey, int> ownerOf, Func<TKey, int, TKey> forOwner)
        {
            var painted = sprites.ToList();
            for (int owner = 0; owner < players.Length; owner++)
            {
                int source = players[owner].Colour == 1 ? 1 : 0;   // Rot hat eigene Bilder
                if (source == owner)
                    continue;
                foreach (var (key, sprite) in painted)
                    if (ownerOf(key) == source)
                        sprites[forOwner(key, owner)] = sprite;
            }
        }
        Share(_villagerSprites, k => k.Owner, (k, o) => (k.Age, o));
        Share(_villagerWalk, k => k.Owner, (k, o) => (k.Age, o));
        Share(_villagerWork, k => k.Owner, (k, o) => (k.Age, o, k.Work));
        Share(_unitSprites, k => k.Owner, (k, o) => (k.Unit, k.Stage, o));
        Share(_unitWalk, k => k.Owner, (k, o) => (k.Unit, k.Stage, o));
        Share(_unitAttack, k => k.Owner, (k, o) => (k.Unit, k.Stage, o));
        Share(_buildingSprites, k => k.Owner, (k, o) => (k.Type, k.Age, o));
        Share(_millBare, k => k.Owner, (k, o) => (k.Age, o));
        Share(_shipSprites, k => k.Owner, (k, o) => (k.Unit, o));
        Share(_siegeSprites, k => k.Owner, (k, o) => (k.Unit, o));
        Share(_siegeAttack, k => k.Owner, (k, o) => (k.Unit, o));
        Share(_trebuchetPacked, k => k, (_, o) => o);
        Share(_relicMonk, k => k, (_, o) => o);
    }

    private const int NO_COLOUR = -1;

    /// <summary>
    /// Was danach in den offenen Batch kommt, trägt die Farbe von <paramref name="owner"/>. Der Batch wechselt nur,
    /// wenn die Farbe wechselt - bei Blau und Rot nie. Am Ende <c>DrawInColourOf(spriteBatch, NO_COLOUR)</c>.
    /// </summary>
    private void DrawInColourOf(SpriteBatch spriteBatch, int owner)
    {
        int colour = owner == NO_COLOUR ? 0 : players[owner].Colour;
        int team = _teamEffect != null && colour >= PlayerColours.FIRST_RECOLOURED ? colour : 0;
        if (team == _teamDrawn)
            return;
        spriteBatch.End();
        _teamDrawn = team;
        if (team == 0)
        {
            spriteBatch.Begin();
            return;
        }
        _teamEffect.Parameters["Recolour"].SetValue(PlayerColours.Recolour(team));
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, null, null, null, _teamEffect);
    }
}
