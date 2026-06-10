using Mirror;
using System.Collections;
using UnityEngine;

public class CustomNetworkManager : NetworkManager
{
    public static CustomNetworkManager instance;

    [Header("Настройки спавна")]
    public Vector3 defaultSpawnPosition = new Vector3(0, 10, 0); // если нет StartPosition

    private void Awake()
    {
        if (instance == null)
            instance = this;
        else
            Destroy(gameObject);
    }

    /// <summary>
    /// Вызывается на сервере, когда клиент подключается и хочет заспавниться
    /// </summary>
    public override void OnServerAddPlayer(NetworkConnectionToClient conn)
    {
        Debug.Log($"[CustomNetworkManager] Клиент {conn.connectionId} пытается зайти. Ждём готовности мира...");

        StartCoroutine(SpawnPlayerWhenWorldReady(conn));
    }

    private IEnumerator SpawnPlayerWhenWorldReady(NetworkConnectionToClient conn)
    {
        // === ЖДЁМ ПОКА МИР ПОЛНОСТЬЮ ГОТОВ ===
        while (WorldData.instance == null || WorldData.instance.tiles == null)
        {
            Debug.Log("[CustomNetworkManager] Ожидаем WorldData...");
            yield return new WaitForSeconds(0.2f);
        }

        while (ChunkManager.instance == null || !ChunkManager.instance.worldGenerationCompleted)
        {
            Debug.Log("[CustomNetworkManager] Ожидаем генерацию чанков...");
            yield return new WaitForSeconds(0.2f);
        }

        // === ВЫБИРАЕМ ПОЗИЦИЮ СПАВНА ===
        Vector3 spawnPos = defaultSpawnPosition;

        if (startPositions.Count > 0)
        {
            Transform startPos = GetStartPosition();
            if (startPos != null)
                spawnPos = startPos.position;
        }

        // === ПОДГРУЖАЕМ ЧАНКИ ВОКРУГ СПАВНА ===
        ChunkManager.instance.LoadChunksAroundPosition(spawnPos, 4);

        // === СПАВНИМ ИГРОКА ===
        GameObject playerObject = Instantiate(playerPrefab, spawnPos, Quaternion.identity);

        NetworkServer.AddPlayerForConnection(conn, playerObject);

        // === ЕЩЁ РАЗ ПОДГРУЖАЕМ ЧАНКИ (на всякий случай) ===
        ChunkManager.instance.LoadChunksAroundPosition(spawnPos, 4);

        Debug.Log($"[CustomNetworkManager] Игрок успешно заспавнен! ID: {conn.connectionId} | Позиция: {spawnPos}");
    }

    // Дополнительно: если хочешь отключать клиентов при проблемах
    public override void OnServerDisconnect(NetworkConnectionToClient conn)
    {
        Debug.Log($"[CustomNetworkManager] Клиент {conn.connectionId} отключился");
        base.OnServerDisconnect(conn);
    }
}