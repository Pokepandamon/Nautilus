
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Net : MonoBehaviour
{
    // Fields
    
    // Properties
    [SerializeField] private AudioSource _audioSource;
    [SerializeField] private AudioClip _rippingSound;
    
    // Events / Delegates
    
    // Monobehaviour Methods (Awake, Start, Update, ...)

    private void OnTriggerEnter(Collider other)
    {
        if (other.gameObject.CompareTag("Hurts"))
        {
            // Debug.Log("Net ripped :(");
            // _audioSource.PlayOneShot(_rippingSound);
            Destroy(gameObject);
        }
    }

    // Public Methods
    
    // Private Methods
    
}
