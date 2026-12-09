using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class RadarPing : MonoBehaviour
{
    // Fields

    // Properties
    public float PingLifetime { get; set; } = 1f;

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Start()
    {
        StartCoroutine(NewPingPulse());
        StartCoroutine(FadeOut());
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

    private IEnumerator FadeOut()
    {
        float elapsedTime = 0f;
        float duration = PingLifetime;

        Image image = GetComponent<Image>();
        
        while (elapsedTime < duration)
        {
            float t = elapsedTime / duration;
            
            Color color = image.color;
            color.a = Mathf.Lerp(1f, 0f, t);
            image.color = color;
            
            elapsedTime += Time.deltaTime;
            yield return null;
        }
    }
}