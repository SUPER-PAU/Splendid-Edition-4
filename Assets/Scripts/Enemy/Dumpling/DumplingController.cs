using System.Collections;
using System.Collections.Generic;
using Enemy;
using Unity.Netcode;
using UnityEngine;
using System;
using Random = System.Random;

public class DumplingController : BossController, IEnemy
{
    protected List<Transform> PlayersToTarget = new List<Transform>();
    protected NetworkObject networkObject;
    
    protected Transform spawnPoint;
    
    [Header("Kingartema Settings")]
    [SerializeField] protected float closeDistance = 1.5f;
    [SerializeField] protected float attackDistance = 20f;
    
    
    [SerializeField] protected float moveSpeed = 3f;
    [SerializeField] protected float rotationSpeed = 8f;
    
    protected int lastAttack = 0;
    protected int sameAttackCount = 0;
    
    protected Vector3 lastPosition;
    protected float currentSpeed = 0f;

    
    [SerializeField] protected GameObject bulletPrefab;
    [SerializeField] protected GameObject shockwavePrefab;
    [SerializeField] protected Transform bulletSpawnPoint;
    
    [SerializeField] protected GameObject impactParticles;

    [SerializeField] protected List<AudioClip> bulletSounds;
    [SerializeField] protected GameObject secondPhaseSmoke;
    protected GameObject secondPhaseSmokeInstance;
    

    private void Start()
    {
        DefaultSetup();
        
        
        animator = GetComponentInChildren<Animator>();
        
        networkObject = GetComponent<NetworkObject>();

        lastPosition = transform.position;
        
        spawnPoint = transform;
    }

    protected virtual void Update()
    {
        if (!IsServer) return;
        if (!alive.Value) return;
        
        if (isAttacking) return;
        PlayersToTarget = bossRoom.GetPlayersInZone();
        if (PlayersToTarget.Count == 0) return;
        float dist = FindClosestPlayer();
        
        
        if (currentTarget == null) return;
        
        
        if (attackTimer > 0f)
            attackTimer -= Time.deltaTime;
        
        if (attackTimer <= 0f)
        {
            DoRandomAttack();
            return;
        }
        if (dist > closeDistance)
        {
            ChasePlayer();
        }
        else if (dist <= closeDistance)
        {
            StopAndLook();
        }
    }

    protected void DoRandomAttack()
    {
        int rand = (new Random()).Next(1, 3);
        if (lastAttack == rand)
            sameAttackCount++;
        
        if (sameAttackCount >= 3)
        {
            sameAttackCount = 0;
            rand = rand == 1 ? 2 : 1;
        }
        StartAttack(rand);
    }

    protected void StartAttack(int type)
    {
        isAttacking = true;
        
        if (type == 1)
            animator.SetBool("Attack", true);
        else if (type == 2)
            animator.SetBool("Attack2", true);
            
        attackTimer = attackCooldown;
    }
    
    public void EndAttack() 
    {
        isAttacking = false;
        animator.SetBool("Attack", false);
        animator.SetBool("Attack2", false);
    }
    public void ShootBullet()
    {
        if (!IsServer) return;
        if (!alive.Value) return;

        StartCoroutine(LightningStrikeCoroutine());
        EndAttack();
    }

    private IEnumerator LightningStrikeCoroutine()
    {
        foreach (var player in PlayersToTarget)
        {
            Vector3 direction = (player.position - bulletSpawnPoint.position).normalized;
            
            Quaternion lookRot = Quaternion.LookRotation(direction);
            lookRot = Quaternion.Euler(lookRot.eulerAngles + new Vector3(0, 180f, 0));

            StartCoroutine(StartBulletAttack(player.position, lookRot));
            
            yield return new WaitForSeconds(0.4f);
        }
    }

    public IEnumerator StartBulletAttack(Vector3 playerPos, Quaternion lookRot)
    {
        yield return new WaitForSeconds(0.4f);
        GameObject bullet = Instantiate(bulletPrefab, playerPos, lookRot);
        bullet.GetComponent<NetworkObject>().Spawn(true);
        
        SpawnImpactParticlesRpc(playerPos);
    }

    [Rpc(SendTo.Everyone)]
    protected void SpawnImpactParticlesRpc(Vector3 position)
    {
        var p = Instantiate(impactParticles, position, Quaternion.identity);
        Destroy(p.gameObject, 2f);
    }
    
    public void ShootShockWave()
    {
        if (!IsServer) return;
        if (!alive.Value) return;
        
        Vector3 shockwavePos = bulletSpawnPoint.position;
        shockwavePos.y = bossRoom.FloorPoint().position.y;
        
        foreach (var player in PlayersToTarget)
        {
            GameObject shockwave = Instantiate(shockwavePrefab, shockwavePos, default);
            shockwave.GetComponent<NetworkObject>().Spawn();
            
            SpawnImpactParticlesRpc(shockwavePos);
        }
        
    }
    
    protected float FindClosestPlayer()
    {
        if (isAttacking) return 0;
        if (currentTarget == null && PlayersToTarget.Count == 0) return 0f;
        float dist = float.MaxValue;
        if (currentTarget)
            dist = Vector3.Distance(transform.position, currentTarget.position);
        foreach (var playerTransform in PlayersToTarget)
        {
            float newDist = Vector3.Distance(transform.position, playerTransform.position);
            if (newDist < dist)
            {
                dist = newDist;
                currentTarget = playerTransform;
            }
        }
        return dist;
    }

    protected void ChasePlayer()
    {
        Vector3 dir = (currentTarget.position - transform.position).normalized;
        dir.y = 0;

        Quaternion targetRot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);

        Vector3 forwardMove = transform.forward * moveSpeed * Time.deltaTime;
        controller.Move(forwardMove);
    }

    protected void StopAndLook()
    {
        Vector3 dir = (currentTarget.position - transform.position).normalized;
        dir.y = 0;

        if (dir != Vector3.zero)
        {
            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
    }

    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        isSecondPhase = true;
        InstatiateSmoke();
        attackCooldown /= 2;
        animator.SetFloat("Speed", 2f);
    }

    private void InstatiateSmoke()
    {
        if (!IsServer) return;
        secondPhaseSmokeInstance = Instantiate(secondPhaseSmoke, spawnPoint.position, Quaternion.identity);
        NetworkObject no = secondPhaseSmokeInstance.GetComponent<NetworkObject>();
        no.Spawn();
    }


    [Rpc(SendTo.Everyone)]
    protected override void DieRpc()
    {
        OnBossDied();
        
        if (secondPhaseSmokeInstance != null && IsServer)
            secondPhaseSmokeInstance.GetComponent<NetworkObject>().Despawn();
        
        Rigidbody rb = GetComponentInChildren<Rigidbody>();
        rb.isKinematic = false;
        rb.useGravity = true;
        SphereCollider sc = GetComponentInChildren<SphereCollider>();
        sc.enabled = true;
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
