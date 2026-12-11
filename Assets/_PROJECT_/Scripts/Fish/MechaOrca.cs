using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NavVolume;
using Unity.VisualScripting;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

[RequireComponent(typeof(Fish))]
[RequireComponent(typeof(NavVolumeAgent))]
public class MechaOrca : MonoBehaviour
{
    [SerializeField] private float _pathUpdateInterval = 2f;
    [SerializeField] private float _defensiveDistance = 12f;
    [SerializeField] private float _distanceCorrectionGain = 1f;
    [SerializeField, Min(0f)] private float _approachBuffer = 0.5f;

    [SerializeField] private Transform _laserOrigin;           
    [SerializeField] private LineRenderer _laserLine;          
    [SerializeField] private float _laserCooldown = 5f;        
    [SerializeField] private float _laserRange = 60f;
    [SerializeField] private float _laserAimTime = 1.2f;       
    [SerializeField] private float _laserFireDuration = 2f;
    [SerializeField] private float _laserTrackSpeed = 30f;     
    [SerializeField] private float _laserWidth = 0.6f;
    [SerializeField] private float _laserAimWidth = 0.08f;
    [SerializeField] private float _laserHitRadius = 0.5f;
    [SerializeField] private int _laserDamage = 1;
    [SerializeField] private float _laserTickInterval = 0.5f;  
    [SerializeField] private LayerMask _laserBlockMask = ~0;

    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _laserAimClip;
    [SerializeField] private AudioClip _laserFireClip;

    private const float MinimumDefensiveSpeed = 0.05f;
    private const float MinimumPathDistance = 2f;

    private Rigidbody _submarineBody;
    private SubmarineHealth _subHealth;
    private int _defensivePathDirection;
    private bool _waitingForDefensivePath;
    private float _normalSpeed;

    private Fish _fish;
    private NavVolumeAgent _agent;
    private Transform _submarine;

    private float _nextFleeRepathTime;
    private float _lastShotTime;
    private Coroutine _laserRoutine;
    private Vector3 _laserDirection;

    private void Awake()
    {
        _fish = GetComponent<Fish>();
        _fish.Mode = FishMode.Roaming;
        _agent = GetComponent<NavVolumeAgent>();
        _normalSpeed = _agent._speed;

        if (_laserOrigin == null) _laserOrigin = transform;
        if (_audioSource == null) _audioSource = GetComponent<AudioSource>();

        if (_laserLine != null)
        {
            _laserLine.useWorldSpace = true;
            _laserLine.positionCount = 2;
            _laserLine.enabled = false;
        }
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
        StopLaser();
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

        Vector3 toSubmarine = _submarine.position - transform.position;
        if (toSubmarine.sqrMagnitude > 1e-6f)
            transform.rotation = Quaternion.LookRotation(toSubmarine, Vector3.up)
                * Quaternion.Euler(_agent._rotationOffset);

        if (_laserRoutine == null && Time.time - _lastShotTime >= _laserCooldown)
            _laserRoutine = StartCoroutine(LaserRoutine());
    }

    private void OnSubmarineDetected(GameObject submarine)
    {
        Debug.Log("ORCA: submarine detected");
        _fish.Mode = FishMode.Custom;
        _submarine = submarine.transform;
        _submarineBody = submarine.GetComponentInParent<Rigidbody>();
        _subHealth = submarine.GetComponentInParent<SubmarineHealth>();
        _nextFleeRepathTime = Time.time;
        _lastShotTime = Time.time; 
    }

    private void OnSubmarineLost()
    {
        StopLaser();
        _fish.Mode = FishMode.Roaming;
        _agent._speed = _normalSpeed;
        _submarine = null;
        _submarineBody = null;
        _subHealth = null;
        _defensivePathDirection = 0;
        _waitingForDefensivePath = false;
    }

    private void OnFishHooked()
    {
        StopLaser();
        _agent._speed = _normalSpeed;
    }


