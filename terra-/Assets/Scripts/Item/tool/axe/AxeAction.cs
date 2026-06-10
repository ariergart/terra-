using UnityEngine;

public class AxeAction : MonoBehaviour, IItemAction
{
    private Grid cachedGrid;

    public void OnLeftClickDown(Vector3 mouseWorldPos, ItemData itemData)
    {
        TryChop(mouseWorldPos, itemData);
    }

    private void TryChop(Vector3 mouseWorldPos, ItemData itemData)
    {
        PlayerController player = PlayerController.LocalPlayer;
        if (player == null || itemData == null)
            return;

        TreeManager treeManager = TreeManager.instance;
        if (treeManager == null)
            return;

        AxeSettings settings = itemData.itemSettings as AxeSettings;
        if (settings == null)
        {
            Debug.LogWarning($"[AxeAction] {itemData.itemName} has no AxeSettings.");
            return;
        }

        float distance = Vector3.Distance(player.transform.position, mouseWorldPos);
        if (distance > settings.range)
        {
            Debug.Log($"[AxeAction] Too far. distance={distance}, range={settings.range}");
            return;
        }

        Vector3Int targetCell = WorldToCell(mouseWorldPos);
        TreeEntity tree = treeManager.GetTreeByCell(targetCell);

        if (tree == null)
        {
            Debug.Log($"[AxeAction] No tree at cell={targetCell}");
            return;
        }

        tree.RequestChop(settings.chopPower, settings.chopThreshold, mouseWorldPos, player.transform.position);
        Debug.Log($"[AxeAction] CHOP cell={targetCell}, power={settings.chopPower}");
    }

    private Vector3Int WorldToCell(Vector3 worldPos)
    {
        if (cachedGrid == null)
            cachedGrid = Object.FindFirstObjectByType<Grid>();

        if (cachedGrid != null)
            return cachedGrid.WorldToCell(worldPos);

        return Vector3Int.FloorToInt(worldPos);
    }

    public void OnLeftClickHeld(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnLeftClickUp(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnRightClickDown(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnRightClickHeld(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnRightClickUp(Vector3 mouseWorldPos, ItemData itemData) { }
}
