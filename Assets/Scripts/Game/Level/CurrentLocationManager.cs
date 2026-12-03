using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.SceneManagement;

public class CurrentLocationManager : MonoBehaviour
{
    public static CurrentLocationManager Instance;
    public bool IsStoryMission = false;
    
    [SerializeField] private GameObject playerPrefab;
    
    private readonly HashSet<ulong> _playersBeingSpawned = new();
    
    public List<GameObject> spawnedPlayers;
    private readonly Dictionary<ulong, Transform> _playerTransformsByClientId = new();
    private readonly List<Transform> _alivePlayersTransforms = new();
    private readonly List<ulong> _alivePlayersIds = new();
    
    private readonly HashSet<ulong> _playersInEvac = new();
    public List<BossUIManager> plaeyrsBossUI;
    public int bossesLeft;

    public bool playingCutscene = false;
    
    public int enemiesKilled = 0;
    public int gainedPoints = 0;

    public int gainedAbooba = 0;
    
    [Header("Dialogue")]
    public LocationDialogueController dialogueController;
    
    private void Awake()
    {
        Cursor.lockState = CursorLockMode.Locked;
        // Cursor.visible = false;
        Instance = this;
        if (!NetworkManager.Singleton.IsServer)
            return;
        
        NetworkManager.Singleton.SceneManager.OnLoadComplete += OnLoadComplete;
        Debug.Log(SceneManager.GetActiveScene().name);
        
        bossesLeft = IsStoryMission ? 
            1 : GameModeManager.Instance.currentBossesCount.Value;
        
        _playersInEvac.Clear();
        StartCoroutine(SetBossesCounter());
    }

    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null && NetworkManager.Singleton.SceneManager != null)
            NetworkManager.Singleton.SceneManager.OnLoadComplete -= OnLoadComplete;
    }

    private void OnLoadComplete(ulong clientId, string sceneName, LoadSceneMode loadMode)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        if (!_playersBeingSpawned.Add(clientId))
            return;

        StartCoroutine(WaitForPlayerManagerAndSpawn(clientId));
    }
    
    private IEnumerator WaitForPlayerManagerAndSpawn(ulong clientId)
    {
        PlayerManager playerManager = null;

        float timeout = 15f;
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            // Ищем PlayerManager именно этого клиента
            var managers = FindObjectsByType<PlayerManager>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            foreach (var manager in managers)
            {
                if (manager.OwnerClientId == clientId &&
                    manager.IsSpawned)
                {
                    playerManager = manager;
                    break;
                }
            }

            // Проверяем, что PlayerEquipment тоже инициализирован
            if (playerManager != null &&
                playerManager.PlayerEquipment != null &&
                playerManager.PlayerEquipment.initialized.Value)
            {
                break;
            }

            playerManager = null;

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (playerManager == null)
        {
            Debug.LogError(
                $"[CurrentLocation] PlayerManager for client {clientId} not found!"
            );

            _playersBeingSpawned.Remove(clientId);
            yield break;
        }

        Debug.Log(
            $"[CurrentLocation] PlayerManager ready for client {clientId}"
        );

        SpawnPlayer(clientId);

        _playersBeingSpawned.Remove(clientId);
    }
    
    private void SpawnPlayer(ulong clientId)
    {
        var player = Instantiate(playerPrefab, GetSpawnPoint(clientId), Quaternion.identity);
        player.GetComponent<NetworkObject>().SpawnAsPlayerObject(clientId, true);
        
        spawnedPlayers.Add(player);
        
        _alivePlayersIds.Add(clientId);
        plaeyrsBossUI.Add(player.GetComponent<BossUIManager>());
        
        Transform playerTransform = player.GetComponentInChildren<ThirdPersonShooterController>().transform;
        
        _alivePlayersTransforms.Add(playerTransform);
        _playerTransformsByClientId[clientId] = playerTransform;
    }


    private Vector3 GetSpawnPoint(ulong id)
    {
        if (PlayerSpawnPoint.Instance != null)
            return PlayerSpawnPoint.Instance.transform.position;
        return new Vector3((id % 4) * 1f, 0.6f, 0);
    }
    
    public void RegisterRevivedPlayer(ulong clientId)
    {
        if (!_alivePlayersIds.Contains(clientId))
            _alivePlayersIds.Add(clientId);

        var playerObj = NetworkManager.Singleton
            .ConnectedClients[clientId]
            .PlayerObject;

        if (playerObj != null)
        {
            var t = playerObj
                .GetComponentInChildren<ThirdPersonShooterController>()
                .transform;

            if (!_alivePlayersTransforms.Contains(t))
                _alivePlayersTransforms.Add(t);

            _playerTransformsByClientId[clientId] = t;
        }
    }

    // =================================== Evac Zone ========================================
    public void PlayerEnteredEvac(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        _playersInEvac.Add(clientId);
        TryFinishRun();
    }

    public void PlayerLeftEvac(ulong clientId)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        _playersInEvac.Remove(clientId);
    }

    private void TryFinishRun()
    {
        if (bossesLeft > 0) return;

        foreach (var p in _alivePlayersIds)
        {
            if (!_playersInEvac.Contains(p)) return;
        }
        
        GameModeManager.Instance.LevelFinishedRpc();
    }
    
    
    
    public IEnumerator PlayCutsceneAndFinish()
    {
        gainedPoints = enemiesKilled * (5 + GameModeManager.Instance.currentLevel.Value);
        SaveDatabase.GainPoints(gainedPoints);
        SaveDatabase.Save();
        
        CutsceneController[] cutsceneControllers = FindObjectsByType<CutsceneController>(FindObjectsSortMode.None);
        var cutsceneController =  cutsceneControllers[0];
        cutsceneController.PlayExitCutscene();
        yield return new WaitForSeconds(cutsceneController.endCutsceneDuration);
        PostLevelUI.Instance.EnablePostLevelUI();
    }

    public void PlayEnterCutscene()
    {
        if (dialogueController != null)
            dialogueController.StartLocationDialogue();
        
        CutsceneController[] cutsceneControllers = FindObjectsByType<CutsceneController>(FindObjectsSortMode.None);
        
        if (cutsceneControllers.Length <= 0) return;
        
        var cutsceneController =  cutsceneControllers[0];
        
        cutsceneController.PlayStartCutscene();
    }
    
    // =================================== On Death Events ========================================
    public void OnPlayerDeath(NetworkPlayerObj npo)
    {
        RemovePlayer(npo, false);
        if (_alivePlayersIds.Count == 0)
        {
            // end game
            StartCoroutine(GameModeManager.Instance.EndGame());
        }
    }

    public void RemovePlayer(NetworkPlayerObj npo, bool disconnected = true)
    {
        if (npo == null) return;

        RemovePlayer(npo.OwnerClientId, disconnected);
    }

    public void RemovePlayer(ulong clientId, bool disconnected = true)
    {
        Debug.Log($"[CurrentLocation] Removing player {clientId}");

        if (_playerTransformsByClientId.TryGetValue(
                clientId, out Transform playerTransform))
        {
            _alivePlayersTransforms.RemoveAll(
                t => ReferenceEquals(t, playerTransform)
            );

            _playerTransformsByClientId.Remove(clientId);
        }

        // Удаляем игрока из списка живых
        _alivePlayersIds.Remove(clientId);

        // Удаляем из зоны эвакуации
        _playersInEvac.Remove(clientId);

        // Удаляем UI
        var playerNo = spawnedPlayers.Find(
            p => p != null &&
                 p.GetComponent<NetworkObject>().OwnerClientId == clientId
        );

        if (playerNo != null)
        {
            if (disconnected)
            {
                var bossUI = playerNo.GetComponent<BossUIManager>();
                
                if (bossUI != null)
                    plaeyrsBossUI.Remove(bossUI);
                
                spawnedPlayers.Remove(playerNo);
            }
        }

        Debug.Log(
            $"[CurrentLocation] Player {clientId} removed. " +
            $"Alive players: {_alivePlayersIds.Count}"
        );
    }

    public IEnumerator SetBossesCounter()
    {
        yield return new WaitForSeconds(GameModeManager.Instance.LevelLoadingTime - 1f);
        
        if (MissionManager.Instance == null) yield break;
        
        MissionManager.Instance.AddMission("Boss", MissionType.Main, MissionObjectiveType.KillBosses,
            bossesLeft);
    }
    
    public void OnBossDied()
    {
        if (!NetworkManager.Singleton.IsServer) return;
        
        bossesLeft--;

        if (MissionManager.Instance != null && SceneManager.GetActiveScene().name != "AbobaDimention") 
            MissionManager.Instance.AddProgress(MissionObjectiveType.KillBosses, 1);
        
        if (bossesLeft == 0)
        {
            if (IsStoryMission)
                StartCoroutine(FinishLevelInSeconds(0.7f));
            else
                GameModeManager.Instance.OpenEvacuationClientRpc();
        }
    }

    public void PlayExtractionLine()
    {
        if (dialogueController != null)
            dialogueController.PlayBossesDefeatedDialogue();
    }

    private IEnumerator FinishLevelInSeconds(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        GameModeManager.Instance.LevelFinishedRpc();
    }
    
    public int AlivePlayerCount => _alivePlayersIds.Count;
    public List<Transform> AlivePlayersTransforms => _alivePlayersTransforms;
}