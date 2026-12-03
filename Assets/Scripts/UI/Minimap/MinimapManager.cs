using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using Unity.Netcode;
using UnityEngine;

public class MinimapManager : NetworkBehaviour
{
    public static MinimapManager Instance { get; private set; }

    [System.Serializable]
    public class MarkerDefinition
    {
        public MinimapMarkerType type;
        public Sprite sprite;
        public Color color;
        public float maxPulseScale;
    }

    [Header("UI")]
    [SerializeField] private RectTransform mapRoot;
    [SerializeField] private RectTransform moduleRoot;
    [SerializeField] private RectTransform otherPlayersRoot;
    [SerializeField] private RectTransform playerIcon;

    [Header("Prefabs")]
    [SerializeField] private GameObject modulePrefab;
    [SerializeField] private GameObject markerPrefab;
    [SerializeField] private GameObject playerIconPrefab;

    [Header("Marker Sprites")]
    [SerializeField] private List<MarkerDefinition> markerDefinitions;

    [Header("Player / Camera")]
    [SerializeField] private Transform cameraTransform;

    [Header("Map Settings")]
    [SerializeField] private float pixelsPerWorldUnit = 3f;

    [SerializeField] private float refreshInterval = 1f;

    [Tooltip("Если true, карта вращается вслед за камерой.")]
    [SerializeField] private bool rotateWithCamera = true;

    [Tooltip("Если true, игрок всегда считается центром карты.")]
    [SerializeField] private bool playerAlwaysCenter = true;
    
    [Tooltip("Кулдаун проверки.")]
    [SerializeField]
    private float revealCheckInterval = 0.25f;

    private float revealTimer;
    
    private Transform playerTransform;

    private readonly Dictionary<
        ModuleData,
        MinimapModuleView
    > moduleViews = new();

    private readonly Dictionary<
        ulong,
        Dictionary<string, MinimapMarkerType>
    > pendingMarkers = new();
    
    private readonly Dictionary<
        NetworkPlayerObj,
        MinimapPlayerView
    > playerViews = new();
    
    private readonly HashSet<ModuleData> revealedModules = new();

    private Coroutine refreshCoroutine;

    public GameObject MarkerPrefab => markerPrefab;

    private void Awake()
    {
        Instance = this;

        if (mapRoot != null)
            mapRoot.anchoredPosition = Vector2.zero;
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();

        if (!IsClient)
            return;

        refreshCoroutine =
            StartCoroutine(RefreshModulesRoutine());
    }

    public override void OnNetworkDespawn()
    {
        if (refreshCoroutine != null)
            StopCoroutine(refreshCoroutine);

        base.OnNetworkDespawn();
    }

    public void Setup(RectTransform mapR, RectTransform moduleR, RectTransform playerIc, RectTransform otherPlRoot)
    {
        this.mapRoot = mapR;
        this.moduleRoot = moduleR;
        this.playerIcon = playerIc;
        this.otherPlayersRoot = otherPlRoot;
    }

    private void LateUpdate()
    {
        if (!IsClient)
            return;

        FindPlayerAndCamera();

        if (playerTransform == null)
            return;

        if (rotateWithCamera)
            UpdateMapRotation();

        UpdateModulePositions();
        
        float playerYaw =
            playerTransform.eulerAngles.y;

        playerIcon.localRotation =
            Quaternion.Euler(
                0f,
                0f,
                -playerYaw
            );
        
        revealTimer -= Time.deltaTime;

        if (revealTimer <= 0f)
        {
            revealTimer = revealCheckInterval;
            UpdateOtherPlayers();
            CheckPlayersModules();
        }
    }

    private void FindPlayerAndCamera()
    {
        if (cameraTransform == null)
        {
            Camera mainCamera = Camera.main;

            if (mainCamera != null)
                cameraTransform = mainCamera.transform;
        }
    }

    public void SetPlayerTransform(Transform playerT)
    {
        playerTransform = playerT;
    }

    private float GetCameraYaw()
    {
        if (cameraTransform == null)
            return 0f;

        return cameraTransform.eulerAngles.y;
    }

