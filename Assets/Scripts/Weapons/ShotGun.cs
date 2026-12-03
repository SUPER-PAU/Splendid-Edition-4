using Unity.Netcode;
using UnityEngine;

namespace Weapons
{
    public class ShotGun : AssaultRifle
    {
        [SerializeField] protected int shotsCount = 5;
        
        public override void Shoot(Vector3 mouseWorldPosition)
        {
            if (!_isMultiplayerOwner) return;

            if (fireRate <= 0.0f && currentClip > 0)
            {
                Vector3 origin = bulletSpawnPoint.position;
                Vector3 aimDir = (mouseWorldPosition - origin).normalized;
                
                for (int i = 0; i < shotsCount; i++)
                {
                    Vector3 spreadDir = ApplySpread(aimDir, spreadAngle);
                    // HITSCAN
                    if (Physics.Raycast(origin, spreadDir, out RaycastHit hit, 200f, hitMask))
                    {
                        IDamagable damagable = hit.collider.GetComponent<IDamagable>();
    
                        if (damagable != null && damagable.IsAlive())
                        {
                            NetworkObject netObj = hit.collider.GetComponentInParent<NetworkObject>();
    
                            if (netObj != null)
                            {   
                                float finalDamage = playerClass.npo.ApplyAllDamageStats(
                                    damage, damagable.GetDamageMultiplier(), damagable.GetSex());
                                
                                playerClass.npo.ReportHitServerRpc(
                                    netObj.NetworkObjectId,
                                    finalDamage
                                );
                            }
                        }
    
                        SpawnHitEffect(hit.point, hit.normal, 
                            (damagable != null && damagable.GetSex() != IDamagable.Sex.Tech));
                    }
    
                    if (Random.value < 0.5f)
                        SpawnTracer(origin, spreadDir);
                }
                
                

                fireRate = baseFireRate;
                currentClip--;

                // PlayEffects();
                impulseSource.GenerateImpulse();
                playerClass.UpdateClipSize();

                playerClass.npo.PlayWeaponShootEffectsRpc();
                
            }
            if (currentClip <= 0 && fireRate <= 0.0f)
            {
                Reload();
            }
        }
        
}
}