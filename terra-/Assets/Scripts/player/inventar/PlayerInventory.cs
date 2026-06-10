using Mirror;
using UnityEngine;

public class PlayerInventory : NetworkBehaviour
{
    public GameObject dropPrefab;
    public float dropForce = 5f;

    // =====================
    // Основной инвентарь (синхронизируется автоматически)
    // =====================
    public SyncList<NetworkItem> items = new SyncList<NetworkItem>();

    // =====================
    // Легкий доступ к локальному игроку из любого скрипта
    // =====================
    public static PlayerInventory LocalPlayer { get; private set; }

    // =====================
    // Событие, когда инвентарь изменился (для UI)
    // =====================
    public event System.Action OnInventoryUpdated;

    public override void OnStartLocalPlayer()
    {
        LocalPlayer = this;
        Debug.Log("✅ Локальный PlayerInventory инициализирован");
    }

    public override void OnStartServer()
    {
        // Создаём 30 пустых слотов при старте сервера
        for (int i = 0; i < 30; i++)
            items.Add(new NetworkItem { itemId = -1, amount = 0 });
    }

    private void OnDestroy()
    {
        if (LocalPlayer == this)
            LocalPlayer = null;
    }

    bool IsValid(int i)
    {
        return i >= 0 && i < items.Count;
    }

    // =====================
    // КОМАНДЫ ДЛЯ ИНВЕНТАРЯ
    // =====================

    [Command]
    public void CmdTakeAll(int index)
    {
        if (!IsValid(index)) return;
        items[index] = new NetworkItem { itemId = -1, amount = 0 };
        OnInventoryUpdated?.Invoke();
    }

    [Command]
    public void CmdTakeOne(int index)
    {
        if (!IsValid(index)) return;

        var item = items[index];
        item.amount--;

        if (item.amount <= 0)
            item = new NetworkItem { itemId = -1, amount = 0 };

        items[index] = item;
        OnInventoryUpdated?.Invoke();
    }

    [Command]
    public void CmdSetSlot(int index, NetworkItem item)
    {
        if (!IsValid(index)) return;
        items[index] = item;
        OnInventoryUpdated?.Invoke();
    }

    [Command]
    public void CmdSwap(int index, NetworkItem handItem)
    {
        if (!IsValid(index)) return;
        items[index] = handItem;
        OnInventoryUpdated?.Invoke();
    }

    [Command]
    public void CmdAddItem(int itemId, int amount)
    {
        AddItemInternal(itemId, amount);
    }

    // =====================
    // Выброс предмета из конкретного слота
    // =====================
    [Command]
    public void CmdDropItem(int index)
    {
        if (!IsValid(index)) return;

        var item = items[index];
        if (item.itemId == -1) return;

        Vector2 dir = transform.localScale.x > 0 ? Vector2.right : Vector2.left;
        Vector2 force = dir * dropForce;

        SpawnDropItem(item.itemId, item.amount, force);

        items[index] = new NetworkItem { itemId = -1, amount = 0 };
        OnInventoryUpdated?.Invoke();
    }

    // =====================
    // Выброс из руки (когда перетаскиваем)
    // =====================
    [Command]
    public void CmdDropItemByData(int itemId, int amount)
    {
        if (itemId == -1 || amount <= 0) return;

        Vector2 dir = transform.right.normalized;
        Vector2 force = dir * dropForce;

        SpawnDropItem(itemId, amount, force);
    }

    // =====================
    // Удобная команда для выброса выбранного слота в хотбаре (Q)
    // =====================
    [Command]
    public void CmdDropSelectedHotbar()
    {
        // Предполагаем, что первые 10 слотов — хотбар (0-9)
        int selectedIndex = 0; // Здесь позже можно взять из HotbarUI

        // Пока просто берём слот 0 как пример. 
        // Мы улучшим это позже, когда подключим HotbarUI правильно.
        CmdDropItem(0); // временно
    }

    // =====================
    // Внутренняя функция спавна дропа (чтобы не дублировать код)
    // =====================
    private void SpawnDropItem(int itemId, int amount, Vector2 force)
    {
        GameObject obj = Instantiate(dropPrefab, transform.position + Vector3.up * 0.5f, Quaternion.identity);

        var drop = obj.GetComponent<DropItem>();
        if (drop != null)
            drop.Init(itemId, amount, force);

        NetworkServer.Spawn(obj);
    }

    // =====================
    // Подбор предмета в инвентарь
    // =====================
    [Command]
    public void CmdPickupItem(int itemId, int amount)
    {
        AddItemInternal(itemId, amount);
    }

    // =====================
    // Серверная функция добавления стака (используется DropItem)
    // =====================
    [Server]
    public int ServerAddItemStack(int itemId, int amount)
    {
        // Защита от null
        if (ItemDatabase.instance == null)
        {
            Debug.LogError("ItemDatabase.instance == null!");
            return amount;
        }

        var data = ItemDatabase.instance.GetItem(itemId);
        if (data == null)
        {
            Debug.LogError($"ServerAddItemStack: Предмет с id = {itemId} НЕ НАЙДЕН в ItemDatabase!");
            return amount; // ничего не добавляем
        }

        int maxStack = data.maxStack;

        // 1. Добавляем в существующие стаки
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].itemId == itemId && items[i].amount < maxStack)
            {
                int space = maxStack - items[i].amount;
                int add = Mathf.Min(space, amount);

                var item = items[i];
                item.amount += add;
                items[i] = item;

                amount -= add;
                if (amount <= 0) return 0;
            }
        }

        // 2. Добавляем в пустые слоты
        for (int i = 0; i < items.Count; i++)
        {
            if (items[i].itemId == -1)
            {
                int add = Mathf.Min(maxStack, amount);

                items[i] = new NetworkItem
                {
                    itemId = itemId,
                    amount = add
                };

                amount -= add;
                if (amount <= 0) return 0;
            }
        }

        return amount; // что не влезло
    }

    // =====================
    // Внутренняя функция добавления (чтобы не дублировать код)
    // =====================
    private void AddItemInternal(int itemId, int amount)
    {
        if (itemId < 0 || amount <= 0) return;

        int remaining = ServerAddItemStack(itemId, amount);

        // Если что-то не влезло — можно дропнуть остаток на землю
        if (remaining > 0)
        {
            SpawnDropItem(itemId, remaining, Vector2.up * 2f);
        }
    }
}