using System;
using System.Collections.Generic;
using AgeOfEvolutions.Core.Data;
using AgeOfEvolutions.Core.Localization;
using HealRules = AoE.Core.Combat.HealRules;
using Resource = AoE.Core.Entities.Resource;

namespace AgeOfEvolutions.Core.Simulation;

/// <summary>Womit sich Verbündete helfen (docs/Plan-Koop.md): heilen, reparieren und Rohstoffe schicken.</summary>
public sealed partial class GameSimulation
{
    /// <summary>Ob dieser Mönch diese Einheit jetzt heilen kann, auch die eines Verbündeten.</summary>
    internal bool CanHeal(Unit monk, Unit patient)
        => HealRules.CanHeal(monk.Core, patient.Core, Allied(monk.OwnerId, patient.OwnerId));

    /// <summary>
    /// Schickt einem Verbündeten Rohstoffe, ohne Abzug und ohne Weg. Abgelehnt wird es, wenn er nicht (mehr) mitspielt, man
    /// selbst oder ein Gegner ist, oder wenn der Vorrat nicht reicht - dann sagt eine Meldung, was fehlt.
    /// </summary>
    internal bool SendResources(int owner, int to, Resource good, int amount)
    {
        if (amount <= 0 || !Enum.IsDefined(good) || owner == to || (uint)to >= (uint)players.Length
            || !Allied(owner, to) || players[to].Defeated)
            return false;
        var from = players[owner];
        var parcel = new Dictionary<Resource, int> { [good] = amount };
        if (!from.Resources.PayCost(parcel))
        {
            Notify(owner, Lang.F("Zum Schicken fehlen: {0}", MissingText(from, parcel)));
            return false;
        }
        players[to].Resources.Add(good, amount);
        Notify(owner, Lang.F("{1} {2} an {0} geschickt", players[to].Name, amount, ResourceName(good)));
        Notify(to, Lang.F("{0} schickt dir {1} {2}", from.Name, amount, ResourceName(good)));
        return true;
    }
}
