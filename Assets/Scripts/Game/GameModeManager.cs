using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Level;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Timeline;

public class GameModeManager : NetworkBehaviour
{
    public static GameModeManager Instance;
    
    private static List<string> levelNames = new List<string>() {"Kazan", "USA", "Africa"}; // "Kazan", "USA", "Africa"
    private static List<string> storyLevelNames = new List<string>()
    {
        "JapanStory", "IskhakovStory", "SaratovStory", "WashingtonStory", "AbobaDimention"
        
    }; // "JapanStory", "IskhakovStory", "DaunCorpStory", "WashingtonStory", "AbobaDimention"
    
    public string currentLevelName;

    public float LevelLoadingTime = 10f;
    
    // Workshop loading
    private bool isLevelLoading = false;

    [Header("Progress")]
    public NetworkVariable<int> currentLevel = new NetworkVariable<int>(0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
    public NetworkList<int> visitedLocations = new NetworkList<int>(new List<int>(), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

    [Header("Level rules")]
    public int baseModules = 3; // на 1-м уровне
    public int modulesIncreaseEveryLevels = 3; // каждые N уровней +1 модуль
    public int baseBosses = 1; // стартовые боссы
    public int bossesIncreaseEveryLevels = 1; // сколько добавлять каждые уровни (или логика)
    
    
    public int currentModulesCount = 0;
    public NetworkVariable<int> currentBossesCount = new NetworkVariable<int>(0);
    public int currentMaxBossModulesCount = 0;

    // список игроков на сервере
    public List<ulong> connectedPlayers = new();
    
    private LevelGenerator currentLevelGenerator;

    private void Awake()
    {
        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer) return;

        Init();

        NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;

        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted += OnLevelLoadCompleted;
    }

    private void OnLevelLoadCompleted(
        string sceneName,
        LoadSceneMode loadSceneMode,
        List<ulong> clientsCompleted,
        List<ulong> clientsTimedOut)
    {
        if (!IsServer) return;

        isLevelLoading = false;

        Debug.Log($"[GameMode] Scene loaded: {sceneName}");
    }

    public override void OnNetworkDespawn()
    {
        if (NetworkManager.Singleton == null)
            return;

        NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;

        NetworkManager.Singleton.SceneManager.OnLoadEventCompleted -= OnLevelLoadCompleted;
    }

    private void Init()
    {
        foreach (ulong clientId in NetworkManager.Singleton.ConnectedClients.Keys)
        {
            OnClientConnected(clientId);
        }
    }

    private void OnClientConnected(PlayerManager player)
    {
        OnClientConnected(player.OwnerClientId);
    }

    private void OnClientConnected(ulong clientId)
    {
        if (!connectedPlayers.Contains(clientId))
            connectedPlayers.Add(clientId);

        Debug.Log($"[GameMode] Client  : {clientId}");
    }

    private void OnClientDisconnected(PlayerManager player)
    {
        OnClientDisconnected(player.OwnerClientId);
    }
    
    private void OnClientDisconnected(ulong clientId)
    {
        connectedPlayers.Remove(clientId);

        Debug.Log($"[GameMode] Client disconnected: {clientId}");

        if (CurrentLocationManager.Instance != null)
        {
            CurrentLocationManager.Instance.RemovePlayer(clientId, true);
        }
    }

    public void ContinueRun()
    {
        if (!IsServer) return;

        if (!RunSaveSystem.Instance.HasSave())
        {
            Debug.LogWarning("[GameMode] No saved run found.");
            return;
        }
        
        currentLevel.Value = RunSaveSystem.Instance.GetSavedLevel();

        Debug.Log($"[GameMode] Continuing from level {currentLevel}");
        
        var loadOp = NetworkManager.Singleton.SceneManager.LoadScene(
            "WorkShop",
            LoadSceneMode.Single
        );
    }
    
    // ========================================= On Level Finish Settings ==========================================
    public void FinishRun()
    {
        if (!IsServer) return;

        if (currentLevelGenerator != null)
            currentLevelGenerator.DeleteAllRooms();

        if (CurrentLocationManager.Instance != null)
            DistributeRewards(CurrentLocationManager.Instance.gainedAbooba);
        else
            DistributeRewards(0);

        // Сохранение забега перед Workshop.
        RunSaveSystem.Instance.SaveRun(currentLevel.Value);

        if (SceneManager.GetActiveScene().name == "AbobaDimention")
        {
            EndGameClientRpc(true);
            return;
        }
        
        var loadOp = NetworkManager.Singleton.SceneManager.LoadScene(
            "WorkShop",
            LoadSceneMode.Single
        );
    }

    private void DistributeRewards(int foundAbooba)
    {
        foreach (var clientId in connectedPlayers)
        {
            GivePlayerMoney(clientId, currentBossesCount.Value + foundAbooba);
        }
    }

    private void GivePlayerMoney(ulong clientId, int amount)
    {
        // Попробуем найти NetworkObject игрока и вызвать RPC на клиент
        var spawned = NetworkManager.Singleton.SpawnManager.SpawnedObjectsList;
        foreach (var kv in NetworkManager.Singleton.SpawnManager.SpawnedObjects)
        {
            // kv.Key — networkId, kv.Value — NetworkObject
        }

        // Лучший путь: найти Client owned player object
        if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
        {
            var playerObj = client.PlayerObject;
            if (playerObj != null)
            {
                var npo = playerObj.GetComponent<NetworkPlayerObj>();
                if (npo != null)
                {
                    npo.LinkedPlayerManager.AddMoneyRpc(amount);
                }
            }
        }
    }

    // ========================================= New Level Start Settings =======================================
    
    // --- для генерации уровня ---
    public void NewLevel()
    {
        if (!IsServer) return;

        currentLevel.Value++;
        currentModulesCount = baseModules + ((currentLevel.Value - 1) / modulesIncreaseEveryLevels);
        currentBossesCount.Value = baseBosses + (currentLevel.Value - 1);
        currentMaxBossModulesCount = 1;
        if (currentLevel.Value > 1)
            currentMaxBossModulesCount = 2;
        
    }
    
    public void SetLevelGenerator(LevelGenerator generator)
    {
        currentLevelGenerator = generator;
    }
    
    [Rpc(SendTo.Server)]
    public void StartNextLevelServerRpc()
    {
        if (!IsServer) return;
     
        if (isLevelLoading)
        {
            Debug.Log("[GameMode] Level is already loading. Request ignored.");
            return;
        }
        
        if (SceneManager.GetActiveScene().name == "WorkShop")
        {
            RunSaveSystem.Instance.SaveRun(currentLevel.Value);
            
            switch (currentLevelName)
            {
                case "Kazan":
                    visitedLocations.Add(1);
                    break;
                case "USA":
                    visitedLocations.Add(2);
                    break;
                case "Africa":
                    visitedLocations.Add(3);
                    break;
            }
        }
        else
        {
            currentLevel.Value = 0;
        }
        
        isLevelLoading = true;
        int previousLevel = currentLevel.Value;
        
        NewLevel();
        
        var currentLocation = levelNames[Random.Range(0, levelNames.Count)];
        while (currentLocation == currentLevelName)
        {
            currentLocation = levelNames[Random.Range(0, levelNames.Count)];
        }

        currentLevelName = (currentLevel.Value) switch
        {
            3 => storyLevelNames[0],
            6 => storyLevelNames[1],
            9 => storyLevelNames[2],
            12 => storyLevelNames[3],
            13 => storyLevelNames[4],
            _ => currentLocation
        };

        // currentLevelName = storyLevelNames[0];
        
        Debug.Log($"[GameMode] Starting level {currentLevelName}, level {currentLevel.Value}");
        
        var status = NetworkManager.Singleton.SceneManager.LoadScene(
            currentLevelName,
            LoadSceneMode.Single
        );

        Debug.Log(status);
        
        // Если NGO не смог начать загрузку, снимаем блокировку
        if (status != SceneEventProgressStatus.Started)
        {
            Debug.LogError($"[GameMode] Failed to start scene loading: {status}");

            currentLevel.Value = previousLevel;
            isLevelLoading = false;
        }
    }
    
    private bool AllPlayersReady()
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            // Хост всегда считается готовым
            if (client.ClientId == NetworkManager.ServerClientId)
                continue;

            if (client.PlayerObject == null)
                return false;

            NetworkPlayerObj player =
                client.PlayerObject.GetComponent<NetworkPlayerObj>();

            if (player == null)
                return false;

            if (!player.LinkedPlayerManager.IsReady.Value)
                return false;
        }

