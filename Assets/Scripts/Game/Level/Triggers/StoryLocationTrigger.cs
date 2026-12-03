using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Playables;
using UnityEngine.Timeline;
using UnityEngine.Video;

public class StoryLocationTrigger : NetworkBehaviour
{
    [Header("Trigger")]
    [SerializeField] private Collider triggerZone;

    [Header("EndLocationTrigger")]
    [SerializeField] private bool isEndLocationTrigger = false;
    
    [Header("Cutscene")]
    [SerializeField] private GameObject cutscene;
    
    [Header("Skip Cutscene")]
    [SerializeField] private SkipCutsceneUI skipUI;

    private bool skipRequested;
    
    [Tooltip("Trigger, который будет вызван у Animator")]
    [SerializeField] private string animatorTrigger = "Play";

    [SerializeField] private VideoPlayer videoPlayer;

    [Tooltip("Длительность катсцены. Используется для Animator.")]
    [SerializeField] private float cutsceneDuration = 10f;

    [SerializeField] private bool stopMusic = false;
    
    [Header("Zone Objects")]
    [Tooltip("Объекты предыдущей зоны, которые нужно выключить")]
    [SerializeField] private List<GameObject> objectsToDisable;

    [Tooltip("Объекты следующей зоны, которые нужно включить")]
    [SerializeField] private List<GameObject> objectsToEnable;
    [SerializeField] private List<MeshRenderer> renderersToEnable;
    [SerializeField] private BossRoomController bossRoomsToActivate;

    public bool switchObjectsAfterTrigger = false;
    
    [Header("Teleport")]
    [Tooltip("Точки телепорта игроков. Порядок соответствует игрокам.")]
    [SerializeField] private List<Transform> teleportPoints;

    [Tooltip("Если точек меньше количества игроков, использовать первую точку.")]
    [SerializeField] private bool useFirstPointIfNotEnough = true;
    
    private readonly HashSet<ulong> playersInside = new();

    public bool activated = false;
    private bool cutscenePlaying;


    private void Awake()
    {
        if (triggerZone == null)
            triggerZone = GetComponent<Collider>();

        if (triggerZone != null)
            triggerZone.isTrigger = true;
        
        SetObjectsState(objectsToEnable, false);
        SetObjectsState(renderersToEnable, false);
    }

