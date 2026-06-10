using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;
using Mirror;

public class WorldData : NetworkBehaviour
{
    public static WorldData instance;

    [Header("Размер мира в клетках")]
    public int width = 640;
    public int height = 640;

    [HideInInspector] public TileInfo[,] tiles;

    [Header("Генерация")]
    [SyncVar] public float worldSeed = 12345f;

    [Header("БАЗОВЫЕ ТАЙЛЫ")]
    [Tooltip("0=земля, 1=камень, 2=дерево/legacy")]
    public TileDefinition[] baseTileDefinitions = new TileDefinition[3];

    [Header("Debug")]
    [SerializeField] private bool debugWorldData = true;

    private bool serverGenerationStarted;

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;

        if (tiles == null)
            InitializeWorld();

        Debug.Log("[WorldData] Instance создан.");
    }

    public override void OnStartServer()
    {
        base.OnStartServer();

        if (!serverGenerationStarted)
        {
            serverGenerationStarted = true;
            StartCoroutine(ServerGenerateAfterReady());
        }
    }

    public override void OnStartClient()
    {
        base.OnStartClient();

        if (tiles == null)
            InitializeWorld();

        if (debugWorldData)
            Debug.Log($"[WorldData] OnStartClient. isServer={isServer}, seed={worldSeed}");
    }

    private IEnumerator ServerGenerateAfterReady()
    {
        yield return null;
        yield return null;

        while (WorldGenerator.instance == null)
        {
            Debug.Log("[WorldData] Ждём WorldGenerator.instance...");
            yield return null;
        }

        GenerateServerWorldData();

        if (ChunkManager.instance != null)
        {
            ChunkManager.instance.worldGenerationCompleted = true;
            ChunkManager.instance.ClearAllChunks();
            ChunkManager.instance.RebuildAllChunks();
        }

        Debug.Log("[WorldData] Сервер закончил генерацию WorldData.");
    }

    [Server]
    private void GenerateServerWorldData()
    {
        InitializeWorld();

        Debug.Log($"[WorldData] До генератора filledTiles={CountFilledTiles()}");

        WorldGenerator.instance.CheckAndGenerate();

        Debug.Log($"[WorldData] После генератора filledTiles={CountFilledTiles()}");

        DebugDefinitionCounts();
    }

    public void InitializeWorld()
    {
        tiles = new TileInfo[width, height];

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
                tiles[x, y] = TileInfo.Empty();
        }

        if (debugWorldData)
            Debug.Log($"[WorldData] Массив tiles создан ({width}×{height})");
    }

    public bool IsValidPosition(int x, int y)
    {
        return tiles != null &&
               x >= 0 &&
               y >= 0 &&
               x < tiles.GetLength(0) &&
               y < tiles.GetLength(1);
    }

    public bool IsValidPosition(Vector3Int cell)
    {
        return IsValidPosition(cell.x, cell.y);
    }

    public TileBase GetTile(int x, int y)
    {
        if (!IsValidPosition(x, y))
            return null;

        return tiles[x, y].GetCurrentTile();
    }

    public TileBase GetTile(Vector3Int cell)
    {
        return GetTile(cell.x, cell.y);
    }

    public TileInfo GetTileInfo(int x, int y)
    {
        if (!IsValidPosition(x, y))
            return TileInfo.Empty();

        return tiles[x, y];
    }

    public TileInfo GetTileInfo(Vector3Int cell)
    {
        return GetTileInfo(cell.x, cell.y);
    }

    public WorldCellType GetCellType(int x, int y)
    {
        if (!IsValidPosition(x, y))
            return WorldCellType.Empty;

        return tiles[x, y].cellType;
    }

    public bool IsEmpty(int x, int y)
    {
        if (!IsValidPosition(x, y))
            return false;

        return tiles[x, y].cellType == WorldCellType.Empty;
    }

    public bool CanPlaceBlock(int x, int y)
    {
        if (!IsValidPosition(x, y))
            return false;

        return !tiles[x, y].blocksPlacement;
    }

    public bool CanPlaceBlock(Vector3Int cell)
    {
        return CanPlaceBlock(cell.x, cell.y);
    }

    public bool CanMoveThrough(int x, int y)
    {
        if (!IsValidPosition(x, y))
            return false;

        return !tiles[x, y].blocksMovement;
    }

    public bool CanMoveThrough(Vector3Int cell)
    {
        return CanMoveThrough(cell.x, cell.y);
    }

    public void SetTile(int x, int y, TileDefinition definition, int variant = 0)
    {
        if (!IsValidPosition(x, y))
            return;

        if (definition == null)
            return;

        tiles[x, y] = TileInfo.Block(definition, variant);
    }

    public void SetTile(Vector3Int cell, TileDefinition definition, int variant = 0)
    {
        SetTile(cell.x, cell.y, definition, variant);
    }

    public void SetTileByDefinitionIndex(int x, int y, int definitionIndex, int variant = 0)
    {
        if (!IsValidPosition(x, y))
            return;

        if (definitionIndex < 0)
        {
            ClearTile(x, y);
            return;
        }

        TileDefinition definition = GetBaseDefinition(definitionIndex);

        if (definition == null)
        {
            ClearTile(x, y);
            return;
        }

        SetTile(x, y, definition, variant);
    }

    public void SetObjectCell(
        int x,
        int y,
        uint networkObjectId,
        bool blocksPlacement,
        bool blocksMovement)
    {
        if (!IsValidPosition(x, y))
            return;

        tiles[x, y] = TileInfo.Object(
            networkObjectId,
            blocksPlacement,
            blocksMovement
        );
    }

    public void SetObjectCell(
        Vector3Int cell,
        uint networkObjectId,
        bool blocksPlacement,
        bool blocksMovement)
    {
        SetObjectCell(cell.x, cell.y, networkObjectId, blocksPlacement, blocksMovement);
    }

    public void SetDoorCell(
        int x,
        int y,
        uint networkObjectId,
        bool blocksPlacement,
        bool blocksMovement)
    {
        if (!IsValidPosition(x, y))
            return;

        tiles[x, y] = TileInfo.Door(
            networkObjectId,
            blocksPlacement,
            blocksMovement
        );
    }

    public void SetDoorCell(
        Vector3Int cell,
        uint networkObjectId,
        bool blocksPlacement,
        bool blocksMovement)
    {
        SetDoorCell(cell.x, cell.y, networkObjectId, blocksPlacement, blocksMovement);
    }

    public void UpdateDoorMovement(int x, int y, bool blocksMovement)
    {
        if (!IsValidPosition(x, y))
            return;

        TileInfo info = tiles[x, y];

        if (info.cellType != WorldCellType.Door)
            return;

        info.blocksMovement = blocksMovement;
        tiles[x, y] = info;
    }

    public void UpdateDoorMovement(Vector3Int cell, bool blocksMovement)
    {
        UpdateDoorMovement(cell.x, cell.y, blocksMovement);
    }

    public void ClearTile(int x, int y)
    {
        if (!IsValidPosition(x, y))
            return;

        tiles[x, y] = TileInfo.Empty();
    }

    public void ClearTile(Vector3Int cell)
    {
        ClearTile(cell.x, cell.y);
    }

    public void ClearObjectCell(int x, int y, uint expectedNetworkObjectId = 0)
    {
        if (!IsValidPosition(x, y))
            return;

        TileInfo info = tiles[x, y];

        if (info.cellType != WorldCellType.Object &&
            info.cellType != WorldCellType.Door)
            return;

        if (expectedNetworkObjectId != 0 &&
            info.networkObjectId != expectedNetworkObjectId)
            return;

        tiles[x, y] = TileInfo.Empty();
    }

    public void ClearObjectCell(Vector3Int cell, uint expectedNetworkObjectId = 0)
    {
        ClearObjectCell(cell.x, cell.y, expectedNetworkObjectId);
    }

    public TileBase[,] GetChunkTiles(Vector2Int chunkCoord, int chunkSize)
    {
        TileBase[,] result = new TileBase[chunkSize, chunkSize];

        int startX = chunkCoord.x * chunkSize;
        int startY = chunkCoord.y * chunkSize;

        for (int localX = 0; localX < chunkSize; localX++)
        {
            for (int localY = 0; localY < chunkSize; localY++)
            {
                int worldX = startX + localX;
                int worldY = startY + localY;

                result[localX, localY] = GetTile(worldX, worldY);
            }
        }

        return result;
    }

    public void GetChunkNetworkData(
        Vector2Int chunkCoord,
        int chunkSize,
        out int[] definitionIds,
        out int[] variants)
    {
        int length = chunkSize * chunkSize;

        definitionIds = new int[length];
        variants = new int[length];

        int startX = chunkCoord.x * chunkSize;
        int startY = chunkCoord.y * chunkSize;

        int index = 0;

        for (int localX = 0; localX < chunkSize; localX++)
        {
            for (int localY = 0; localY < chunkSize; localY++)
            {
                int worldX = startX + localX;
                int worldY = startY + localY;

                if (!IsValidPosition(worldX, worldY))
                {
                    definitionIds[index] = -1;
                    variants[index] = 0;
                }
                else
                {
                    TileInfo info = tiles[worldX, worldY];

                    if (info.cellType == WorldCellType.Block)
                    {
                        definitionIds[index] = GetDefinitionIndex(info.definition);
                        variants[index] = info.variant;
                    }
                    else
                    {
                        definitionIds[index] = -1;
                        variants[index] = 0;
                    }
                }

                index++;
            }
        }
    }

    public TileBase[,] BuildChunkTilesFromNetworkData(
        int[] definitionIds,
        int[] variants,
        int chunkSize)
    {
        TileBase[,] result = new TileBase[chunkSize, chunkSize];

        if (definitionIds == null || variants == null)
            return result;

        int index = 0;

        for (int localX = 0; localX < chunkSize; localX++)
        {
            for (int localY = 0; localY < chunkSize; localY++)
            {
                if (index >= definitionIds.Length || index >= variants.Length)
                {
                    result[localX, localY] = null;
                    index++;
                    continue;
                }

                TileDefinition definition = GetBaseDefinition(definitionIds[index]);

                if (definition == null ||
                    definition.variants == null ||
                    definition.variants.Length == 0)
                {
                    result[localX, localY] = null;
                }
                else
                {
                    int clampedVariant = Mathf.Clamp(
                        variants[index],
                        0,
                        definition.variants.Length - 1
                    );

                    result[localX, localY] = definition.variants[clampedVariant];
                }

                index++;
            }
        }

        return result;
    }

    public int GetDefinitionIndex(TileDefinition definition)
    {
        if (definition == null || baseTileDefinitions == null)
            return -1;

        for (int i = 0; i < baseTileDefinitions.Length; i++)
        {
            if (baseTileDefinitions[i] == definition)
                return i;
        }

        return -1;
    }

    public TileDefinition GetBaseDefinition(int index)
    {
        if (baseTileDefinitions == null)
            return null;

        if (index < 0 || index >= baseTileDefinitions.Length)
            return null;

        return baseTileDefinitions[index];
    }

    public int CountFilledTiles()
    {
        if (tiles == null)
            return 0;

        int count = 0;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (tiles[x, y].cellType != WorldCellType.Empty)
                    count++;
            }
        }

        return count;
    }

    private void DebugDefinitionCounts()
    {
        int dirt = 0;
        int stone = 0;
        int blockOther = 0;
        int objects = 0;
        int doors = 0;
        int empty = 0;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                TileInfo info = GetTileInfo(x, y);

                if (info.cellType == WorldCellType.Empty)
                {
                    empty++;
                    continue;
                }

                if (info.cellType == WorldCellType.Object)
                {
                    objects++;
                    continue;
                }

                if (info.cellType == WorldCellType.Door)
                {
                    doors++;
                    continue;
                }

                int index = GetDefinitionIndex(info.definition);

                if (index == 0) dirt++;
                else if (index == 1) stone++;
                else blockOther++;
            }
        }

        Debug.Log(
            $"[WorldData DEBUG] dirt={dirt}, stone={stone}, blockOther={blockOther}, " +
            $"objects={objects}, doors={doors}, empty={empty}"
        );
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}

