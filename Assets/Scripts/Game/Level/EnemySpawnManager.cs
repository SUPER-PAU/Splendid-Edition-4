using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class EnemySpawnManager : NetworkBehaviour
{
    public static EnemySpawnManager Instance { get; private set; }

    [Header("Enemy Limit")]
    [SerializeField] private int maxEnemies = 50;

    private readonly List<NetworkObject> spawnedEnemies = new();

    public int CurrentEnemyCount => spawnedEnemies.Count;
    public int MaxEnemies => maxEnemies;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;

        spawnedEnemies.Clear();
    }
    
    public void RegisterEnemy(NetworkObject enemy)
    {
        if (!IsServer || enemy == null)
            return;

        if (spawnedEnemies.Contains(enemy))
            return;

        spawnedEnemies.Add(enemy);
    }

    public void UnregisterEnemy(NetworkObject enemy)
    {
        if (enemy == null)
            return;

        if (spawnedEnemies.Contains(enemy))
            spawnedEnemies.Remove(enemy);
    }

    public void MakeRoomFor(int amount)
    {
        if (!IsServer || amount <= 0)
            return;

        int needToRemove = Mathf.Max(
            0,
            spawnedEnemies.Count + amount - maxEnemies
        );

        for (int i = 0; i < needToRemove; i++)
        {
            DespawnOldestEnemy();
        }
    }

    private void DespawnOldestEnemy()
    {
        while (spawnedEnemies.Count > 0)
        {
            NetworkObject enemy = spawnedEnemies[0];
            spawnedEnemies.RemoveAt(0);

            if (enemy == null)
                continue;

            if (!enemy.IsSpawned)
                continue;

            enemy.Despawn(true);
            return;
        }
    }

    public override void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        base.OnDestroy();
    }
}