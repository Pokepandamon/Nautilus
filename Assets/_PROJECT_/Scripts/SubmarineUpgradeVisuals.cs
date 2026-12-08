using UnityEngine;

public class SubmarineUpgradeVisuals : MonoBehaviour
{
    // Fields
    [SerializeField] private SubUpgrades _subUpgrades;
    [SerializeField] private Renderer _hull;
    [SerializeField] private Rigidbody _body;
    [SerializeField] private Material[] _stealthPaints;
    [SerializeField] private GameObject _speedThrusters;
    [SerializeField] private int _stockSpeedLevel = 1;
    [SerializeField, Min(0.1f)] private float _fullExhaustSpeed = 5f;
    [SerializeField] private Transform[] _thrusterExhausts;
    [SerializeField] private GameObject[] _oxygenTanks;
    [SerializeField] private GameObject[] _harpoonMounts;

    private Material _stockPaint;
    private Vector3[] _exhaustScales;
    private (int Speed, int Stealth, int Oxygen, int Harpoon)? _displayedLevels;

    // Properties

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        _stockPaint = _hull.sharedMaterial;
        _exhaustScales = new Vector3[_thrusterExhausts.Length];
        for (int i = 0; i < _thrusterExhausts.Length; i++)
        {
            _exhaustScales[i] = _thrusterExhausts[i].localScale;
        }

        RefreshUpgrades();
    }

    private void LateUpdate()
    {
        RefreshUpgrades();
        if (_speedThrusters.activeSelf)
        {
            UpdateThrusterExhaust();
        }
    }

    // Public Methods

    // Private Methods
    private void RefreshUpgrades()
    {
        var levels = (_subUpgrades.Speed, _subUpgrades.Stealth, _subUpgrades.Oxygen, _subUpgrades.Harpoon);
        if (_displayedLevels == levels)
        {
            return;
        }

        _displayedLevels = levels;
        _speedThrusters.SetActive(levels.Speed > _stockSpeedLevel);
        int paintTier = Mathf.Clamp(levels.Stealth, 0, _stealthPaints.Length);
        _hull.sharedMaterial = paintTier == 0 ? _stockPaint : _stealthPaints[paintTier - 1];
        ShowPurchasedTiers(_oxygenTanks, levels.Oxygen);
        ShowPurchasedTiers(_harpoonMounts, levels.Harpoon);
    }

    private static void ShowPurchasedTiers(GameObject[] tierParts, int purchasedTiers)
    {
        for (int i = 0; i < tierParts.Length; i++)
        {
            tierParts[i].SetActive(i < purchasedTiers);
        }
    }

    private void UpdateThrusterExhaust()
    {
        // The submarine's forward axis points from the hull toward the harpoon spawn.
        float forwardSpeed = Vector3.Dot(_body.linearVelocity, -transform.up);
        float exhaustLength = Mathf.Lerp(0.18f, 1f, forwardSpeed / _fullExhaustSpeed);

        for (int i = 0; i < _thrusterExhausts.Length; i++)
        {
            Vector3 scale = _exhaustScales[i];
            scale.y *= exhaustLength;
            _thrusterExhausts[i].localScale = scale;
        }
    }
}
