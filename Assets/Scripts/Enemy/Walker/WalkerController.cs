using Unity.Netcode;
using UnityEngine;

public class WalkerController : TankMovement
{
    
    protected override void Update()
    {
        if (!IsServer) return;
        if (!alive.Value) return;

        if (targetTimer <= 0f)
        {
            FindClosestPlayer();
            if (turrets.Count > 0)
            {
                foreach (var turret in turrets)
                {
                    turret.SetTarget(currentTarget);
                }
            }
            
            targetTimer = targetUpdateInterval;
        }
        
        if (currentTarget == null) return;

        float dist = Vector3.Distance(transform.position, currentTarget.position);
        
        if (fireTimer > 0f)
            fireTimer -= Time.deltaTime;
        if (reloadTimer > 0f)
        {
            reloadTimer -= Time.deltaTime;
            if (reloadTimer <= 0f)
            {
                bulletCount = maxBulletCapacity;
            }
        }
        
        if (!HasLineOfSight()) return;
        
        if (dist <= attackDistance && bulletCount > 0 && HasLineOfSight())
        {
            TryShoot();
        }
        
        if (dist <= chaseDistance && dist > closeDistance)
        {
            if (!Mathf.Approximately(chaseDistance, triggeredChaseDistance))
                chaseDistance = triggeredChaseDistance;

            ChasePlayer();
        }
        else if (dist <= closeDistance)
        {
            if (animator != null)
                animator.SetFloat("Speed", 0f);
            StopAndLook();
        }
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void DieRpc()
    {
        if (animator != null)
            animator.enabled = false;
        if (NetworkManager.Singleton.IsServer)
        {
            alive.Value = false;
            if (explosionsTransforms.Count <= 0)
                SpawnPrefab(explosionPrefab, transform.position);
            else
                StartCoroutine(StartExplodingCoroutine());
            if (agent != null)
            {
                agent.isStopped = true;
                agent.enabled = false;
            }
        }
        
        // controller.enabled = false;
        StartCoroutine(StartDestroy(30f));
        foreach (var turret in turrets)
        {
            turret.Disable();
            Rigidbody rb = turret.gameObject.GetComponent<Rigidbody>();
            if (rb == null) continue;
            rb.isKinematic = false;
            rb.useGravity = true;
        }
        
        foreach (var rb in rigidbodies)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }

        var anim = GetComponent<Animation>();
        if (anim != null)
            anim.Stop();
            
        
        if (removeObjectOnDeath != null)
            removeObjectOnDeath.SetActive(false);
        
        foreach (var particle in deathEffects)
        {
            particle.Play();
        }
        LayerUtils.SetLayerRecursively(gameObject, "Default");
    }
    
    protected override void TryShoot()
    {
        if (fireTimer > 0f) return;
        if (isAttacking) return;
        if (bulletCount <= 0) return;
        
        isAttacking = true;
        fireTimer = fireCooldown;
        bulletCount--;

        ShootBullet();
        
        if (bulletCount <= 0)
        {
            reloadTimer = 15f;
        }
    }
    
    protected override void ShootBullet()
    {
        if (!IsServer) return;
        if (!alive.Value) return;
        if (currentTarget == null) return;

        GameObject rocket = Instantiate(
            bulletPrefab,
            bulletSpawnTransform.position,
            bulletSpawnTransform.rotation
        );

        NetworkObject netObj = rocket.GetComponent<NetworkObject>();
        netObj.Spawn(true);

        Missile projectile = rocket.GetComponent<Missile>();

        projectile.Init(currentTarget.position);
        
        PlayShootSoundRpc();
            
        isAttacking = false;
    }
}
