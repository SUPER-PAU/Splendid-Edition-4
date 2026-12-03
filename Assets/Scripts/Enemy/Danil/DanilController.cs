using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class DanilController : BossMelee
{
    [Header("Bullet Settings")]
    [SerializeField] GameObject bulletPrefab;
    [SerializeField] Transform bulletSpawnTransform;
    [SerializeField] float bulletSpread = 2f;
    [SerializeField] float bulletDamage = 20f;
    
    [SerializeField] ParticleSystem bulletEffect;
    [SerializeField] private List<AudioClip> bulletSounds;
    
    [Header("Ultimate Settings")]
    [SerializeField] GameObject ultimateWeaponsParent;
    [SerializeField] GameObject explosionPrefab;
    [SerializeField] private List<ParticleSystem> ultimateWeaponsEffects;
    [SerializeField] private AudioClip shootUltimateWeaponSoundEffect;
    
    
    protected override void StartAttack()
    {
        isAttacking = true;
        attackTimer = attackCooldown;

        SetMovement(false); // стопаем движение

        int maxAttacks = 3;
        if (isSecondPhase)
            maxAttacks = 4;
        int attackType = Random.Range(1, maxAttacks); // Анимации Attack1, Attack2, Attack3

        animator.SetInteger("AttackId", attackType);
        animator.SetBool("Attack", true);
    }
    
    public void ShootBullet()
    {
        if (!IsServer) return;
        if (!alive.Value) return;
        if (currentTarget == null) return;
            
        Vector3 dir = (currentTarget.position + new Vector3(0f, +1f, 0f)) - (bulletSpawnTransform.position);
        Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
        bulletSpawnTransform.rotation = targetRot;
            
        Quaternion direction = ApplySpread(bulletSpawnTransform.rotation, bulletSpread);

        GameObject bullet = Instantiate(bulletPrefab, bulletSpawnTransform.position, direction);

        NetworkObject bulletNetObj = bullet.GetComponent<NetworkObject>();
        BulletProjectile projectile = bullet.GetComponent<BulletProjectile>();
        
        projectile.SetDamage(bulletDamage);
            
        bulletNetObj.Spawn();
            
        PlayBulletEffectsRpc();
            
        isAttacking = false;
    }

    [Rpc(SendTo.Everyone)]
    protected void PlayBulletEffectsRpc()
    {
        PlayShootSoundRpc();
        if (bulletEffect != null) 
            bulletEffect.Play();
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
        
    protected Quaternion ApplySpread(Quaternion direction, float maxAngle)
    {
        // Генерация случайного отклонения в пределах maxAngle
        Quaternion randomRotation = Quaternion.Euler(
            Random.Range(-maxAngle, maxAngle),
            Random.Range(-maxAngle, maxAngle),
            0f
        );
        return randomRotation * direction;
    }

    // ======================== Ultimate ==========================

    public void PlayUltimateWeaponsEffects()
    {
        foreach (var effect in ultimateWeaponsEffects)
        {
            effect.Play();
        }
        audioSource.PlayOneShot(shootUltimateWeaponSoundEffect);
    }

    public void EnableUltimateWeapons()
    {
        ultimateWeaponsParent.gameObject.SetActive(true);
    }

    public void DisableUltimateWeapons()
    {
        ultimateWeaponsParent.gameObject.SetActive(false);
    }
    
    public void SpawnExplosionLine()
    {
        if (!IsServer) return;
        StartCoroutine(SpawnExplosionLineRoutine());
    }
    
    private IEnumerator SpawnExplosionLineRoutine()
    {
        int count = 5;
        float spacing = 5f;
        float delay = 0.2f;

        Vector3 direction = transform.forward;
        Vector3 startPos = transform.position + direction * spacing;

        for (int i = 0; i < count; i++)
        {
            Vector3 spawnPos = startPos + direction * (i * spacing);

            SpawnExplosion(spawnPos);

            yield return new WaitForSeconds(delay);
        }
    }

    protected void SpawnExplosion(Vector3 spawnPos)
    {
        if (!IsServer) return;
        var ex = Instantiate(explosionPrefab, spawnPos, Quaternion.identity);
        ex.GetComponent<NetworkObject>().Spawn(true);
    }
}
