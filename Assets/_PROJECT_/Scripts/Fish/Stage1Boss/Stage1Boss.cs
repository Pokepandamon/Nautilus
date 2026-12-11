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
public class Stage1Boss : MonoBehaviour
{
    public enum Stage1BossStates
    {
        Patrolling,
        Pursuing,
        Fleeing,
        Tiring,
        Defensive
    }

    // Fields
    [SerializeField] private float _fleeDistance = 6f;
    [SerializeField] private float _fleeRepathInterval = 0.5f;
    [SerializeField] private float _defensiveDistance = 3.0f;
    [SerializeField] private float _speed;
    [SerializeField] private float _timeTillTire;
    [SerializeField] private float _timeTillEndPursue;
    [SerializeField] private float _speedRecoveryRate;
    [SerializeField] private Stage1BossSchool _school;
    [SerializeField] private float _detectionDistance;
    [SerializeField] private float _communicationDistance;
    [SerializeField] private float _looseDistance;
    [SerializeField] private float _minimumSpeedModifier;
    [SerializeField] private float _disengageDistance;
    [SerializeField] private float _shotCooldown;
    [SerializeField] private GameObject _projectilePrefab;
    [SerializeField] private Transform _projectileSpawn;
    [SerializeField] private float _rotationSpeed;
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _ambientGrowl;
    [SerializeField] private float _minAmbientGap;
    [SerializeField] private float _maxAmbientGap;
    [SerializeField] private AudioClip _fireClip;
    [SerializeField] private AudioClip _engageClip;
    [SerializeField] private AudioClip _disengageClip;

    private Fish _fish;
    private Transform _submarine;
    private float _nextFleeRepathTime;
    private Vector3 _currentPatrolTarget;
    private float _fleeTime;
    private float _pursueTime;
    private NavVolumeAgent _navVolumeAgent;
    float _speedModifier = 1.0f;
    private float _currentShotCooldown;
    private float _effectiveCommunicationDistance;
    private float _effectiveDetectionDistance;
    private float _effectiveDisengageDistance;
    //private Renderer _objectRenderer;
    private Stage1BossAnimator _animator;

    private static List<Stage1Boss> _bosses = new List<Stage1Boss>();
    private static float _ambientCooldown;
    private static float _soundEffectCooldown;

    public Stage1BossStates CurrentState = Stage1BossStates.Patrolling;

    // Properties

