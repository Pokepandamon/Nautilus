using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CaveEntrance : MonoBehaviour
{
    // Fields

    [SerializeField] private string targetSceneName = "Mecha Orca Cave"; // Name of the destination scene

    private bool isLoading = false;

    // Properties

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)

    private void OnTriggerEnter(Collider other)
    {
        SubmarineMovement submarine = other.GetComponentInParent<SubmarineMovement>();
        if (submarine == null || other.CompareTag("Net"))
        {
            Debug.Log("Trigger entered by non-player: " + other.gameObject.name);
            return;
        }

        if (isLoading)
            return;

        isLoading = true;
        if (submarine.TryGetComponent(out SubmarineOxygen oxygen) && oxygen.isActiveAndEnabled)
        {
            oxygen.CarryOverTo(targetSceneName);
        }
        Debug.Log($"Player entered trigger! Loading cave scene: {targetSceneName}");

        SceneManager.LoadScene(targetSceneName);
    }

    // Public Methods

    // Private Methods

}
