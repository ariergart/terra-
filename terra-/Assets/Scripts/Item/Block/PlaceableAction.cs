using UnityEngine;

public class PlaceableAction : MonoBehaviour, IItemAction
{
    public void OnLeftClickDown(Vector3 mouseWorldPos, ItemData itemData) { }

    public void OnRightClickDown(Vector3 mouseWorldPos, ItemData itemData)
    {
        Debug.Log($"[PLACE ACTION] ПКМ. mouseWorldPos={mouseWorldPos}");

        if (itemData == null)
        {
            Debug.LogError("[PLACE ACTION] itemData == null");
            return;
        }

        BlockItemSettings settings = itemData.itemSettings as BlockItemSettings;

        if (settings == null)
        {
            Debug.LogError($"[PLACE ACTION] У предмета {itemData.itemName} нет BlockItemSettings");
            return;
        }

        if (TileManager.instance == null)
        {
            Debug.LogError("[PLACE ACTION] TileManager.instance == null");
            return;
        }

        TileManager.instance.RequestPlaceTile(mouseWorldPos, settings.tileTypeId);
    }

    public void OnRightClickHeld(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnRightClickUp(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnLeftClickHeld(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnLeftClickUp(Vector3 mouseWorldPos, ItemData itemData) { }
}