using UnityEngine;
using UnityEngine.InputSystem;

public class Radar : MonoBehaviour
{
    // Fields
    [SerializeField] private Transform _subTransform;
    [SerializeField] private float _capsuleMaxY;
    [SerializeField] private float _capsuleMinY;
    [SerializeField] private float _capsuleRadius;

    private InputAction _radarAction;

    // Properties

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        _radarAction = InputSystem.actions.FindAction("Radar");
    }

    private void Update()
    {
        if (_radarAction.WasPressedThisFrame())
        {
            Scan();
        }
    }

    // Public Methods

    // Private Methods
    private void Scan()
    {
        Vector3 top = new Vector3(_subTransform.position.x, _capsuleMaxY, _subTransform.position.z);
        Vector3 bottom = new Vector3(_subTransform.position.x, _capsuleMinY, _subTransform.position.z);
        Collider[] colliders = Physics.OverlapCapsule(top, bottom, _capsuleRadius);
        foreach (Collider collider in colliders)
        {
            Fish fish = collider.GetComponent<Fish>();
            if (fish != null)
            {
                // do something with the fish
                Debug.Log("Fish detected: " + fish.name);
            }
        }
    }
}