    private void UpdateMapRotation()
    {
        if (mapRoot == null)
            return;

        float cameraYaw = GetCameraYaw();

        mapRoot.localRotation =
            Quaternion.Euler(
                0f,
                0f,
                +cameraYaw
            );
    }

    private void CheckPlayersModules()
    {
        if (playerTransform != null)
        {
            CheckPlayerModule(playerTransform);
        }

        foreach (var pair in playerViews)
        {
            NetworkPlayerObj player = pair.Key;

            if (player == null)
                continue;

            Transform t = GetPlayerTransform(player);

            if (t == null)
                continue;

            CheckPlayerModule(t);
        }
    }
    
    private void CheckPlayerModule(Transform player)
    {
        ModuleData module = GetModuleAtPosition(player.position);

        if (module == null)
            return;

        RevealModule(module);
    }
    
    private ModuleData GetModuleAtPosition(Vector3 worldPosition)
    {
        foreach (var pair in moduleViews)
        {
            ModuleData module = pair.Key;

            if (module == null)
                continue;

            BoxCollider box =
                module.GetComponent<BoxCollider>();

            if (box == null)
                continue;

            Vector3 localPosition =
                box.transform.InverseTransformPoint(worldPosition);

            Vector3 halfSize =
                box.size * 0.5f;

            Vector3 delta =
                localPosition - box.center;

            if (Mathf.Abs(delta.x) <= halfSize.x &&
                Mathf.Abs(delta.z) <= halfSize.z)
            {
                return module;
            }
        }

        return null;
    }
    
    private void RevealModule(ModuleData module)
    {
        if (module == null)
            return;

        if (revealedModules.Contains(module))
            return;

        revealedModules.Add(module);

        if (moduleViews.TryGetValue(
                module,
                out MinimapModuleView view))
        {
            view.Reveal();
        }
    }
    
    private IEnumerator RefreshModulesRoutine()
    {
        while (mapRoot == null)
            yield return null;
        
        while (true)
        {
            if (IsClient)
            {
                RefreshModules();
                RefreshPlayerViews();
            }

            yield return new WaitForSeconds(refreshInterval);
        }
    }

    private void RefreshModules()
    {
        if (NetworkManager.Singleton == null)
            return;

        ModuleData[] modules =
            FindObjectsByType<ModuleData>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

        HashSet<ModuleData> foundModules =
            new HashSet<ModuleData>();

        foreach (ModuleData module in modules)
        {
            if (module == null)
                continue;

            NetworkObject networkObject =
                module.GetComponent<NetworkObject>();

            if (networkObject == null ||
                !networkObject.IsSpawned)
                continue;

            foundModules.Add(module);

            if (!moduleViews.ContainsKey(module))
                CreateModuleView(module);
        }

        // Удаляем комнаты, которые были Despawn.
        List<ModuleData> toRemove = null;

        foreach (var pair in moduleViews)
        {
            ModuleData module = pair.Key;

            if (module == null ||
                !foundModules.Contains(module))
            {
                toRemove ??= new List<ModuleData>();
                toRemove.Add(module);
            }
        }

        if (toRemove != null)
        {
            foreach (ModuleData module in toRemove)
            {
                RemoveModuleView(module);
            }
        }
    }

    private void CreateModuleView(ModuleData module)
    {
        if (modulePrefab == null)
        {
            Debug.LogError(
                "[Minimap] Module prefab is not assigned."
            );

            return;
        }

        if (moduleRoot == null)
        {
            Debug.LogError(
                "[Minimap] Module Root is not assigned."
            );

            return;
        }

        GameObject obj =
            Instantiate(
                modulePrefab,
                moduleRoot
            );

        obj.name =
            $"Minimap_{module.gameObject.name}";

        MinimapModuleView view =
            obj.GetComponent<MinimapModuleView>();

        if (view == null)
        {
            Debug.LogError(
                "[Minimap] Module prefab doesn't contain " +
                "MinimapModuleView."
            );

            Destroy(obj);
            return;
        }

        view.Initialize(module, this);

        Vector2 size =
            CalculateModuleUISize(module);

        view.SetSize(size);

        moduleViews.Add(module, view);
        
        if (module.GetComponent<MinimapModuleVisual>().isStartModule)
            RevealModule(module);
        else
            view.SetRevealed(false);
        
        // Проверяем, не пришёл ли раньше Network RPC
        // с маркером для этого модуля.
        TryApplyPendingMarkers(module);
    }

