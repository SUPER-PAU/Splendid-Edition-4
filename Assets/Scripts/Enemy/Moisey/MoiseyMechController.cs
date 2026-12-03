using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class MoiseyMechController : BossMelee
{
    [Header("Bullet Attack")]
    [SerializeField] protected GameObject bulletPrefab;
    [SerializeField] protected Transform bulletSpawnPoint;
    [SerializeField] protected float bulletDamage;
    [SerializeField] protected List<AudioClip> bulletSounds;
    [SerializeField] float bulletSpread = 2f;
    
    [Header("Slash Attack")]
    [SerializeField] protected GameObject bulletSlashPrefab;
    [SerializeField] protected float slashDamage;
    
    [Header("Missile Attack")]
    [SerializeField] protected GameObject bulletMissilePrefab;
    [SerializeField] protected Transform missileSpawnPoint;
    [SerializeField] protected List<AudioClip> missileSounds;

    [Header("DeathExplosion")]
    [SerializeField] protected Transform explosionSpawnPoint;

    [SerializeField] protected GameObject explosion1Prefab;
    [SerializeField] protected GameObject explosion2Prefab;

    [SerializeField] protected GameObject moiseyBossPrefab;
    
    [Header("Effects")]
    [SerializeField] protected List<GameObject> jetpackObjects;

    public void EnableJetpacks()
    {
        foreach (var go in jetpackObjects)
        {
            go.SetActive(true);
        }
    }
    
    public void DisableJetpacks()
    {
        foreach (var go in jetpackObjects)
        {
            go.SetActive(false);
        }
    }
    
    public void StartMissileAttack()
    {
        if (!IsServer) return;
        if (!isSecondPhase) return;
        StartCoroutine(MissileAttackCoroutine());
    }

    protected IEnumerator MissileAttackCoroutine()
    {
        if (!IsServer) yield break;
        foreach (var target in bossRoom.GetPlayersInZone())
        {
            ShootMissile(target);
            PlayMissileSoundRpc();
            yield return new WaitForSeconds(.2f);
        }
    }

    [Rpc(SendTo.Everyone)]
    protected void PlayMissileSoundRpc()
    {
        audioSource.PlayOneShot(missileSounds[Random.Range(0, missileSounds.Count)]);
    }
    
    protected void ShootMissile(Transform target)
    {
        if (!IsServer) return;
        if (!alive.Value) return;
        if (target == null) return;

        GameObject rocket = Instantiate(
            bulletMissilePrefab,
            missileSpawnPoint.position,
            missileSpawnPoint.rotation
        );

        NetworkObject netObj = rocket.GetComponent<NetworkObject>();
        netObj.Spawn(true);

        Missile projectile = rocket.GetComponent<Missile>();

        projectile.Init(target.position);
        
        PlayShootSoundRpc();
            
        isAttacking = false;
    }
    
    public void StartFastDash()
    {
        moveSpeed += 8f;
        SetMovement(true);
    }

    public void EndFastDash()
    {
        moveSpeed -= 8f;
        SetMovement(false);
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        isSecondPhase = true;

        moveSpeed *= 1.5f;
        attackCooldown *= 0.8f;
        
        animator.SetFloat("AttackSpeed", 1.25f);
    }

    public void ShootBulletAttack()
    {
        ShootBullet(bulletSpawnPoint);
    }
    
    protected override void StartAttack()
    {
        isAttacking = true;
        attackTimer = attackCooldown;

        SetMovement(false);

        int maxAttacks = 5;
        int attackType = Random.Range(1, maxAttacks); // Анимации Attack1, Attack2, Attack3, Attack4

        animator.SetInteger("AttackId", attackType);
        animator.SetBool("Attack", true);
    }
    
    protected void ShootBullet(Transform spawnPoint)
    {
        if (!IsServer) return;
        if (!alive.Value) return;
        if (currentTarget == null) return;
        
        Vector3 dir = (currentTarget.position + new Vector3(0f, +1f, 0f)) - (spawnPoint.position);
        Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);

        Quaternion direction = ApplySpread(targetRot, bulletSpread);
        
        GameObject bullet = Instantiate(bulletPrefab, spawnPoint.position, direction);

        NetworkObject bulletNetObj = bullet.GetComponent<NetworkObject>();
        
        BulletProjectile projectile = bullet.GetComponent<BulletProjectile>();
        projectile.SetDamage(bulletDamage);
            
        bulletNetObj.Spawn();
            
        PlayShootSoundRpc();
        
        isAttacking = false;
    }
    
    protected Quaternion ApplySpread(Quaternion direction, float maxAngle)
    {
        Quaternion randomRotation = Quaternion.Euler(
            Random.Range(-maxAngle, maxAngle),
            Random.Range(-maxAngle, maxAngle),
            0f
        );
        return randomRotation * direction;
    }
    
    [Rpc(SendTo.Everyone)]
    protected void PlayShootSoundRpc()
    {
        if (bulletSounds.Count == 0)
        {
            return;
        }

        int index = Random.Range(0, bulletSounds.Count);
        audioSource.PlayOneShot(bulletSounds[index]);
    }
    
    public void SpawnSlashes()
    {
        if (!IsServer) return;
        foreach (var player in bossRoom.GetPlayersInZone())
        {
            Vector3 dir = (player.position - transform.position).normalized;
            Quaternion baseRot = Quaternion.LookRotation(dir, Vector3.up);

            baseRot.x = 0;
            baseRot.z = 0;

            SpawnSlash(baseRot);

        }
    }
    
    protected void SpawnSlash(Quaternion rot)
    {
        GameObject bullet = Instantiate(
            bulletSlashPrefab,
            transform.position,
            rot
        );

        SlashBullet projectile = bullet.GetComponent<SlashBullet>();
        projectile.SetDamage(slashDamage);

        NetworkObject netObj = bullet.GetComponent<NetworkObject>();
        netObj.Spawn(true);
    }


    public void SpawnDeathExplosion(int id)
    {
        GameObject prefab = id switch
        {
            0 => explosion1Prefab,
            1 => explosion2Prefab
        };
        
        SpawnPrefab(prefab, explosionSpawnPoint.position);
    }
    
    protected void SpawnPrefab(GameObject prefab, Vector3 position)
    {
        if (!IsServer) return;
        if (prefab == null)
        {
            Debug.LogError("Explosion prefab not assigned!");
            return;
        }

        GameObject go = Instantiate(prefab, position, Quaternion.identity);
        
        var netObj = go.GetComponent<NetworkObject>();
        
        if (netObj != null)
            netObj.Spawn();
    }

    public void SpawnMoisey()
    {
        if (!IsServer) return;

        GameObject boss = Instantiate(moiseyBossPrefab, transform.position, Quaternion.identity);
        boss.GetComponent<NetworkObject>().Spawn(true);

        BossController ctrl = boss.GetComponent<BossController>();
        ctrl.SetZone(bossRoom);

        bossRoom.spawnedBosses[0] = ctrl;
    }
    
    protected override void OnBossDied()
    {
        if (animator) animator.SetBool("Die", true);
        EndAttack();
        if (controller) controller.enabled = false;
        if (navMeshAgent)
        {
            navMeshAgent.isStopped = true;
            navMeshAgent.enabled = false;
        }
        if (!NetworkManager.Singleton.IsServer) return;
        SpawnDrop();
        foreach (var PlayerUI in CurrentLocationManager.Instance.plaeyrsBossUI)
        {
            PlayerUI.RemoveBossBarClientRpc(NetworkObjectId);
        }
        
        LayerUtils.SetLayerRecursively(gameObject, "Default");
        StartCoroutine(DestroyAfterSeconds(60f));
    }
}
