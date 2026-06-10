using UnityEngine;
using UnityEngine.UI;

public class InventoryTabsUI : MonoBehaviour
{
    [Header("Buttons")]
    [SerializeField] private Button inventoryButton;
    [SerializeField] private Button craftButton;

    [Header("Pages")]
    [SerializeField] private GameObject inventoryPage;
    [SerializeField] private GameObject craftPage;

    private void Awake()
    {
        if (inventoryButton != null)
            inventoryButton.onClick.AddListener(ShowInventory);

        if (craftButton != null)
            craftButton.onClick.AddListener(ShowCraft);

        ShowInventory();
    }

    public void ShowInventory()
    {
        if (inventoryPage != null)
            inventoryPage.SetActive(true);

        if (craftPage != null)
            craftPage.SetActive(false);
    }

    public void ShowCraft()
    {
        if (inventoryPage != null)
            inventoryPage.SetActive(false);

        if (craftPage != null)
            craftPage.SetActive(true);
    }
}