    private IEnumerator LaserRoutine()
    {
        Debug.Log("ORCA: laser routine started");
        if (_audioSource != null && _laserAimClip != null)
            _audioSource.PlayOneShot(_laserAimClip);

        float timer = 0f;
        while (timer < _laserAimTime)
        {
            if (_submarine == null) { EndLaser(); yield break; }

            _laserDirection = (_submarine.position - _laserOrigin.position).normalized;
            ShowLaser(_laserAimWidth, _laserRange);
            timer += Time.deltaTime;
            yield return null;
        }

        if (_audioSource != null && _laserFireClip != null)
            _audioSource.PlayOneShot(_laserFireClip);

        float tickTimer = 0f;
        timer = 0f;
        while (timer < _laserFireDuration)
        {
            if (_submarine == null) { EndLaser(); yield break; }

            Vector3 desired = (_submarine.position - _laserOrigin.position).normalized;
            float maxRadians = _laserTrackSpeed * Mathf.Deg2Rad * Time.deltaTime;
            _laserDirection = Vector3.RotateTowards(_laserDirection, desired, maxRadians, 0f);

            float beamLength = CastLaser(out bool hitSub);
            ShowLaser(_laserWidth, beamLength);

            tickTimer -= Time.deltaTime;
            if (hitSub && tickTimer <= 0f)
            {
                tickTimer = _laserTickInterval;
                if (_subHealth != null)
                    _subHealth.TakeDamage(_laserDamage);
            }

            timer += Time.deltaTime;
            yield return null;
        }

        EndLaser();
    }

    private float CastLaser(out bool hitSub)
    {
        hitSub = false;

        RaycastHit[] hits = Physics.SphereCastAll(
            _laserOrigin.position, _laserHitRadius, _laserDirection, _laserRange,
            _laserBlockMask, QueryTriggerInteraction.Ignore);

        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        foreach (RaycastHit hit in hits)
        {
            if (hit.collider.transform.IsChildOf(transform)) continue; 

            if (hit.collider.GetComponentInParent<SubmarineMovement>() != null)
                hitSub = true;

            return hit.distance;
        }

        return _laserRange;
    }

    private void ShowLaser(float width, float length)
    {
        if (_laserLine == null) return;

        _laserLine.enabled = true;
        _laserLine.widthMultiplier = width;
        _laserLine.SetPosition(0, _laserOrigin.position);
        _laserLine.SetPosition(1, _laserOrigin.position + _laserDirection * length);
    }

    private void EndLaser()
    {
        if (_laserLine != null)
            _laserLine.enabled = false;
        _laserRoutine = null;
        _lastShotTime = Time.time; 
    }

    private void StopLaser()
    {
        if (_laserRoutine != null)
            StopCoroutine(_laserRoutine);
        if (_laserLine != null)
            _laserLine.enabled = false;
        _laserRoutine = null;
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
  
        float radialSpeed = distanceError > 0f
            ? Mathf.Abs(submarineRadialSpeed) + distanceError * _distanceCorrectionGain
            : submarineRadialSpeed;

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

    [ContextMenu("Diagnose Laser")]
    private void DiagnoseLaser()
    {
        var sub = SubmarineMovement.Instance;
        float dist = sub != null ? Vector3.Distance(sub.transform.position, transform.position) : -1f;

        Debug.Log(
            "=== LASER DIAGNOSIS ===\n" +
            $"Laser Line assigned: {_laserLine != null}\n" +
            $"Laser Line active in hierarchy: {(_laserLine != null && _laserLine.gameObject.activeInHierarchy)}\n" +
            $"Laser Line material: {(_laserLine != null && _laserLine.sharedMaterial != null ? _laserLine.sharedMaterial.name : "NONE")}\n" +
            $"Laser Origin: {(_laserOrigin != null ? _laserOrigin.name : "null")}\n" +
            $"Fish component enabled: {_fish.enabled}\n" +
            $"Agent enabled: {_agent.enabled}\n" +
            $"NavVolumeSpace found: {_agent.NavVolumeSpace != null}\n" +
            $"Fish Mode: {_fish.Mode}\n" +
            $"Sub detected (Fish.IsSubmarineDetected): {_fish.IsSubmarineDetected}\n" +
            $"Sub reference set: {_submarine != null}\n" +
            $"Is hooked: {_fish.IsHooked}\n" +
            $"Detection radius (current stealth): {_fish.GetDetectionRadius()}\n" +
            $"Distance to sub: {dist}\n" +
            $"IsDefending: {IsDefending}\n" +
            $"Laser routine running: {_laserRoutine != null}\n" +
            $"Cooldown remaining: {Mathf.Max(0f, _laserCooldown - (Time.time - _lastShotTime))}");
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0f, 1f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, _laserRange);
        Gizmos.color = new Color(1f, 0.5f, 0f, 0.4f);
        Gizmos.DrawWireSphere(transform.position, _defensiveDistance);
    }

}
