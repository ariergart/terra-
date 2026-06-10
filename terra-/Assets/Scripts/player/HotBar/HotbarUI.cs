using Mirror;
using UnityEngine;
using UnityEngine.UI;

public class HotbarUI : MonoBehaviour
{
    [Header("Настройки хотбара")]
    public InventorySlotUI[] slots;
    public Image selector;
    public int hotbarSize = 9;

    private PlayerInventory playerInventory;
    private int selectedIndex = 0;

    void Start()
    {
        InvokeRepeating(nameof(TryFindLocalPlayer), 0.2f, 0.5f);

        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] != null)
                slots[i].Init(i, null);
        }
    }

    void TryFindLocalPlayer()
    {
        if (playerInventory != null) return;

        foreach (var inv in FindObjectsOfType<PlayerInventory>())
        {
            if (inv.isLocalPlayer)
            {
                playerInventory = inv;
                playerInventory.items.Callback += OnInventoryChanged;
                RefreshHotbar();
                CancelInvoke(nameof(TryFindLocalPlayer));
                Debug.Log("✅ Hotbar подключился к инвентарю игрока");
                return;
            }
        }
    }

    private void OnInventoryChanged(SyncList<NetworkItem>.Operation op, int index, NetworkItem oldItem, NetworkItem newItem)
    {
        if (index < hotbarSize)
            RefreshHotbar();
    }

    public void RefreshHotbar()
    {
        if (playerInventory == null) return;

        for (int i = 0; i < slots.Length && i < hotbarSize && i < playerInventory.items.Count; i++)
        {
            slots[i].SetItem(playerInventory.items[i]);
        }

        UpdateSelectorPosition();
    }

    void Update()
    {
        if (playerInventory == null) return;

        // Выбор слота клавишами 1-9
        for (int i = 0; i < hotbarSize; i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                SelectSlot(i);
            }
        }

        // Колёсико мыши
        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0)
        {
            int newIndex = selectedIndex - (int)Mathf.Sign(scroll);
            if (newIndex < 0) newIndex = hotbarSize - 1;
            if (newIndex >= hotbarSize) newIndex = 0;
            SelectSlot(newIndex);
        }
    }

    public void SelectSlot(int index)
    {
        if (index < 0 || index >= hotbarSize) return;

        selectedIndex = index;
        UpdateSelectorPosition();

        // Добавляем визуальное выделение слота
        UpdateSelectionVisual();

        Debug.Log($"Выбран слот хотбара: {index}");
    }

    private void UpdateSelectorPosition()
    {
        if (selector == null || slots.Length == 0 || selectedIndex >= slots.Length) return;

        selector.transform.position = slots[selectedIndex].transform.position;
    }

    // ←←← НОВЫЙ МЕТОД — визуальное выделение выбранного слота
    private void UpdateSelectionVisual()
    {
        for (int i = 0; i < slots.Length; i++)
        {
            if (slots[i] == null) continue;

            bool isSelected = (i == selectedIndex);

            // Увеличиваем масштаб выбранного слота
            slots[i].transform.localScale = isSelected ? new Vector3(1.15f, 1.15f, 1f) : Vector3.one;

            // Можно изменить цвет (если у слота есть Image)
            var slotImage = slots[i].GetComponent<Image>();
            if (slotImage != null)
            {
                slotImage.color = isSelected ? new Color(1f, 1f, 0.8f) : Color.white;
            }
        }
    }

    // ======================= Полезные методы =======================
    public int GetSelectedIndex() => selectedIndex;

    public NetworkItem GetSelectedItem()
    {
        if (playerInventory == null || selectedIndex >= playerInventory.items.Count)
            return new NetworkItem { itemId = -1, amount = 0 };
        return playerInventory.items[selectedIndex];
    }

    public void UseSelectedItem()
    {
        Debug.Log($"Используем предмет из слота {selectedIndex}");
    }

    public void OnItemUsed()
    {
        RefreshHotbar();
    }
}