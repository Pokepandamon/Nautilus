using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;


public class PlayerInteract : MonoBehaviour
{
  [SerializeField] private GameObject _interactPrompt;
  [SerializeField] private GameObject _subInteractPrompt;
  [SerializeField] private float interact_dist = 3f;
  [SerializeField] private string _subSceneName;
  [SerializeField] private LayerMask _mask;


   private InputAction _interactAction;
   private bool _isLookingAtInteractable = false;
   private bool _isLookingAtSub = false;
   private InteractableBase _currentInteractable;


   void Awake()
   {
       _interactAction = InputSystem.actions.FindAction("Interact");
   }   


   private void OnEnable()
   {
       _interactAction.Enable();
   }


   private void OnDisable()
   {
       _interactAction.Disable();
   }


   void Update()
   {
       if(_interactAction == null) return;


       NpcVillagers fishShop = NpcVillagers.currentShopOpen;
       UpgradeShop upgradeShop = UpgradeShop.Current;
       if (Time.timeScale == 0f || fishShop != null || upgradeShop != null)
       {
           if (_interactAction.WasPressedThisFrame())
           {
               if (fishShop != null)
               {
                   fishShop.CloseShop();
               }
               else if (upgradeShop != null)
               {
                   upgradeShop.CloseShop();
               }
           }

           _isLookingAtInteractable = false;
           _currentInteractable = null;
           _isLookingAtSub = false;
           if (_interactPrompt != null)
           {
               _interactPrompt.SetActive(false);
           }
           if (_subInteractPrompt != null)
           {
               _subInteractPrompt.SetActive(false);
           }
           return;
       }

       CheckForInteractable();


       if(_interactAction.WasPressedThisFrame()){
           if(_isLookingAtInteractable && _currentInteractable != null){
               _currentInteractable.Interact();
           }
           else if(_isLookingAtSub){
               if(!string.IsNullOrEmpty(_subSceneName)){
                   SceneManager.LoadScene(_subSceneName);
               }
           }
       }
   }




   private void CheckForInteractable(){
       Ray ray = new Ray(transform.position, transform.forward);
       RaycastHit hit;
       bool foundInteractable = false;
       bool foundSub = false;
       InteractableBase hitInteractable = null;


       if(Physics.Raycast(ray, out hit, interact_dist, _mask)){ // will cast a ray in front of player
           if(hit.collider.TryGetComponent<InteractableBase>(out hitInteractable)){
               foundInteractable = true;
           }
           else if(hit.collider.CompareTag("sub")){
               foundSub = true;
           }
       }


       if (_isLookingAtInteractable != foundInteractable || _currentInteractable != hitInteractable || _isLookingAtSub != foundSub) // will check if its either true or false
       {
           _isLookingAtInteractable = foundInteractable; // then change if not equal to each other
           _currentInteractable = hitInteractable;
           _isLookingAtSub = foundSub;


           if (_interactPrompt != null)
           {
               _interactPrompt.SetActive(_isLookingAtInteractable);
           }
           if (_subInteractPrompt != null)
           {
               _subInteractPrompt.SetActive(_isLookingAtSub);
           }
       }
   }


}
