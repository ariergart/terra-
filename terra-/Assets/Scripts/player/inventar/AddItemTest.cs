using UnityEngine;

public class AddItemTest : MonoBehaviour
{
    private PlayerInventory inventory;

    void Start()
    {
        inventory = GetComponent<PlayerInventory>();
    }

    void Update()
    {
        if (inventory == null || !inventory.isLocalPlayer) return;

        // G — Добавить Землю (id = 1)
        if (Input.GetKeyDown(KeyCode.G))
        {
            inventory.CmdAddItem(3, 1);
            Debug.Log("Добавлено 50 Ground");
        }

        // S — Добавить Камень (id = 0)
        if (Input.GetKeyDown(KeyCode.S))
        {
            inventory.CmdAddItem(0, 3);
            Debug.Log("Добавлено 30 Stone");
        }

        // P — Добавить Кирку (id = 2)
        if (Input.GetKeyDown(KeyCode.P))
        {
            inventory.CmdAddItem(2, 1);
            Debug.Log("Добавлена Кирка (id 2)");
        }

        // 0 — Полный стартовый набор
        if (Input.GetKeyDown(KeyCode.Alpha0))
        {
            inventory.CmdAddItem(1, 9);   // Ground
            inventory.CmdAddItem(0, 9);   // Stone
            inventory.CmdAddItem(2, 1);    // Кирка
            Debug.Log("Добавлен полный стартовый набор!");
        }
    }
}