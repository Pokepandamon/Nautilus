using System.Collections;
using UnityEngine;

public class Radar : MonoBehaviour
{
    // Fields
    [SerializeField] private Transform _subTransform;
    [SerializeField] private Transform _pointerTransform;
    [SerializeField] private float _capsuleMaxY;
    [SerializeField] private float _capsuleMinY;
    [SerializeField] private float _capsuleRadius;
    [SerializeField] private GameObject _pingPrefab;
    [SerializeField] private float _pingInterval;
    [SerializeField] private RectTransform _homeIconTransform;
    [SerializeField] private Transform _homeLocation;

    private RectTransform _rectTransform;

    // Properties

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        _rectTransform = GetComponent<RectTransform>();
    }

    private void Start()
    {
        StartCoroutine(DoScans());
    }

    private void Update()
    {
        // subtract 90 because of the way the sub prefab is rotated
        _pointerTransform.rotation = Quaternion.Euler(0, 0, -_subTransform.eulerAngles.y - 90);

        Vector3 subPosition = _subTransform.position;
        Vector3 homePosition = _homeLocation.position;
        float x = (homePosition.x - subPosition.x) / (_capsuleRadius * 2) * _rectTransform.rect.width;
        float y = (homePosition.z - subPosition.z) / (_capsuleRadius * 2) * _rectTransform.rect.height;
        _homeIconTransform.anchoredPosition = Vector2.ClampMagnitude(new Vector2(x, y), _rectTransform.rect.width / 2);
    }

    // Public Methods

    // Private Methods
    private IEnumerator DoScans()
    {
        while (true)
        {
            yield return new WaitForSeconds(_pingInterval);
            Scan();
        }
    }

    private void Scan()
    {
        foreach (Transform child in transform)
        {
            if (child.gameObject != _pointerTransform.gameObject
                && child.gameObject != _homeIconTransform.gameObject)
            {
                Destroy(child.gameObject);
            }
        }

        Vector3 top = new Vector3(_subTransform.position.x, _capsuleMaxY, _subTransform.position.z);
        Vector3 bottom = new Vector3(_subTransform.position.x, _capsuleMinY, _subTransform.position.z);
        Collider[] colliders = Physics.OverlapCapsule(top, bottom, _capsuleRadius);
        foreach (Collider collider in colliders)
        {
            Fish fish = collider.GetComponent<Fish>();
            if (fish != null)
            {
                Vector3 fishPosition = fish.transform.position;
                Vector3 subPosition = _subTransform.position;
                float x = (fishPosition.x - subPosition.x) / (_capsuleRadius * 2) * _rectTransform.rect.width;
                float y = (fishPosition.z - subPosition.z) / (_capsuleRadius * 2) * _rectTransform.rect.height;

                GameObject ping = Instantiate(_pingPrefab, transform);
                ping.GetComponent<RectTransform>().anchoredPosition = new Vector2(x, y);
                ping.GetComponent<RadarPing>().PingLifetime = _pingInterval;
            }
        }
    }
}