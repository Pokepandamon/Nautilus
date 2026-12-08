using System;
using TMPro;
using UnityEngine;

public class SubmarineHealth : MonoBehaviour
{
    // Fields

    [SerializeField] private int _maxHealth = 3;
    [SerializeField] private HealthBar _healthBar;
    [SerializeField] private GameObject _deathPanel;
    [SerializeField] private TMP_Text _deathMessage;

    [SerializeField] private AudioClip _submarineHurt;
    [SerializeField] private AudioClip _submarineBreak;

    private AudioSource _audioSource;

    private int _currentSubHp;
    private float _nextDamageTime;
    private float _damageCooldown = 1f;

    // Properties

    public bool IsDead { get; private set; }

    // Events / Delegates

    public static event Action OnDeath;

    // Monobehaviour Methods (Awake, Start, Update, ...)

    private void Awake()
    {
        _audioSource = GetComponent<AudioSource>();
        _currentSubHp = _maxHealth;

        if (_healthBar != null)
        {
            _healthBar.SetMaxHealth(_maxHealth);
        }
    }

    // Public Methods

    public void TakeDamage(int damage)
    {
        if (IsDead || Time.time < _nextDamageTime)
        {
            return;
        }

        _nextDamageTime = Time.time + _damageCooldown;
        _currentSubHp -= damage;
        _currentSubHp = Mathf.Clamp(_currentSubHp, 0, _maxHealth); //make sure the health doesn't drop below 0 
        Debug.Log("Sub got hit, health decreased by 1");

        if (_currentSubHp == 0)
        {
            Die();
            return;
        }

        if (_healthBar != null)
        {
            _healthBar.SetHealth(_currentSubHp);
        }

        _audioSource.PlayOneShot(_submarineHurt);
    }

    public void RunOutOfOxygen()
    {
        Die("Out of oxygen");
    }

    // Private Methods

    private void Die(string message = null)
    {
        if (IsDead)
        {
            return;
        }

        IsDead = true;
        _currentSubHp = 0;
        if (_healthBar != null)
        {
            _healthBar.SetHealth(_currentSubHp);
        }

        if (_deathMessage != null && message != null)
        {
            _deathMessage.text = message;
        }

        InventoryManager.instance?.ClearFishBag();
        Time.timeScale = 0f;
        OnDeath?.Invoke();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        if (_deathPanel != null)
        {
            _deathPanel.SetActive(true);
        }

        if (_audioSource != null && _submarineBreak != null)
        {
            _audioSource.PlayOneShot(_submarineBreak);
        }

        Debug.Log("The submarine has sunk");
    }
}