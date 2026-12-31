using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Resource = AoE.Core.Entities.Resource;
using AoE.Core.Economy;

namespace AgeOfEvolutions.Core.Data;

/// <summary>
/// Represents the player's state in the game
/// </summary>
public class Player
{
    /// <summary>So viele Spieler kann ein Spiel höchstens haben.</summary>
    public const int MAX_PLAYERS = 8;

    public int Id { get; set; }

    /// <summary>Nummer der Farbe (<see cref="PlayerColours"/>). Online ist man in der eigenen Welt immer Spieler 0, behält aber die Farbe, die alle sehen.</summary>
    public int Colour { get; set; }

    /// <summary>Wer dieselbe Nummer hat, ist verbündet (<see cref="Simulation.GameSimulation.Allied"/>). Vorgabe: jeder für sich.</summary>
    public int Team { get; set; }

    public string Name { get; set; }
    public string Civilization { get; set; }

    /// <summary>Ausgeschieden (RTSGameplayScreen.CheckDefeat): er hat nichts mehr und schaut nur noch zu.</summary>
    public bool Defeated { get; set; }
    
    // Ressourcen: eine ResourcePool aus AoE.Core statt eines eigenen Dictionary.
    // Startkapital und Verrechnung kommen damit aus der getesteten Kernbibliothek;
    // das Niveau (Arm/Normal/Reich) ist die Menü-Option „Startkapital".
    public ResourcePool Resources { get; }
    
    // Population
    public int Population { get; set; }
    // Bevölkerungsgrenze: rechnet RTSGameplayScreen.UpdatePopulationLimits aus
    // den Gebäuden des Spielers (Stadtzentrum und Haus je 5, höchstens 200)
    public int PopulationLimit { get; set; }
    /// <summary>Belegte Plätze — Summe über die Einheiten, Belagerungsgeräte
    /// zählen mehrere (F15, Regel in AoE.Core.Combat.SiegeRules.Slots).</summary>
    public int PopulationCount { get; set; }
    
    // Civilization bonus
    public string CivilizationBonus { get; set; }
    
    // Town center location
    public Vector2 TownCenterPosition { get; set; }
    
    // Zeitalter und Aufstieg - Regeln und Ablauf aus AoE.Core (AgeRules, AgeProgress)
    public AgeProgress Ages { get; } = new AgeProgress();

    // Forschungen (P2): was erforscht ist und was gerade läuft - Regeln und Wirkung aus
    // AoE.Core (TechRules, TechProgress, TechEffects)
    public TechProgress Techs { get; } = new TechProgress();
    
    // Units owned
    public List<Unit> Units { get; set; } = new List<Unit>();
    
    // Buildings owned
    public List<Building> Buildings { get; set; } = new List<Building>();
    
    // Constructor
    public Player(int id, string name, string civilization,
                  AoE.Core.Economy.StartingCapital capital = AoE.Core.Economy.StartingCapital.Normal)
    {
        Id = id;
        Colour = id;
        Team = id;
        Name = name;
        Civilization = civilization;

        // Startkapital nach der gewählten Stufe (Menü-Option „Startkapital"):
        // ResourcePool.Add addiert und ueberschreibt nicht, also kommt der
        // Wert direkt aus dem Konstruktor, nichts nachlegen.
        var start = AoE.Core.Economy.StartingCapitalRules.Values(capital);
        Resources = new ResourcePool(start.Food, start.Wood, start.Gold, start.Stone);
        
        // Setup civilization
        SetupCivilization();
    }
    
    private void SetupCivilization()
    {
        switch (Civilization.ToLower())
        {
            case "briten":
                CivilizationBonus = "Langbogen 25% schneller";
                Resources.Add(Resource.Wood, 50);
                break;
            case "franken":
                CivilizationBonus = "Kavallerie 15% schneller";
                break;
            case "mongolen":
                CivilizationBonus = "Ritter 20% günstiger";
                break;
            case "azteken":
                CivilizationBonus = "Dorfbewohner sammeln +15% schneller";
                break;
            default:
                CivilizationBonus = "Kein spezieller Bonus";
                break;
        }
    }
    
    // Resource management
    public bool HasResources(Dictionary<Resource, int> costs)
        => Resources.HasEnough(costs);
    
    /// <summary>
    /// Bucht die Kosten ab. Gibt false zurueck, wenn das Guthaben nicht reicht -
    /// anders als zuvor kann der Kontostand damit nicht mehr negativ werden.
    /// </summary>
    public bool PayResources(Dictionary<Resource, int> costs)
        => Resources.PayCost(costs);
    
    // Population management
    public bool CanSpawnUnit()
    {
        return PopulationCount < PopulationLimit;
    }
    
    public void AddUnit(Unit unit)
    {
        PopulationCount += CoreUnits.PopulationSlots(unit.Type);   // F15: Geräte belegen mehrere Plätze
        Units.Add(unit);
    }

    public void RemoveUnit(Unit unit)
    {
        PopulationCount = Math.Max(0, PopulationCount - CoreUnits.PopulationSlots(unit.Type));
        Units.Remove(unit);
    }
}
