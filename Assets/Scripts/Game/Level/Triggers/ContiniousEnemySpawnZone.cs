using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Unity.Netcode;

public class ContiniousEnemySpawnZone : NetworkBehaviour
{
    [Header("Spawn Points")]
    public List<EnemySpawnPoint> spawnPoints;

    [Header("Enemies")]
    public List<GameObject> enemyPrefabs;

    [Header("Spawn Settings")]
    [SerializeField] private float minSpawnInterval = 3f;
    [SerializeField] private float maxSpawnInterval = 5f;
    [SerializeField] private float intervalReductionPerPlayer = 1f;
    [SerializeField] private float minIntervalLimit = 0.5f;
    
    private int currentSpawnPointIndex = 0;

    private Coroutine spawnCoroutine;
    public bool isSpawning = false;

    public override void OnNetworkDespawn()
    {
        StopSpawning();
        base.OnNetworkDespawn();
    }

    public void StartSpawning()
    {
        if (!IsServer || isSpawning)
            return;

        if (spawnPoints == null || spawnPoints.Count == 0)
        {
            Debug.LogWarning("EnemySpawnZone: No spawn points!");
            return;
        }

        if (enemyPrefabs == null || enemyPrefabs.Count == 0)
        {
            Debug.LogWarning("EnemySpawnZone: No enemy prefabs!");
            return;
        }

        isSpawning = true;
        
        spawnPoints.Shuffle();
        currentSpawnPointIndex = 0;

        EnemySpawnManager.Instance.MakeRoomFor(1000);
        
        spawnCoroutine = StartCoroutine(SpawnRoutine());
    }

    public void StopSpawning()
    {
        isSpawning = false;

        if (spawnCoroutine != null)
        {
            StopCoroutine(spawnCoroutine);
            spawnCoroutine = null;
        }
    }

    private IEnumerator SpawnRoutine()
    {
        while (isSpawning)
        {
            float interval = CalculateSpawnInterval();

            yield return new WaitForSeconds(interval);

            if (!isSpawning)
                yield break;

            SpawnEnemy();
        }

        spawnCoroutine = null;
    }

    private float CalculateSpawnInterval()
    {
        float interval = Random.Range(minSpawnInterval, maxSpawnInterval);

        int additionalPlayers = Mathf.Max(
            0,
            GameModeManager.Instance.PlayerCount - 1
        );

        interval -= additionalPlayers * intervalReductionPerPlayer;

        return Mathf.Max(minIntervalLimit, interval);
    }

    private void SpawnEnemy()
    {
        if (EnemySpawnManager.Instance.CurrentEnemyCount > (6 + GameModeManager.Instance.PlayerCount))
            return;
        
        EnemySpawnPoint point = GetNextSpawnPoint();

        if (point == null)
        {
            return;
        }

        GameObject prefab = enemyPrefabs[
            Random.Range(0, enemyPrefabs.Count)
        ];

        GameObject enemy = Instantiate(
            prefab,
            point.transform.position,
            point.transform.rotation
        );

        NetworkObject networkObject = enemy.GetComponent<NetworkObject>();

        if (networkObject == null)
        {
            Debug.LogError($"Enemy prefab {prefab.name} has no NetworkObject!");
            Destroy(enemy);
            return;
        }

        networkObject.Spawn(true);

        EnemySpawnManager.Instance.RegisterEnemy(networkObject);
    }

    // Получить следующую точку
    private EnemySpawnPoint GetNextSpawnPoint()
    {
        if (spawnPoints.Count == 0)
            return null;

        // Все точки использованы — перемешиваем заново
        if (currentSpawnPointIndex >= spawnPoints.Count)
        {
            spawnPoints.Shuffle();
            currentSpawnPointIndex = 0;
        }

        EnemySpawnPoint point = spawnPoints[currentSpawnPointIndex];

        currentSpawnPointIndex++;

        return point;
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