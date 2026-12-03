using System;
using System.Collections.Generic;
using Items;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

public class ModuleData : NetworkBehaviour
{
    public Transform entryPoint;
    public List<Transform> exitPoints;
    public Guid id = Guid.NewGuid();
    public List<BoxCollider> colliders = new List<BoxCollider>();

    public bool isHugeRoom = false;
    
    [Header("BossRoom")]
    public BossRoomController bossRoomController;
    
    [Header("Interactable")]
    public GameObject interactablePrefab;
    public List<Transform> interactableSpawns = new List<Transform>();
    public int maxInteractableSpawnCount = 3;
    
    public void Start()
    {
        if (!IsServer)
        {
            DisableColliders();
            return;
        }
        if (interactablePrefab == null || interactableSpawns.Count <= 0) return;
        
        interactableSpawns.Shuffle();

        float spawnChance = 1f;
        int prefabsSpawned = 0;

        foreach (var spawnP in interactableSpawns)
        {
            if (prefabsSpawned > maxInteractableSpawnCount)
            {
                break;
            }
            if (spawnChance < Random.value)
            {
                break;
            }
            
            var go = Instantiate(interactablePrefab, spawnP.position, spawnP.rotation);
            go.GetComponent<IInteractable>().SetModuleData(this);
            go.GetComponent<NetworkObject>().Spawn(true);
            
            spawnChance *= 0.5f;
            prefabsSpawned++;
        }
        
    }

    [Rpc(SendTo.Everyone)]
    public void DisableCollidersRpc()
    {
        DisableColliders();
    }

    public void DisableColliders()
    {
        foreach (var collider in colliders)
        {
            collider.enabled = false;
        }
    }
}
