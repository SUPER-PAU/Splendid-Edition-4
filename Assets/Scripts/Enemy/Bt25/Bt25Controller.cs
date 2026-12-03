using Enemy;
using Unity.Netcode;
using UnityEngine;

public class Bt25Controller : BossController, IEnemy
{
    
    [Header("Move Settings")]
    [SerializeField] protected float moveSpeed = 5f;
    [SerializeField] protected float rotationSpeed = 6f;
    
    [Header ("Attack Settings")]
    [SerializeField] private GameObject closeAttackLaserGameObject;
    [SerializeField] private Transform DroneSpawnPoint;
    [SerializeField] private GameObject dronePrefab;
    [SerializeField] private ParticleSystem droneSummonParticles;
    [SerializeField] private AudioClip droneSummonSound;
    
    [Header("Turret Settings")]
    [SerializeField] protected float targetUpdateInterval = 1f;
    protected float TargetTimer;
    
    [SerializeField] private TurretController turret;
    [Header("Death Settings")]
    [SerializeField] private ParticleSystem smoke;
    public GameObject explosionPrefab;
    [SerializeField] GameObject engineGameObject;
    
    protected void Start()
    {
        DefaultSetup();
    }
    
    protected void Update()
    {
        if (!IsServer) return;
        if (!alive.Value) return;
        
        ApplyGravity();

        playersInZone = bossRoom.GetPlayersInZone();
        if (playersInZone.Count == 0) return;
        
        TargetTimer -= Time.deltaTime;
        if (TargetTimer <= 0f)
        {
            
            PickRandomTarget();
            turret.SetTarget(currentTarget);
            TargetTimer = targetUpdateInterval;
            PickRandomTarget();
        }
        
        // If already attacking — wait
        if (!isAttacking && isSecondPhase)
        {
            // === ATTACK TIMER ===
            if (attackTimer > 0)
                attackTimer -= Time.deltaTime;

            if (attackTimer <= 0)
            {
                StartAttack();
                return;
            }
        }
        
        if (canMove)
            ChaseTarget();
    }
    
    // =============================================== Attack ===============================================

    protected void StartAttack()
    {
        isAttacking = true;
        attackTimer = attackCooldown;
        int attackId = Random.Range(1, 2); // 1, 2
        switch (attackId)
        {
            case 1:
                DoDroneAttack();
                PlayDroneSummonEffectRpc();
                break;
        }
        isAttacking = false;
    }

    [Rpc(SendTo.Everyone)]
    public void PlayDroneSummonEffectRpc()
    {
        droneSummonParticles.Play();
        audioSource.PlayOneShot(droneSummonSound);
    }
    
    public void DoDroneAttack()
    {
        if (!IsServer) return;
        foreach (var player in bossRoom.GetPlayersInZone())
        {
            SpawnDroneProjectile(player.transform);
        }
    }

    private void SpawnDroneProjectile(Transform targetPlayer)
    {
        if (!IsServer) return;

        GameObject obj = Instantiate(
            dronePrefab,
            DroneSpawnPoint.transform.position,
            Quaternion.identity
        );

        HomingProjectile proj = obj.GetComponent<HomingProjectile>();
        proj.Init(targetPlayer);

        obj.GetComponent<NetworkObject>().Spawn();
    }
    
    // =============================================== Movement ===============================================
    protected void ChaseTarget()
    {
        if (currentTarget == null) return;

        Vector3 dir = currentTarget.position - transform.position;
        dir.y = 0;
        dir.Normalize();

        Quaternion targetRot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);

        controller.Move(transform.forward * moveSpeed * Time.deltaTime);
    }
    public void PickRandomTarget()
    {
        if (playersInZone.Count == 0) return;
        int index = Random.Range(0, playersInZone.Count);

        currentTarget = playersInZone[index];
    }
    
    // =============================================== DEATH ===============================================
    
    [Rpc(SendTo.Everyone)]
    protected override void StartThirdPhaseRpc()
    {
        isThirdPhase = true;
        moveSpeed *= 1.25f;

        attackCooldown *= 0.4f;
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        isSecondPhase = true;
        attackTimer = 0.5f;
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void DieRpc()
    {
        OnBossDied();
        if (NetworkManager.Singleton.IsServer)
        {
            alive.Value = false;
            SpawnPrefab(explosionPrefab);
        }
        closeAttackLaserGameObject.SetActive(false);
        Rigidbody rb = turret.gameObject.GetComponent<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true;
        turret.Disable();
        smoke.Play();
        engineGameObject.SetActive(false);
    }
    
    private void SpawnPrefab(GameObject prefab)
    {
        if (prefab == null)
        {
            Debug.LogError("Explosion prefab not assigned!");
            return;
        }

        // Создаём взрыв
        GameObject go = Instantiate(prefab, transform.position, Quaternion.identity);
        // Очень важно — обязательно Spawn() с NetworkObject
        var netObj = go.GetComponent<NetworkObject>();
        
        if (netObj != null)
            netObj.Spawn();
    }
    
    public float GetHealth()
    {
        return health.Value;
    }

    public float GetMaxHealth()
    {
        return maxHealth.Value;
    }
}
