using UnityEngine;

public class TreeSeedAction : MonoBehaviour, IItemAction
{
    public void OnRightClickDown(Vector3 mouseWorldPos, ItemData itemData)
    {
        if (TreeWorldSpawner.instance == null)
        {
            Debug.LogWarning("[TreeSeedAction] TreeWorldSpawner.instance == null");
            return;
        }

        TreeWorldSpawner.instance.RequestPlantTree(mouseWorldPos);
    }

    public void OnLeftClickDown(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnLeftClickHeld(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnLeftClickUp(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnRightClickHeld(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnRightClickUp(Vector3 mouseWorldPos, ItemData itemData) { }
}
