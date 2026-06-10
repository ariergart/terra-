using UnityEngine;
using UnityEngine.Tilemaps;

public class MapDebugTool : MonoBehaviour
{
    [Header("Debug")]
    [SerializeField] private KeyCode debugKey = KeyCode.F8;
    [SerializeField] private bool runDebugOnStart = true;
    [SerializeField] private float startDelay = 3f;

    private void Start()
    {
        if (runDebugOnStart)
            Invoke(nameof(PrintFullDebug), startDelay);
    }

    private void Update()
    {
        if (Input.GetKeyDown(debugKey))
            PrintFullDebug();
    }

    public void PrintFullDebug()
    {
        Debug.Log("========== MAP DEBUG START ==========");

        DebugWorldData();
        DebugGrid();
        DebugChunkManager();
        DebugChunks();
        DebugPlayerAndCamera();

        Debug.Log("========== MAP DEBUG END ==========");
    }

    private void DebugWorldData()
    {
        Debug.Log("----- WorldData -----");

        if (WorldData.instance == null)
        {
            Debug.LogError("[MapDebug] WorldData.instance == null");
            return;
        }

        WorldData wd = WorldData.instance;

        Debug.Log($"[MapDebug] WorldData object={wd.name}");
        Debug.Log($"[MapDebug] World size cells = {wd.width} x {wd.height}");
        Debug.Log($"[MapDebug] worldSeed = {wd.worldSeed}");
        Debug.Log($"[MapDebug] tiles null = {wd.tiles == null}");

        if (wd.tiles == null)
            return;

        int filled = 0;
        int nullInfo = 0;
        int sampleStepX = Mathf.Max(1, wd.width / 32);
        int sampleStepY = Mathf.Max(1, wd.height / 32);

        for (int x = 0; x < wd.width; x += sampleStepX)
        {
            for (int y = 0; y < wd.height; y += sampleStepY)
            {
                TileBase tile = wd.GetTile(x, y);

                if (tile != null)
                    filled++;
            }
        }

        int totalSamples = Mathf.CeilToInt((float)wd.width / sampleStepX) *
                           Mathf.CeilToInt((float)wd.height / sampleStepY);

        Debug.Log($"[MapDebug] WorldData sample filled = {filled} / {totalSamples}");

        int centerX = wd.width / 2;

        for (int y = wd.height - 1; y >= 0; y--)
        {
            TileBase tile = wd.GetTile(centerX, y);

            if (tile != null)
            {
                Debug.Log($"[MapDebug] Highest tile at centerX={centerX}: y={y}, tile={tile.name}");
                return;
            }
        }

        Debug.LogWarning($"[MapDebug] No tiles found at centerX={centerX}");
    }

    private void DebugGrid()
    {
        Debug.Log("----- Grid -----");

        Grid grid = FindObjectOfType<Grid>();

        if (grid == null)
        {
            Debug.LogError("[MapDebug] Grid not found");
            return;
        }

        Debug.Log($"[MapDebug] Grid object={grid.name}");
        Debug.Log($"[MapDebug] Grid cellSize={grid.cellSize}");
        Debug.Log($"[MapDebug] Grid transform position={grid.transform.position}");
        Debug.Log($"[MapDebug] Grid transform scale={grid.transform.localScale}");

        if (grid.cellSize.x != 0.25f || grid.cellSize.y != 0.25f)
            Debug.LogWarning("[MapDebug] Grid Cell Size не 0.25 x 0.25");

        if (grid.transform.localScale != Vector3.one)
            Debug.LogWarning("[MapDebug] Grid Scale не 1,1,1. Это может ломать координаты.");
    }

    private void DebugChunkManager()
    {
        Debug.Log("----- ChunkManager -----");

        if (ChunkManager.instance == null)
        {
            Debug.LogError("[MapDebug] ChunkManager.instance == null");
            return;
        }

        ChunkManager cm = ChunkManager.instance;

        Debug.Log($"[MapDebug] ChunkManager object={cm.name}");
        Debug.Log($"[MapDebug] chunkSize={cm.chunkSize}");
        Debug.Log($"[MapDebug] loadRadius={cm.loadRadius}");
        Debug.Log($"[MapDebug] LoadedChunkCount={cm.LoadedChunkCount}");
        Debug.Log($"[MapDebug] chunkWorldSize={cm.GetChunkWorldSize()}");
        Debug.Log($"[MapDebug] cellSize={cm.GetCellSize()}");

        if (PlayerController.LocalPlayer != null)
        {
            Vector3 playerPos = PlayerController.LocalPlayer.transform.position;
            Vector2Int playerChunk = cm.GetChunkCoord(playerPos);

            Debug.Log($"[MapDebug] LocalPlayer pos={playerPos}, chunk={playerChunk}");
        }
        else
        {
            Debug.LogWarning("[MapDebug] PlayerController.LocalPlayer == null");
        }
    }

