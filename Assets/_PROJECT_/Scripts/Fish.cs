using System;
using System.Collections;
using NavVolume;
using UnityEngine;

// TODO: add patrolling, maybe chasing too, depends if its useful to other fish or if they're implementing their own logic
public enum FishMode
{
    Custom,
    Roaming,
    S1BLeader
}

[RequireComponent(typeof(NavVolumeAgent))]
public class Fish : MonoBehaviour
{
    // Fields
    public FishMode Mode = FishMode.Custom;
    public bool IsCatchable = true;
    public bool AutoCollectInNet = true; // some fish (clams) do their own checks

    [SerializeField] private FishData _fishData;
    [SerializeField] private float[] _detectionRadius = { 0, 0, 0, 0, 0, 0, 0 };
    [SerializeField] private float[] _harpoonDetectionRadius = { 0, 0, 0, 0, 0, 0, 0 };
    [SerializeField] private float _maxRoamDistance = 10f;
    [SerializeField] private float _minRoamDistance = 5f;
    [SerializeField] private float _roamTurnSpeed = 60f;
    [SerializeField] private bool _sleepWhenNotVisible = true;
    [SerializeField] private SubUpgrades _subUpgrades;
    [SerializeField] public DebugFlags _debugFlags;

    private NavVolumeAgent _agent;
    private Rigidbody _rb;
    private bool _wasKinematic;
    private Vector3 _lastDestination = Vector3.positiveInfinity;
    private Vector3 _attemptingRoamingDestination = Vector3.positiveInfinity;
    private bool _hasDestination = false;
    private Vector3 _initialPosition;

    // Properties
    public FishData FishData => _fishData;
    public bool IsHooked { get; private set; }
    public bool IsSubmarineDetected { get; private set; } = false;
    public bool IsHarpoonDetected { get; private set; } = false;

