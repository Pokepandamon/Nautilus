using UnityEngine; 
using System.Collections.Generic; 

public class SubStats : MonoBehaviour 
{
    // Fields

    [SerializeField] private SubUpgrades _subUpgrades;

    [SerializeField] private List<int> speedUpgradeCosts = new List<int> {6 , 40}; // made a list with the cost of upgrade lvl 1, 2 etc
    [SerializeField] private List<int> stealthUpgradeCosts = new List<int> {15, 60};
    [SerializeField] private List<int> harpoonUpgradeCosts = new List<int> {10, 50};
    [SerializeField] private AudioClip _successClip;
    [SerializeField] private AudioClip _failureClip;
    
    private AudioSource _source;

    // Properties

    // The fish and submarine read these values from the shared SubUpgrades asset.
    // Keeping the village UI on the same asset makes purchased upgrades apply in
    // Master Map after leaving the village scene.
    public int SpeedLevel => _subUpgrades.Speed;
    public int StealthLevel => _subUpgrades.Stealth;
    public int HarpoonLevel => _subUpgrades.Harpoon;
    public int OxygenLevel => _subUpgrades.Oxygen;
    public int OxygenCapacitySeconds => _subUpgrades.OxygenCapacitySeconds;

    public List<int> SpeedUpgradeCosts => speedUpgradeCosts;
    public List<int> StealthUpgradeCosts => stealthUpgradeCosts;
    public List<int> HarpoonUpgradeCosts => harpoonUpgradeCosts;

    public float currentSpeed => _subUpgrades.Speed;
    public float currentSleath => _subUpgrades.Stealth;
    public float currentHarpoon => _subUpgrades.Harpoon;

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        _source = GetComponent<AudioSource>();
    }

    // Public Methods

    public bool TryGetNextOxygenTier(out SubUpgrades.OxygenTier tier)
    {
        return _subUpgrades.TryGetNextOxygenTier(out tier);
    }

    public void UpgradeOxygen()
    {
        InventoryManager inventory = InventoryManager.instance;
        if (inventory == null || !TryGetNextOxygenTier(out var tier) || inventory.playerCoins < tier.Cost)
        {
            _source.PlayOneShot(_failureClip);
            return;
        }

        inventory.playerCoins -= tier.Cost;
        _source.PlayOneShot(_successClip);
        _subUpgrades.Oxygen++;
        inventory.UpdateCoins(inventory.playerCoins);
        if (VillageUIManager.instance != null)
        {
            VillageUIManager.instance.UpdateUpgradeCosts();
        }
    }

    public void UpgradeSpeed(){
        if(_subUpgrades.Speed >= speedUpgradeCosts.Count){
            Debug.Log("Speed is maxed out");
            return;
        }
        int costToUpgrade = speedUpgradeCosts[_subUpgrades.Speed];

        if(InventoryManager.instance.playerCoins >= costToUpgrade){
            InventoryManager.instance.playerCoins -= costToUpgrade;
            InventoryManager.instance.UpdateCoins(InventoryManager.instance.playerCoins);
            _subUpgrades.Speed++;
            Debug.Log($"Speed is now Level {_subUpgrades.Speed}");
            _source.PlayOneShot(_successClip);

            if(VillageUIManager.instance != null){
                VillageUIManager.instance.UpdateUpgradeCosts();
            }
        }else{
            Debug.Log($"Not enough coins");
            _source.PlayOneShot(_failureClip);
        }
    }

    public void UpgradeStealth(){
        if(_subUpgrades.Stealth >= stealthUpgradeCosts.Count){
            Debug.Log("Stealth is maxed out");
            return;
        }
        int costToUpgrade = stealthUpgradeCosts[_subUpgrades.Stealth];

        if(InventoryManager.instance.playerCoins >= costToUpgrade){
            InventoryManager.instance.playerCoins -= costToUpgrade;
            InventoryManager.instance.UpdateCoins(InventoryManager.instance.playerCoins);
            _subUpgrades.Stealth++;
            Debug.Log($"Stealth is now Level {_subUpgrades.Stealth}");
            _source.PlayOneShot(_successClip);

            if(VillageUIManager.instance != null){
                VillageUIManager.instance.UpdateUpgradeCosts();
            }
        }else{
            Debug.Log($"Not enough coins");
            _source.PlayOneShot(_failureClip);
        }
    }

    public void UpgradeHarpoon(){
        if(_subUpgrades.Harpoon >= harpoonUpgradeCosts.Count){
            Debug.Log("Harpoon is maxed out");
            return;
        }
        int costToUpgrade = harpoonUpgradeCosts[_subUpgrades.Harpoon];

        if(InventoryManager.instance.playerCoins >= costToUpgrade){
            InventoryManager.instance.playerCoins -= costToUpgrade;
            InventoryManager.instance.UpdateCoins(InventoryManager.instance.playerCoins);
            _subUpgrades.Harpoon++;
            Debug.Log($"Harpoon is now Level {_subUpgrades.Harpoon}");
            _source.PlayOneShot(_successClip);

            if(VillageUIManager.instance != null){
                VillageUIManager.instance.UpdateUpgradeCosts();
            }
        }else{
            Debug.Log($"Not enough coins");
            _source.PlayOneShot(_failureClip);
        }
    }

    // Private Methods

}
