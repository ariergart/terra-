using Mirror;
using UnityEngine;
using UnityEngine.Tilemaps;

public class TileManager : NetworkBehaviour
{
    public static TileManager instance;

    [Header("Drop")]
    public GameObject itemDropPrefab;

    [Header("Block definitions")]
    public TileDefinition DirtDefinition;
    public TileDefinition StoneDefinition;
    public TileDefinition WoodDefinition;

    [Header("Block type ids")]
    public int DirtTileTypeId = 0;
    public int StoneTileTypeId = 1;
    public int WoodTileTypeId = 2;

    [Header("Debug")]
    [SerializeField] private bool debugTiles = true;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            Debug.Log("[TileManager] Instance created.");
        }
        else
        {
            Debug.LogWarning("[TileManager] Duplicate destroyed.");
            Destroy(gameObject);
        }
    }

    public void RequestBreakGroundTile(Vector3Int worldCell)
    {
        if (isServer)
        {
            ServerBreakGroundTile(worldCell, null);
            return;
        }

        CmdBreakGroundTile(worldCell);
    }

    [Command(requiresAuthority = false)]
    private void CmdBreakGroundTile(Vector3Int worldCell, NetworkConnectionToClient sender = null)
    {
        ServerBreakGroundTile(worldCell, sender);
    }

    [Server]
    private void ServerBreakGroundTile(Vector3Int worldCell, NetworkConnectionToClient sender)
    {
        if (TreeManager.instance != null && TreeManager.instance.IsTreeCellOccupied(worldCell))
        {
            Debug.LogWarning($"[TileManager] Mine rejected: living tree cell={worldCell}. Use Chop.");
            return;
        }

        if (ChunkManager.instance == null)
            return;

        Vector2Int chunkCoord = ChunkManager.instance.WorldCellToChunkCoord(worldCell);
        Chunk chunk = ChunkManager.instance.GetLoadedChunk(chunkCoord);

        if (chunk == null || chunk.mainTilemap == null)
        {
            Debug.LogWarning($"[TileManager] Chunk not found. cell={worldCell}, chunk={chunkCoord}");
            return;
        }

        Tilemap tilemap = chunk.mainTilemap;
        TileBase tile = tilemap.GetTile(worldCell);

        if (tile == null)
        {
            Debug.LogWarning($"[TileManager] No tile in cell={worldCell}");
            return;
        }

        Vector3 tileWorldCenter = tilemap.GetCellCenterWorld(worldCell);

        if (sender != null && sender.identity != null)
        {
            float reach = 6f;
            float dist = Vector3.Distance(sender.identity.transform.position, tileWorldCenter);

            if (dist > reach)
            {
                Debug.LogWarning($"[TileManager] Too far to mine. dist={dist}, cell={worldCell}");
                return;
            }
        }

        TileDefinition blockDefinition = GetDefinitionByTileName(tile.name);

        tilemap.SetTile(worldCell, null);
        tilemap.RefreshTile(worldCell);

        if (WorldData.instance != null)
            WorldData.instance.ClearTile(worldCell.x, worldCell.y);

        RpcApplyBreakGroundTile(worldCell);

        if (blockDefinition != null)
            SpawnDropItem(tileWorldCenter, blockDefinition);

        if (debugTiles)
            Debug.Log($"[TileManager] Server mined {tile.name}, cell={worldCell}, chunk={chunkCoord}");
    }

    [ClientRpc]
    private void RpcApplyBreakGroundTile(Vector3Int worldCell)
    {
        if (isServer)
            return;

        if (WorldData.instance != null)
            WorldData.instance.ClearTile(worldCell.x, worldCell.y);

        if (ChunkManager.instance == null)
            return;

        Vector2Int chunkCoord = ChunkManager.instance.WorldCellToChunkCoord(worldCell);
        Chunk chunk = ChunkManager.instance.GetLoadedChunk(chunkCoord);

        if (chunk == null || chunk.mainTilemap == null)
        {
            Debug.LogWarning($"[TileManager] Client chunk not found. cell={worldCell}, chunk={chunkCoord}");
            return;
        }

        chunk.mainTilemap.SetTile(worldCell, null);
        chunk.mainTilemap.RefreshTile(worldCell);
    }

    public void RequestPlaceTile(Vector3 mouseWorldPos, int tileTypeId)
    {
        if (ChunkManager.instance == null)
        {
            Debug.LogError("[TileManager] ChunkManager.instance == null");
            return;
        }

        Vector2Int chunkCoord = ChunkManager.instance.GetChunkCoord(mouseWorldPos);
        Chunk chunk = ChunkManager.instance.GetLoadedChunk(chunkCoord);

        if (chunk == null || chunk.mainTilemap == null)
        {
            Debug.LogWarning($"[TileManager] Chunk not found under mouse. pos={mouseWorldPos}, chunk={chunkCoord}");
            return;
        }

        Vector3Int placeCell = chunk.mainTilemap.WorldToCell(mouseWorldPos);

        if (isServer)
        {
            ServerPlaceTile(placeCell, tileTypeId, null);
            return;
        }

        CmdPlaceTile(placeCell, tileTypeId);
    }

    [Command(requiresAuthority = false)]
    private void CmdPlaceTile(Vector3Int worldCell, int tileTypeId, NetworkConnectionToClient sender = null)
    {
        ServerPlaceTile(worldCell, tileTypeId, sender);
    }

    [Server]
    private void ServerPlaceTile(Vector3Int worldCell, int tileTypeId, NetworkConnectionToClient sender)
    {
        if (TreeManager.instance != null && TreeManager.instance.IsTreeCellOccupied(worldCell))
        {
            Debug.LogWarning($"[TileManager] Place rejected: cell occupied by living tree. cell={worldCell}");
            return;
        }

        if (ChunkManager.instance == null)
            return;

        Vector2Int chunkCoord = ChunkManager.instance.WorldCellToChunkCoord(worldCell);
        Chunk chunk = ChunkManager.instance.GetLoadedChunk(chunkCoord);

        if (chunk == null || chunk.mainTilemap == null)
        {
            Debug.LogWarning($"[TileManager] Chunk not found for place. cell={worldCell}, chunk={chunkCoord}");
            return;
        }

        Tilemap tilemap = chunk.mainTilemap;

        if (tilemap.GetTile(worldCell) != null)
        {
            Debug.LogWarning($"[TileManager] Place rejected: cell is occupied. cell={worldCell}");
            return;
        }

        if (!HasAnyNeighborBlock(worldCell))
        {
            Debug.LogWarning($"[TileManager] Place rejected: no neighbor block. cell={worldCell}");
            return;
        }

        Vector3 tileWorldCenter = tilemap.GetCellCenterWorld(worldCell);

        if (sender != null && sender.identity != null)
        {
            float reach = 6f;
            float dist = Vector3.Distance(sender.identity.transform.position, tileWorldCenter);

            if (dist > reach)
            {
                Debug.LogWarning($"[TileManager] Too far to place. dist={dist}, cell={worldCell}");
                return;
            }
        }

        TileDefinition definition = GetDefinitionByTileTypeId(tileTypeId);

        if (definition == null)
        {
            Debug.LogWarning($"[TileManager] TileDefinition not found for tileTypeId={tileTypeId}");
            return;
        }

        int variantIndex;
        TileBase tileToPlace = GetRandomVariant(definition, out variantIndex);

        if (tileToPlace == null)
        {
            Debug.LogWarning($"[TileManager] {definition.name} has no variants.");
            return;
        }

        tilemap.SetTile(worldCell, tileToPlace);
        tilemap.RefreshTile(worldCell);

        if (WorldData.instance != null)
            WorldData.instance.SetTile(worldCell.x, worldCell.y, definition, variantIndex);

        RpcApplyPlaceTile(worldCell, tileTypeId, variantIndex);

        if (debugTiles)
            Debug.Log($"[TileManager] Server placed {tileToPlace.name}, cell={worldCell}, chunk={chunkCoord}");
    }

    [ClientRpc]
    private void RpcApplyPlaceTile(Vector3Int worldCell, int tileTypeId, int variantIndex)
    {
        if (isServer)
            return;

        if (ChunkManager.instance == null)
            return;

        Vector2Int chunkCoord = ChunkManager.instance.WorldCellToChunkCoord(worldCell);
        Chunk chunk = ChunkManager.instance.GetLoadedChunk(chunkCoord);

        if (chunk == null || chunk.mainTilemap == null)
            return;

        TileDefinition definition = GetDefinitionByTileTypeId(tileTypeId);
        if (definition == null || definition.variants == null || definition.variants.Length == 0)
            return;

        variantIndex = Mathf.Clamp(variantIndex, 0, definition.variants.Length - 1);
        TileBase tileToPlace = definition.variants[variantIndex];

        chunk.mainTilemap.SetTile(worldCell, tileToPlace);
        chunk.mainTilemap.RefreshTile(worldCell);

        if (WorldData.instance != null)
            WorldData.instance.SetTile(worldCell.x, worldCell.y, definition, variantIndex);
    }

    private bool HasAnyNeighborBlock(Vector3Int cell)
    {
        return GetTileAtWorldCell(cell + Vector3Int.left) != null ||
               GetTileAtWorldCell(cell + Vector3Int.right) != null ||
               GetTileAtWorldCell(cell + Vector3Int.up) != null ||
               GetTileAtWorldCell(cell + Vector3Int.down) != null;
    }

    private TileBase GetTileAtWorldCell(Vector3Int cell)
    {
        if (ChunkManager.instance == null)
            return null;

        Vector2Int chunkCoord = ChunkManager.instance.WorldCellToChunkCoord(cell);
        Chunk chunk = ChunkManager.instance.GetLoadedChunk(chunkCoord);

        if (chunk == null || chunk.mainTilemap == null)
            return null;

        return chunk.mainTilemap.GetTile(cell);
    }

    private TileDefinition GetDefinitionByTileTypeId(int tileTypeId)
    {
        if (tileTypeId == DirtTileTypeId)
            return DirtDefinition;

        if (tileTypeId == StoneTileTypeId)
            return StoneDefinition;

        if (tileTypeId == WoodTileTypeId)
            return WoodDefinition;

        return null;
    }

    private TileDefinition GetDefinitionByTileName(string tileName)
    {
        if (string.IsNullOrEmpty(tileName))
            return null;

        if (MatchesDefinition(DirtDefinition, tileName))
            return DirtDefinition;

        if (MatchesDefinition(StoneDefinition, tileName))
            return StoneDefinition;

        if (MatchesDefinition(WoodDefinition, tileName))
            return WoodDefinition;

        return null;
    }

    private bool MatchesDefinition(TileDefinition definition, string tileName)
    {
        if (definition == null || definition.variants == null)
            return false;

        foreach (TileBase variant in definition.variants)
        {
            if (variant != null && variant.name == tileName)
                return true;
        }

        return false;
    }

    private TileBase GetRandomVariant(TileDefinition definition, out int variantIndex)
    {
        variantIndex = 0;

        if (definition == null || definition.variants == null || definition.variants.Length == 0)
            return null;

        variantIndex = Random.Range(0, definition.variants.Length);
        return definition.variants[variantIndex];
    }

    [Server]
    private void SpawnDropItem(Vector3 worldPos, TileDefinition blockDefinition)
    {
        if (itemDropPrefab == null || blockDefinition == null || blockDefinition.dropItem == null || blockDefinition.dropAmount <= 0)
        {
            Debug.LogWarning("[TileManager] Block drop skipped: drop config missing.");
            return;
        }

        GameObject dropObj = Instantiate(itemDropPrefab, worldPos + new Vector3(0f, 0.35f, 0f), Quaternion.identity);

        NetworkIdentity identity = dropObj.GetComponent<NetworkIdentity>();
        DropItem drop = dropObj.GetComponent<DropItem>();

        if (identity == null || drop == null)
        {
            Debug.LogError("[TileManager] itemDropPrefab must have NetworkIdentity and DropItem.");
            Destroy(dropObj);
            return;
        }

        drop.Init(blockDefinition.dropItem.id, blockDefinition.dropAmount, Vector2.zero);
        NetworkServer.Spawn(dropObj);
        drop.ForceSyncToClients();
    }
}
