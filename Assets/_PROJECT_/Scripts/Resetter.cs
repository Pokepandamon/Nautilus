
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Resetter : MonoBehaviour
{
    // Fields
    [SerializeField] private VillageState _villageState;
    [SerializeField] private SubUpgrades _subUpgrades;
    
    // Properties
    
    // Events / Delegates
    
    // Monobehaviour Methods (Awake, Start, Update, ...)
    
    void Awake()
    {
        _villageState.TimesVisited = 0;
        _villageState.S1BUpgradeGiven = false;
        _subUpgrades.Speed = 0;
        _subUpgrades.Stealth = 0;
        _subUpgrades.Harpoon = 0;
        _subUpgrades.Oxygen = 0;
        _subUpgrades.Reflector = 0;
    }
    
    // Public Methods
    
    // Private Methods
    
}