public enum WorldCellType
{
    Empty = 0,
    Block = 1,
    Object = 2,
    Door = 3
}

[System.Serializable]
public struct TileInfo
{
    public WorldCellType cellType;

    public TileDefinition definition;
    public int variant;
    public int currentHits;

    public uint networkObjectId;

    public bool blocksPlacement;
    public bool blocksMovement;

    public TileInfo(TileDefinition def, int var)
    {
        cellType = def == null ? WorldCellType.Empty : WorldCellType.Block;

        definition = def;
        variant = var;
        currentHits = 0;

        networkObjectId = 0;

        blocksPlacement = def != null;
        blocksMovement = def != null;
    }

    public static TileInfo Empty()
    {
        return new TileInfo(null, 0);
    }

    public static TileInfo Block(TileDefinition def, int var)
    {
        return new TileInfo(def, var)
        {
            cellType = WorldCellType.Block,
            blocksPlacement = true,
            blocksMovement = true,
            networkObjectId = 0
        };
    }

    public static TileInfo Object(
        uint networkObjectId,
        bool blocksPlacement,
        bool blocksMovement)
    {
        return new TileInfo(null, 0)
        {
            cellType = WorldCellType.Object,
            networkObjectId = networkObjectId,
            blocksPlacement = blocksPlacement,
            blocksMovement = blocksMovement
        };
    }

    public static TileInfo Door(
        uint networkObjectId,
        bool blocksPlacement,
        bool blocksMovement)
    {
        return new TileInfo(null, 0)
        {
            cellType = WorldCellType.Door,
            networkObjectId = networkObjectId,
            blocksPlacement = blocksPlacement,
            blocksMovement = blocksMovement
        };
    }

    public TileBase GetCurrentTile()
    {
        if (cellType != WorldCellType.Block)
            return null;

        if (definition == null ||
            definition.variants == null ||
            definition.variants.Length == 0)
            return null;

        int index = Mathf.Clamp(variant, 0, definition.variants.Length - 1);
        return definition.variants[index];
    }
}