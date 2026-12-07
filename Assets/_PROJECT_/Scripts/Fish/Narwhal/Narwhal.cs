using UnityEngine;
using NavVolume;

[RequireComponent(typeof(Fish), typeof(NavVolumeAgent))]
public class Narwhal : MonoBehaviour
{
    [SerializeField] private float _pathUpdateInterval = 2f;
    [SerializeField] private GameObject _nosePrefab;
    [SerializeField] private Transform _noseMount;
    [SerializeField] private float _noseSpeed = 10f;
    [SerializeField] private float _shootCooldown = 4f;
    [SerializeField] private float _defensiveDistance = 4f;

    [SerializeField] private float _distanceCorrectionGain = 1f;
    [SerializeField, Min(0f)] private float _approachBuffer = 0.5f;

    private const float MinimumDefensiveSpeed = 0.05f;
    private const float MinimumPathDistance = 2f;

    private Rigidbody _submarineBody;
    private int _defensivePathDirection;
    private bool _waitingForDefensivePath;
    private float _normalSpeed;

    private Fish _fish;
    private NavVolumeAgent _agent;
    private Transform _submarine;

    private float _nextFleeRepathTime;
    private float _lastShotTime = 0f;
    private float _noseLifetime = 5f;

    private void Awake()
    {
        _fish = GetComponent<Fish>();
        _agent = GetComponent<NavVolumeAgent>();
        _normalSpeed = _agent._speed;
    }

    private void OnEnable()
    {
        _fish.DetectedSubmarine += OnSubmarineDetected;
        _fish.LostSubmarine += OnSubmarineLost;
        _fish.Hooked += OnFishHooked;
    }

    private void OnDisable()
    {
        _fish.DetectedSubmarine -= OnSubmarineDetected;
        _fish.LostSubmarine -= OnSubmarineLost;
        _fish.Hooked -= OnFishHooked;
        if (_submarine != null)
            OnSubmarineLost();
    }

    private bool IsDefending =>
        _fish.Mode == FishMode.Custom && _submarine != null && _agent.NavVolumeSpace != null && !_fish.IsHooked;

    private void Update()
    {
        if (IsDefending)
            UpdateDefensiveMovement();
    }

    private void LateUpdate()
    {
        if (!IsDefending)
            return;

        // Face the submarine after the navigation agent applies its movement rotation.
        Vector3 toSubmarine = _submarine.position - transform.position;
        if (toSubmarine.sqrMagnitude > 1e-6f)
            transform.rotation = Quaternion.LookRotation(toSubmarine, Vector3.up)
                * Quaternion.Euler(_agent._rotationOffset);

        if (Time.time - _lastShotTime >= _shootCooldown)
        {
            ShootNose();
            _lastShotTime = Time.time;
        }
    }

    private void OnSubmarineDetected(GameObject submarine)
    {
        _fish.Mode = FishMode.Custom;
        _submarine = submarine.transform;
        _nextFleeRepathTime = Time.time;
        _submarineBody = submarine.GetComponentInParent<Rigidbody>();
    }

    private void OnSubmarineLost()
    {
        _fish.Mode = FishMode.Roaming;
        _agent._speed = _normalSpeed;
        _submarine = null;
        _submarineBody = null;
        _defensivePathDirection = 0;
        _waitingForDefensivePath = false;
    }

    private void OnFishHooked()
    {
        _agent._speed = _normalSpeed;

        // remove hurts from the narwhal's nose when hooked
        if (_noseMount != null)
        {
            foreach (Transform child in _noseMount)
            {
                if (child.CompareTag("Hurts"))
                {
                    child.tag = "Untagged";
                }
            }
        }
    }

    private void ShootNose()
    {
        GameObject noseInstance = Instantiate(_nosePrefab, _noseMount.position, _noseMount.rotation);
        noseInstance.transform.localScale = Vector3.Scale(noseInstance.transform.localScale, _noseMount.lossyScale);

        Rigidbody noseRigidbody = noseInstance.GetComponent<Rigidbody>();
        noseRigidbody.linearVelocity = _noseMount.up * _noseSpeed;

        Destroy(noseInstance, _noseLifetime);
    }

    private void UpdateDefensiveMovement()
    {
        Vector3 separation = transform.position - _submarine.position;
        float distance = separation.magnitude;
        Vector3 away = distance > 0.001f ? separation / distance : -_submarine.forward;

        float submarineRadialSpeed = _submarineBody != null
            ? Vector3.Dot(_submarineBody.linearVelocity, away)
            : 0f;

        float distanceError = _defensiveDistance - distance;
        // Inside the defensive distance, always retreat with a speed boost.
        float radialSpeed = distanceError > 0f
            ? Mathf.Abs(submarineRadialSpeed) + distanceError * _distanceCorrectionGain
            : submarineRadialSpeed;
        // Require extra clearance before starting an approach. Once moving inward,
        // keep tracking until we reach the defensive distance.
        float approachThreshold = _defensivePathDirection < 0
            ? _defensiveDistance
            : _defensiveDistance + _approachBuffer;
        if (radialSpeed < 0f && distance <= approachThreshold)
            radialSpeed = 0f;

        float speed = Mathf.Min(Mathf.Abs(radialSpeed), _normalSpeed);
        if (speed < MinimumDefensiveSpeed)
        {
            _agent._speed = 0f;
            if (distance <= _defensiveDistance && _defensivePathDirection < 0)
                _defensivePathDirection = 0;
            return;
        }

        int direction = radialSpeed > 0f ? 1 : -1;
        bool changingDirection = direction != _defensivePathDirection;
        if (changingDirection || (Time.time >= _nextFleeRepathTime && !_agent.IsPathPending))
        {
            // Give the agent enough path to keep moving until the next refresh.
            float travel = Mathf.Max(MinimumPathDistance, speed * _pathUpdateInterval);
            float targetDistance = Mathf.Max(0f, distance + direction * travel);
            Vector3 destination = _submarine.position + away * targetDistance;

            if (_fish.SetDestination(destination))
            {
                _defensivePathDirection = direction;
                _waitingForDefensivePath |= changingDirection;
            }

            _nextFleeRepathTime = Time.time + _pathUpdateInterval;
        }

        _waitingForDefensivePath &= _agent.IsPathPending;
        _agent._speed = direction == _defensivePathDirection && !_waitingForDefensivePath
            ? speed
            : 0f;
    }
}
