
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

public class S1BNPC : InteractableBase
{
    // Fields
    [SerializeField] private VillageState _state;
    [SerializeField] private GameObject _tutorialScreen;
    [SerializeField] private Transform _firstTimePosition;
    [SerializeField] private Transform _normalPosition;
    [SerializeField] private float textSpeed;
    [SerializeField] private GameObject _normalGUI;

    [SerializeField] private FishData _S1BData;
    [SerializeField] private SubUpgrades _subUpgrades;

    [SerializeField] private AudioClip[] _clips;
    //private Renderer _renderer;

    private AudioSource _source;
    private int _tutorialProgress;
    private int _mesasaurProgress;
    private int _hintProgress;
    private GameObject _button1;
    private TMP_Text _button1Text;
    private GameObject _button2;
    private TMP_Text _button2Text;
    private GameObject _button3;
    private TMP_Text _button3Text;
    private Coroutine _currentCoroutine;
    private TMP_Text textBox;
    private Vector3 _defaultCameraStart;

    private Animator _animator; 
        
    // Properties
    
    // Events / Delegates
    
    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        //_renderer = GetComponent<Renderer>();
        _source = GetComponent<AudioSource>();
        _button1 = _tutorialScreen.transform.GetChild(2).gameObject;
        _button2 = _tutorialScreen.transform.GetChild(3).gameObject;
        _button3 = _tutorialScreen.transform.GetChild(4).gameObject;
        _button1Text = _button1.GetComponentInChildren<TMP_Text>();
        _button2Text = _button2.GetComponentInChildren<TMP_Text>();
        _button3Text = _button3.GetComponentInChildren<TMP_Text>();
        textBox = _tutorialScreen.transform.GetChild(1).gameObject.GetComponent<TMP_Text>();
        _animator = GetComponentInChildren<Animator>();
    }
    void Start()
    {
        _defaultCameraStart = PlayerCamera.Instance.transform.position;
        //Debug.Log("You have gone to the village " + _state.TimesVisited + " time(s)");
        if (_state.TimesVisited == 0)
        {
            PlayerCamera.Instance.Animator.enabled = true;
            _mesasaurProgress = -2;
            _hintProgress = -2;
            _animator.SetTrigger("Greeting");
             transform.position = _firstTimePosition.position;
            _tutorialScreen.SetActive(true);
            _button2Text.text = "Next";
            _button2.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            PlayerCamera.Instance.Disabled = true;
            _source.Stop();
            _source.PlayOneShot(_clips[0]);
            _currentCoroutine = StartCoroutine(ShowText("Hello! Welcome to San Fluid Obispo! It's so nice for you to have volunteered to catch the <#FF0000>MECHA-ORCA</color>"));
        }
        else
        {
            _normalGUI.SetActive(true);
            _tutorialProgress = -1;
            transform.position = _normalPosition.position;
        }

        //_renderer.enabled = true;
        
        // TODO: Uncomment
        _state.TimesVisited = _state.TimesVisited + 1;
        //Debug.Log("You have gone to the village " + _state.TimesVisited + " time(s)");
    }
    
    // Public Methods
    public override void Interact(){
        Debug.Log("Megan interacted");
        if (_tutorialProgress > 0)
        {
            _mesasaurProgress = -2;
            _hintProgress = -2;
            _button2Text.text = "Exit";
            _tutorialScreen.SetActive(true);
            _button2.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            PlayerCamera.Instance.Disabled = true;
            VillageUIManager.instance.InventoryHint.SetActive(false);
            _source.Stop();
            _source.PlayOneShot(_clips[1]);
            _currentCoroutine = StartCoroutine(ShowText("Once you are ready, <#FFD700>interact with your submarine</color> to dive into the valley and start your journey!"));
        }
        else
        {

        Debug.Log($"Inventory: {InventoryManager.instance != null}, S1B data: {_S1BData != null}, State: {_state != null}");
        if (InventoryManager.instance != null && InventoryManager.instance.fishBag.Exists(e => e.fishData == _S1BData))
            {
                //Debug.Log(_state.S1BUpgradeGiven);
                if (!_state.S1BUpgradeGiven)
                {
                    _mesasaurProgress = 0;
                    _hintProgress = -2;
                    _button1Text.text = "Yes";
                    _button2Text.text = "No";
                    _tutorialScreen.SetActive(true);
                    _button1.SetActive(true);
                    _button2.SetActive(true);
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    PlayerCamera.Instance.Disabled = true;
                    VillageUIManager.instance.InventoryHint.SetActive(false);
                    _source.Stop();
                    _source.PlayOneShot(_clips[2]);
                    _currentCoroutine = StartCoroutine(ShowText("Woah, did you catch the dreaded <#FF0000>Mezasaur</color>?"));
                }
                else
                {
                    _mesasaurProgress = -3;
                    _hintProgress = -2;
                    _button1Text.text = "Sell";
                    _button2Text.text = "Ask for help";
                    _tutorialScreen.SetActive(true);
                    _button1.SetActive(true);
                    _button2.SetActive(true);
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    PlayerCamera.Instance.Disabled = true;
                    VillageUIManager.instance.InventoryHint.SetActive(false);
                    _source.Stop();
                    _source.PlayOneShot(_clips[3]);
                    _currentCoroutine = StartCoroutine(ShowText("Is that another <#FF0000>Mezasaur</color>? I'd buy it for " + _S1BData.baseSellPrice + " coins"));
                }
            }
            else
            {
                _mesasaurProgress = -2;
                _hintProgress = 0;
                _button2Text.text = "Next";
                _tutorialScreen.SetActive(true);
                _button2.SetActive(true);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                PlayerCamera.Instance.Disabled = true;
                VillageUIManager.instance.InventoryHint.SetActive(false);
                _source.Stop();
                _source.PlayOneShot(_clips[4]);
                _currentCoroutine = StartCoroutine(ShowText("Oh you're needing help with the <#FF0000>Mezasaurs</color> in the Barnacle Gardens? Ya, I can help"));
            }
        }
    }
    
    public void PressButton1()
    {
        switch (_mesasaurProgress)
        {
            case -4:
                StopCoroutine(_currentCoroutine);
                _mesasaurProgress = -2;
                _hintProgress = 0;
                _button2Text.text = "Next";
                _tutorialScreen.SetActive(true);
                _button2.SetActive(true);
                _button1.SetActive(false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                PlayerCamera.Instance.Disabled = true;
                VillageUIManager.instance.InventoryHint.SetActive(false);
                _source.Stop();
                _source.PlayOneShot(_clips[4]);
                _currentCoroutine = StartCoroutine(ShowText("Oh you're needing help with the <#FF0000>Mezasaurs</color> in the Barnacle Gardens? Ya, I can help with that"));
                break;
            case -3:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[5]);
                _currentCoroutine = StartCoroutine(ShowText("Pleasure doing business"));
                InventoryManager.instance.SellSpecificFish(_S1BData, 0);
                _button1Text.text = "Ask for Hints";
                _button2Text.text = "Exit";
                _mesasaurProgress = -4;
                break;
            case 0:
                _state.S1BUpgradeGiven = true;
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[6]);
                _currentCoroutine = StartCoroutine(ShowText("Awesome! I'll take that and upgrade your sub with its scales! It should be able to <#FFD700>reflect lasers</color> now!"));
                _button2Text.text = "Next";
                _mesasaurProgress = 1;
                InventoryManager.instance.fishBag.RemoveAt(InventoryManager.instance.fishBag.FindIndex(e => e.fishData.Equals(_S1BData)));
                _subUpgrades.Reflector = 1;
                _button1.SetActive(false);
                break;
        }
    }
    
    public void PressButton2()
    {
        switch (_tutorialProgress)
        {
            case 0:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[7]);
                _currentCoroutine = StartCoroutine(ShowText("That dastardly beast has terrorized us for too long, Dr. Fisher tried to save us but..."));
                break;
            case 1:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[8]);
                _currentCoroutine = StartCoroutine(ShowText("Anways, my name is Megan and I am the leader of our village"));
                PlayerCamera.Instance.Animator.Play("PanMegan1");
                break;
            case 2:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[9]);
                _currentCoroutine = StartCoroutine(ShowText("Up ahead are villagers looking to buy any fish you catch"));
                PlayerCamera.Instance.Animator.Play("PanVillagers");
                break;
            case 3:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[10]);
                _currentCoroutine = StartCoroutine(ShowText("On the right you'll find Bertha, the village mechanic. She can upgrade your submarine"));
                PlayerCamera.Instance.Animator.Play("PanBertha");
                break;
            case 4:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[11]);
                _currentCoroutine = StartCoroutine(ShowText("To talk with someone or interact with something <#FFD700>press E</color> while looking at them"));
                PlayerCamera.Instance.Animator.Play("PanMegan2");
                break;
            case 5:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[12]);
                _currentCoroutine = StartCoroutine(ShowText("Be careful. I've heard that to even hope to catch the <#FF0000>MECHA-ORCA</color> you'll have to catch a fearsome beast in the Barnacle Gardens"));
                // TODO: Camera Pan to Megan
                break;
            case 6:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[13]);
                _currentCoroutine = StartCoroutine(ShowText("If you end up catching that beast <#FFD700>talk to me</color> and I might be able to upgrade your sub to be able to beat the <#FF0000>MECHA-ORCA</color>"));
                // TODO: Camera Pan to Megan
                break;
            case 7:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[14]);
                _currentCoroutine = StartCoroutine(ShowText("If you have any questions feel free to talk with me"));
                // TODO: Camera Pan to Megan
                break;
            case 8:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[15]);
                _currentCoroutine = StartCoroutine(ShowText("Once you are ready, <#FFD700>interact with your submarine</color> to dive into the valley and start your journey!"));
                _button2Text.text = "Exit";
                PlayerCamera.Instance.Animator.Play("PanNormal");
                break;
            case 9:
                PlayerCamera.Instance.transform.position = _defaultCameraStart;
                _button2.SetActive(false);
                _tutorialScreen.SetActive(false);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                Time.timeScale = 1;
                PlayerCamera.Instance.Disabled = false;
                _normalGUI.SetActive(true);
                PlayerCamera.Instance.Animator.enabled = false;
                break;
            case >= 10:
                _button2.SetActive(false);
                _tutorialScreen.SetActive(false);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                Time.timeScale = 1;
                PlayerCamera.Instance.Disabled = false;
                _normalGUI.SetActive(true);
                VillageUIManager.instance.InventoryHint.SetActive(true);
                PlayerCamera.Instance.Animator.enabled = false;
                StopCoroutine(_currentCoroutine);
                break;
        }
        
        switch (_mesasaurProgress)
        {
            case -1:
                _button2.SetActive(false);
                _tutorialScreen.SetActive(false);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                Time.timeScale = 1;
                PlayerCamera.Instance.Disabled = false;
                _normalGUI.SetActive(true);
                VillageUIManager.instance.InventoryHint.SetActive(true);
                StopCoroutine(_currentCoroutine);
                break;
            case -4:
                _button2.SetActive(false);
                _button1.SetActive(false);
                _tutorialScreen.SetActive(false);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                Time.timeScale = 1;
                PlayerCamera.Instance.Disabled = false;
                _normalGUI.SetActive(true);
                VillageUIManager.instance.InventoryHint.SetActive(true);
                StopCoroutine(_currentCoroutine);
                break;
            case 0:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[16]);
                _currentCoroutine = StartCoroutine(ShowText("Oh, well if you do have one I can use it to upgrade your sub to defeat the <#FF0000>MECHA-ORCA</color>!"));
                _button2Text.text = "Exit";
                _mesasaurProgress = -1;
                _button1.SetActive(false);
                break;
            case 1:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[17]);
                _currentCoroutine = StartCoroutine(ShowText("You should be able to defeat the <#FF0000>MECHA-ORCA</color> now! If you want any tips just ask!"));
                _button2Text.text = "Exit";
                _mesasaurProgress = -1;
                _button1.SetActive(false);
                break;
            case -3:
                StopCoroutine(_currentCoroutine);
                _mesasaurProgress = -2;
                _hintProgress = 0;
                _button2Text.text = "Next";
                _tutorialScreen.SetActive(true);
                _button2.SetActive(true);
                _button1.SetActive(false);
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                PlayerCamera.Instance.Disabled = true;
                VillageUIManager.instance.InventoryHint.SetActive(false);
                _source.Stop();
                _source.PlayOneShot(_clips[4]);
                _currentCoroutine = StartCoroutine(ShowText("Oh you're needing help with the <#FF0000>Mezasaurs</color> in the Barnacle Gardens? Ya, I can help with that"));
                break;
        }

        switch (_hintProgress)
        {
            case -1:
                _button2.SetActive(false);
                _tutorialScreen.SetActive(false);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                Time.timeScale = 1;
                PlayerCamera.Instance.Disabled = false;
                _normalGUI.SetActive(true);
                VillageUIManager.instance.InventoryHint.SetActive(true);
                StopCoroutine(_currentCoroutine);
                break;
            case 0:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[18]);
                _currentCoroutine = StartCoroutine(ShowText("You are going to need to find them and then fight through the fear. You need to chase them till they tire and then harpoon em'"));
                _button2Text.text = "Next";
                _hintProgress = 1;
                break;
            case 1:
                StopCoroutine(_currentCoroutine);
                _source.Stop();
                _source.PlayOneShot(_clips[19]);
                _currentCoroutine = StartCoroutine(ShowText("Be careful though, if another <#FF0000>Mezasaur</color> is in the area they might team up on you!"));
                _button2Text.text = "Exit";
                _hintProgress = -1;
                break;
        }
        

        if (_tutorialProgress >= 0)
        {
            _tutorialProgress++;
        }
    }
    
    public void PressButton3()
    {
        
    }
    
    // Private Methods
    private IEnumerator ShowText(String text)
    {
        for (int i = 1; i <= text.Length; i++)
        {
            if(text[i - 1] == '<')
            {
                int j = i;
                while (text[j] != '>' && j < text.Length)
                {
                    j++;
                }

                i = j + 2;
            }
            textBox.text = text.Substring(0, i);
            yield return new WaitForSecondsRealtime(textSpeed);
        }
    }
    
}
