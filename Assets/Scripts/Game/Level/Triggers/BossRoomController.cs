using System.Collections.Generic;
using System.Linq;
using Enemy;
using Unity.Netcode;
using UnityEngine;

public class BossRoomController : NetworkBehaviour
{
    [Header("BOSS SETTINGS")]
    [SerializeField] public List<GameObject> bossPrefabs; // Префабы босса (с NetworkObject)
    public int bossesToSpawn = 0;
    [SerializeField] private Transform bossSpawnPoint;
    [SerializeField] private bool SpawnBossStrictlyAtPoint = false;
    [SerializeField] private Transform floorPoint;
    
    [SerializeField] private GameObject eventCamera;

    public NetworkVariable<bool> bossesSpawned = new NetworkVariable<bool>(false);
    public NetworkVariable<bool> bossesDefeated = new NetworkVariable<bool>(false);
    
    [Header("ZONE SETTINGS")]
    [SerializeField] private Collider bossZoneTrigger;   // Trigger зоны
    [SerializeField] private GameObject doorBlocker;     // Объект, закрывающий выход
    [SerializeField] private GameObject bulletBlocker;     // Объект, закрывающий выход
    
    // Игроки, которые вошли в зону
    private List<GameObject> playersInZone = new List<GameObject>();

    public List<BossController> spawnedBosses = new List<BossController>();
    
    public StoryLocationTrigger locationTrigger;

    [Header("Music Settings")]
    [SerializeField] private int bossMusicId = -1;
    
    void Start()
    {
        if (eventCamera) eventCamera.SetActive(false);
        bossPrefabs.Shuffle();
        if (doorBlocker != null)
            doorBlocker.SetActive(false);
        if (bulletBlocker != null)
            bulletBlocker.SetActive(false);

        if (MinimapManager.Instance)
        {
            MinimapManager.Instance.SetMarkerForAllClients(GetComponentInParent<ModuleData>(), MinimapMarkerType.Boss, "Boss");
        }
    }
    
    private void OnTriggerEnter(Collider other)
    {
        Debug.Log("OnTriggerEnter BossRoomController");
        Debug.Log(bossesDefeated.Value);
        if (!other.CompareTag("Player") || bossesDefeated.Value) return;
        ThirdPersonShooterController shController = other.gameObject.GetComponent<ThirdPersonShooterController>();
        if (!shController)
            return;
        if (shController.npo.IsOwner)
        {
            HintManager.Instance.ShowHint(HintManager.HintType.Dash);
            
            if (MusicManager.Instance != null)
                MusicManager.Instance.PlayPhase(MusicManager.Phase.Boss, bossMusicId);
            EnableDoorBlocker(true);
            if (!bossesSpawned.Value)
            {
                if (eventCamera != null)
                {
                    eventCamera.gameObject.SetActive(true);
                    eventCamera.GetComponent<EventCamera>().EnableCam();
                }
            }
        }
        
        if (!IsServer) return;
        // Добавить игрока в список
        if (!playersInZone.Contains(other.gameObject))
        {
            Debug.Log("Added");
            playersInZone.Add(other.gameObject);
        }

        EnableBulletBlockerRpc(true);
        Debug.Log("2 Boss Room");

        // Призвать босса, если его ещё нет
        if (!bossesSpawned.Value && bossesToSpawn > 0)
        {
            Debug.Log("Not Spawned Boss Room");
            SpawnBosses();
        }
    }

    private void SpawnBosses()
    {
        if (!IsServer) return;
        bossesSpawned.Value = true;
        if (bossPrefabs.Count == 0)
        {
            Debug.LogError("Boss list is empty!");
            return;
        }
        for (int i = 0; i < bossesToSpawn; i++)
        {
            Debug.Log("4 Boss Room");
            GameObject prefab = bossPrefabs[i % bossPrefabs.Count];

            GameObject boss = Instantiate(prefab, GetSpawnOffset(i), Quaternion.identity);
            boss.GetComponent<NetworkObject>().Spawn(true);

            BossController ctrl = boss.GetComponent<BossController>();
            ctrl.SetZone(this);

            spawnedBosses.Add(ctrl);
        }
    }
    
    private Vector3 GetSpawnOffset(int index)
    {
        if (SpawnBossStrictlyAtPoint)
        {
            return bossSpawnPoint.position;
        }
        float angle = index * (360f / bossesToSpawn);
        Vector3 offset = Quaternion.Euler(0, angle, 0) * Vector3.forward * 3f;
        return bossSpawnPoint.position + offset;
    }
    
    // ————————————————————————————————————————————————
    // 🔥 RPC: Включить / выключить блокировку двери
    // ————————————————————————————————————————————————
    [Rpc(SendTo.Everyone)]
    private void EnableBulletBlockerRpc(bool state)
    {
        if (bulletBlocker != null)
            bulletBlocker.SetActive(state);
    }

    private void EnableDoorBlocker(bool state)
    {
        if (doorBlocker != null)
            doorBlocker.SetActive(state);
    }
    

    // ————————————————————————————————————————————————
    // Возвращает список Transform всех игроков в зоне
    // ————————————————————————————————————————————————
    public List<Transform> GetPlayersInZone()
    {
        List<Transform> transforms = new List<Transform>();

        foreach (GameObject pl in playersInZone)
        {
            if (pl != null && pl.gameObject.CompareTag("Player"))
            {
                IDamagable damagable = pl.GetComponentInChildren<IDamagable>();
                if (damagable != null && !damagable.IsAlive())
                    continue;
                transforms.Add(pl.transform);
            }
               
        }
        if (transforms.Count == 0)
            DeleteBosses();
        return transforms;
    }

    public List<BossController> GetBosses()
    {
        return spawnedBosses;
    }

    public void DeleteBosses()
    {
        bossesSpawned.Value = false;

        foreach (var boss in spawnedBosses)
            boss.FleeRpc();

        spawnedBosses.Clear();
        
        DisableAllBarriersRpc();
    }

    public void OnBossDied()
    {
        foreach (var bossController in spawnedBosses.ToList())
        {
            if (bossController != null && !bossController.IsAlive() )
                spawnedBosses.Remove(bossController);
        }
        if (spawnedBosses.Count == 0)
        {
            bossesDefeated.Value = true;
            DisableAllBarriersRpc();
            StopMusicRpc();

            if (MinimapManager.Instance)
            {
                MinimapManager.Instance.RemoveMarkerForAllClients(GetComponentInParent<ModuleData>(), "Boss");
            }
        }
    }

    [Rpc(SendTo.Everyone)]
    public void StopMusicRpc()
    {
        if (MusicManager.Instance != null)
            MusicManager.Instance.StopBossMusic();
    }

    [Rpc(SendTo.Everyone)]
    public void DisableAllBarriersRpc()
    {
        if (doorBlocker != null)
            doorBlocker.SetActive(false);
        if (bulletBlocker != null)
            bulletBlocker.SetActive(false);
    }

    public Transform FloorPoint()
    {
        return floorPoint;
    }
}
