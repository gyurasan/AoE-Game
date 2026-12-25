using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework.Graphics;
using AoE.Core.World;

namespace AgeOfEvolutions.Core.Screens;

// Ägyptische Kleidung der Menschen (Nutzer 2026-12-22: „die gebäude sind zwar egyptisch aber die Soldaten und
// dorfbewohner sehen nicht so aus. Diese müssen wir wohl für die Karte neue generieren“): auf der Ägypten-Karte
// trägt jede Figur ihren Bildsatz unter Einheiten/aegypten/ (EgyptClothes.EgyptAsset) - je Figur ganz oder gar
// nicht wie die Winterkleidung (WinterClothes.CompleteSet), sonst bleibt sie europäisch. Belagerungswaffen und
// Schiffe haben keinen ägyptischen Satz.
public partial class RTSGameplayScreen
{
    /// <summary>
    /// Tauscht auf der Ägypten-Karte die Bilder der Menschen gegen ihren ägyptischen Satz.
    /// VERTRAG:
    /// - nur bei _mapStyle == Data.MapStyle.Egypten, sonst ändert sich nichts;
    /// - Figuren: Dorfbewohner je Schlüssel (Age, Owner) in _villagerSprites mit Standbild, Gehbildern
    ///   (_villagerWalk, falls da) und allen Arbeitsbildern (_villagerWork mit demselben Age und Owner);
    ///   Soldat je Schlüssel in _unitSprites mit Standbild, Gehbildern (_unitWalk) und Schlagbildern (_unitAttack),
    ///   jeweils falls da; Mönch mit Reliquie je Owner in _relicMonk mit Stand und Walk;
    /// - Dress(Figur) liefert einen Satz (europäisch → ägyptisch) nur, wenn jedes Bild der Figur ein ägyptisches
    ///   gleicher Größe hat; dann ersetzt er die Bilder dieser Figur überall (Standbild per set[stand], die Arrays
    ///   als neue Arrays über Swap), und die Figur zählt; sonst bleibt sie, wie sie ist;
    /// - die Schlüssel vorher mit ToList() kopieren (die Wörterbücher ändern sich beim Tauschen);
    /// - am Ende, wenn mindestens eine Figur getauscht wurde: Diagnostics.GameLog.Info($"Ägyptische Kleidung: {figures} Figuren").
    /// </summary>
    private void LoadEgyptClothes()
    {
        if (_mapStyle != Data.MapStyle.Egypten)
            return;
        var cache = new Dictionary<string, Texture2D>();
        // Das ägyptische Bild zu einem geladenen Figurenbild: still geladen (kein „Asset fehlt“), je Name einmal
        Texture2D Egypt(Texture2D european)
        {
            if (!_assetOf.TryGetValue(european, out var asset) || EgyptClothes.EgyptAsset(asset) is not { } name)
                return null;
            if (!cache.TryGetValue(name, out var tex))
            {
                cache[name] = tex = LoadQuiet(name);
                if (tex != null)
                    _assetOf[tex] = name;
            }
            return tex;
        }
        Dictionary<Texture2D, Texture2D> Dress(IEnumerable<Texture2D> figure)
            => WinterClothes.CompleteSet(figure, Egypt, t => (t.Width, t.Height));
        Texture2D[] Swap(Texture2D[] frames, Dictionary<Texture2D, Texture2D> set)
            => frames.Select(f => f != null && set.TryGetValue(f, out var e) ? e : f).ToArray();
        int figures = 0;

        // HIER 1: Dorfbewohner

        // HIER 2: Soldaten

        // HIER 3: Mönch mit Reliquie

        if (figures > 0)
            Diagnostics.GameLog.Info($"Ägyptische Kleidung: {figures} Figuren");
    }
}
