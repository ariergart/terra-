using UnityEngine;
using UnityEngine.Tilemaps;

public class PickaxeAction : MonoBehaviour, IItemAction
{
    [SerializeField] private LayerMask groundMask;

    public void OnLeftClickDown(Vector3 mouseWorldPos, ItemData itemData)
    {
        TryBreak(mouseWorldPos);
    }

    public void OnLeftClickHeld(Vector3 mouseWorldPos, ItemData itemData) { }

    private void TryBreak(Vector3 mouseWorldPos)
    {
        PlayerController player = PlayerController.LocalPlayer;
        if (player == null)
            return;

        TileManager tileManager = TileManager.instance;
        if (tileManager == null)
            return;

        Vector2 origin = player.transform.position;
        Vector2 target = mouseWorldPos;
        Vector2 direction = target - origin;
        float distance = Mathf.Min(direction.magnitude, player.GetPlaceReach());

        if (distance <= 0.01f)
            return;

        RaycastHit2D hit = Physics2D.Raycast(origin, direction.normalized, distance, LayerMask.GetMask("Ground"));

        if (!hit.collider)
            return;

        Tilemap tilemap = hit.collider.GetComponent<Tilemap>();
        if (tilemap == null)
            tilemap = hit.collider.GetComponentInParent<Tilemap>();

        if (tilemap == null)
            return;

        Vector3 insideTilePoint = hit.point - hit.normal * 0.03f;
        Vector3Int worldCell = tilemap.WorldToCell(insideTilePoint);

        if (tilemap.GetTile(worldCell) == null)
            return;

        if (TreeManager.instance != null && TreeManager.instance.IsTreeCellOccupied(worldCell))
        {
            Debug.Log("[PickaxeAction] This is a living tree. Pickaxe ignores it.");
            return;
        }

        tileManager.RequestBreakGroundTile(worldCell);
    }

    public void OnLeftClickUp(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnRightClickDown(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnRightClickHeld(Vector3 mouseWorldPos, ItemData itemData) { }
    public void OnRightClickUp(Vector3 mouseWorldPos, ItemData itemData) { }
}
