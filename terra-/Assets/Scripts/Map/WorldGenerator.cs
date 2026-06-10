using Mirror;
using UnityEngine;
using System.Collections;

public class WorldGenerator : NetworkBehaviour
{
    public static WorldGenerator instance;

    [Header("Terrain")]
    [Range(0.1f, 0.5f)] public float skyHeightPercent = 0.28f;
    [Range(3f, 30f)] public float surfaceAmplitude = 12f;
    [Range(3, 20)] public int dirtLayerThickness = 6;
    [SerializeField] private float terrainNoiseScale = 0.025f;

    [Header("Caves")]
    [Range(0.35f, 0.58f)] public float caveFillPercent = 0.45f;
    [Range(1, 8)] public int caveSmoothIterations = 5;
    [Range(4, 60)] public int caveMinDepthFromSurface = 12;

    [Header("Debug")]
    public bool showDebugLogs = true;

    private WorldData wd;

    private void Awake()
    {
        if (instance == null)
            instance = this;
    }

    public override void OnStartServer()
    {
        base.OnStartServer();
        Debug.Log("[WorldGenerator] Ждём вызов от WorldData.");
    }

    public void CheckAndGenerate()
    {
        wd = WorldData.instance;

        if (wd == null || wd.baseTileDefinitions == null || wd.baseTileDefinitions.Length < 3)
        {
            Debug.LogError("[WorldGenerator] Нужно 3 TileDefinition: 0=Dirt, 1=Stone, 2=Tree.");
            return;
        }

        Debug.Log("[WorldGenerator] === START ===");
        DoGeneration();
    }

    private void DoGeneration()
    {
        System.Random rand = new System.Random((int)wd.worldSeed);

        GenerateBaseTerrain(rand);
        GenerateCaves(rand);

        if (TreeWorldSpawner.instance != null)
            TreeWorldSpawner.instance.SpawnTreesAfterWorldGeneration();
        else
            Debug.LogWarning("[WorldGenerator] TreeWorldSpawner.instance == null");

        DebugDefinitionCounts();

        StartCoroutine(DelayedChunkUpdate());

        Debug.Log("[WorldGenerator] === DONE ===");
    }

    private void GenerateBaseTerrain(System.Random rand)
    {
        TileDefinition dirtDef = wd.baseTileDefinitions[0];
        TileDefinition stoneDef = wd.baseTileDefinitions[1];

        int width = wd.width;
        int height = wd.height;

        int skyHeight = Mathf.FloorToInt(height * skyHeightPercent);
        int baseSurfaceY = height - skyHeight;

        for (int x = 0; x < width; x++)
        {
            float noise = Mathf.PerlinNoise(x * terrainNoiseScale, wd.worldSeed * 0.001f);
            int surfaceY = baseSurfaceY + Mathf.RoundToInt((noise - 0.5f) * surfaceAmplitude);
            surfaceY = Mathf.Clamp(surfaceY, dirtLayerThickness + 8, height - 20);

            for (int y = 0; y < height; y++)
            {
                if (y > surfaceY)
                    wd.ClearTile(x, y);
                else if (y >= surfaceY - dirtLayerThickness)
                    wd.SetTile(x, y, dirtDef, 0);
                else
                    wd.SetTile(x, y, stoneDef, 0);
            }
        }

        Debug.Log("[WorldGenerator] Terrain generated: Dirt + Stone only.");
    }

    private void GenerateCaves(System.Random rand)
    {
        int width = wd.width;
        int height = wd.height;

        bool[,] map = new bool[width, height];

        for (int x = 0; x < width; x++)
        {
            int surfaceY = FindSurfaceY(x);
            int caveStartY = surfaceY - dirtLayerThickness - caveMinDepthFromSurface;

            for (int y = 0; y < height; y++)
            {
                if (y < caveStartY)
                    map[x, y] = rand.NextDouble() < caveFillPercent;
                else
                    map[x, y] = true;
            }
        }

        for (int i = 0; i < caveSmoothIterations; i++)
        {
            bool[,] newMap = new bool[width, height];

            for (int x = 0; x < width; x++)
            {
                for (int y = 0; y < height; y++)
                {
                    int walls = CountWallNeighbours(x, y, map);

                    if (map[x, y])
                        newMap[x, y] = walls >= 4;
                    else
                        newMap[x, y] = walls >= 5;
                }
            }

            map = newMap;
        }

        TileDefinition stoneDef = wd.baseTileDefinitions[1];
        int carved = 0;

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                if (!map[x, y] && wd.GetTileInfo(x, y).definition == stoneDef)
                {
                    wd.ClearTile(x, y);
                    carved++;
                }
            }
        }

        Debug.Log($"[WorldGenerator] Caves generated. Carved={carved}");
    }

    private int CountWallNeighbours(int x, int y, bool[,] map)
    {
        int count = 0;

        for (int ox = -1; ox <= 1; ox++)
        {
            for (int oy = -1; oy <= 1; oy++)
            {
                if (ox == 0 && oy == 0)
                    continue;

                int nx = x + ox;
                int ny = y + oy;

                if (nx < 0 || nx >= map.GetLength(0) || ny < 0 || ny >= map.GetLength(1))
                {
                    count++;
                    continue;
                }

                if (map[nx, ny])
                    count++;
            }
        }

        return count;
    }

    private int FindSurfaceY(int x)
    {
        for (int y = wd.height - 2; y >= 1; y--)
        {
            if (wd.GetTile(x, y) != null && wd.GetTile(x, y + 1) == null)
                return y;
        }

        return wd.height / 2;
    }

    private void DebugDefinitionCounts()
    {
        int dirt = 0;
        int stone = 0;
        int tree = 0;
        int other = 0;
        int empty = 0;

        for (int x = 0; x < wd.width; x++)
        {
            for (int y = 0; y < wd.height; y++)
            {
                TileInfo info = wd.GetTileInfo(x, y);

                if (info.definition == null)
                {
                    empty++;
                    continue;
                }

                int index = wd.GetDefinitionIndex(info.definition);

                if (index == 0) dirt++;
                else if (index == 1) stone++;
                else if (index == 2) tree++;
                else other++;
            }
        }

        Debug.Log($"[WorldGenerator DEBUG] dirt={dirt}, stone={stone}, tree={tree}, other={other}, empty={empty}");
    }

    private IEnumerator DelayedChunkUpdate()
    {
        yield return new WaitForSeconds(0.7f);

        if (ChunkManager.instance != null)
        {
            ChunkManager.instance.RebuildAllChunks();
            Debug.Log("[WorldGenerator] Chunks rebuilt.");
        }
    }
}