        return true;
    }
    // ========================================= End Game Settings =======================================

    // RPC для открытия эвак у клиентов (можешь показывать UI и активировать Evac zone)
    [Rpc(SendTo.Everyone)]
    public void OpenEvacuationClientRpc()
    {
        var evac = FindObjectsByType<EvacuationZone>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        if (evac != null)
        {
            evac[0].SetEvacOpen(true);
            if (MinimapManager.Instance)
            {
                MinimapManager.Instance.SetMarkerForAllClients(evac[0].gameObject.GetComponentInParent<ModuleData>(), MinimapMarkerType.Extraction, "Extraction");
            }
            if (MissionManager.Instance != null)
                MissionManager.Instance.AddMission("Extraction", MissionType.Main, MissionObjectiveType.Extract, 1);
        }

        CurrentLocationManager.Instance.PlayExtractionLine();
    }
    
    [Rpc(SendTo.Everyone)]
    public void LevelFinishedRpc()
    {
        EnemySpawnManager.Instance.MakeRoomFor(1000);
        StartCoroutine(CurrentLocationManager.Instance.PlayCutsceneAndFinish());
    }
    
    
    public IEnumerator EndGame()
    {
        yield return new WaitForSeconds(2f);

        Debug.Log("[GameMode] EndGame called");

        // Очищаем уровень (если нужно)
        if (currentLevelGenerator != null)
            currentLevelGenerator.DeleteAllRooms();

        // RPC всем игрокам
        EndGameClientRpc();
    }
    
    [Rpc(SendTo.Everyone)]
    private void EndGameClientRpc(bool loadCredits = false)
    {
        Debug.Log("[GameMode] EndGameClientRpc received");

        // Запускаем локальное завершение
        StartCoroutine(EndGameRoutine(loadCredits));
    }
    
    
    private IEnumerator EndGameRoutine(bool loadCredits = false)
    {
        // Небольшая пауза, чтобы RPC точно дошёл
        yield return new WaitForSeconds(0.2f);
        
        Cursor.lockState = CursorLockMode.None;

        // Если мы клиент — сначала отключаемся
        if (NetworkManager.Singleton.IsClient && !NetworkManager.Singleton.IsHost)
        {
            NetworkManager.Singleton.Shutdown();
        }

        // Если мы хост — выключаем Netcode ПОСЛЕ загрузки сцены
        if (NetworkManager.Singleton.IsHost)
        {
            
            // RunSaveSystem.Instance.DeleteSave();
            
            yield return new WaitForSeconds(0.3f);
            Debug.Log("[GameMode] EndGame called");
            NetworkManager.Singleton.Shutdown();
        }
        ResetAllParams();
        
        if (loadCredits)
            MainMenuUI.ShowCreditsOnLoad = true;
        
        // Загружаем меню ЛОКАЛЬНО
        SceneManager.LoadScene("MainMenu");
        
    }

    private void ResetAllParams()
    {
        connectedPlayers.Clear();
        currentModulesCount = 0;
        if (IsServer)
            currentBossesCount.Value = 0;
        currentMaxBossModulesCount = 0;
        currentLevel.Value = 0;
        UpgradeDatabase.Instance.ClearUnlockedItems();
    }
    
    public int PlayerCount => connectedPlayers.Count;
}
