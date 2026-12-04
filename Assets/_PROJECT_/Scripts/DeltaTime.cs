
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DeltaTime : MonoBehaviour
{
    // Fields
    [SerializeField] private float _deltaTime;
    
    // Properties
    
    // Events / Delegates
    
    // Monobehaviour Methods (Awake, Start, Update, ...)
    
    void Update()
    {
        if (Time.timeScale != 0)
        {
            Time.timeScale = _deltaTime;
        }
    }
    
    // Public Methods
    
    // Private Methods
    
}
