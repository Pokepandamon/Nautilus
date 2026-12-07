using System;
using UnityEngine;

public class HarpoonTip : MonoBehaviour
{
    public event Action<Fish> HitFish;
    public AudioClip _breakClip;

    private void OnTriggerEnter(Collider other) => TryHit(other);
    private void OnCollisionEnter(Collision collision) => TryHit(collision.collider);

    private void TryHit(Collider other)
    {
        Fish fish = other.GetComponentInParent<Fish>();
        if (fish != null)
            HitFish?.Invoke(fish);

        if (other.CompareTag("Hurts"))
        {
            AudioManager.Instance.PlaySound(_breakClip);
            Destroy(transform.parent.gameObject);
        }
    }
}