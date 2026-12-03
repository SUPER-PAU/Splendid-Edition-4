using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class EgorController : BossMelee
{
    
    [SerializeField] Transform bulletSpawnTransform;
    [SerializeField] GameObject bulletPrefab;

    
    public void ShootBullet()
    {
        if (!IsServer) return;
        if (!alive.Value) return;
        if (currentTarget == null) return;
            
        Vector3 dir = (currentTarget.position + new Vector3(0f, +3f, 0f)) - (bulletSpawnTransform.position);
        Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
        bulletSpawnTransform.rotation = targetRot;
        
        GameObject bullet = Instantiate(bulletPrefab, bulletSpawnTransform.position, bulletSpawnTransform.rotation);

        NetworkObject bulletNetObj = bullet.GetComponent<NetworkObject>();
        // BulletProjectile projectile = bullet.GetComponent<TankProjectile>();
        bulletNetObj.Spawn();
    }

    public void ShrinkInSize()
    {
        StartCoroutine(ShrinkRoutine());
    }

    private IEnumerator ShrinkRoutine(float size = 0.5f)
    {
        
        Vector3 startScale = transform.localScale;
        Vector3 targetScale = new Vector3(size, size, size);
        
        float startRadius = meleeRadius;
        float targetRadius = startRadius * (targetScale.x / startScale.x);

        float duration = 1f;
        float time = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t = time / duration;

            transform.localScale = Vector3.Lerp(startScale, targetScale, t);
            meleeRadius = Mathf.Lerp(startRadius, targetRadius, t);

            yield return null;
        }

        transform.localScale = targetScale;
        meleeRadius = targetRadius;
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        isSecondPhase = true;

        moveSpeed *= 1.5f;
        attackCooldown /= 2f;

        ShrinkInSize();
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void DieRpc()
    {
        Vector3 targetScale = new Vector3(0.75f, 0.75f, 0.75f);
        transform.localScale = targetScale;
        
        OnBossDied();
        
        ragdoll.Activate();
    }
}