    private void DebugChunks()
    {
        Debug.Log("----- Chunks / Tilemaps -----");

        Chunk[] chunks = FindObjectsOfType<Chunk>();

        Debug.Log($"[MapDebug] Chunk components in scene = {chunks.Length}");

        if (chunks.Length == 0)
        {
            Debug.LogError("[MapDebug] Нет ни одного Chunk в сцене.");
            return;
        }

        int chunksWithTilemap = 0;
        int chunksWithTiles = 0;
        int totalSampleTiles = 0;

        for (int i = 0; i < chunks.Length; i++)
        {
            Chunk chunk = chunks[i];

            if (chunk == null)
                continue;

            if (chunk.mainTilemap == null)
            {
                Debug.LogWarning($"[MapDebug] Chunk {chunk.name} has no mainTilemap");
                continue;
            }

            chunksWithTilemap++;

            BoundsInt bounds = chunk.mainTilemap.cellBounds;
            int tileCount = 0;

            foreach (Vector3Int pos in bounds.allPositionsWithin)
            {
                if (chunk.mainTilemap.GetTile(pos) != null)
                    tileCount++;
            }

            if (tileCount > 0)
                chunksWithTiles++;

            totalSampleTiles += tileCount;

            if (i < 10)
            {
                Debug.Log(
                    $"[MapDebug] Chunk {chunk.name}, coord={chunk.chunkCoord}, " +
                    $"bounds={bounds}, tileCount={tileCount}, " +
                    $"rendererEnabled={chunk.GetComponent<TilemapRenderer>()?.enabled}"
                );
            }
        }

        Debug.Log($"[MapDebug] chunksWithTilemap={chunksWithTilemap}");
        Debug.Log($"[MapDebug] chunksWithTiles={chunksWithTiles}");
        Debug.Log($"[MapDebug] totalTilemapTiles={totalSampleTiles}");

        if (totalSampleTiles == 0)
            Debug.LogError("[MapDebug] Tilemap чанки есть, но в них 0 тайлов. Проблема в WorldData/GetChunkTiles/генерации.");

        if (chunksWithTilemap > 0 && totalSampleTiles > 0)
            Debug.Log("[MapDebug] Тайлы реально есть в Tilemap. Если карты не видно — проблема в камере, Sorting Layer, PPU, Material или позиции.");
    }

    private void DebugPlayerAndCamera()
    {
        Debug.Log("----- Player / Camera -----");

        if (PlayerController.LocalPlayer == null)
        {
            Debug.LogWarning("[MapDebug] LocalPlayer == null");
        }
        else
        {
            Vector3 playerPos = PlayerController.LocalPlayer.transform.position;
            Debug.Log($"[MapDebug] Player position={playerPos}");

            if (WorldData.instance != null)
            {
                Grid grid = FindObjectOfType<Grid>();

                if (grid != null)
                {
                    Vector3Int playerCell = grid.WorldToCell(playerPos);
                    Debug.Log($"[MapDebug] Player world cell={playerCell}");

                    bool insideWorld =
                        playerCell.x >= 0 &&
                        playerCell.y >= 0 &&
                        playerCell.x < WorldData.instance.width &&
                        playerCell.y < WorldData.instance.height;

                    Debug.Log($"[MapDebug] Player inside world cells = {insideWorld}");

                    if (!insideWorld)
                        Debug.LogWarning("[MapDebug] Игрок вне границ мира по cell-координатам.");
                }
            }
        }

        Camera cam = Camera.main;

        if (cam == null)
        {
            Debug.LogError("[MapDebug] Camera.main == null");
            return;
        }

        Debug.Log($"[MapDebug] Camera name={cam.name}");
        Debug.Log($"[MapDebug] Camera position={cam.transform.position}");
        Debug.Log($"[MapDebug] Camera orthographic={cam.orthographic}");
        Debug.Log($"[MapDebug] Camera size={cam.orthographicSize}");
        Debug.Log($"[MapDebug] Camera cullingMask={cam.cullingMask}");
    }
}