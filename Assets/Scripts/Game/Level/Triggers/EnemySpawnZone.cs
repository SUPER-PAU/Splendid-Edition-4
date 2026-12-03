using System.Collections;
using UnityEngine;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Netcode;
using Unity.VisualScripting;

public class EnemySpawnZone : NetworkBehaviour
{
    public List<EnemySpawnPoint> spawnPoints;
    public List<EnemySpawnPoint> hardTechSpawnPoints;
    public List<GameObject> enemyPrefabs;
    public GameObject hardTechPrefab;

    public int minEnemies = 5;
    public int maxEnemies = 20;

    private bool activated = false;
    private bool triggered = false;
    private int timesActivated = 0;
    
    public int maxActivations = 2;

    [SerializeField]
    private float defaultHardTechSpawnChance = 0.1f;

    void Start()
    {
        StartCoroutine(ActivateInSeconds(GameModeManager.Instance.LevelLoadingTime + 2f));
    }

    private IEnumerator ActivateInSeconds(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        activated = true;
    }
    
    void OnTriggerEnter(Collider other)
    {
        if (!activated || triggered || !IsServer || timesActivated >= maxActivations)
            return;
        if (!other.CompareTag("Player")) return;
        
        Debug.Log("enemy OnTriggerEnter");
        
        timesActivated++;
        triggered = true;
        StartCoroutine(SpawnRoutine(other.transform));
        StartCoroutine(ReloadRoutine());
    }

    private IEnumerator ReloadRoutine()
    {
        yield return new WaitForSeconds(220f);
        triggered = false;
    }

    private IEnumerator<WaitForSeconds> SpawnRoutine(Transform player)
    {
        float hardTechChance =
            GameModeManager.Instance.currentLevel.Value * defaultHardTechSpawnChance;
        
        int hardTechCount = Mathf.FloorToInt(hardTechChance);
        
        float fractionalChance = hardTechChance - hardTechCount;
        
        if (Random.value < fractionalChance)
        {
            hardTechCount++;
        }
        
        hardTechCount = Mathf.Min(hardTechCount, hardTechSpawnPoints.Count);
        int spawnedHardTech = 0;
        
        ListExtensions.Shuffle(hardTechSpawnPoints);
        
        for (int i = 0; i < hardTechCount; i++)
        {

            if (CurrentLocationManager.Instance.playingCutscene)
                yield break;
            
            EnemySpawnPoint point = GetFreePoint(player, hardTechSpawnPoints);

            if (point == null)
                break;

            point.used = true;

            yield return new WaitForSeconds(Random.Range(0.2f, 1.2f));

            GameObject en = Instantiate(
                hardTechPrefab,
                point.transform.position,
                point.transform.rotation
            );

            NetworkObject networkObject = en.GetComponent<NetworkObject>();
            networkObject.Spawn(true);

            EnemySpawnManager.Instance.RegisterEnemy(networkObject);
            
            point.Activate();

            spawnedHardTech++;
        }

        
        ListExtensions.Shuffle(spawnPoints);
        
        float enemyMultiplier = 1f + (GameModeManager.Instance.PlayerCount - 1) * 0.2f;

        int enemiesToSpawn = Random.Range(
            (int)(minEnemies * enemyMultiplier),
            (int)(maxEnemies * enemyMultiplier) + GameModeManager.Instance.currentLevel.Value
        );
        
        EnemySpawnManager.Instance.MakeRoomFor(enemiesToSpawn);

        for (int i = 0; i < enemiesToSpawn; i++)
        {
            if (CurrentLocationManager.Instance.playingCutscene)
                yield break;
            
            EnemySpawnPoint point = GetFreePoint(player, spawnPoints);
            if (point == null)
                yield break;

            point.used = true;
            
            yield return new WaitForSeconds(Random.Range(0.1f, 0.8f));

            EnemySpawnManager.Instance.MakeRoomFor(1);

            GameObject en = Instantiate(
                enemyPrefabs[Random.Range(0, enemyPrefabs.Count)],
                point.transform.position,
                point.transform.rotation
            );

            var networkObject = en.GetComponent<NetworkObject>();
            networkObject.Spawn(true);
            
            EnemySpawnManager.Instance.RegisterEnemy(networkObject);
            
            point.Activate();
        }
    }

    private EnemySpawnPoint GetFreePoint(Transform player, List<EnemySpawnPoint> pointsList)
    {
        List<EnemySpawnPoint> possible = new();
        foreach (var p in pointsList)
        {
            if (p.used) continue;

            float dist = Vector3.Distance(player.position, p.transform.position);

            if (dist > p.activationRadius && !IsVisibleToPlayer(p, player))
            {
                possible.Add(p);
            }
        }

        if (possible.Count == 0) return null;

        return possible[Random.Range(0, possible.Count)];
    }

    private bool IsVisibleToPlayer(EnemySpawnPoint point, Transform player)
    {
        Vector3 dir = point.transform.position - player.position;

        if (Vector3.Angle(player.forward, dir) < 70f) // в поле зрения?
        {
            // если между игроком и спавном ничего нет → видимый
            if (!Physics.Raycast(player.position, dir.normalized, dir.magnitude, LayerMask.GetMask("Default")))
            {
                // Debug.Log("Visible");
                return true;
            }
        }
        return false;
    }
    
    [ContextMenu("Fill Spawn Points")]
    private void FillSpawnPoints()
    {
        spawnPoints.Clear();

        foreach (EnemySpawnPoint child in GetComponentsInChildren<EnemySpawnPoint>())
        {
            if (child.name.StartsWith("SpawnP"))
            {
                spawnPoints.Add(child);
            }
        }

        Debug.Log($"Found {spawnPoints.Count} spawn points.");
    }
}
