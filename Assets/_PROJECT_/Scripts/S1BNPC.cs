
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
    //private Renderer _renderer;
    
    private int _tutorialProgress;
    private GameObject _button1;
    private TMP_Text _button1Text;
    private GameObject _button2;
    private TMP_Text _button2Text;
    private GameObject _button3;
    private TMP_Text _button3Text;
    private Coroutine _currentCoroutine;
    private TMP_Text textBox;

    private Animator _animator; 
        
    // Properties
    
    // Events / Delegates
    
    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        //_renderer = GetComponent<Renderer>();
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
        if (_state.TimesVisited == 0)
        {
            _animator.SetTrigger("Greeting");
            transform.position = _firstTimePosition.position;
            _tutorialScreen.SetActive(true);
            _button2Text.text = "Next";
            _button2.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            PlayerCamera.Instance.Disabled = true;
            _currentCoroutine = StartCoroutine(ShowText("Hello! Welcome to San Fluid Obispo! It's so nice for you to have volunteered to catch the MECHA-ORCA"));
        }
        else
        {
            transform.position = _normalPosition.position;
        }

        //_renderer.enabled = true;
        
        // TODO: Uncomment
        // _state.TimesVisited++;
    }
    
    // Public Methods
    public override void Interact(){
        if (_tutorialProgress > 0)
        {
            _button2Text.text = "Exit";
            _tutorialScreen.SetActive(true);
            _button2.SetActive(true);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            _currentCoroutine = StartCoroutine(ShowText("Once you are ready, <#FFD700>interact with your submarine</color> to dive into the valley and start your journey!"));
        }
    }
    
    public void PressButton1()
    {
        
    }
    
    public void PressButton2()
    {
        switch (_tutorialProgress)
        {
            case 0:
                StopCoroutine(_currentCoroutine);
                _currentCoroutine = StartCoroutine(ShowText("That dastardly beast has terrorized us for too long, Dr. Fish tried to save us but..."));
                break;
            case 1:
                StopCoroutine(_currentCoroutine);
                _currentCoroutine = StartCoroutine(ShowText("Anways, my name is Megan and I am the leader of our village"));
                PlayerCamera.Instance.Animator.Play("PanMegan1");
                break;
            case 2:
                StopCoroutine(_currentCoroutine);
                _currentCoroutine = StartCoroutine(ShowText("Up ahead are villagers looking to buy any fish you catch"));
                PlayerCamera.Instance.Animator.Play("PanVillagers");
                break;
            case 3:
                StopCoroutine(_currentCoroutine);
                _currentCoroutine = StartCoroutine(ShowText("On the right you'll find Bertha, the village mechanic. She can upgrade your submarine"));
                PlayerCamera.Instance.Animator.Play("PanBertha");
                break;
            case 4:
                StopCoroutine(_currentCoroutine);
                _currentCoroutine = StartCoroutine(ShowText("To talk with someone or interact with someone <#FFD700>press E</color> while looking at them"));
                PlayerCamera.Instance.Animator.Play("PanMegan2");
                break;
            case 5:
                StopCoroutine(_currentCoroutine);
                _currentCoroutine = StartCoroutine(ShowText("Be careful. I've heard that to even hope to catch the MECHA-ORCA you'll have to catch a fearsome beast in the Barnacle Gardens"));
                // TODO: Camera Pan to Megan
                break;
            case 6:
                StopCoroutine(_currentCoroutine);
                _currentCoroutine = StartCoroutine(ShowText("If you end up catching that beast <#FFD700>talk to me</color> and I might be able to upgrade your sub to be able to beat the MECHA-ORCA"));
                // TODO: Camera Pan to Megan
                break;
            case 7:
                StopCoroutine(_currentCoroutine);
                _currentCoroutine = StartCoroutine(ShowText("If you have any questions feel free to talk with me"));
                // TODO: Camera Pan to Megan
                break;
            case 8:
                StopCoroutine(_currentCoroutine);
                _currentCoroutine = StartCoroutine(ShowText("Once you are ready, <#FFD700>interact with your submarine</color> to dive into the valley and start your journey!"));
                _button2Text.text = "Exit";
                PlayerCamera.Instance.Animator.Play("PanNormal");
                break;
            case 9:
                _button2.SetActive(false);
                _tutorialScreen.SetActive(false);
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                Time.timeScale = 1;
                PlayerCamera.Instance.Disabled = false;
                _normalGUI.SetActive(true);
                break;
        }

        _tutorialProgress++;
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
