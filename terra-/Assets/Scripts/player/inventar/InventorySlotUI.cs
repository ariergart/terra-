using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

public class InventorySlotUI : MonoBehaviour, IPointerClickHandler
{
    public Image icon;
    public TMP_Text amountText;

    private int index;
    private InventoryUI inventory;

    public void Init(int i, InventoryUI inv)
    {
        index = i;
        inventory = inv;
    }

    public void SetItem(NetworkItem item)
    {
        if (item.itemId == -1)
        {
            icon.enabled = false;
            amountText.text = "";
            return;
        }

        var data = ItemDatabase.instance.GetItem(item.itemId);
        if (data == null)
        {
            Debug.LogError($"ITEM DATA NULL для id {item.itemId}");
            return;
        }

        icon.sprite = data.icon;
        icon.enabled = true;
        amountText.text = item.amount > 1 ? item.amount.ToString() : "";
    }

    // ====================== КЛИКИ ======================
    public void OnPointerClick(PointerEventData eventData)
    {
        if (inventory == null)
        {
            Debug.LogError("InventoryUI NULL ❌");
            return;
        }

        if (eventData.button == PointerEventData.InputButton.Left)
        {
            inventory.OnLeftClick(index);           // ← правильно
        }
        else if (eventData.button == PointerEventData.InputButton.Right)
        {
            inventory.OnRightClickStart(index);     // ← исправлено!
        }
    }

    public int GetIndex()
    {
        return index;
    }
}