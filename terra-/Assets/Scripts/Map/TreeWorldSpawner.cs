using Mirror;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TreeWorldSpawner : NetworkBehaviour
{
    public static TreeWorldSpawner instance;

    [Header("Tree")]
    [SerializeField] private GameObject treePrefab;
    [SerializeField] private TreeDefinition treeDefinition;

    [Header("Spawn")]
    [SerializeField] private float spawnChance = 0.08f;
    [SerializeField] private int minSpacing = 5;

    [Header("Surface")]
    [SerializeField] private int minY = 1;
    [SerializeField] private int maxY = 638;

    [Header("WorldData Indexes")]
    [SerializeField] private int dirtDefinitionIndex = 0;

    private int lastTreeX = -99999;

    private void Awake()
    {
        instance = this;
        Debug.Log("[TreeWorldSpawner] Instance создан.");
    }

    [Server]
    public void SpawnTreesAfterWorldGeneration()
    {
        Debug.Log("[TreeWorldSpawner] SpawnTreesAfterWorldGeneration вызван.");

        if (WorldData.instance == null || WorldData.instance.tiles == null)
        {
            Debug.LogError("[TreeWorldSpawner] WorldData не готов.");
            return;
        }

        if (treePrefab == null)
        {
            Debug.LogError("[TreeWorldSpawner] treePrefab НЕ назначен.");
            return;
        }

        if (treeDefinition == null)
        {
            Debug.LogError("[TreeWorldSpawner] treeDefinition НЕ назначен.");
            return;
        }

        if (treeDefinition.saplingTile == null || treeDefinition.trunkTile == null)
        {
            Debug.LogError("[TreeWorldSpawner] В TreeDefinition не назначены saplingTile/trunkTile.");
            return;
        }

        SpawnTrees();
    }

    [Server]
    private void SpawnTrees()
    {
        int spawned = 0;
        int checkedPositions = 0;
        int noSurface = 0;
        int wrongGround = 0;
        int blockedRoot = 0;
        int blockedHeight = 0;
        int occupiedByTree = 0;

        lastTreeX = -99999;

        for (int x = 2; x < WorldData.instance.width - 2; x++)
        {
            if (x - lastTreeX < minSpacing)
                continue;

            if (Random.value > spawnChance)
                continue;

            checkedPositions++;

            int surfaceY = FindSurfaceY(x);

            if (surfaceY < 0)
            {
                noSurface++;
                continue;
            }

            PlantRejectReason reason;

            if (!CanPlantTree(x, surfaceY, out reason))
            {
                switch (reason)
                {
                    case PlantRejectReason.WrongGround:
                        wrongGround++;
                        break;

                    case PlantRejectReason.BlockedRoot:
                        blockedRoot++;
                        break;

                    case PlantRejectReason.BlockedHeight:
                        blockedHeight++;
                        break;

                    case PlantRejectReason.OccupiedByTree:
                        occupiedByTree++;
                        break;
                }

                continue;
            }

            Vector3Int rootCell = new Vector3Int(x, surfaceY + 1, 0);
            SpawnTree(rootCell);

            lastTreeX = x;
            spawned++;
        }

        Debug.Log(
            $"[TreeWorldSpawner DEBUG] spawned={spawned}, checked={checkedPositions}, " +
            $"noSurface={noSurface}, wrongGround={wrongGround}, blockedRoot={blockedRoot}, " +
            $"blockedHeight={blockedHeight}, occupiedByTree={occupiedByTree}"
        );
    }

    private int FindSurfaceY(int x)
    {
        int top = Mathf.Min(maxY, WorldData.instance.height - 2);
        int bottom = Mathf.Max(minY, 1);

        for (int y = top; y >= bottom; y--)
        {
            TileBase current = WorldData.instance.GetTile(x, y);
            TileBase above = WorldData.instance.GetTile(x, y + 1);

            if (current != null && above == null)
                return y;
        }

        return -1;
    }

    private bool CanPlantTree(int groundX, int groundY, out PlantRejectReason reason)
    {
        reason = PlantRejectReason.None;

        TileInfo groundInfo = WorldData.instance.GetTileInfo(groundX, groundY);

        if (groundInfo.definition == null)
        {
            reason = PlantRejectReason.WrongGround;
            return false;
        }

        int groundIndex = WorldData.instance.GetDefinitionIndex(groundInfo.definition);

        if (groundIndex != dirtDefinitionIndex)
        {
            reason = PlantRejectReason.WrongGround;
            return false;
        }

        int rootY = groundY + 1;

        if (!WorldData.instance.IsValidPosition(groundX, rootY))
        {
            reason = PlantRejectReason.BlockedRoot;
            return false;
        }

        if (WorldData.instance.GetTile(groundX, rootY) != null)
        {
            reason = PlantRejectReason.BlockedRoot;
            return false;
        }

        int maxHeight = Mathf.Max(treeDefinition.maxBigHeight, treeDefinition.smallHeight);

        for (int y = rootY; y < rootY + maxHeight; y++)
        {
            if (!WorldData.instance.IsValidPosition(groundX, y))
            {
                reason = PlantRejectReason.BlockedHeight;
                return false;
            }

            if (WorldData.instance.GetTile(groundX, y) != null)
            {
                reason = PlantRejectReason.BlockedHeight;
                return false;
            }

            Vector3Int cell = new Vector3Int(groundX, y, 0);

            if (TreeManager.instance != null && TreeManager.instance.IsTreeCellOccupied(cell))
            {
                reason = PlantRejectReason.OccupiedByTree;
                return false;
            }
        }

        return true;
    }

    [Server]
    private void SpawnTree(Vector3Int rootCell)
    {
        GameObject obj = Instantiate(treePrefab, Vector3.zero, Quaternion.identity);

        TreeEntity tree = obj.GetComponent<TreeEntity>();

        if (tree == null)
        {
            Debug.LogError("[TreeWorldSpawner] На treePrefab нет TreeEntity.");
            Destroy(obj);
            return;
        }

        // ВАЖНО: сначала Init, потом NetworkServer.Spawn
        tree.Init(treeDefinition, rootCell);

        NetworkServer.Spawn(obj);

        Debug.Log($"[TreeWorldSpawner] Tree spawned at rootCell={rootCell}");
    }
    public void RequestPlantTree(Vector3 mouseWorldPos)
    {
        Vector3Int clickedCell = WorldToCell(mouseWorldPos);

        if (isServer)
        {
            ServerTryPlantTree(clickedCell, null);
            return;
        }

        CmdTryPlantTree(clickedCell);
    }

    [Command(requiresAuthority = false)]
    private void CmdTryPlantTree(
        Vector3Int clickedCell,
        NetworkConnectionToClient sender = null)
    {
        ServerTryPlantTree(clickedCell, sender);
    }

    [Server]
    private void ServerTryPlantTree(
        Vector3Int clickedCell,
        NetworkConnectionToClient sender)
    {
        if (WorldData.instance == null)
            return;

        Vector3Int groundCell = clickedCell;
        Vector3Int rootCell = clickedCell + Vector3Int.up;

        TileInfo groundInfo = WorldData.instance.GetTileInfo(groundCell.x, groundCell.y);

        if (groundInfo.definition == null)
        {
            Debug.Log("[TreeWorldSpawner] Нельзя посадить: нет блока под деревом.");
            return;
        }

        int groundIndex = WorldData.instance.GetDefinitionIndex(groundInfo.definition);

        if (groundIndex != dirtDefinitionIndex)
        {
            Debug.Log($"[TreeWorldSpawner] Нельзя посадить: нужен Dirt index={dirtDefinitionIndex}, а тут index={groundIndex}");
            return;
        }

        PlantRejectReason reason;

        if (!CanPlantTree(groundCell.x, groundCell.y, out reason))
        {
            Debug.Log($"[TreeWorldSpawner] Нельзя посадить дерево. reason={reason}");
            return;
        }

        if (sender != null && sender.identity != null)
        {
            Vector3 rootWorld = rootCell;
            float distance = Vector3.Distance(sender.identity.transform.position, rootWorld);

            if (distance > 6f)
            {
                Debug.Log($"[TreeWorldSpawner] Слишком далеко для посадки. distance={distance}");
                return;
            }
        }

        SpawnTree(rootCell);

        Debug.Log($"[TreeWorldSpawner] Дерево посажено вручную rootCell={rootCell}");
    }

    private Vector3Int WorldToCell(Vector3 worldPos)
    {
        Grid grid = Object.FindFirstObjectByType<Grid>();

        if (grid != null)
            return grid.WorldToCell(worldPos);

        return Vector3Int.FloorToInt(worldPos);
    }
    private enum PlantRejectReason
    {
        None,
        WrongGround,
        BlockedRoot,
        BlockedHeight,
        OccupiedByTree
    }
}