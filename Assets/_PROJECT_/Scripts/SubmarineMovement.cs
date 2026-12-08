using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class SubmarineMovement : MonoBehaviour
{
    // Fields

    private const float HarpoonYawLimit = 55f;
    private const float HarpoonPitchLimit = 35f;

    [SerializeField] private float _turnSpeed;
    [SerializeField] private GameObject _netPrefab;
    [SerializeField] private Transform _netSpawn;
    [SerializeField] private GameObject _harpoonPrefab;
    [SerializeField] private Transform _harpoonSpawn;
    [SerializeField, Min(0f)] private float _harpoonAimSensitivity = 0.12f;
    [SerializeField] private SubUpgrades _subUpgrades;
    [SerializeField] private float[] _speedUpgrades;

    // 0: Kelp
    // 1: Sandy Dunes
    // 2: Barnacle Gardens
    [SerializeField] private float[] _fogValues;
    [SerializeField] private Color[] _fogColors;
    [SerializeField] private float _fogAdjustmentTime;


    private Rigidbody _rigidbody;
    private InputAction _linearMovementAction;
    private InputAction _rotationalMovementAction;
    private InputAction _attackAction;
    private InputAction _harpoonAimAction;
    private InputAction _lookAction;

    private Vector2 _linearMovement;
    private float _rotationalMovement;
    private Vector2 _harpoonAimAngles;

    private GameObject _currentHarpoon;
    private GameObject _currentHarpoonPoint;

    public static SubmarineMovement Instance;

    private SubmarineHealth _submarineHealth;

    private float _currentFogDensity;
    private float _targetFogDensity;
    private float _storedFogDensity;
    private bool _fogCleared;
    private float _currentFogDensityDelta;
    private float[] _currentFogColor = new float[3];
    private Color _targetFogColor;
    private float[] _currentFogColorDelta = new float[3];
    private InputAction _fogClearAction;
    private SubmarineOxygen _oxygen;

    [SerializeField]
    private float _fogClearDensity;
    [SerializeField] private float _fogClearTime;
    [SerializeField] private AudioClip _fogClearClip;
    [SerializeField] private AudioClip _fogBackClip;

    // Properties

    public bool IsAimingHarpoon { get; private set; }

    public Quaternion HarpoonAimRotation =>
        Quaternion.LookRotation(_harpoonSpawn.right, _harpoonSpawn.up) *
        Quaternion.Euler(_harpoonAimAngles.x, _harpoonAimAngles.y, 0f);

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        _rigidbody = GetComponent<Rigidbody>();

        _linearMovementAction =
            InputSystem.actions.FindAction("ForwardBackUpDown");

        _rotationalMovementAction =
            InputSystem.actions.FindAction("Move");

        _attackAction = InputSystem.actions.FindAction("Attack");
        _harpoonAimAction = InputSystem.actions.FindAction("Player/RightClick");
        _harpoonAimAction?.Enable();
        _lookAction = InputSystem.actions.FindAction("Look");

        _fogClearAction = InputSystem.actions.FindAction("FogClear");

        // Fix: Re-enable turning after returning from the Village.
        if (_rotationalMovementAction != null)
        {
            _rotationalMovementAction.Enable();
        }
        else
        {
            Debug.LogError("SubmarineMovement: Move input action not found!");
        }

        _submarineHealth = GetComponent<SubmarineHealth>();
        _oxygen = GetComponent<SubmarineOxygen>();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Start()
    {
        _currentFogDensity = _fogValues[0];
        _targetFogDensity = _fogValues[0];
        _storedFogDensity = _targetFogDensity;
        _currentFogColor[0] = _fogColors[0].r;
        _currentFogColor[1] = _fogColors[0].g;
        _currentFogColor[2] = _fogColors[0].b;
        _targetFogColor = _fogColors[0];
    }

    private void Update()
    {
        _linearMovement = _linearMovementAction.ReadValue<Vector2>();

        if (_rotationalMovementAction != null)
        {
            _rotationalMovement =
                _rotationalMovementAction.ReadValue<Vector2>().x;
        }

        if (Time.timeScale > 0f && (_submarineHealth == null || !_submarineHealth.IsDead))
        {
            UpdateFishingInput();

            if (!IsAimingHarpoon && _fogClearTime > 0f && !_fogCleared &&
                _fogClearAction?.WasPressedThisFrame() == true &&
                _oxygen != null && _oxygen.isActiveAndEnabled && _oxygen.UseFogClear())
            {
                StartCoroutine(ClearFog());
                _targetFogDensity = _fogClearDensity;
                _currentFogDensityDelta = Mathf.Abs(_targetFogDensity - _currentFogDensity) / _fogAdjustmentTime;
            }
        }

        _currentFogDensity = _targetFogDensity - _currentFogDensity > 0
            ? Mathf.Clamp(_currentFogDensity + _currentFogDensityDelta * Time.deltaTime, _currentFogDensity,
                _targetFogDensity)
            : Mathf.Clamp(_currentFogDensity - _currentFogDensityDelta * Time.deltaTime, _targetFogDensity,
                _currentFogDensity);
        _currentFogColor[0] = _targetFogColor.r - _currentFogColor[0] > 0
            ? Mathf.Clamp(_currentFogColor[0] + _currentFogColorDelta[0] * Time.deltaTime, _currentFogColor[0],
                _targetFogColor.r)
            : Mathf.Clamp(_currentFogColor[0] - _currentFogColorDelta[0] * Time.deltaTime, _targetFogColor.r,
                _currentFogColor[0]);
        _currentFogColor[1] = _targetFogColor.g - _currentFogColor[1] > 0
            ? Mathf.Clamp(_currentFogColor[1] + _currentFogColorDelta[1] * Time.deltaTime, _currentFogColor[1],
                _targetFogColor.g)
            : Mathf.Clamp(_currentFogColor[1] - _currentFogColorDelta[1] * Time.deltaTime, _targetFogColor.g,
                _currentFogColor[1]);
        _currentFogColor[2] = _targetFogColor.b - _currentFogColor[2] > 0
            ? Mathf.Clamp(_currentFogColor[2] + _currentFogColorDelta[2] * Time.deltaTime, _currentFogColor[2],
                _targetFogColor.b)
            : Mathf.Clamp(_currentFogColor[2] - _currentFogColorDelta[2] * Time.deltaTime, _targetFogColor.b,
                _currentFogColor[2]);
        RenderSettings.fogDensity = _currentFogDensity;
        Color newFogColor = new Color(_currentFogColor[0], _currentFogColor[1], _currentFogColor[2]);
        RenderSettings.fogColor = newFogColor;

        // Debug.Log(_currentFogColor[0] + ", " + _currentFogColor[1] + ", "+ _currentFogColor[2]);
        // Debug.Log(RenderSettings.fogDensity + " : " + _currentFogDensity);
    }

    private void FixedUpdate()
    {
        _rigidbody.AddRelativeForce(
            _linearMovement.y * _speedUpgrades[_subUpgrades.Speed],
            _linearMovement.x * _speedUpgrades[_subUpgrades.Speed],
            0f
        );

        _rigidbody.AddTorque(
            0f,
            _rotationalMovement * _turnSpeed,
            0f
        );
    }

    private void OnCollisionEnter(Collision collision)
    {
        Debug.Log("Ow");
        if (_submarineHealth != null)
        {
            _submarineHealth.TakeDamage(1);
        }

        // knockback effect
        if (collision.contactCount > 0)
        {
            Vector3 contactPoint = collision.GetContact(0).point;
            Vector3 knockbackDirection = (transform.position - contactPoint).normalized;
            _rigidbody.AddForce(knockbackDirection * 2f, ForceMode.Impulse);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("KelpForest"))
        {
            Debug.Log("Entered the Kelp Forest");
            if (!_fogCleared)
            {
                _targetFogDensity = _fogValues[0];
                _currentFogDensityDelta = Mathf.Abs(_targetFogDensity - _currentFogDensity) / _fogAdjustmentTime;
            }
            _storedFogDensity = _fogValues[0];
            _targetFogColor = _fogColors[0];
            _currentFogColorDelta[0] = Mathf.Abs(_targetFogColor.r - _currentFogColor[0]) / _fogAdjustmentTime;
            _currentFogColorDelta[1] = Mathf.Abs(_targetFogColor.g - _currentFogColor[1]) / _fogAdjustmentTime;
            _currentFogColorDelta[2] = Mathf.Abs(_targetFogColor.b - _currentFogColor[2]) / _fogAdjustmentTime;
        }
        else if (other.CompareTag("SandyRocks"))
        {
            if (!_fogCleared)
            {
                _targetFogDensity = _fogValues[1];
                _currentFogDensityDelta = Mathf.Abs(_targetFogDensity - _currentFogDensity) / _fogAdjustmentTime;
            }
            _storedFogDensity = _fogValues[1];
            _targetFogColor = _fogColors[1];
            _currentFogColorDelta[0] = Mathf.Abs(_targetFogColor.r - _currentFogColor[0]) / _fogAdjustmentTime;
            _currentFogColorDelta[1] = Mathf.Abs(_targetFogColor.g - _currentFogColor[1]) / _fogAdjustmentTime;
            _currentFogColorDelta[2] = Mathf.Abs(_targetFogColor.b - _currentFogColor[2]) / _fogAdjustmentTime;
            Debug.Log("Entered Sandy Rocks");
        }
        else if (other.CompareTag("BarnacleGarden"))
        {
            if (!_fogCleared)
            {
                _targetFogDensity = _fogValues[2];
                _currentFogDensityDelta = Mathf.Abs(_targetFogDensity - _currentFogDensity) / _fogAdjustmentTime;
            }
            _storedFogDensity = _fogValues[2];
            _targetFogColor = _fogColors[2];
            _currentFogColorDelta[0] = Mathf.Abs(_targetFogColor.r - _currentFogColor[0]) / _fogAdjustmentTime;
            _currentFogColorDelta[1] = Mathf.Abs(_targetFogColor.g - _currentFogColor[1]) / _fogAdjustmentTime;
            _currentFogColorDelta[2] = Mathf.Abs(_targetFogColor.b - _currentFogColor[2]) / _fogAdjustmentTime;
            Debug.Log("Entered the Barnacle Garden");
        }else if (other.CompareTag("Hurts"))
        {
            Debug.Log("Ow");
            if(_submarineHealth != null){
                _submarineHealth.TakeDamage(1);
            }
            // Destroy(other.gameObject);
        }
    }

    private IEnumerator ClearFog()
    {
        _fogCleared = true;
        StartCoroutine(CanvasUIManager.Instance.StartFogClear(_fogClearTime));
        AudioManager.Instance.PlaySound(_fogClearClip);
        yield return new WaitForSeconds(_fogClearTime);
        _fogCleared = false;
        AudioManager.Instance.PlaySound(_fogBackClip);
        _targetFogDensity = _storedFogDensity;
        _currentFogDensityDelta = Mathf.Abs(_targetFogDensity - _currentFogDensity) / _fogAdjustmentTime;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Public Methods

    public Transform GetHarpoonSpawn()
    {
        return _harpoonSpawn;
    }

    public GameObject GetHarpoon()
    {
        return _currentHarpoonPoint;
    }

    public float[] GetFogColor()
    {
        return _currentFogColor;
    }

    // Private Methods

    private void UpdateFishingInput()
    {
        if (_harpoonAimAction?.WasPressedThisFrame() == true && _harpoonSpawn != null && _harpoonPrefab != null)
        {
            IsAimingHarpoon = !IsAimingHarpoon;
            _harpoonAimAngles = Vector2.zero;
            return;
        }

        if (IsAimingHarpoon)
        {
            Vector2 look = (_lookAction?.ReadValue<Vector2>() ?? Vector2.zero) * _harpoonAimSensitivity;
            _harpoonAimAngles.x = Mathf.Clamp(_harpoonAimAngles.x - look.y, -HarpoonPitchLimit, HarpoonPitchLimit);
            _harpoonAimAngles.y = Mathf.Clamp(_harpoonAimAngles.y + look.x, -HarpoonYawLimit, HarpoonYawLimit);
        }

        if (_attackAction?.WasPressedThisFrame() != true)
        {
            return;
        }

        if (IsAimingHarpoon)
        {
            if (_currentHarpoon == null)
            {
                FireHarpoon();
            }
        }
        else
        {
            Destroy(Instantiate(_netPrefab, _netSpawn), 5f);
        }
    }

    private void FireHarpoon()
    {
        // The harpoon travels along its local X axis. The camera looks along its local Z axis.
        Quaternion rotation = HarpoonAimRotation * Quaternion.Euler(0f, -90f, 0f);
        _currentHarpoon = Instantiate(_harpoonPrefab, _harpoonSpawn.position, rotation);

        Harpoon harpoon = _currentHarpoon.GetComponent<Harpoon>();
        harpoon.SetSub(gameObject);
        harpoon.GetRopeSource().transform.SetParent(_harpoonSpawn, true);

        _currentHarpoonPoint = _currentHarpoon.transform.GetChild(0).gameObject;
    }
}