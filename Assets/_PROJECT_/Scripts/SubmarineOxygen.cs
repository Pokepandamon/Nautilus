using UnityEngine;

[RequireComponent(typeof(SubmarineHealth))]
public class SubmarineOxygen : MonoBehaviour
{
    // Fields

    [SerializeField] private SubUpgrades _subUpgrades;
    [SerializeField] private float _fogClearCost;

    private static (string SceneName, float Seconds)? _sceneTransfer;
    private SubmarineHealth _health;
    private bool _atDock;

    // Properties

    public int CapacitySeconds => _subUpgrades.OxygenCapacitySeconds;
    public float RemainingSeconds { get; private set; }

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)

    private void Awake()
    {
        _health = GetComponent<SubmarineHealth>();
        RemainingSeconds = CapacitySeconds;

        if (enabled && _sceneTransfer is { } transfer && transfer.SceneName == gameObject.scene.name)
        {
            RemainingSeconds = Mathf.Min(transfer.Seconds, RemainingSeconds);
            _sceneTransfer = null;
        }
    }

    private void Update()
    {
        if (_atDock || _health.IsDead || Time.deltaTime <= 0f)
        {
            return;
        }

        RemainingSeconds = Mathf.Max(0f, RemainingSeconds - Time.deltaTime);
        if (RemainingSeconds == 0f)
        {
            _health.RunOutOfOxygen();
        }
    }

    // Public Methods

    public void SetAtDock(bool atDock)
    {
        _atDock = atDock;
    }

    public void RefillAtDock()
    {
        _atDock = true;
        RemainingSeconds = CapacitySeconds;
    }

    public void CarryOverTo(string sceneName)
    {
        _sceneTransfer = (sceneName, RemainingSeconds);
        // Loading completes on the next frame. Stop this instance from spending transferred oxygen.
        enabled = false;
    }

    public bool UseFogClear()
    {
        if (RemainingSeconds >= _fogClearCost)
        {
            RemainingSeconds -= _fogClearCost;
            return true;
        }
        else
        {
            return false;
        }
    }

    // Private Methods

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetSceneTransfer()
    {
        _sceneTransfer = null;
    }
}
