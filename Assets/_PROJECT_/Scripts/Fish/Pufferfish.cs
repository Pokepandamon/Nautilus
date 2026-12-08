using UnityEngine;

[RequireComponent(typeof(Fish))]
public class Pufferfish : MonoBehaviour
{
    // Fields
    [SerializeField] private float _puffSize;
    [SerializeField] private float _puffSpeed = 5f;
    [SerializeField] private Transform _spikeySide;

    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _inflateClip;
    [SerializeField] private AudioClip _deflateClip;

    private Fish _fish;
    private Vector3 _initialScale;
    private Vector3 _targetScale;

    private bool _harpoonDetected;
    private bool _submarineDetected;
    private bool _puffed;
    
    // Properties

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        _fish = GetComponent<Fish>();
        _initialScale = _spikeySide.localScale;
        _targetScale = _initialScale;
    }

    private void OnEnable()
    {
        _fish.DetectedSubmarine += OnSubmarineDetection;
        _fish.DetectedHarpoon += OnHarpoonDetection;
        _fish.LostHarpoon += OnHarpoonLoss;
        _fish.LostSubmarine += OnSubmarineLoss;
    }

    private void OnDisable()
    {
        _fish.DetectedSubmarine -= OnSubmarineDetection;
        _fish.DetectedHarpoon -= OnHarpoonDetection;
        _fish.LostHarpoon -= OnHarpoonLoss;
        _fish.LostSubmarine -= OnSubmarineLoss;
    }

    private void Update()
    {
        float t = 1f - Mathf.Exp(-_puffSpeed * Time.deltaTime);
        _spikeySide.localScale = Vector3.Lerp(_spikeySide.localScale, _targetScale, t);
        if (!_puffed && (_harpoonDetected || _submarineDetected))
        {
            Puff();
            _puffed = true;
        }
        else if(_puffed && !_harpoonDetected && !_submarineDetected)
        {
            Deflate();
            _puffed = false;
        }
    }

    // Public Methods

    // Private Methods
    private void OnHarpoonDetection(GameObject _)
    {
        Debug.Log("Harppon!");
        _harpoonDetected = true;
    }

    private void OnHarpoonLoss()
    {
        _harpoonDetected = false;
    }

    private void OnSubmarineDetection(GameObject _)
    {
        _submarineDetected = true;
    }

    private void OnSubmarineLoss()
    {
        _submarineDetected = false;
    }
    
    private void Puff()
    {
        _targetScale = Vector3.one * _puffSize;
        _fish.IsCatchable = false;
        _audioSource.PlayOneShot(_inflateClip);
    }

    private void Deflate()
    {
        _targetScale = _initialScale;
        _fish.IsCatchable = true;
        _audioSource.PlayOneShot(_deflateClip);
    }
}