    private void RemoveModuleView(ModuleData module)
    {
        if (module == null)
            return;

        if (!moduleViews.TryGetValue(
                module,
                out MinimapModuleView view))
        {
            return;
        }

        if (view != null)
            Destroy(view.gameObject);

        moduleViews.Remove(module);
    }

    // ============================================================
    // MODULE POSITION / ROTATION
    // ============================================================

    private Vector3 GetModuleWorldCenter(ModuleData module)
    {
        if (module == null)
            return Vector3.zero;

        BoxCollider box =
            module.GetComponent<BoxCollider>();

        if (box != null)
        {
            /*
             * Важно:
             * используем TransformPoint(box.center),
             * а не Collider.bounds.center.
             *
             * Это продолжает работать даже когда Collider
             * отключён перед NavMesh Bake.
             */
            return box.transform.TransformPoint(box.center);
        }

        return module.transform.position;
    }

    private Vector2 CalculateModuleUISize(
        ModuleData module)
    {
        if (module == null)
            return new Vector2(100f, 100f);

        MinimapModuleVisual visual =
            module.GetComponent<MinimapModuleVisual>();

        BoxCollider box =
            module.GetComponent<BoxCollider>();

        if (visual != null &&
            !visual.useColliderSize)
        {
            return visual.customSize;
        }

        if (box != null)
        {
            Vector3 scale =
                box.transform.lossyScale;

            float width =
                Mathf.Abs(box.size.x * scale.x);

            float height =
                Mathf.Abs(box.size.z * scale.z);

            return new Vector2(
                width * pixelsPerWorldUnit,
                height * pixelsPerWorldUnit
            );
        }

        if (visual != null)
            return visual.customSize;

        return new Vector2(
            100f,
            100f
        );
    }

    private void UpdateModulePositions()
    {
        if (playerTransform == null)
            return;

        foreach (var pair in moduleViews)
        {
            ModuleData module = pair.Key;
            MinimapModuleView view = pair.Value;

            if (module == null ||
                view == null)
                continue;

            // -------------------------------------------------
            // POSITION
            // -------------------------------------------------

            Vector3 moduleWorldPosition =
                GetModuleWorldCenter(module);

            Vector3 offset =
                moduleWorldPosition -
                playerTransform.position;

            Vector2 minimapPosition =
                new Vector2(
                    offset.x * pixelsPerWorldUnit,
                    offset.z * pixelsPerWorldUnit
                );

            RectTransform rect =
                view.transform as RectTransform;

            if (rect == null)
                continue;

            rect.anchoredPosition =
                minimapPosition;

            // -------------------------------------------------
            // ROTATION
            // -------------------------------------------------

            float moduleRotation =
                GetModuleUIRotation(module);

            rect.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    moduleRotation
                );
        }

