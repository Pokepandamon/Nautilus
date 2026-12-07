using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class CaveEntrance : MonoBehaviour
{
    [SerializeField] private string targetSceneName = "Mecha Orca Cave"; // Name of the destination scene

    private bool isLoading = false;

    private void OnTriggerEnter(Collider other)
    {
        if (!IsPlayer(other))
        {
            Debug.Log("Trigger entered by non-player: " + other.gameObject.name);
            return;
        }

        if (isLoading)
            return;

        isLoading = true;
        Debug.Log($"Player entered trigger! Loading cave scene: {targetSceneName}");

        SceneManager.LoadScene(targetSceneName);
    }

    private bool IsPlayer(Collider other)
    {
        return other.GetComponentInParent<SubmarineMovement>() != null;
    }
    
}