    private void Start()
    {
        if (!IsServer) return;
        if (bossRoomsToActivate)
            bossRoomsToActivate.bossesDefeated.Value = true;
    }


    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer)
            return;

        if (!other.CompareTag("Player"))
            return;

        NetworkPlayerObj player = other.GetComponentInParent<NetworkPlayerObj>();

        if (player == null)
            return;

        playersInside.Add(player.OwnerClientId);

        CheckPlayersReady();
    }


    private void OnTriggerExit(Collider other)
    {
        if (!IsServer)
            return;

        if (!other.CompareTag("Player"))
            return;

        NetworkPlayerObj player = other.GetComponentInParent<NetworkPlayerObj>();

        if (player == null)
            return;

        playersInside.Remove(player.OwnerClientId);
    }


    private void CheckPlayersReady()
    {
        if (activated || cutscenePlaying)
            return;

        if (NetworkManager.Singleton.ConnectedClients.Count == 0)
            return;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
                return;

            NetworkPlayerObj player =
                client.PlayerObject.GetComponent<NetworkPlayerObj>();

            if (player == null)
                return;

            // Мёртвый игрок не обязан находиться в зоне
            if (!IsPlayerAlive(player))
                continue;

            if (!playersInside.Contains(client.ClientId))
                return;
        }

        StartStoryEvent();
    }


    private bool IsPlayerAlive(NetworkPlayerObj player)
    {
        ThirdPersonShooterController shooter =
            player.GetComponentInChildren<ThirdPersonShooterController>();

        if (shooter == null)
            return false;

        return shooter.IsAlive();
    }


    public void StartStoryEvent()
    {
        if (activated || cutscenePlaying)
            return;

        activated = true;

        if (isEndLocationTrigger)
        {
            GameModeManager.Instance.LevelFinishedRpc();
            return;
        }
        
        cutscenePlaying = true;
        
        StartCoroutine(StoryRoutine());
    }


    private IEnumerator StoryRoutine()
    {
        if (!IsServer) yield break;
        
        // Despawn all enemies
        if (EnemySpawnManager.Instance != null)
            EnemySpawnManager.Instance.MakeRoomFor(EnemySpawnManager.Instance.MaxEnemies);
        
        // Блокируем управление
        SetCutsceneStateRpc(true);

        // Запускаем катсцену у всех
        PlayCutsceneClientRpc();

        SetVisibilityRpc(false);
        
        SetPlayersRpc(false);
        
        if (!switchObjectsAfterTrigger)
            ChangeZoneObjectsRpc();
        
        skipRequested = false;

        float timer = 0f;

        // Ждём катсцену
        while (timer < cutsceneDuration && !skipRequested)
        {
            timer += Time.deltaTime;
            yield return null;
        }
        
        if (bossRoomsToActivate)
            bossRoomsToActivate.bossesDefeated.Value = false;
        
        SetPlayersRpc(true);

        // Телепортируем игроков
        TeleportPlayers();

        // Небольшая задержка после телепорта
        yield return new WaitForSeconds(0.1f);
        
        if (switchObjectsAfterTrigger)
            ChangeZoneObjectsRpc();

        StopCutsceneClientRpc();
        // Возвращаем управление
        SetCutsceneStateRpc(false);

        cutscenePlaying = false;
    }

    [Rpc(SendTo.Server)]
    void SetPlayersRpc(bool state)
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            NetworkPlayerObj player =
                client.PlayerObject.GetComponent<NetworkPlayerObj>();
            if (player != null)
                player.SetPlayerVisibilityRpc(state);
        }
    }

    [Rpc(SendTo.Server)]
    public void RequestSkipCutsceneRpc()
    {
        if (!cutscenePlaying || activated == false)
            return;

        skipRequested = true;
    }
    
    public void RequestSkipCutscene()
    {
        if (!IsServer)
            RequestSkipCutsceneRpc();
        else
            skipRequested = true;
    }

    [Rpc(SendTo.Everyone)]
    private void SetCutsceneStateRpc(bool state)
    {
        if (CurrentLocationManager.Instance != null)
            CurrentLocationManager.Instance.playingCutscene = state;
        if (stopMusic)
        {
            MusicManager.Instance.SetSwitchState(!state);
            MusicManager.Instance.musicSource.Stop();
        }
    }

    [Rpc(SendTo.Everyone)]
    private void SetVisibilityRpc(bool visibility)
    {
        MeshRenderer renderer_ = GetComponent<MeshRenderer>();
        if (renderer_ != null)
            renderer_.enabled = visibility;
    }


    // =========================================================
    // CUTSCENE
    // =========================================================

    [Rpc(SendTo.Everyone)]
    private void PlayCutsceneClientRpc()
    {
        skipUI.Show(this);
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
                continue;

            NetworkPlayerObj player =
                client.PlayerObject.GetComponent<NetworkPlayerObj>();

            if (player == null)
                continue;

            AudioListener listener =
                player.GetComponentInChildren<AudioListener>();
            if (listener != null)
                listener.enabled = false;
        }
        
        // Animator
        if (cutscene != null)
        {
            cutscene.gameObject.SetActive(true);
        }

        
        if (HUDCameraFollow.Instance != null)
            HUDCameraFollow.Instance.Disable();
        
        // Video
        if (videoPlayer != null)
        {
            videoPlayer.gameObject.SetActive(true);
            videoPlayer.Stop();
            videoPlayer.Play();
        }
    }

    [Rpc(SendTo.Everyone)]
    private void StopCutsceneClientRpc()
    {
        
        if (skipUI != null)
        {
            skipUI.Hide();
        }
        
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null || !client.PlayerObject.IsOwner)
                continue;

            NetworkPlayerObj player =
                client.PlayerObject.GetComponent<NetworkPlayerObj>();

            if (player == null)
                continue;

            AudioListener listener =
                player.GetComponentInChildren<AudioListener>();
            if (listener != null)
                listener.enabled = true;
        }
        
        
        if (HUDCameraFollow.Instance != null)
            HUDCameraFollow.Instance.Enable();
        
        if (cutscene != null)
        {
            cutscene.gameObject.SetActive(false);
        }
    }


    // =========================================================
    // ZONE OBJECTS
    // =========================================================

    [Rpc(SendTo.Everyone)]
    private void ChangeZoneObjectsRpc()
    {
        SetObjectsState(objectsToDisable, false);
        SetObjectsState(objectsToEnable, true);
        SetObjectsState(renderersToEnable, true);
    }


    private void SetObjectsState(List<GameObject> objects, bool state)
    {
        if (objects == null)
            return;

        foreach (GameObject obj in objects)
        {
            if (obj != null)
                obj.SetActive(state);
        }
    }
    
    private void SetObjectsState(List<MeshRenderer> objects, bool state)
    {
        if (objects == null)
            return;

        foreach (MeshRenderer rend in objects)
        {
            if (rend != null)
                rend.enabled = state;
        }
    }


    // =========================================================
    // TELEPORT
    // =========================================================

    private void TeleportPlayers()
    {
        if (!IsServer)
            return;
        
        int pointIndex = 0;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
                continue;

            NetworkPlayerObj player =
                client.PlayerObject.GetComponent<NetworkPlayerObj>();

            if (player == null)
                continue;

            ThirdPersonShooterController shooter =
                player.GetComponentInChildren<ThirdPersonShooterController>();

            if (shooter == null)
                continue;

            Transform point = GetTeleportPoint(pointIndex);

            if (point == null)
                continue;

            TeleportPlayerClientRpc(
                client.ClientId,
                point.position,
                point.rotation
            );

            pointIndex++;
        }
    }
    
    private Transform GetTeleportPoint(int index)
    {
        if (teleportPoints == null || teleportPoints.Count == 0)
            return null;

        if (index < teleportPoints.Count)
            return teleportPoints[index];

        if (useFirstPointIfNotEnough)
            return teleportPoints[0];

        return null;
    }

    [Rpc(SendTo.Everyone)]
    private void TeleportPlayerClientRpc(
        ulong targetClientId,
        Vector3 position,
        Quaternion rotation)
    {
        if (NetworkManager.Singleton.LocalClientId != targetClientId)
            return;

        NetworkPlayerObj player =
            NetworkManager.Singleton.LocalClient.PlayerObject
                .GetComponent<NetworkPlayerObj>();

        if (player == null)
            return;
        
        player.playerHealth.RequestReviveServerRpc();

        CharacterController characterController =
            player.GetComponentInChildren<CharacterController>();

        bool wasEnabled = false;

        if (characterController != null)
        {
            wasEnabled = characterController.enabled;
            characterController.enabled = false;
        }

        characterController.transform.SetPositionAndRotation(
            position,
            rotation
        );

        if (characterController != null)
            characterController.enabled = wasEnabled;
    }


    // =========================================================
    // DEBUG
    // =========================================================

    private void OnDrawGizmos()
    {
        if (triggerZone == null)
            return;

        Gizmos.color = Color.cyan;

        if (triggerZone is BoxCollider box)
        {
            Matrix4x4 oldMatrix = Gizmos.matrix;

            Gizmos.matrix =
                transform.localToWorldMatrix;

            Gizmos.DrawWireCube(
                box.center,
                box.size
            );

            Gizmos.matrix = oldMatrix;
        }

        if (teleportPoints != null)
        {
            Gizmos.color = Color.green;

            foreach (Transform point in teleportPoints)
            {
                if (point == null)
                    continue;

                Gizmos.DrawSphere(point.position, 0.3f);
                Gizmos.DrawRay(
                    point.position,
                    point.forward
                );
            }
        }
    }
}