using UnityEngine;
using UnityEngine.Tilemaps;

public class Chunk : MonoBehaviour
{
    public Vector2Int chunkCoord;

    [HideInInspector] public Tilemap mainTilemap;

    private int chunkSize;

    public void Initialize(Vector2Int coord, int size)
    {
        chunkCoord = coord;
        chunkSize = size;

        name = $"Chunk_{coord.x}_{coord.y}";

        CreateTilemap();

        Debug.Log($"[Chunk] Initialize {chunkCoord}, chunkSize={chunkSize}");
    }

    private void CreateTilemap()
    {
        int groundLayer = LayerMask.NameToLayer("Ground");

        if (groundLayer != -1)
        {
            gameObject.layer = groundLayer;
            Debug.Log($"[Chunk] Layer установлен Ground для {name}");
        }
        else
        {
            Debug.LogError("[Chunk] Layer 'Ground' не найден. Создай Layer с именем Ground.");
        }

        mainTilemap = gameObject.AddComponent<Tilemap>();

        TilemapRenderer renderer = gameObject.AddComponent<TilemapRenderer>();
        renderer.sortingLayerName = "Tiles";

        Rigidbody2D rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Static;

        TilemapCollider2D tilemapCollider = gameObject.AddComponent<TilemapCollider2D>();
        tilemapCollider.usedByComposite = true;

        CompositeCollider2D composite = gameObject.AddComponent<CompositeCollider2D>();
        composite.geometryType = CompositeCollider2D.GeometryType.Outlines;

        Debug.Log($"[Chunk] Tilemap + Collider созданы для {name}");
    }

    public void LoadChunkData(TileBase[,] chunkTiles)
    {
        if (mainTilemap == null)
        {
            Debug.LogError($"[Chunk] mainTilemap == null у {name}");
            return;
        }

        if (chunkTiles == null)
        {
            Debug.LogError($"[Chunk] chunkTiles == null у {name}");
            return;
        }

        int width = chunkTiles.GetLength(0);
        int height = chunkTiles.GetLength(1);

        Vector3Int[] positions = new Vector3Int[width * height];
        TileBase[] tiles = new TileBase[width * height];

        int startX = chunkCoord.x * chunkSize;
        int startY = chunkCoord.y * chunkSize;

        int index = 0;
        int filled = 0;

        for (int localX = 0; localX < width; localX++)
        {
            for (int localY = 0; localY < height; localY++)
            {
                int worldX = startX + localX;
                int worldY = startY + localY;

                TileBase tile = chunkTiles[localX, localY];

                positions[index] = new Vector3Int(worldX, worldY, 0);
                tiles[index] = tile;

                if (tile != null)
                    filled++;

                index++;
            }
        }

        mainTilemap.SetTiles(positions, tiles);
        mainTilemap.CompressBounds();

        Debug.Log(
            $"[Chunk] LoadChunkData {chunkCoord}. " +
            $"size={width}x{height}, filled={filled}, " +
            $"cellRange=({startX},{startY})-({startX + width - 1},{startY + height - 1})"
        );
    }

    public void SetWorldTile(Vector3Int worldCell, TileBase tile)
    {
        if (mainTilemap == null)
        {
            Debug.LogError($"[Chunk] SetWorldTile: mainTilemap == null у {name}");
            return;
        }

        mainTilemap.SetTile(worldCell, tile);
        mainTilemap.RefreshTile(worldCell);

        Debug.Log($"[Chunk] SetWorldTile chunk={chunkCoord}, worldCell={worldCell}, tile={(tile != null ? tile.name : "null")}");
    }
}