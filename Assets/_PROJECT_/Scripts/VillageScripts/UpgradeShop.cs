using UnityEngine;

public class UpgradeShop : InteractableBase
{
    // Fields
    [SerializeField] private GameObject _upgradeShopPanel;

    // Properties
    public static UpgradeShop Current { get; private set; }

    // Events / Delegates

    // Monobehaviour Methods (Awake, Start, Update, ...)
    private void Awake()
    {
        if (_upgradeShopPanel != null)
        {
            _upgradeShopPanel.SetActive(false);
        }
    }

    // Public Methods
    public override void Interact()
    {
        OpenShop();
    }

    public void OpenShop()
    {
        if (_upgradeShopPanel == null || Current != null)
        {
            return;
        }

        Current = this;
        _upgradeShopPanel.SetActive(true);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        Time.timeScale = 0f;
    }

    public void CloseShop()
    {
        if (Current != this)
        {
            return;
        }

        Current = null;
        _upgradeShopPanel.SetActive(false);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        Time.timeScale = 1f;
    }

    // Private Methods
}
