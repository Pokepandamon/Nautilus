using System.Collections;
using UnityEngine;

public class RadarPing : MonoBehaviour
{
    // Fields

    // Properties

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Start()
    {
        StartCoroutine(NewPingPulse());
    }

    // Public Methods

    // Private Methods
    private IEnumerator NewPingPulse()
    {
        transform.localScale = new Vector3(2f, 2f, 2f);

        float elapsedTime = 0f;
        float duration = 0.25f;

        while (elapsedTime < duration)
        {
            float t = elapsedTime / duration;
            float scale = Mathf.Lerp(2f, 1f, t);
            transform.localScale = new Vector3(scale, scale, scale);
            elapsedTime += Time.deltaTime;
            yield return null;
        }
    }
}