        if (playerAlwaysCenter &&
            mapRoot != null)
        {
            mapRoot.anchoredPosition =
                Vector2.zero;
        }
    }

    public float GetModuleUIRotation(ModuleData module)
    {
        if (module == null)
            return 0f;

        Vector3 forward = module.transform.forward;

        // Проецируем направление 3D на горизонтальную плоскость.
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.001f)
            return 0f;

        forward.Normalize();

        /*
         * World:
         *
         *      Z+
         *      ↑
         *      |
         *      └────→ X+
         *
         * UI:
         *
         *      Y+
         *      ↑
         *      |
         *      └────→ X+
         *
         * Поэтому atan2 берём в такой форме,
         * чтобы направление +Z соответствовало 0°.
         */
        float angle =
            Mathf.Atan2(
                forward.x,
                forward.z
            ) * Mathf.Rad2Deg;

        return -angle;
    }
    
    private Vector2 GetModuleWorldSize(ModuleData module)
    {
        if (module == null)
            return Vector2.one;

        BoxCollider box =
            module.GetComponent<BoxCollider>();

        if (box == null)
            return Vector2.one * 10f;

        Vector3 scale =
            box.transform.lossyScale;

        Vector3 size =
            Vector3.Scale(
                box.size,
                new Vector3(
                    Mathf.Abs(scale.x),
                    Mathf.Abs(scale.y),
                    Mathf.Abs(scale.z)
                )
            );

        /*
         * Размер комнаты в мировых координатах.
         *
         * X -> UI X
         * Z -> UI Y
         */
        return new Vector2(
            size.x * pixelsPerWorldUnit,
            size.z * pixelsPerWorldUnit
        );
    }
    
    // ============================================================
    // Other Players
    // ============================================================

    private void UpdateOtherPlayers()
    {
        if (NetworkManager.Singleton == null)
            return;

        if (otherPlayersRoot == null)
            return;

        foreach (var pair in playerViews)
        {
            NetworkPlayerObj player =
                pair.Key;

            MinimapPlayerView view =
                pair.Value;

            if (player == null ||
                view == null)
            {
                playerViews.Remove(player);
                Destroy(view.gameObject);
                break;
            }

            Transform playerTransform =
                GetPlayerTransform(player);

            if (playerTransform == null)
                continue;

            // ---------------------------------------------
            // POSITION
            // ---------------------------------------------

            Vector3 offset =
                playerTransform.position -
                this.playerTransform.position;

            Vector2 minimapPosition =
                new Vector2(
                    offset.x * pixelsPerWorldUnit,
                    offset.z * pixelsPerWorldUnit
                );

            view.SetPosition(
                minimapPosition
            );

            // ---------------------------------------------
            // ROTATION
            // ---------------------------------------------

            view.SetRotation(0f);
        }
    }
    
    private Transform GetPlayerTransform(
        NetworkPlayerObj player)
    {
        if (player == null)
            return null;

        ThirdPersonController controller =
            player.GetComponentInChildren<
                ThirdPersonController
            >(true);

        if (controller != null)
            return controller.transform;

        ThirdPersonShooterController shooter =
            player.GetComponentInChildren<
                ThirdPersonShooterController
            >(true);

        if (shooter != null)
            return shooter.transform;

        return null;
    }
    
    private void RefreshPlayerViews()
    {
        if (NetworkManager.Singleton == null)
            return;

        HashSet<NetworkPlayerObj> foundPlayers =
            new HashSet<NetworkPlayerObj>();

        foreach (NetworkObject networkObject
                 in NetworkManager.Singleton
                     .SpawnManager
                     .SpawnedObjectsList)
        {
            if (networkObject == null)
                continue;

            if (!networkObject.IsSpawned)
                continue;

            NetworkPlayerObj player =
                networkObject.GetComponent<
                    NetworkPlayerObj
                >();

            if (player == null)
                continue;

            if (networkObject.IsOwner)
                continue;

            foundPlayers.Add(player);

            if (!playerViews.ContainsKey(player))
            {
                CreatePlayerView(player);
            }
        }

        List<NetworkPlayerObj> toRemove = null;

        foreach (var pair in playerViews)
        {
            if (!foundPlayers.Contains(pair.Key))
            {
                toRemove ??=
                    new List<NetworkPlayerObj>();

                toRemove.Add(pair.Key);
            }
        }

        if (toRemove != null)
        {
            foreach (NetworkPlayerObj player in toRemove)
            {
                RemovePlayerView(player);
            }
        }
    }
    
    private void CreatePlayerView(
        NetworkPlayerObj player)
    {
        if (playerIconPrefab == null)
        {
            Debug.LogError(
                "[Minimap] Other Player Prefab " +
                "is not assigned."
            );

            return;
        }

        if (otherPlayersRoot == null)
        {
            Debug.LogError(
                "[Minimap] Other Players Root " +
                "is not assigned."
            );

            return;
        }

        GameObject obj =
            Instantiate(
                playerIconPrefab,
                otherPlayersRoot
            );

        obj.name =
            $"Minimap_Player_{player.OwnerClientId}";

        MinimapPlayerView view =
            obj.GetComponent<MinimapPlayerView>();

        if (view == null)
        {
            Debug.LogError(
                "[Minimap] Other player prefab " +
                "doesn't contain MinimapPlayerView."
            );

            Destroy(obj);
            return;
        }

        RectTransform rect =
            obj.transform as RectTransform;

        view.Initialize(
            player,
            this
        );

        playerViews.Add(
            player,
            view
        );
    }
    
    private void RemovePlayerView(
        NetworkPlayerObj player)
    {
        if (player == null)
            return;

        if (!playerViews.TryGetValue(
                player,
                out MinimapPlayerView view))
        {
            return;
        }

        if (view != null)
            Destroy(view.gameObject);

        playerViews.Remove(player);
    }
    
    // ============================================================
    // MARKER Params
    // ============================================================

    public MarkerDefinition GetMarkerDefinition(
        MinimapMarkerType type)
    {
        foreach (MarkerDefinition definition
                 in markerDefinitions)
        {
            if (definition.type == type)
                return definition;
        }

        return null;
    }

    // ============================================================
    // LOCAL MARKERS
    // ============================================================

    public void SetMarker(
        ModuleData module,
        MinimapMarkerType type,
        string markerId = null)
    {
        if (module == null)
        {
            Debug.LogWarning(
                "[Minimap] SetMarker: module is null."
            );

            return;
        }

        if (string.IsNullOrEmpty(markerId))
            markerId = type.ToString();

        if (!moduleViews.TryGetValue(
                module,
                out MinimapModuleView view))
        {
            /*
             * Модуль ещё не успел попасть в RefreshModules.
             */
            QueuePendingMarker(
                module,
                markerId,
                type
            );

            return;
        }

        MarkerDefinition md = GetMarkerDefinition(type);
        
        view.SetMarker(
            markerId,
            type,
            md
        );
    }

    public void RemoveMarker(
        ModuleData module,
        string markerId)
    {
        if (module == null)
            return;

        if (!moduleViews.TryGetValue(
                module,
                out MinimapModuleView view))
        {
            return;
        }

        view.RemoveMarker(markerId);
    }

    public void RemoveAllMarkers(
        ModuleData module)
    {
        if (module == null)
            return;

        if (!moduleViews.TryGetValue(
                module,
                out MinimapModuleView view))
        {
            return;
        }

        view.RemoveAllMarkers();
    }

    public void ClearAllMarkers()
    {
        foreach (MinimapModuleView view
                 in moduleViews.Values)
        {
            if (view != null)
                view.RemoveAllMarkers();
        }

        pendingMarkers.Clear();
    }

    // ============================================================
    // CONVENIENCE METHODS
    // ============================================================

    public void SetMissionTarget(
        ModuleData module,
        string markerId = "Mission")
    {
        SetMarker(
            module,
            MinimapMarkerType.Mission,
            markerId
        );
    }

    public void SetBossTarget(
        ModuleData module,
        string markerId = "Boss")
    {
        SetMarker(
            module,
            MinimapMarkerType.Boss,
            markerId
        );
    }

    public void SetExtractionTarget(
        ModuleData module,
        string markerId = "Extraction")
    {
        SetMarker(
            module,
            MinimapMarkerType.Extraction,
            markerId
        );
    }

    public void SetObjectiveTarget(
        ModuleData module,
        string markerId = "Objective")
    {
        SetMarker(
            module,
            MinimapMarkerType.Objective,
            markerId
        );
    }

    // ============================================================
    // PENDING MARKERS
    // ============================================================

    private void QueuePendingMarker(
        ModuleData module,
        string markerId,
        MinimapMarkerType type)
    {
        NetworkObject networkObject =
            module.GetComponent<NetworkObject>();

        if (networkObject == null)
            return;

        ulong networkObjectId =
            networkObject.NetworkObjectId;

        if (!pendingMarkers.TryGetValue(
                networkObjectId,
                out Dictionary<string, MinimapMarkerType> markers))
        {
            markers =
                new Dictionary<string, MinimapMarkerType>();

            pendingMarkers.Add(
                networkObjectId,
                markers
            );
        }

        markers[markerId] = type;
    }

    private void TryApplyPendingMarkers(
        ModuleData module)
    {
        NetworkObject networkObject =
            module.GetComponent<NetworkObject>();

        if (networkObject == null)
            return;

        ulong id =
            networkObject.NetworkObjectId;

        if (!pendingMarkers.TryGetValue(
                id,
                out Dictionary<string, MinimapMarkerType> markers))
        {
            return;
        }

        foreach (var pair in markers)
        {
            SetMarker(
                module,
                pair.Value,
                pair.Key
            );
        }

        pendingMarkers.Remove(id);
    }

    // ============================================================
    // NETWORKED MARKERS
    // ============================================================

    /*
     * ЭТОТ МЕТОД ВЫЗЫВАЕТСЯ НА СЕРВЕРЕ.
     *
     * Например:
     *
     * MinimapManager.Instance.SetMarkerForAllClients(
     *     bossModule,
     *     MinimapMarkerType.Boss
     * );
     */
    public void SetMarkerForAllClients(
        ModuleData module,
        MinimapMarkerType type,
        string markerId = null)
    {
        if (!IsServer)
        {
            Debug.LogWarning(
                "[Minimap] SetMarkerForAllClients " +
                "must be called on server."
            );

            return;
        }
        
        if (module == null)
            return;
        
        NetworkObject networkObject =
            module.GetComponent<NetworkObject>();

        if (networkObject == null)
        {
            Debug.LogError(
                "[Minimap] Module doesn't have NetworkObject."
            );

            return;
        }

        if (string.IsNullOrEmpty(markerId))
            markerId = type.ToString();
        
        SetMarkerRpc(
            networkObject.NetworkObjectId,
            type,
            markerId
        );
    }

    [Rpc(SendTo.Everyone)]
    private void SetMarkerRpc(
        ulong moduleNetworkObjectId,
        MinimapMarkerType type,
        string markerId)
    {

        StartCoroutine(
            WaitForModuleAndSetMarker(
                moduleNetworkObjectId,
                type,
                markerId
            )
        );
    }

    private IEnumerator WaitForModuleAndSetMarker(
        ulong networkObjectId,
        MinimapMarkerType type,
        string markerId)
    {
        float timeout = 10f;
        float timer = 0f;

        while (timer < timeout)
        {
            if (NetworkManager.Singleton != null &&
                NetworkManager.Singleton.SpawnManager.SpawnedObjects
                    .TryGetValue(
                        networkObjectId,
                        out NetworkObject networkObject))
            {
                ModuleData module =
                    networkObject.GetComponent<ModuleData>();

                if (module != null)
                {
                    SetMarker(
                        module,
                        type,
                        markerId
                    );

                    yield break;
                }
            }
            
            timer += Time.deltaTime;
            yield return null;
        }

        Debug.LogWarning(
            $"[Minimap] Couldn't find module " +
            $"{networkObjectId} for marker {markerId}."
        );
    }

    public void RemoveMarkerForAllClients(
        ModuleData module,
        string markerId)
    {
        if (!IsServer)
        {
            Debug.LogWarning(
                "[Minimap] RemoveMarkerForAllClients " +
                "must be called on server."
            );

            return;
        }

        if (module == null)
            return;

        NetworkObject networkObject =
            module.GetComponent<NetworkObject>();

        if (networkObject == null)
            return;

        RemoveMarkerRpc(
            networkObject.NetworkObjectId,
            markerId
        );
    }

    [Rpc(SendTo.Everyone)]
    private void RemoveMarkerRpc(
        ulong moduleNetworkObjectId,
        string markerId)
    {
        if (NetworkManager.Singleton == null)
            return;

        if (!NetworkManager.Singleton
                .SpawnManager.SpawnedObjects
                .TryGetValue(
                    moduleNetworkObjectId,
                    out NetworkObject networkObject))
        {
            return;
        }

        ModuleData module =
            networkObject.GetComponent<ModuleData>();

        if (module != null)
            RemoveMarker(module, markerId);
    }

    public void ClearAllMarkersForAllClients()
    {
        if (!IsServer)
            return;

        ClearAllMarkersRpc();
    }

    [Rpc(SendTo.Everyone)]
    private void ClearAllMarkersRpc()
    {
        ClearAllMarkers();
    }
}