    // Events / Delegates
    public event Action DestinationReached;
    public event Action<GameObject> DetectedSubmarine;
    public event Action LostSubmarine;
    public event Action<GameObject> DetectedHarpoon;
    public event Action LostHarpoon;
    public event Action Hooked;

    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        _agent = GetComponent<NavVolumeAgent>();
        _rb = GetComponent<Rigidbody>(); // may be null, that's fine
        _initialPosition = transform.position;
        _agent.MovementTurnSpeed = Mode == FishMode.Roaming ? _roamTurnSpeed : 0f;
    }

    private void Start()
    {
        StartCoroutine(DisableWhenFar());
    }

    private void Update()
    {
        if (_agent.NavVolumeSpace == null)
        {
            Debug.LogError($"Fish \"{name}\" requires a NavVolumeSpace. Disabling...");
            enabled = false;
            return;
        }

        _agent.MovementTurnSpeed = Mode == FishMode.Roaming ? _roamTurnSpeed : 0f;

        if (IsHooked) return; // frozen: no detection, no destination events

        CheckForSubmarine();
        CheckForHarpoon();

        float arrivalDistance = Mode == FishMode.Roaming
            ? Mathf.Max(1f, _agent.MovementLookAheadDistance)
            : 1f;

        if (Mode == FishMode.S1BLeader)
        {
            arrivalDistance = 10f;
        }

        /*if (_agent.SmoothedWaypoints.Count > _agent.CurrentWaypointIndex + 1)
        {
            Vector3 currentWaypoint = _agent.SmoothedWaypoints[_agent._currentWaypointIndex];
            Vector3 nextWaypoint = _agent.SmoothedWaypoints[_agent.CurrentWaypointIndex + 1];

            while (Vector3.Distance(currentWaypoint, nextWaypoint) >
                Vector3.Distance(transform.position, nextWaypoint))
            {
                Debug.Log("Oop you should get a new computer (" + _agent._currentWaypointIndex + "/" + _agent.SmoothedWaypoints.Count + ")");
                _agent._currentWaypointIndex += 1;

                if (_agent.SmoothedWaypoints.Count > _agent.CurrentWaypointIndex + 1)
                {
                    currentWaypoint = _agent.SmoothedWaypoints[_agent.CurrentWaypointIndex];
                    nextWaypoint = _agent.SmoothedWaypoints[_agent.CurrentWaypointIndex + 1];
                }
                else
                {
                    Debug.Log("Dude really?");
                    nextWaypoint = currentWaypoint;
                }
            }
        }*/

        if (_hasDestination && Vector3.Distance(transform.position, _lastDestination) < arrivalDistance)
        {
            // Debug.Log("We reached it. Should we have?");
            /*if (GetComponent<Tuna>() != null && Mode == FishMode.Custom)
            {
                Debug.Log("should not be here");
            }*/
            _hasDestination = false;
            DestinationReached?.Invoke();
        }

        if (Mode == FishMode.Roaming)
        {
            const int maxRoamAttempts = 5;

            for (int tryCount = 0; tryCount < maxRoamAttempts && !_hasDestination; tryCount++)
            {
                Vector3 destination = GetAlmostRandomDestination();

                // retry if raycast goes through ground
                if (Physics.Raycast(transform.position, destination - transform.position, out var hitInfo,
                        Vector3.Distance(transform.position, destination)))
                {
                    if (tryCount == maxRoamAttempts - 1)
                    {
                        destination = Vector3.Lerp(transform.position, hitInfo.point, 0.8f);
                    }
                    else
                    {
                        continue;
                    }
                }

                bool success = SetDestination(destination);
                _attemptingRoamingDestination = destination;

                if (!success)
                {
                    continue;
                }
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (AutoCollectInNet && IsCatchable && other.CompareTag("Net"))
        {
            Collect();
        }
    }

    private void OnDrawGizmos()
    {
        if (Mode == FishMode.Roaming && !IsHooked && _attemptingRoamingDestination != Vector3.positiveInfinity)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(transform.position, _attemptingRoamingDestination);
            Gizmos.DrawWireSphere(_attemptingRoamingDestination, 0.5f);
        }

        if (_debugFlags.ShowDetectionRadiusSpheres)
        {
            float radius = _detectionRadius[_subUpgrades.Stealth];
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }

    // Public Methods
    public bool Collect()
    {
        if (_fishData != null)
        {
            if (InventoryManager.instance == null)
            {
                Debug.LogError($"Fish \"{name}\" cannot be collected because no InventoryManager is active.");
                return false;
            }

            if (!InventoryManager.instance.AddFish(_fishData))
            {
                return false;
            }
        }

        Destroy(gameObject);
        return true;
    }

    public bool SetDestination(Vector3 destination)
    {
        if (IsHooked || !_agent.isActiveAndEnabled) return false;

        NavVolumeSpace space = _agent.NavVolumeSpace;

        if (space == null || !space.IsReady)
        {
            return false;
        }

        if (!space.IsNavigable(destination)
            && !space.TrySnapToNavigable(destination, 10f, out destination))
        {
            return false;
        }

        if (_lastDestination != destination)
        {
            _lastDestination = destination;
            _hasDestination = true;
            _agent.SetDestination(destination);
        }

        return true;
    }

    public void Hook()
    {
        if (IsHooked) return;
        IsHooked = true;

        _hasDestination = false;
        _lastDestination = Vector3.positiveInfinity; // so the first order after release isn't ignored

        _agent.enabled = false; // stop navigation

        if (_rb != null)
        {
            _rb.linearVelocity = Vector3.zero; // zero BEFORE going kinematic
            _rb.angularVelocity = Vector3.zero;
            _wasKinematic = _rb.isKinematic;
            _rb.isKinematic = true;
        }

        Hooked?.Invoke(); // lets other scripts (AI, animation) freeze themselves
    }

    public void Release()
    {
        if (!IsHooked) return;
        IsHooked = false;

        if (_rb != null) _rb.isKinematic = _wasKinematic;

        IsSubmarineDetected = false; // re-detect cleanly after release
        _agent.enabled = true;
    }

    public float GetDetectionRadius()
    {
        return _detectionRadius[_subUpgrades.Stealth];
    }

    public float GetHarpoonDetectionRadius()
    {
        return _harpoonDetectionRadius[_subUpgrades.Stealth];
    }

    public bool GetHasDestination()
    {
        return _hasDestination;
    }

    public Vector3 GetLastDestination()
    {
        return _lastDestination;
    }

    // Private Methods
    private void CheckForSubmarine()
    {
        float radius = GetDetectionRadius();


        if (Vector3.Magnitude(SubmarineMovement.Instance.transform.position - transform.position) <= radius)
        {
            if (!IsSubmarineDetected)
            {
                IsSubmarineDetected = true;
                DetectedSubmarine?.Invoke(SubmarineMovement.Instance.gameObject);
            }
        }
        else if (IsSubmarineDetected &&
                 Vector3.Magnitude(SubmarineMovement.Instance.transform.position - transform.position) > radius * 1.5f)
        {
            IsSubmarineDetected = false;
            LostSubmarine?.Invoke();
        }
    }

    private void CheckForHarpoon()
    {
        if (SubmarineMovement.Instance.GetHarpoon() == null)
        {
            if (IsHarpoonDetected)
            {
                IsHarpoonDetected = false;
                LostHarpoon?.Invoke();
            }

            return;
        }

        if (Vector3.Magnitude(SubmarineMovement.Instance.GetHarpoon().transform.position - transform.position) <=
            GetHarpoonDetectionRadius())
        {
            if (!IsHarpoonDetected)
            {
                IsHarpoonDetected = true;
                DetectedHarpoon?.Invoke(SubmarineMovement.Instance.GetHarpoon());
            }
        }
        else if (IsHarpoonDetected)
        {
            IsHarpoonDetected = false;
            LostHarpoon?.Invoke();
        }
    }

    // random but sends you towards initial position over time
    private Vector3 GetAlmostRandomDestination()
    {
        // undo the agents model rotation offset to get actual swimming direction
        Quaternion rotationOffset = Quaternion.Euler(_agent._rotationOffset);
        Quaternion headingRotation = transform.rotation * Quaternion.Inverse(rotationOffset);

        Vector3 localRandomDirection = UnityEngine.Random.insideUnitSphere;
        localRandomDirection.z = Mathf.Abs(localRandomDirection.z);

        // bias towards initial position
        Vector3 directionToSpawn = (_initialPosition - transform.position).normalized;
        Vector3 localDirectionToSpawn = Quaternion.Inverse(headingRotation) * directionToSpawn;
        localDirectionToSpawn.z = Mathf.Max(0f, localDirectionToSpawn.z);

        Vector3 localDirection = localRandomDirection + localDirectionToSpawn * UnityEngine.Random.value;
        float distance = UnityEngine.Random.Range(_minRoamDistance, _maxRoamDistance);
        return transform.position + headingRotation * (localDirection.normalized * distance);
    }

    private IEnumerator DisableWhenFar()
    {
        while (true)
        {
            if (IsHooked)
            {
                enabled = true;
                _agent.enabled = false;
            }
            else if (_sleepWhenNotVisible && !IsVisibleToSub())
            {
                enabled = false;
                _agent.enabled = false;
            }
            else
            {
                enabled = true;
                _agent.enabled = true;
            }

            yield return new WaitForSeconds(1f);
        }
    }

    private bool IsVisibleToSub()
    {
        // reverse exponential squared fog
        const float remainingObjectColor = 0.05f;
        float fogDensity = RenderSettings.fogDensity;
        float fogDistance = RenderSettings.fog && fogDensity > 0f
            ? Mathf.Sqrt(-Mathf.Log(remainingObjectColor)) / fogDensity
            : Mathf.Infinity;

        return Vector3.Distance(SubmarineMovement.Instance.transform.position, transform.position) < fogDistance;
    }
}