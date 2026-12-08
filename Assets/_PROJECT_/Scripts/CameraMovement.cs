
using UnityEngine;
using UnityEngine.InputSystem;
using RenderSettings = UnityEngine.RenderSettings;

public class CameraMovement : MonoBehaviour
{
    // Fields
    [SerializeField] private float _distance;
    [SerializeField] private Transform _playerTransform;
    [SerializeField] private float _sensitivity;
    [SerializeField, Range(30f, 75f)] private float _harpoonAimFieldOfView = 46f;
    [SerializeField, Min(0f)] private float _harpoonCameraOffset = 0.24f;
    [SerializeField] private LayerMask _layerMask;
    [SerializeField] private Light _light;
    [SerializeField] private float _maxLight;
    [SerializeField] private float _minLight;
    [SerializeField] private float _maxHeight;
    [SerializeField] private float _minHeight;
    
    private float _theta = 180;
    private float _phi = 0;
    private InputAction _mouseDelta;
    private bool _lightInitialized;
    private Camera _camera;
    private float _orbitFieldOfView;
    private bool _paused;

    // Properties

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)

    private void Awake()
    {
        _mouseDelta = InputSystem.actions.FindAction("Look");
        transform.position = _distance * new Vector3(Mathf.Cos(_theta), Mathf.Sin(_phi), Mathf.Sin(_theta));
        _lightInitialized = _light != null;
        _camera = GetComponent<Camera>();
        _orbitFieldOfView = _camera.fieldOfView;
    }

    private void OnEnable()
    {
        _paused = Time.timeScale <= 0f;
        CanvasUIManager.OnPause += OnPause;
        CanvasUIManager.OnResume += OnResume;
        SubmarineHealth.OnDeath += OnPause;
    }

    private void OnDisable()
    {
        CanvasUIManager.OnPause -= OnPause;
        CanvasUIManager.OnResume -= OnResume;
        SubmarineHealth.OnDeath -= OnPause;
    }

    private void LateUpdate()
    {
        SubmarineMovement submarine = SubmarineMovement.Instance;
        if (submarine == null)
        {
            return;
        }

        if (!_paused && Time.timeScale > 0f)
        {
            if (submarine.IsAimingHarpoon)
            {
                AimFromHarpoonSpawn(submarine);
            }
            else
            {
                UpdateOrbitCamera();
            }
        }

        float[] currentFogColor = submarine.GetFogColor();
        _camera.backgroundColor = new Color(currentFogColor[0], currentFogColor[1], currentFogColor[2]);
        if (_lightInitialized)
        {
            _light.intensity = Mathf.Lerp(_minLight, _maxLight, (_playerTransform.position.y - _minHeight) / (_maxHeight - _minLight));
        }
    }

    // Public Methods

    // Private Methods

    private void AimFromHarpoonSpawn(SubmarineMovement submarine)
    {
        Quaternion rotation = submarine.HarpoonAimRotation;
        Vector3 position = submarine.GetHarpoonSpawn().position + rotation * Vector3.forward * _harpoonCameraOffset;
        transform.SetPositionAndRotation(position, rotation);
        _camera.fieldOfView = _harpoonAimFieldOfView;
    }

    private void UpdateOrbitCamera()
    {
        Vector2 look = _mouseDelta?.ReadValue<Vector2>() ?? Vector2.zero;
        _theta -= look.x * _sensitivity / 100f;
        _phi = Mathf.Clamp(_phi - look.y * _sensitivity / 100f, -Mathf.PI / 2f, Mathf.PI / 2f);

        Vector3 orbitDirection = new Vector3(Mathf.Cos(_theta), Mathf.Sin(_phi), Mathf.Sin(_theta));
        float distance = Physics.Raycast(_playerTransform.position, orbitDirection, out RaycastHit hit, _distance, _layerMask)
            ? hit.distance * 0.9f
            : _distance;
        transform.position = _playerTransform.position + distance * orbitDirection;
        transform.LookAt(_playerTransform);
        _camera.fieldOfView = _orbitFieldOfView;
    }

    private void OnPause()
    {
        _paused = true;
    }

    private void OnResume()
    {
        _paused = false;
    }
    
}
