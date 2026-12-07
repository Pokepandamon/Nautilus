
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    // Fields
    [SerializeField] private AudioSource _source1;
    [SerializeField] private AudioSource _source2;
    [SerializeField] private AudioSource _source3;

    public static AudioManager Instance;
    
    // Properties
    
    // Events / Delegates
    
    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
        }
        else
        {
            Instance = this;
        }
    }
    
    // Public Methods
    public bool PlaySound(AudioClip clip)
    {
        if (!_source1.isPlaying)
        {
            _source1.PlayOneShot(clip);
            return true;
        }
        if (!_source2.isPlaying)
        {
            _source2.PlayOneShot(clip);
            return true;
        }
        if (!_source3.isPlaying)
        {
            _source3.PlayOneShot(clip);
            return true;
        }

        return false;
    }
    
    // Private Methods
    
}
