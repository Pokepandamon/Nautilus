
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

public class NpcVillagers : InteractableBase
{
    public static NpcVillagers currentShopOpen {get; private set;} // since we have multiple villagers this will be useful to know which shop is open

    [SerializeField] private string villagerName;

    [SerializeField] private GameObject villagerShopPanel; 

    [SerializeField] private AudioClip greetingClip;
    [SerializeField] private String greetingText;
    [SerializeField] private AudioClip exitClip;
    [SerializeField] private AudioClip thanksClip;
    [SerializeField] private String thanksText;
    [SerializeField] private AudioClip helpClip;
    [SerializeField] private String helpText;

    [SerializeField] private float textSpeed;
        
    [SerializeField] private FishData fishWanted;
    [SerializeField] private int bonusSellPrice;

    private enum ShopState
    {
        Closed,
        Greeting,
        Help,
        Thanks
    }
    
    private AudioSource _audioSource;
    private Animator _animator; 
    private bool _isShopOpen = false;
    private TMP_Text textBox;
    private ShopState state;

    private void Awake(){
        _audioSource = GetComponent<AudioSource>();
        _audioSource.spatialBlend = 1f; 
        _animator = GetComponent<Animator>();
        textBox = villagerShopPanel.transform.GetChild(1).gameObject.GetComponent<TMP_Text>();
        state = ShopState.Closed;

        if(villagerShopPanel != null){
            villagerShopPanel.SetActive(false);
        }
    }


    public override void Interact(){
        if(_isShopOpen) return; 

        OpenShop();
    }

    private void OpenShop(){
        VillageUIManager.instance.InventoryHint.SetActive(false);
        _isShopOpen = true; 

        //currentShopOpen = this;
        
        if(villagerShopPanel != null){
            villagerShopPanel.SetActive(true);
        }
        
        PlayAudio(greetingClip);
        if(_animator != null){
            _animator.SetTrigger("Greeting");
        }

        state = ShopState.Greeting;
        StartCoroutine(ShowGreetingText());

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        PlayerCamera.Instance.Disabled = true;
    }

    public void SellWantedFish(){
        if(fishWanted == null || InventoryManager.instance == null) {
            return;}

        
        int totalEarnings = InventoryManager.instance.SellSpecificFish(fishWanted, bonusSellPrice);

        if(totalEarnings > 0){
            PlayAudio(thanksClip);
            if(_animator != null){
                _animator.SetTrigger("Dance 1");
            }

            state = ShopState.Thanks;
            StartCoroutine(ShowThanksText());

            Debug.Log($"Sold {fishWanted.fishName} for {totalEarnings} coins");
        }else{
            Debug.Log($"You don't have any {fishWanted.fishName}");
        }
    }
    
    public void GetHelp()
    {
        PlayAudio(helpClip);

        state = ShopState.Help;
        StartCoroutine(ShowHelpText());
    }

    public void CloseShop(){
        if(!_isShopOpen) return;
        VillageUIManager.instance.InventoryHint.SetActive(true);

        _isShopOpen = false;

        if(villagerShopPanel != null){
            villagerShopPanel.SetActive(false);
        }

        currentShopOpen = null;

        PlayAudio(exitClip);

        PlayerCamera.Instance.Disabled = false;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        state = ShopState.Closed;
    }

     private void PlayAudio(AudioClip clip){
        if(clip != null && _audioSource != null){
            _audioSource.Stop();
            _audioSource.PlayOneShot(clip);
        }
     }

     private IEnumerator ShowGreetingText()
     {
         for (int i = 1; i <= greetingText.Length; i++)
         {
             //Debug.Log("Trying to display the next letter, " + state);
             textBox.text = greetingText.Substring(0, i);
             //Debug.Log("Updated the text, now waiting for " + textSpeed + " seconds");
             yield return new WaitForSecondsRealtime(textSpeed);
             if (state != ShopState.Greeting)
             {
                 //Debug.Log("Get me out of here");
                 break;
             }
         }

         Debug.Log("Done trying to display greeting");
     }
     
     private IEnumerator ShowThanksText()
     {
         for (int i = 1; i <= thanksText.Length; i++)
         {
             textBox.text = thanksText.Substring(0, i);
             yield return new WaitForSecondsRealtime(textSpeed);
             if (state != ShopState.Thanks)
             {
                 break;
             }
         }
     }
     
     private IEnumerator ShowHelpText()
     {
         for (int i = 1; i <= helpText.Length; i++)
         {
             textBox.text = helpText.Substring(0, i);
             yield return new WaitForSecondsRealtime(textSpeed);
             if (state != ShopState.Help)
             {
                 break;
             }
         }
     }
    
}
