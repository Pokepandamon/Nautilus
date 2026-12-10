using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;

public class InventoryManager : MonoBehaviour
{
    // Fields

    [SerializeField] private PreviousFish _previousFish;
    public static InventoryManager instance;

    public List<InventoryItem> fishBag = new List<InventoryItem>();
    public int maxBagCapacity = 5;
    public int playerCoins = 0;

    private String[] _cheatCode =
    {
        "upArrow", "upArrow", "downArrow", "downArrow", "leftArrow", "rightArrow", "leftArrow", "rightArrow", "b", "a" 
    };

    private IDisposable eventListener;
    private float _lastCheatInput = 0f;
    private int _currentCheatIndex = 0;

    // Properties

    public int FishCount
    {
        get
        {
            int total = 0;

            foreach (InventoryItem item in fishBag)
            {
                total += item.stackCount;
            }

            return total;
        }
    }

    public bool IsFishBagFull => FishCount >= maxBagCapacity;

    // Events / Delegates

    public static event Action OnInventoryChange;

    // Monobehaviour Methods (Awake, Start, Update, ...)

    void OnEnable()
    {
        eventListener = InputSystem.onAnyButtonPress.Call(OnButtonPressed);
    }

    void OnDisable()
    {
        eventListener?.Dispose();
    }

    public void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        _previousFish.lastFishCaught.RemoveRange(0, _previousFish.lastFishCaught.Count);
    }

    private void Update()
    {
        if (_currentCheatIndex > 0 && Time.time - _lastCheatInput > 1f)
        {
            _currentCheatIndex = 0;
        }
    }

    private void OnButtonPressed(InputControl control)
    {
        if (control.name == _cheatCode[_currentCheatIndex])
        {
            _currentCheatIndex++;
            _lastCheatInput = Time.time;
        }

        if (_currentCheatIndex > 9)
        {
            _currentCheatIndex = 0;
            playerCoins += 100;
        }
    }

    // Public Methods

    public bool AddFish(FishData _fishCaught)
    {
        if (_fishCaught == null)
        {
            return false;
        }

        SubmarineMovement submarine = SubmarineMovement.Instance;
        if (submarine != null && submarine.TryGetComponent(out SubmarineHealth health) && health.IsDead)
        {
            return false;
        }

        if (IsFishBagFull)
        {
            Debug.Log("Fishbag is full!");
            return false;
        }

        InventoryItem fish_inside = null;

        for (int i = 0; i < fishBag.Count; i++)
        {
            if (fishBag[i].fishData == _fishCaught)
            {
                fish_inside = fishBag[i];
                break;
            }
        }

        if (fish_inside != null)
        {
            fish_inside.stackCount += 1;
        }
        else
        {
            InventoryItem newFish = new InventoryItem(_fishCaught);
            fishBag.Add(newFish);
        }

        Debug.Log($"Caught {_fishCaught.fishName}!");

        OnInventoryChange?.Invoke(); // will trigger event that the inventory has been changed
        return true;
    }

    public void SellFishBag()
    {
        int totalEarnings = 0;

        for (int i = 0; i < fishBag.Count; i++)
        {
            totalEarnings += fishBag[i].fishData.baseSellPrice * fishBag[i].stackCount;
        }

        playerCoins += totalEarnings;
        UpdateCoins(playerCoins);
        fishBag.Clear();

        Debug.Log($"Sold all fish for {totalEarnings}");

        OnInventoryChange?.Invoke();
    }

    public void ClearFishBag()
    {
        if (fishBag.Count == 0)
        {
            return;
        }

        fishBag.Clear();
        OnInventoryChange?.Invoke();
    }

    public void UpdateCoins(int coins)
    {
        if (VillageUIManager.instance != null && VillageUIManager.instance.coinsText != null)
        {
            VillageUIManager.instance.coinsText.text = "Coins: " + coins;
        }
    }

    public int SellSpecificFish(FishData targetFish, int pricePerFish)
    {
        int fishCount = 0;
        InventoryItem targetItem = null; //will make sure which fish we want
        pricePerFish =
            (int)Math.Ceiling(targetFish.baseSellPrice * (1 - 0.25 * (CountFishInPreviousFish(targetFish) / 20.0)));

        for (int i = 0; i < fishBag.Count; i++)
        {
            if (fishBag[i].fishData == targetFish)
            {
                targetItem = fishBag[i];
                fishCount = fishBag[i].stackCount;
                break;
            }
        }

        if (fishCount > 0 && targetFish != null)
        {
            int totalEarnings = fishCount * pricePerFish;
            PreviousFishUpdate(targetFish, fishCount);
            fishBag.Remove(targetItem);
            playerCoins += totalEarnings;
            UpdateCoins(playerCoins);

            OnInventoryChange?.Invoke();
            return totalEarnings;
        }

        return 0;
    }

    // Private Methods

    private void PreviousFishUpdate(FishData fish, int count)
    {
        _previousFish.lastFishCaught.RemoveRange(0, Math.Max(0, _previousFish.lastFishCaught.Count + count - 20));
        for (int i = 0; i < count; i++)
        {
            _previousFish.lastFishCaught.Add(fish);
        }
    }

    private int CountFishInPreviousFish(FishData fish)
    {
        int count = 0;
        foreach (FishData data in _previousFish.lastFishCaught)
        {
            if (data.Equals(fish))
            {
                count++;
            }
        }

        return count;
    }
}