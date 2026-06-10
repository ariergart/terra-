using Mirror;
using UnityEngine;
using System.Collections;

public class PlayerController : NetworkBehaviour
{
    public static PlayerController LocalPlayer { get; private set; }

    [Header("References")]
    [SerializeField] private Transform taz;

    [Header("Дальность действий игрока (Reach)")]
    [SerializeField] private float placeReach = 5.5f;

    [Header("Debug")]
    [SerializeField] private bool debugMapLoading = true;

    private Rigidbody2D rb;
    private Camera mainCam;
    private HotbarUI hotbarUI;

    private bool mapReady;

    public override void OnStartLocalPlayer()
    {
        LocalPlayer = this;

        rb = GetComponent<Rigidbody2D>();
        mainCam = Camera.main;
        hotbarUI = FindObjectOfType<HotbarUI>();

        Debug.Log("[PlayerController] Локальный игрок инициализирован");
        Debug.Log($"[PlayerController] Mirror spawn position = {transform.position}");
        Debug.Log($"[PlayerController] isServer={isServer}, isClient={isClient}, isLocalPlayer={isLocalPlayer}");

        DontDestroyOnLoad(gameObject);

        StartCoroutine(PrepareMapAfterMirrorSpawn());
    }

    private IEnumerator PrepareMapAfterMirrorSpawn()
    {
        Debug.Log("[PlayerController] Ждём карту после Mirror spawn...");

        EnsureReferences();

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = false;
            Debug.Log("[PlayerController] Rigidbody временно выключен до загрузки чанков.");
        }

        yield return null;
        yield return null;

        float waitTimer = 0f;

        while (WorldData.instance == null || WorldData.instance.tiles == null)
        {
            waitTimer += Time.deltaTime;

            if (debugMapLoading && waitTimer >= 1f)
            {
                waitTimer = 0f;
                Debug.Log("[PlayerController] Ожидание WorldData.instance или WorldData.tiles...");
            }

            yield return null;
        }

        waitTimer = 0f;

        while (ChunkManager.instance == null)
        {
            waitTimer += Time.deltaTime;

            if (debugMapLoading && waitTimer >= 1f)
            {
                waitTimer = 0f;
                Debug.Log("[PlayerController] Ожидание ChunkManager.instance...");
            }

            yield return null;
        }

        yield return null;
        yield return null;
        yield return null;
        yield return null;

        Debug.Log($"[PlayerController] Загружаем чанки вокруг Mirror spawn position: {transform.position}");

        ChunkManager.instance.ClearAllChunks();
        ChunkManager.instance.RequestChunksAroundPosition(transform.position, ChunkManager.instance.loadRadius);

        yield return null;
        yield return null;

        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.simulated = true;
            Debug.Log("[PlayerController] Rigidbody включен после загрузки чанков.");
        }

        mapReady = true;

        Vector2Int currentChunk = ChunkManager.instance.GetChunkCoord(transform.position);

        Debug.Log($"[PlayerController] Карта готова. Игрок={transform.position}, чанк={currentChunk}");
    }

    private void Update()
    {
        if (!isLocalPlayer)
            return;

        EnsureReferences();

        if (!mapReady)
            return;

        if (rb != null && !rb.simulated)
            return;

        CameraMovement();
        Flip();
        HandleRawMouseInput();
    }

    private void EnsureReferences()
    {
        if (rb == null)
            rb = GetComponent<Rigidbody2D>();

        if (mainCam == null)
            mainCam = Camera.main;

        if (hotbarUI == null)
            hotbarUI = FindObjectOfType<HotbarUI>();
    }

    private void HandleRawMouseInput()
    {
        if (hotbarUI == null)
            return;

        if (mainCam == null)
            return;

        if (FindObjectOfType<InventoryUI>()?.IsOpen() == true)
            return;

        Vector3 mouseWorldPos = mainCam.ScreenToWorldPoint(Input.mousePosition);
        mouseWorldPos.z = 0f;

        if (Vector3.Distance(transform.position, mouseWorldPos) > placeReach)
            return;

        NetworkItem selected = hotbarUI.GetSelectedItem();

        if (selected.itemId == -1)
            return;

        ItemData data = ItemDatabase.instance.GetItem(selected.itemId);

        if (data == null)
            return;

        if (data.itemActionPrefab == null)
        {
            Debug.LogWarning($"[PlayerController] У предмета {data.itemName} нет itemActionPrefab!");
            return;
        }

        IItemAction action = data.itemActionPrefab.GetComponent<IItemAction>();

        if (action == null)
        {
            Debug.LogWarning($"[PlayerController] На префабе {data.itemActionPrefab.name} нет компонента IItemAction!");
            return;
        }

        if (Input.GetMouseButtonDown(0))
            action.OnLeftClickDown(mouseWorldPos, data);

        if (Input.GetMouseButton(0))
            action.OnLeftClickHeld(mouseWorldPos, data);

        if (Input.GetMouseButtonUp(0))
            action.OnLeftClickUp(mouseWorldPos, data);

        if (Input.GetMouseButtonDown(1))
            action.OnRightClickDown(mouseWorldPos, data);

        if (Input.GetMouseButton(1))
            action.OnRightClickHeld(mouseWorldPos, data);

        if (Input.GetMouseButtonUp(1))
            action.OnRightClickUp(mouseWorldPos, data);
    }

    private void Flip()
    {
        if (mainCam == null || taz == null)
            return;

        Vector3 mouseWorldPos = mainCam.ScreenToWorldPoint(Input.mousePosition);
        Vector3 difference = mouseWorldPos - transform.position;

        if (difference.x < 0)
            taz.rotation = Quaternion.Euler(0, 0, 0);
        else if (difference.x > 0)
            taz.rotation = Quaternion.Euler(0, 180, 0);
    }

    private void CameraMovement()
    {
        if (mainCam == null)
            return;

        mainCam.transform.position = new Vector3(transform.position.x, transform.position.y, -10f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, placeReach);
    }

    public float GetPlaceReach()
    {
        return placeReach;
    }
}