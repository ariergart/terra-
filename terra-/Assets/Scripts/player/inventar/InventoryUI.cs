using Mirror;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class InventoryUI : MonoBehaviour
{
    private PlayerInventory player;

    public GameObject slotPrefab;
    public Transform content;
    public Transform fixedHotbarRow;
    public GameObject panel;

    public Image dragImage;
    public TMP_Text dragAmountText;

    private bool isOpen = false;

    // Предмет в руке
    private NetworkItem handItem = new NetworkItem { itemId = -1, amount = 0 };

    void Start()
    {
        InvokeRepeating(nameof(FindPlayer), 0.5f, 0.5f);
        panel.SetActive(false);
        if (dragImage) dragImage.gameObject.SetActive(false);
    }

    void FindPlayer()
    {
        if (player != null) return;

        foreach (var p in FindObjectsOfType<PlayerInventory>())
        {
            if (p.isLocalPlayer)
            {
                player = p;
                player.items.Callback += OnInventoryChanged;
                return;
            }
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.I))
            Toggle();

        if (handItem.itemId != -1 && dragImage && dragImage.gameObject.activeSelf)
        {
            dragImage.transform.position = Input.mousePosition;
            dragAmountText.text = handItem.amount > 1 ? handItem.amount.ToString() : "";
        }
    }

    void Toggle()
    {
        isOpen = !isOpen;
        panel.SetActive(isOpen);
        if (isOpen) Refresh();
        else ClearHand();
    }

    void OnInventoryChanged(SyncList<NetworkItem>.Operation op, int index, NetworkItem oldItem, NetworkItem newItem)
    {
        if (isOpen) Refresh();
    }

    void Refresh()
    {
        if (player == null) return;

        foreach (Transform child in content) Destroy(child.gameObject);
        foreach (Transform child in fixedHotbarRow) Destroy(child.gameObject);

        for (int i = 0; i < 10; i++)
        {
            var slot = Instantiate(slotPrefab, fixedHotbarRow);
            var ui = slot.GetComponent<InventorySlotUI>();
            ui.Init(i, this);
            ui.SetItem(player.items[i]);
        }

        for (int i = 10; i < player.items.Count; i++)
        {
            var slot = Instantiate(slotPrefab, content);
            var ui = slot.GetComponent<InventorySlotUI>();
            ui.Init(i, this);
            ui.SetItem(player.items[i]);
        }

        UpdateDragVisual();
    }

    // ====================== ЛКМ — СТРОГО ПО ТВОЕМУ ПРАВИЛУ ======================
    // ====================== ЛКМ — обновлённая логика ======================
    public void OnLeftClick(int slotIndex)
    {
        if (player == null) return;

        NetworkItem slotItem = player.items[slotIndex];

        // 1. Рука пустая → просто берём весь стак в руку
        if (handItem.itemId == -1)
        {
            handItem = slotItem;
            player.items[slotIndex] = new NetworkItem { itemId = -1, amount = 0 };
        }
        // 2. В руке есть предмет
        else
        {
            if (handItem.itemId == slotItem.itemId)
            {
                // Тот же предмет → складываем в РУКУ (как ты просил)
                int total = handItem.amount + slotItem.amount;
                int maxStack = 99;                    // потом можно брать из ItemData

                handItem.amount = Mathf.Min(total, maxStack);   // максимум в руку
                int remainder = total - handItem.amount;        // остаток в слот

                player.items[slotIndex] = new NetworkItem
                {
                    itemId = slotItem.itemId,
                    amount = remainder
                };

                if (remainder <= 0)
                    player.items[slotIndex] = new NetworkItem { itemId = -1, amount = 0 };
            }
            else
            {
                // Разные предметы → свапаем
                player.items[slotIndex] = handItem;
                handItem = slotItem;
            }
        }

        Refresh();
    }

    // ====================== ПКМ — только берёт по одному в руку ======================
    public void OnRightClickStart(int slotIndex)
    {
        if (player == null) return;

        NetworkItem slotItem = player.items[slotIndex];

        // ПКМ всегда берёт один предмет из слота в руку (если в слоте что-то есть)
        if (slotItem.amount > 0)
        {
            // Если в руке ничего нет или это тот же предмет
            if (handItem.itemId == -1 || handItem.itemId == slotItem.itemId)
            {
                if (handItem.itemId == -1)
                {
                    handItem.itemId = slotItem.itemId;
                    handItem.amount = 0;
                }

                handItem.amount++;           // ← добавляем один в руку
                slotItem.amount--;           // ← убираем один из слота

                if (slotItem.amount <= 0)
                {
                    slotItem.itemId = -1;
                    slotItem.amount = 0;
                }

                player.items[slotIndex] = slotItem;
            }
        }

        Refresh();
    }
    private int GetMaxStack(int itemId)
    {
        var data = ItemDatabase.instance.GetItem(itemId);
        return data != null ? data.maxStack : 99;
    }

    private void UpdateDragVisual()
    {
        if (handItem.itemId != -1 && dragImage != null)
        {
            var data = ItemDatabase.instance.GetItem(handItem.itemId);
            if (data != null)
            {
                dragImage.sprite = data.icon;
                dragImage.gameObject.SetActive(true);
                dragAmountText.text = handItem.amount > 1 ? handItem.amount.ToString() : "";
            }
        }
        else if (dragImage != null)
        {
            dragImage.gameObject.SetActive(false);
        }
    }

    private void ClearHand()
    {
        handItem = new NetworkItem { itemId = -1, amount = 0 };
        if (dragImage) dragImage.gameObject.SetActive(false);
    }

    public bool IsOpen()
    {
        return isOpen;
    }
}