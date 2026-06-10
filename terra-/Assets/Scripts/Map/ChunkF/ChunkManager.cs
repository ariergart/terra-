using Mirror;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class ChunkManager : NetworkBehaviour
{
    public static ChunkManager instance;

    [Header("Настройки чанков")]
    public int chunkSize = 32;
    public int loadRadius = 3;

    [Header("Grid")]
    [SerializeField] private Grid grid;
    [SerializeField] private float fallbackCellSize = 0.25f;

    [Header("Автоподгрузка")]
    [SerializeField] private bool autoLoadAroundLocalPlayer = true;
    [SerializeField] private float autoLoadInterval = 0.35f;

    [Header("Debug")]
    [SerializeField] private bool debugChunks = true;

    private readonly Dictionary<Vector2Int, Chunk> loadedChunks = new Dictionary<Vector2Int, Chunk>();
    private float autoLoadTimer;

    public bool worldGenerationCompleted = false;
    public int LoadedChunkCount => loadedChunks.Count;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            Debug.Log("[ChunkManager] Instance создан.");
        }
        else
        {
            Debug.LogWarning("[ChunkManager] Дубликат ChunkManager уничтожен.");
            Destroy(gameObject);
            return;
        }

        FindGridIfNeeded();
    }

    private void Update()
    {
        if (!autoLoadAroundLocalPlayer)
            return;

        autoLoadTimer += Time.deltaTime;

        if (autoLoadTimer < autoLoadInterval)
            return;

        autoLoadTimer = 0f;

        if (WorldData.instance == null || WorldData.instance.tiles == null)
        {
            if (debugChunks)
                Debug.Log("[ChunkManager] Автоподгрузка ждёт WorldData.");
            return;
        }

        if (PlayerController.LocalPlayer == null)
        {
            if (debugChunks)
                Debug.Log("[ChunkManager] Автоподгрузка ждёт LocalPlayer.");
            return;
        }

        RequestChunksAroundPosition(PlayerController.LocalPlayer.transform.position);
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        Debug.Log("[ChunkManager] Сервер запущен.");
    }

    public override void OnStartClient()
    {
        base.OnStartClient();
        Debug.Log("[ChunkManager] Клиент запущен.");
    }

    private void FindGridIfNeeded()
    {
        if (grid == null)
            grid = FindObjectOfType<Grid>();

        if (grid == null)
        {
            Debug.LogWarning($"[ChunkManager] Grid НЕ найден. Используем fallbackCellSize={fallbackCellSize}");
        }
        else if (debugChunks)
        {
            Debug.Log($"[ChunkManager] Grid найден: {grid.name}, cellSize={grid.cellSize}, scale={grid.transform.localScale}");
        }
    }

    public float GetCellSize()
    {
        FindGridIfNeeded();

        if (grid != null)
            return grid.cellSize.x * grid.transform.lossyScale.x;

        return fallbackCellSize;
    }

    public float GetChunkWorldSize()
    {
        return chunkSize * GetCellSize();
    }

    public Vector2Int GetChunkCoord(Vector3 worldPos)
    {
        FindGridIfNeeded();

        if (grid != null)
        {
            Vector3Int cell = grid.WorldToCell(worldPos);

            return new Vector2Int(
                Mathf.FloorToInt((float)cell.x / chunkSize),
                Mathf.FloorToInt((float)cell.y / chunkSize)
            );
        }

        float chunkWorldSize = GetChunkWorldSize();

        return new Vector2Int(
            Mathf.FloorToInt(worldPos.x / chunkWorldSize),
            Mathf.FloorToInt(worldPos.y / chunkWorldSize)
        );
    }

    public Vector2Int WorldCellToChunkCoord(Vector3Int worldCell)
    {
        return new Vector2Int(
            Mathf.FloorToInt((float)worldCell.x / chunkSize),
            Mathf.FloorToInt((float)worldCell.y / chunkSize)
        );
    }

    // =========================================================
    // СОВМЕСТИМОСТЬ СО СТАРЫМ КОДОМ
    // CustomNetworkManager и старые скрипты могут вызывать это.
    // =========================================================
    public void LoadChunksAroundPosition(Vector3 worldPos, int radius = -1)
    {
        RequestChunksAroundPosition(worldPos, radius);
    }

    // =========================================================
    // ОСНОВНОЙ МЕТОД
    // Клиент запрашивает чанки у сервера.
    // Сервер может грузить локально.
    // =========================================================
    public void RequestChunksAroundPosition(Vector3 worldPos, int radius = -1)
    {
        if (radius == -1)
            radius = loadRadius;

        if (isServer)
        {
            LoadChunksAroundPositionLocal(worldPos, radius);
            return;
        }

        CmdRequestChunksAroundPosition(worldPos, radius);
    }

    [Command(requiresAuthority = false)]
    private void CmdRequestChunksAroundPosition(
        Vector3 worldPos,
        int radius,
        NetworkConnectionToClient sender = null)
    {
        if (sender == null)
        {
            Debug.LogWarning("[ChunkManager] CmdRequestChunksAroundPosition: sender == null");
            return;
        }

        ServerSendChunksAroundPosition(sender, worldPos, radius);
    }

    [Server]
    private void ServerSendChunksAroundPosition(
        NetworkConnectionToClient target,
        Vector3 worldPos,
        int radius)
    {
        if (WorldData.instance == null || WorldData.instance.tiles == null)
        {
            Debug.LogWarning("[ChunkManager] ServerSendChunks отменён: WorldData не готов.");
            return;
        }

        Vector2Int center = GetChunkCoord(worldPos);

        int sent = 0;
        int skippedOutOfWorld = 0;

        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                Vector2Int coord = new Vector2Int(center.x + x, center.y + y);

                if (!ChunkTouchesWorld(coord))
                {
                    skippedOutOfWorld++;
                    continue;
                }

                WorldData.instance.GetChunkNetworkData(
                    coord,
                    chunkSize,
                    out int[] definitionIds,
                    out int[] variants
                );

                TargetReceiveChunkData(target, coord, definitionIds, variants);

                sent++;
            }
        }

        if (debugChunks)
        {
            Debug.Log(
                $"[ChunkManager] SERVER отправил чанки клиенту. " +
                $"center={center}, sent={sent}, skippedOutOfWorld={skippedOutOfWorld}"
            );
        }
    }

    [TargetRpc]
    private void TargetReceiveChunkData(
        NetworkConnection target,
        Vector2Int coord,
        int[] definitionIds,
        int[] variants)
    {
        ApplyNetworkChunkData(coord, definitionIds, variants);
    }

    private void ApplyNetworkChunkData(
        Vector2Int coord,
        int[] definitionIds,
        int[] variants)
    {
        if (WorldData.instance == null)
        {
            Debug.LogWarning("[ChunkManager] ApplyNetworkChunkData: WorldData.instance == null");
            return;
        }

        ApplyChunkDataToLocalWorldData(coord, definitionIds, variants);

        TileBase[,] chunkTiles = WorldData.instance.BuildChunkTilesFromNetworkData(
            definitionIds,
            variants,
            chunkSize
        );

        if (loadedChunks.TryGetValue(coord, out Chunk existingChunk))
        {
            existingChunk.LoadChunkData(chunkTiles);

            if (debugChunks)
            {
                Debug.Log(
                    $"[ChunkManager] Клиент обновил полученный чанк {coord}. " +
                    $"filledTiles={CountFilledTiles(chunkTiles)}"
                );
            }

            return;
        }

        FindGridIfNeeded();

        GameObject chunkObj = new GameObject($"Chunk_{coord.x}_{coord.y}");

        if (grid != null)
            chunkObj.transform.SetParent(grid.transform, false);
        else
            Debug.LogWarning($"[ChunkManager] Grid не найден. Чанк {coord} создан в корне сцены.");

        chunkObj.transform.localPosition = Vector3.zero;
        chunkObj.transform.localRotation = Quaternion.identity;
        chunkObj.transform.localScale = Vector3.one;

        Chunk chunk = chunkObj.AddComponent<Chunk>();
        chunk.Initialize(coord, chunkSize);
        chunk.LoadChunkData(chunkTiles);

        loadedChunks.Add(coord, chunk);

        if (debugChunks)
        {
            Debug.Log(
                $"[ChunkManager] Клиент получил и создал чанк {coord}. " +
                $"filledTiles={CountFilledTiles(chunkTiles)}, totalLoaded={loadedChunks.Count}"
            );
        }
    }

    private void ApplyChunkDataToLocalWorldData(
        Vector2Int coord,
        int[] definitionIds,
        int[] variants)
    {
        if (WorldData.instance == null || WorldData.instance.tiles == null)
            return;

        if (definitionIds == null || variants == null)
            return;

        int startX = coord.x * chunkSize;
        int startY = coord.y * chunkSize;

        int index = 0;

        for (int localX = 0; localX < chunkSize; localX++)
        {
            for (int localY = 0; localY < chunkSize; localY++)
            {
                int worldX = startX + localX;
                int worldY = startY + localY;

                if (index >= definitionIds.Length || index >= variants.Length)
                {
                    index++;
                    continue;
                }

                WorldData.instance.SetTileByDefinitionIndex(
                    worldX,
                    worldY,
                    definitionIds[index],
                    variants[index]
                );

                index++;
            }
        }
    }

    // =========================================================
    // ЛОКАЛЬНАЯ ЗАГРУЗКА
    // Используется сервером/host, потому что у сервера есть WorldData.
    // =========================================================
    private void LoadChunksAroundPositionLocal(Vector3 worldPos, int radius = -1)
    {
        if (WorldData.instance == null || WorldData.instance.tiles == null)
        {
            Debug.LogWarning("[ChunkManager] LoadChunks local отменён: WorldData не готов.");
            return;
        }

        if (radius == -1)
            radius = loadRadius;

        Vector2Int center = GetChunkCoord(worldPos);

        int needTotal = (radius * 2 + 1) * (radius * 2 + 1);
        int createdNow = 0;
        int alreadyLoaded = 0;
        int skippedOutOfWorld = 0;

        for (int x = -radius; x <= radius; x++)
        {
            for (int y = -radius; y <= radius; y++)
            {
                Vector2Int coord = new Vector2Int(center.x + x, center.y + y);

                if (loadedChunks.ContainsKey(coord))
                {
                    alreadyLoaded++;
                    continue;
                }

                if (!ChunkTouchesWorld(coord))
                {
                    skippedOutOfWorld++;
                    continue;
                }

                if (GenerateAndLoadChunkLocal(coord))
                    createdNow++;
            }
        }

        if (debugChunks)
        {
            Debug.Log(
                $"[ChunkManager] LOCAL итог загрузки: center={center}, need={needTotal}, " +
                $"totalLoaded={loadedChunks.Count}, createdNow={createdNow}, " +
                $"alreadyLoaded={alreadyLoaded}, skippedOutOfWorld={skippedOutOfWorld}"
            );
        }
    }

    private bool ChunkTouchesWorld(Vector2Int coord)
    {
        if (WorldData.instance == null)
            return false;

        int startX = coord.x * chunkSize;
        int startY = coord.y * chunkSize;

        int endX = startX + chunkSize - 1;
        int endY = startY + chunkSize - 1;

        if (endX < 0) return false;
        if (endY < 0) return false;
        if (startX >= WorldData.instance.width) return false;
        if (startY >= WorldData.instance.height) return false;

        return true;
    }

    private bool GenerateAndLoadChunkLocal(Vector2Int coord)
    {
        if (WorldData.instance == null || WorldData.instance.tiles == null)
        {
            Debug.LogWarning($"[ChunkManager] Нельзя создать чанк {coord}: WorldData не готов.");
            return false;
        }

        if (loadedChunks.ContainsKey(coord))
            return false;

        FindGridIfNeeded();

        GameObject chunkObj = new GameObject($"Chunk_{coord.x}_{coord.y}");

        if (grid != null)
            chunkObj.transform.SetParent(grid.transform, false);
        else
            Debug.LogWarning($"[ChunkManager] Grid не найден. Чанк {coord} создан в корне сцены.");

        chunkObj.transform.localPosition = Vector3.zero;
        chunkObj.transform.localRotation = Quaternion.identity;
        chunkObj.transform.localScale = Vector3.one;

        Chunk chunk = chunkObj.AddComponent<Chunk>();
        chunk.Initialize(coord, chunkSize);

        TileBase[,] chunkTiles = WorldData.instance.GetChunkTiles(coord, chunkSize);
        chunk.LoadChunkData(chunkTiles);

        loadedChunks.Add(coord, chunk);

        if (debugChunks)
        {
            Debug.Log(
                $"[ChunkManager] LOCAL создан чанк {coord}. " +
                $"filledTiles={CountFilledTiles(chunkTiles)}, totalLoaded={loadedChunks.Count}"
            );
        }

        return true;
    }

    private int CountFilledTiles(TileBase[,] tiles)
    {
        if (tiles == null)
            return 0;

        int count = 0;

        for (int x = 0; x < tiles.GetLength(0); x++)
        {
            for (int y = 0; y < tiles.GetLength(1); y++)
            {
                if (tiles[x, y] != null)
                    count++;
            }
        }

        return count;
    }

    public void UpdateTileInChunk(Vector2Int chunkCoord, int localX, int localY, TileBase newTile)
    {
        if (!loadedChunks.TryGetValue(chunkCoord, out Chunk chunk))
        {
            Debug.LogWarning($"[ChunkManager] UpdateTileInChunk: чанк не найден {chunkCoord}");
            return;
        }

        int worldX = chunkCoord.x * chunkSize + localX;
        int worldY = chunkCoord.y * chunkSize + localY;

        Vector3Int worldCell = new Vector3Int(worldX, worldY, 0);

        chunk.SetWorldTile(worldCell, newTile);

        if (debugChunks)
        {
            Debug.Log(
                $"[ChunkManager] Обновлён тайл в чанке: chunk={chunkCoord}, " +
                $"local=({localX},{localY}), worldCell={worldCell}, " +
                $"tile={(newTile != null ? newTile.name : "null")}"
            );
        }
    }

    public Chunk GetLoadedChunk(Vector2Int coord)
    {
        loadedChunks.TryGetValue(coord, out Chunk chunk);
        return chunk;
    }

    public void RebuildAllChunks()
    {
        List<Vector2Int> coords = new List<Vector2Int>(loadedChunks.Keys);

        if (debugChunks)
            Debug.Log($"[ChunkManager] RebuildAllChunks. count={coords.Count}");

        foreach (Vector2Int coord in coords)
            RebuildChunk(coord);
    }

    public void RebuildChunk(Vector2Int coord)
    {
        Chunk chunk = GetLoadedChunk(coord);

        if (chunk == null)
            return;

        if (WorldData.instance == null || WorldData.instance.tiles == null)
            return;

        TileBase[,] chunkTiles = WorldData.instance.GetChunkTiles(coord, chunkSize);
        chunk.LoadChunkData(chunkTiles);

        if (debugChunks)
            Debug.Log($"[ChunkManager] RebuildChunk {coord}, filledTiles={CountFilledTiles(chunkTiles)}");
    }

    public void ClearAllChunks()
    {
        Debug.Log($"[ChunkManager] Очистка чанков. Кол-во={loadedChunks.Count}");

        foreach (var pair in loadedChunks)
        {
            if (pair.Value != null)
                Destroy(pair.Value.gameObject);
        }

        loadedChunks.Clear();
    }

    private void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}