using System;
using UnityEngine;

[CreateAssetMenu(fileName = "SubUpgrades", menuName = "Scriptable Objects/SubUpgrades")]
public class SubUpgrades : ScriptableObject
{
    // Fields

    public int Speed;
    public int Stealth;
    public int Harpoon;
    [Min(0)] public int Oxygen;
    [Min(0)] public int Reflector;
    [Min(0)] public int ReflectorCost = 40;

    [SerializeField, Min(1)] private int _baseOxygenSeconds = 90;
    [SerializeField] private OxygenTier[] _oxygenTiers =
    {
        new OxygenTier { CapacitySeconds = 120, Cost = 5 },
        new OxygenTier { CapacitySeconds = 180, Cost = 12 },
        new OxygenTier { CapacitySeconds = 300, Cost = 25 },
        new OxygenTier { CapacitySeconds = 440, Cost = 35 },
        new OxygenTier { CapacitySeconds = 600, Cost = 50 },
        new OxygenTier { CapacitySeconds = 800, Cost = 75 },
        new OxygenTier { CapacitySeconds = 1000, Cost = 100},
        new OxygenTier { CapacitySeconds = 1500, Cost = 200 }
    };

    // Properties

    public int OxygenCapacitySeconds
    {
        get
        {
            int level = Mathf.Clamp(Oxygen, 0, _oxygenTiers.Length);
            return level == 0 ? _baseOxygenSeconds : _oxygenTiers[level - 1].CapacitySeconds;
        }
    }

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)

    // Public Methods

    public bool TryGetNextOxygenTier(out OxygenTier tier)
    {
        int level = Mathf.Max(0, Oxygen);
        if (level < _oxygenTiers.Length)
        {
            tier = _oxygenTiers[level];
            return true;
        }

        tier = default;
        return false;
    }

    // Private Methods

    // Types

    [Serializable]
    public struct OxygenTier
    {
        [Min(1)] public int CapacitySeconds;
        [Min(0)] public int Cost;
    }
}
