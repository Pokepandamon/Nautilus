
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SubmarineDock : MonoBehaviour
{
    // Fields

    [SerializeField] private Transform submarine;
    [SerializeField] private string villageSceneName = "Village";

    private SubmarineOxygen _oxygen;
    private bool hasLeftDock = false;
    private bool isLoading = false;

    // Properties

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)

    private void Awake()
    {
        if (submarine == null)
        {
            return;
        }

        _oxygen = submarine.GetComponent<SubmarineOxygen>();
    }

    private void Start()
    {
        if (_oxygen == null || !_oxygen.isActiveAndEnabled ||
            !TryGetComponent(out Collider dockCollider) || !submarine.TryGetComponent(out Collider hullCollider))
        {
            return;
        }

        // Scene loading can run an Update before the first dock trigger event.
        bool startsAtDock = Physics.ComputePenetration(
            dockCollider, transform.position, transform.rotation,
            hullCollider, submarine.position, submarine.rotation,
            out _, out _);
        _oxygen.SetAtDock(startsAtDock);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsSubmarine(other))
            return;

        _oxygen?.SetAtDock(false);
        hasLeftDock = true;

        Debug.Log("Submarine left dock. Fishing trip started!");
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsSubmarine(other))
            return;

        if (isLoading)
            return;

        if (!hasLeftDock)
        {
            _oxygen?.SetAtDock(true);
            return;
        }

        isLoading = true;
        _oxygen?.RefillAtDock();

        Debug.Log("Submarine returned to dock. Loading village!");

        SceneManager.LoadScene(villageSceneName);
    }

    // Public Methods

    // Private Methods

    private bool IsSubmarine(Collider other)
    {
        return submarine != null &&
               (other.transform == submarine ||
                (other.transform.IsChildOf(submarine) && !other.CompareTag("Net")));
    }
}