    // Events / Delegates
    [ContextMenu("Generate Combined Collider")]
    public void GenerateCollider()
    {
        MeshFilter[] meshFilters = GetComponentsInChildren<MeshFilter>();
        CombineInstance[] combine = new CombineInstance[meshFilters.Length];

        for (int i = 0; i < meshFilters.Length; i++)
        {
            if (meshFilters[i].sharedMesh == null) continue;

            combine[i].mesh = meshFilters[i].sharedMesh;
            combine[i].transform = transform.worldToLocalMatrix * meshFilters[i].transform.localToWorldMatrix;
        }

        Mesh combinedMesh = new Mesh();
        combinedMesh.name = gameObject.name + "_CombinedCollider";
        combinedMesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        combinedMesh.CombineMeshes(combine);

#if UNITY_EDITOR
        // Create a folder for generated meshes if it doesn't exist
        if (!AssetDatabase.IsValidFolder("Assets/_PROJECT_/Meshes"))
        {
            // AssetDatabase.CreateFolder("Assets/_PROJECT_", "GeneratedColliders");
        }

        // Save the mesh as a permanent asset file on disk
        string path = $"Assets/_PROJECT_/Meshes/{combinedMesh.name}.asset";
        AssetDatabase.CreateAsset(combinedMesh, path);
        AssetDatabase.SaveAssets();
#endif

        MeshCollider meshCollider = GetComponent<MeshCollider>();
        if (meshCollider == null)
            meshCollider = gameObject.AddComponent<MeshCollider>();

        meshCollider.sharedMesh = combinedMesh;

#if UNITY_EDITOR
        // Mark the object dirty so Unity knows the prefab/scene changed
        EditorUtility.SetDirty(this);
        EditorUtility.SetDirty(meshCollider);
#endif
    }

    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        _bosses.Append(this);
        _fish = GetComponent<Fish>();
        _navVolumeAgent = GetComponent<NavVolumeAgent>();
        _navVolumeAgent._speed = _speed;
        _navVolumeAgent.MovementTurnSpeed = _rotationSpeed;
        _speedModifier = 1.0f;
        _currentShotCooldown = _shotCooldown;
        //_objectRenderer = GetComponent<Renderer>();
        _animator = GetComponent<Stage1BossAnimator>();
        _audioSource = GetComponent<AudioSource>();
        _ambientCooldown = 0f;
        _soundEffectCooldown = 0f;
    }

    private void Start()
    {
        _submarine = SubmarineMovement.Instance.transform;
        StartCoroutine(AmbientGrowl());
    }

    private void FixedUpdate()
    {
        _ambientCooldown = Mathf.Clamp(_ambientCooldown - Time.deltaTime / _bosses.Count, 0, _ambientCooldown);
        _soundEffectCooldown =
            Mathf.Clamp(_soundEffectCooldown - Time.deltaTime / _bosses.Count, 0, _soundEffectCooldown);
        ChangeState();
        if (CurrentState != Stage1BossStates.Pursuing)
        {
            _nextFleeRepathTime = 0f;
        }

        if (CurrentState != Stage1BossStates.Defensive)
        {
            _navVolumeAgent._speed = _speed * _speedModifier;
        }
        else
        {
            _navVolumeAgent._speed = _speed * (1 - (1 - _speedModifier) / 2);
        }

        if (CurrentState == Stage1BossStates.Patrolling)
        {
            PatrollingUpdate();
        }
        else if (CurrentState == Stage1BossStates.Pursuing)
        {
            PursuingUpdate();
        }
        else if (CurrentState == Stage1BossStates.Fleeing)
        {
            FleeingUpdate();
        }
        else if (CurrentState == Stage1BossStates.Tiring)
        {
            TiringUpdate();
        }
        else
        {
            DefensiveUpdate();
        }
    }

    // Public Methods
    public void SetPatrolTarget(Vector3 target)
    {
        _currentPatrolTarget = target;
    }

    // Private Methods
    private void ChangeState()
    {
        float subDistance = DistanceToSub();
        if (CurrentState == Stage1BossStates.Patrolling)
        {
            if (subDistance <= _detectionDistance)
            {
                bool foundAlly = false;
                foreach (Stage1Boss member in _bosses)
                {
                    if (member != this && Vector3.Distance(transform.position, member.transform.position) <=
                        _communicationDistance)
                    {
                        member.CurrentState = Stage1BossStates.Pursuing;
                        member._navVolumeAgent._freezeRotationX = true;
                        member._navVolumeAgent._freezeRotationY = true;
                        member._navVolumeAgent._freezeRotationZ = true;
                        foundAlly = true;
                    }
                }

                if (!foundAlly)
                {
                    CurrentState = Stage1BossStates.Fleeing;
                }
                else
                {
                    CurrentState = Stage1BossStates.Pursuing;
                    _navVolumeAgent._freezeRotationX = true;
                    _navVolumeAgent._freezeRotationY = true;
                    _navVolumeAgent._freezeRotationZ = true;
                    if (_soundEffectCooldown == 0f)
                    {
                        _audioSource.PlayOneShot(_engageClip);
                        _soundEffectCooldown = 10f;
                    }
                }
            }
        }
        else if (CurrentState == Stage1BossStates.Pursuing)
        {
            if (subDistance > _looseDistance ||
                (Vector3.Distance(transform.position, _currentPatrolTarget) > _disengageDistance) &&
                Vector3.Distance(transform.position, _currentPatrolTarget) <
                Vector3.Distance(_submarine.position, _currentPatrolTarget))
            {
                CurrentState = Stage1BossStates.Patrolling;
                if (_soundEffectCooldown == 0f)
                {
                    _audioSource.PlayOneShot(_disengageClip);
                    _soundEffectCooldown = 10f;
                }

                _navVolumeAgent._freezeRotationX = false;
                _navVolumeAgent._freezeRotationY = false;
                _navVolumeAgent._freezeRotationZ = false;
            }

            if (_pursueTime > _timeTillEndPursue)
            {
                CurrentState = Stage1BossStates.Patrolling;
                if (_soundEffectCooldown == 0f)
                {
                    _audioSource.PlayOneShot(_disengageClip);
                    _soundEffectCooldown = 10f;
                }
            }
        }
        else if (CurrentState == Stage1BossStates.Fleeing)
        {
            if (subDistance <= _looseDistance)
            {
                // 10 is a placeholder for how many seconds we want to have them flee for before tiring
                if (_fleeTime > _timeTillTire)
                {
                    CurrentState = Stage1BossStates.Tiring;
                }
            }
            else
            {
                CurrentState = Stage1BossStates.Patrolling;
            }
        }
        else if (CurrentState == Stage1BossStates.Tiring)
        {
            if (subDistance <= _looseDistance)
            {
                // 10 is a placeholder for the threat distance when they turn around and engage defences and atatack
                if (subDistance <= _defensiveDistance)
                {
                    CurrentState = Stage1BossStates.Defensive;
                    _navVolumeAgent._freezeRotationX = true;
                    _navVolumeAgent._freezeRotationY = true;
                    _navVolumeAgent._freezeRotationZ = true;
                }
                else
                {
                    CurrentState = Stage1BossStates.Tiring;
                }
            }
            else
            {
                CurrentState = Stage1BossStates.Patrolling;
            }
        }
        else if (CurrentState == Stage1BossStates.Defensive)
        {
            if (subDistance > _looseDistance ||
                (Vector3.Distance(transform.position, _currentPatrolTarget) > _disengageDistance) &&
                Vector3.Distance(transform.position, _currentPatrolTarget) <
                Vector3.Distance(_submarine.position, _currentPatrolTarget))
            {
                CurrentState = Stage1BossStates.Patrolling;
                if (_soundEffectCooldown == 0f)
                {
                    _audioSource.PlayOneShot(_disengageClip);
                    _soundEffectCooldown = 10f;
                }

                _navVolumeAgent._rotationOffset.y = 0;
            }
        }
    }

    public float DistanceToSub()
    {
        return Vector3.Magnitude(transform.position - _submarine.position);
    }

    private void PatrollingUpdate()
    {
        //_objectRenderer.material.color = Color.blue;
        _speedModifier = Mathf.Clamp(_speedModifier + Time.deltaTime * _speedRecoveryRate / 2, 0, 1f);
        _fish.SetDestination(_currentPatrolTarget);
        _fleeTime = Mathf.Clamp(_fleeTime - Time.deltaTime / 2, 0f, _fleeTime);
        _pursueTime = 0f;
        //Debug.Log(_fish.GetLastDestination());
    }

    private void PursuingUpdate()
    {
        // _objectRenderer.material.color = Color.red;
        //Debug.Log("Pursuing update");
        Vector3 direction = (transform.position - _submarine.position).normalized;
        if (Time.time >= _nextFleeRepathTime && !_navVolumeAgent.IsPathPending)
        {
            _nextFleeRepathTime = Time.time + _fleeRepathInterval;
            Vector3 destination = _submarine.position + direction * _defensiveDistance;
            if (!_fish.SetDestination(destination))
            {
                Debug.Log("Ran into a problem with making the S1B backup");
            }
        }

        //transform.LookAt(_submarine);

        Quaternion targetRotation = Quaternion.LookRotation(-direction);

        transform.rotation =
            Quaternion.RotateTowards(transform.rotation, targetRotation, _rotationSpeed * Time.deltaTime);

        _navVolumeAgent._initialEuler = transform.rotation.eulerAngles;


        _currentShotCooldown = Mathf.Clamp(_currentShotCooldown - Time.deltaTime, 0f, _currentShotCooldown);
        if (_currentShotCooldown == 0f)
        {
            StartCoroutine(FireProjectile());
        }

        _pursueTime += Time.deltaTime;
    }

    private void FleeingUpdate()
    {
        // _objectRenderer.material.color = Color.green;
        Vector3 direction = (transform.position - _submarine.position).normalized;
        // Vector3 destination = transform.position + direction * _fleeDistance;
        if (Time.time >= _nextFleeRepathTime && !_navVolumeAgent.IsPathPending)
        {
            _nextFleeRepathTime = Time.time + _fleeRepathInterval;
            Vector3 destination = transform.position + direction * _fleeDistance;
            if (!_fish.SetDestination(destination))
            {
                Debug.Log("Ran into a problem with making the S1B backup");
            }
        }

        _fleeTime += Time.deltaTime;
    }

    private void TiringUpdate()
    {
        //_objectRenderer.material.color = Color.lightBlue;
        _speedModifier = Mathf.Clamp(_speedModifier - Time.deltaTime * _speedRecoveryRate, _minimumSpeedModifier, 1f);
        Vector3 direction = (transform.position - _submarine.position).normalized;
        if (Time.time >= _nextFleeRepathTime && !_navVolumeAgent.IsPathPending)
        {
            _nextFleeRepathTime = Time.time + _fleeRepathInterval;
            Vector3 destination = transform.position + direction * _fleeDistance;
            if (!_fish.SetDestination(destination))
            {
                Debug.Log("Ran into a problem with making the S1B backup");
            }
        }

        _fleeTime += Time.deltaTime;
    }

    private void DefensiveUpdate()
    {
        //_objectRenderer.material.color = Color.orange;
        Vector3 direction = (transform.position - _submarine.position).normalized;
        if (Time.time >= _nextFleeRepathTime && !_navVolumeAgent.IsPathPending &&
            Vector3.Distance(transform.position, _submarine.position) < _defensiveDistance / 1.5f)
        {
            _nextFleeRepathTime = Time.time + _fleeRepathInterval;
            Vector3 destination = _submarine.position + direction * _defensiveDistance / 1.5f;
            if (!_fish.SetDestination(destination))
            {
                Debug.Log("Ran into a problem with making the S1B backup");
            }
        }

        Quaternion targetRotation = Quaternion.LookRotation(-direction);

        transform.rotation =
            Quaternion.RotateTowards(transform.rotation, targetRotation, _rotationSpeed * Time.deltaTime);

        _navVolumeAgent._initialEuler = transform.rotation.eulerAngles;

        _currentShotCooldown = Mathf.Clamp(_currentShotCooldown - 3 * Time.deltaTime, 0f, _currentShotCooldown);
        if (_currentShotCooldown == 0f)
        {
            StartCoroutine(FireProjectile());
        }
    }

    #if UNITY_EDITOR
    private void OnDrawGizmos()
    {
        if (Application.isPlaying && _fish._debugFlags.ShowS1BDebugSpheres)
        {
            if (CurrentState == Stage1BossStates.Patrolling)
            {
                Gizmos.color = ChangeAlpha(Color.red, 0.25f);
                Gizmos.DrawSphere(transform.position, _detectionDistance);
                Gizmos.color = ChangeAlpha(Color.blue, 0.25f);
                Gizmos.DrawSphere(transform.position, _communicationDistance);
            }
            else if (CurrentState == Stage1BossStates.Pursuing)
            {
                Gizmos.color = ChangeAlpha(Color.green, 0.25f);
                Gizmos.DrawSphere(transform.position, _looseDistance);
                Gizmos.color = ChangeAlpha(Color.darkGreen, 0.25f);
                Gizmos.DrawSphere(_currentPatrolTarget, _disengageDistance);
            }
            else if (CurrentState == Stage1BossStates.Fleeing)
            {
                Gizmos.color = ChangeAlpha(Color.green, 0.25f);
                Gizmos.DrawSphere(transform.position, _looseDistance);
                Handles.Label(transform.position + Vector3.up * 10, (_timeTillTire - _fleeTime).ToString());
                Handles.Label(transform.position + Vector3.up * 5, _speedModifier.ToString());
            }
            else if (CurrentState == Stage1BossStates.Tiring)
            {
                Gizmos.color = ChangeAlpha(Color.green, 0.25f);
                Gizmos.DrawSphere(transform.position, _looseDistance);
                Gizmos.color = ChangeAlpha(Color.red, 0.25f);
                Gizmos.DrawSphere(transform.position, _detectionDistance);
                Handles.Label(transform.position + Vector3.up * 10, (_timeTillTire - _fleeTime).ToString());
                Handles.Label(transform.position + Vector3.up * 5, _speedModifier.ToString());
            }
            else if (CurrentState == Stage1BossStates.Defensive)
            {
                Gizmos.color = ChangeAlpha(Color.green, 0.25f);
                Gizmos.DrawSphere(transform.position, _looseDistance);
                Gizmos.color = ChangeAlpha(Color.darkGreen, 0.25f);
                Gizmos.DrawSphere(_currentPatrolTarget, _disengageDistance);
            }
        }
    }
    #endif

    private Color ChangeAlpha(Color color, float alpha)
    {
        return new Color(color.r, color.g, color.b, alpha);
    }

    private IEnumerator FireProjectile()
    {
        // Debug.Log("Tried to fire");
        _currentShotCooldown = _shotCooldown;
        _animator.Fire();
        _audioSource.PlayOneShot(_fireClip);
        yield return new WaitForSeconds(_animator._jawOpeningDuration);
        GameObject projectile = Instantiate(_projectilePrefab, _projectileSpawn);
        projectile.transform.SetParent(null);
        projectile.transform.position = _projectileSpawn.position;
    }

    private IEnumerator AmbientGrowl()
    {
        yield return new WaitForSeconds(Random.Range(_minAmbientGap, _maxAmbientGap));
        while (_ambientCooldown > 0f)
        {
            yield return new WaitForSeconds(_ambientCooldown);
        }

        _ambientCooldown = 20f;
        _audioSource.PlayOneShot(_ambientGrowl);
    }

    /*private void GoNextPoint()
    {
        if (_submarine != null || _points == null || _points.Length == 0)
        {
            return;
        }

        _currentPoint = (_currentPoint + 1) % _points.Length;
    }

    private void OnDetectedSubmarine(GameObject submarine)
    {
        _submarine = submarine.transform;
        _nextFleeRepathTime = 0f;
    }

    private void OnLostSubmarine()
    {
        _submarine = null;
    }

    private void Flee()
    {
        Vector3 direction = (transform.position - _submarine.position).normalized;
        Vector3 destination = transform.position + direction * _fleeDistance;
        _fish.SetDestination(destination);
    }*/
}