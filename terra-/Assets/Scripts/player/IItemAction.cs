using UnityEngine;

public interface IItemAction
{
    void OnLeftClickDown(Vector3 mouseWorldPos, ItemData itemData);
    void OnLeftClickHeld(Vector3 mouseWorldPos, ItemData itemData);
    void OnLeftClickUp(Vector3 mouseWorldPos, ItemData itemData);

    void OnRightClickDown(Vector3 mouseWorldPos, ItemData itemData);
    void OnRightClickHeld(Vector3 mouseWorldPos, ItemData itemData);
    void OnRightClickUp(Vector3 mouseWorldPos, ItemData itemData);
}