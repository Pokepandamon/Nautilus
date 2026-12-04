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
    [SerializeField] private float _fleeDistance = 4f;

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
    }

    private void Update()
    {
        if (_fish.Mode != FishMode.Custom || _submarine == null || _agent.NavVolumeSpace == null || _fish.IsHooked)
            return;

        if (Time.time >= _nextFleeRepathTime)
        {
            Vector3 direction = (transform.position - _submarine.position).normalized;
            Vector3 destination = transform.position + direction * _fleeDistance;
            _fish.SetDestination(destination);
            _nextFleeRepathTime = Time.time + _pathUpdateInterval;
        }

        if (Time.time - _lastShotTime >= _shootCooldown)
        {
            ShootNose();
            _lastShotTime = Time.time;
        }
    }

    private void OnSubmarineDetected(GameObject submarine)
    {
        _fish.Mode = FishMode.Custom;
        _agent._rotationOffset.y = 180f;
        _submarine = submarine.transform;
        _nextFleeRepathTime = Time.time;
    }

    private void OnSubmarineLost()
    {
        _fish.Mode = FishMode.Roaming;
        _agent._rotationOffset.y = 0f;
        _submarine = null;
    }

    private void OnFishHooked()
    {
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
}
