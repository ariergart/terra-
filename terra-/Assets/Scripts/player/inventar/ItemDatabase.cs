using UnityEngine;

public class ItemDatabase : MonoBehaviour
{
    public static ItemDatabase instance;

    public ItemData[] items;

    void Awake()
    {
        instance = this;
        Debug.Log("ITEM DATABASE INIT");
    }

    public ItemData GetItem(int id)
    {
        if (items == null || items.Length == 0)
        {
            Debug.LogError("ItemDatabase.items пустой!");
            return null;
        }

        foreach (var item in items)
        {
            if (item != null && item.id == id)
                return item;
        }

        Debug.LogError($"ITEM NOT FOUND id:{id} ❌");
        return null;
    }

}