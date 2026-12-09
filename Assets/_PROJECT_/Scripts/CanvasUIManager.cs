using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class CanvasUIManager : MonoBehaviour {

    // Fields

    private const float LowOxygenSeconds = 15f;
    private static readonly Color LowOxygenColor = new Color32(255, 183, 81, 255);

    [SerializeField] private GameObject _controlsPanel;
    [SerializeField] private GameObject _pauseMenu;
    [SerializeField] private Slider _oxygenBar;
    [SerializeField] private Image _oxygenIcon;
    [SerializeField] private TMP_Text _fishBagText;
    [SerializeField] private Slider _fogClearBar;
    [SerializeField] private GameObject _harpoonReticle;

    private InputAction _pauseAction;
    private SubmarineHealth _submarineHealth;
    private SubmarineOxygen _oxygen;
    private Image _oxygenFill;
    private Color _oxygenFillColor;
    private Color _oxygenIconColor;
    private bool _oxygenIsLow;

    private bool _isPaused = false;

    private float _fogClearRemainingTime;

    // Properties

    // Events / Delegates

    public static event Action OnPause;
    public static event Action OnResume;

    public static CanvasUIManager Instance;

    // Monobehaviour Methods (Awake, Start, Update, ...)

    public void Awake(){
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
        }
        _pauseAction = InputSystem.actions.FindAction("Pause");
        if (_harpoonReticle != null)
        {
            _harpoonReticle.SetActive(false);
        }
    }

    private void OnEnable(){
        if(_pauseAction != null){
            _pauseAction.performed += OnPauseTriggered;
            _pauseAction.Enable();
        }

        if (_fishBagText != null)
        {
            InventoryManager.OnInventoryChange += RefreshFishBagCount;
            RefreshFishBagCount();
        }
    }

    private void OnDisable(){
        if(_pauseAction != null){
            _pauseAction.performed -= OnPauseTriggered;
            _pauseAction.Disable();
        }

        InventoryManager.OnInventoryChange -= RefreshFishBagCount;
    }

    private void Start()
    {
        RefreshFishBagCount();
        SubmarineMovement submarine = SubmarineMovement.Instance;
        if (submarine == null)
        {
            return;
        }

        _submarineHealth = submarine.GetComponent<SubmarineHealth>();
        _oxygen = submarine.GetComponent<SubmarineOxygen>();
        if (_oxygen == null || !_oxygen.isActiveAndEnabled || _oxygenBar == null ||
            _oxygenBar.fillRect == null || !_oxygenBar.fillRect.TryGetComponent(out _oxygenFill))
        {
            return;
        }

        _oxygenBar.maxValue = _oxygen.CapacitySeconds;
        _oxygenFillColor = _oxygenFill.color;
        if (_oxygenIcon != null)
        {
            _oxygenIconColor = _oxygenIcon.color;
        }
    }

    private void LateUpdate()
    {
        if (_harpoonReticle != null)
        {
            SubmarineMovement submarine = SubmarineMovement.Instance;
            bool showReticle = Time.timeScale > 0f && submarine != null && submarine.IsAimingHarpoon;
            if (_harpoonReticle.activeSelf != showReticle)
            {
                _harpoonReticle.SetActive(showReticle);
            }
        }

        if (_oxygenBar != null && _oxygenFill != null && _oxygen != null)
        {
            float remaining = _oxygen.RemainingSeconds;
            _oxygenBar.SetValueWithoutNotify(remaining);
            _oxygenFill.enabled = remaining > 0f;
            bool low = remaining <= LowOxygenSeconds;
            if (_oxygenIsLow != low)
            {
                _oxygenIsLow = low;
                _oxygenFill.color = low ? LowOxygenColor : _oxygenFillColor;
                if (_oxygenIcon != null)
                {
                    _oxygenIcon.color = low ? LowOxygenColor : _oxygenIconColor;
                }
            }
        }

        if (_fogClearBar != null && _fogClearBar.gameObject.activeSelf)
        {
            _fogClearRemainingTime = Mathf.Max(0f, _fogClearRemainingTime - Time.deltaTime);
            _fogClearBar.SetValueWithoutNotify(_fogClearRemainingTime);
        }
    }

    // Public Methods

    public void RestartGame(){
        Time.timeScale = 1f;
        SceneManager.LoadScene("Village_testing");
    }

    public void QuitGame(){
        Time.timeScale = 1f;
        SceneManager.LoadScene("Title");
    }

    public void ResumeGame(){
        OnResume?.Invoke();
		Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        _isPaused = false; 
        _pauseMenu.SetActive(false);
        Time.timeScale = 1f;
    }

    public void PauseGame()
    {
        OnPause?.Invoke();
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        _isPaused = true; 
        _pauseMenu.SetActive(true);
        Time.timeScale = 0f;
    }

    public void ReturnToVillage()
    {
        Time.timeScale = 1.0f;
        SceneManager.LoadScene("Village_testing");
    }

    public IEnumerator StartFogClear(float time)
    {
        if (_fogClearBar == null)
        {
            yield break;
        }

        _fogClearBar.gameObject.SetActive(true);
        _fogClearBar.maxValue = time;
        _fogClearRemainingTime = time;
        yield return new WaitForSeconds(time);
        _fogClearBar.gameObject.SetActive(false);
    }

    // Private Methods

    private void RefreshFishBagCount()
    {
        InventoryManager inventory = InventoryManager.instance;
        if (_fishBagText != null && inventory != null)
        {
            _fishBagText.text = $"Fish Bag: {inventory.FishCount}/{inventory.maxBagCapacity}";
        }
    }

    private void OnPauseTriggered(InputAction.CallbackContext context)
    {
        if (_submarineHealth != null && _submarineHealth.IsDead)
        {
            return;
        }

        if (_isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }
}