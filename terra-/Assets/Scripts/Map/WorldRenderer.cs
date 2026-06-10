using UnityEngine;
using UnityEngine.Tilemaps;

public class WorldRenderer : MonoBehaviour
{
    public WorldData worldData;
    public Tilemap groundTilemap;

    void Start()
    {
        Debug.LogWarning("[WorldRenderer] Start() вызван");
        Invoke(nameof(RenderWorld), 0.5f); // начальная отрисовка
    }

    // Полная перерисовка (только для старта)
    public void RenderWorld()
    {
        if (groundTilemap == null || worldData == null || worldData.tiles == null)
        {
            Debug.LogError("[WorldRenderer] Не хватает данных!");
            return;
        }

        groundTilemap.ClearAllTiles();

        int count = 0;
        for (int x = 0; x < worldData.width; x++)
        {
            for (int y = 0; y < worldData.height; y++)
            {
                TileBase tile = worldData.tiles[x, y].GetCurrentTile();
                if (tile != null)
                {
                    groundTilemap.SetTile(new Vector3Int(x, y, 0), tile);
                    count++;
                }
            }
        }

        Debug.LogWarning($"[WorldRenderer] Полная перерисовка завершена: {count} тайлов");
    }

    public void UpdateSingleTile(int x, int y)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();

        if (groundTilemap == null || worldData == null) return;

        Vector3Int cell = new Vector3Int(x, y, 0);

        groundTilemap.SetTile(cell, null);
        groundTilemap.RefreshTile(cell);

        sw.Stop();
        Debug.Log($"<color=yellow>[TIME] UpdateSingleTile выполнен за {sw.ElapsedMilliseconds} мс</color>");
    }

    private void UpdatePhysicsDelayed()
    {
        var tileCollider = groundTilemap.GetComponent<TilemapCollider2D>();
        var composite = groundTilemap.GetComponent<CompositeCollider2D>();

        if (tileCollider != null)
            tileCollider.ProcessTilemapChanges();

        if (composite != null)
        {
            composite.enabled = false;
            composite.enabled = true;   // перезапускаем композит
        }

        Debug.Log("<color=cyan>[WorldRenderer] Физика (коллайдер) обновлена с задержкой</color>");
    }
}