using System;
using System.Collections.Generic;
using System.Net.Mime;
using Enemy;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Weapons
{
    public class AssaultRifle : MonoBehaviour, IGun
    {
        [SerializeField] protected LayerMask hitMask;
        
        [SerializeField] protected float baseFireRate = 0.5f;
        protected float fireRate;
        
        [SerializeField] protected int clipSize = 30;
        protected int currentClip;
        [SerializeField] protected float baseReloadTime = 2f;
        protected float reloadTimer;
        [SerializeField] protected float damage = 10f;
        [SerializeField] protected float spreadAngle = 2f;

        [Header("Recoil")]
        [SerializeField] private int shotsToMaxSpread = 5;
        [SerializeField] private float spreadResetDelay = 0.3f; // Дополнительное время после скорострельности

        private int shotsInBurst = 0;
        private float lastShotTime = -Mathf.Infinity;
        
        [SerializeField] protected bool hasScope = false;
        
        [SerializeField] protected int AnimationIndex = 1;
        protected bool isReloading = false;
        
        protected List<Image> reloadPanels;

        [SerializeField] protected GameObject magazinePrefab;
        [SerializeField] protected Transform magazinePoint;
        
        [SerializeField] public GameObject bulletPrefab;
        [SerializeField] protected Transform bulletSpawnPoint;
        [SerializeField] protected GameObject gunGameObject;
        [SerializeField] protected ThirdPersonShooterController playerClass;
        
        
        [SerializeField] protected List<AudioClip> ShootSounds;
        protected AudioSource audioSource;
        
        [Header("Effects")]
        protected Cinemachine.CinemachineImpulseSource impulseSource;
        
        [SerializeField] protected ParticleSystem ShootEff1;
        [SerializeField] protected ParticleSystem ShootEff2;
        
        [SerializeField] protected GameObject hitEffect;
        [SerializeField] protected GameObject damageEffect;
        
        [SerializeField] private GameObject tracerPrefab;
        [SerializeField] protected GameObject tracerRedPrefab;
        [SerializeField] protected GameObject redWeaponEffect;
        protected bool _isDoubleDamage = false;
        protected bool _isMultiplayerOwner;
                
        
        public void Awake()
        {
            currentClip = clipSize;
            fireRate = baseFireRate;
            reloadTimer = 0f;
            
            playerClass = GetComponentInParent<ThirdPersonShooterController>();
            audioSource = GetComponent<AudioSource>();
            impulseSource = GetComponent<Cinemachine.CinemachineImpulseSource>();
            _isMultiplayerOwner = playerClass.npo.IsOwner;
            _isDoubleDamage = false;
            redWeaponEffect.gameObject.SetActive(false);
        }

        public void Start()
        {
            if (GetMagazineObject() != null) return;
            InstantiateMagazineAtPoint(magazinePoint).ResetWorldScale();
        }

        void Update()
        {
            if (!_isMultiplayerOwner) return;
            
            if (fireRate > 0)
                fireRate -= Time.deltaTime;
            if (isReloading)
            {
                reloadTimer += Time.deltaTime;
                foreach (var panel in reloadPanels)
                {
                    panel.fillAmount = Mathf.Clamp01(reloadTimer / baseReloadTime);
                }
                if (reloadTimer >= baseReloadTime)
                {
                    shotsInBurst = 0;
                    lastShotTime = -Mathf.Infinity;
                    
                    reloadTimer = 0f;
                    currentClip = clipSize;
                    isReloading = false;
                    
                    playerClass.EndReload();
                    playerClass.DisableAbilityButtons();
                    playerClass.UpdateClipSize();
                }
            }
            else
            {
                if (reloadPanels.Count > 0)
                {
                    foreach (var panel in reloadPanels)
                        panel.fillAmount = 0f;
                }
            }
        }

        public void SetStats()
        {
            spreadAngle /= playerClass.npo.playerStats.recoilControl;
            baseReloadTime /= playerClass.npo.playerStats.reloadSpeedMult;
            baseFireRate /= playerClass.npo.playerStats.shootSpeedMult;
            clipSize = Convert.ToInt32(clipSize * playerClass.npo.playerStats.clipSizeMult);
            currentClip = clipSize;
        }

        public bool Reload()
        {
            if (isReloading || currentClip == clipSize) return false;
            reloadTimer = 0f;
            isReloading = true;
            playerClass.StartReload();
            PlayReloadSound();
            return true;
        }

        // ReSharper disable Unity.PerformanceAnalysis
        public void InterruptReload()
        {
            reloadTimer = 0f;
            isReloading = false;
            // playerClass.EndReload();
            playerClass.DeleteMagAtHand();
            if (GetMagazineObject() != null) return;
            InstantiateMagazineAtPoint(magazinePoint).ResetWorldScale();
        }

        public void PlayEffects()
        {
            PlayShootSound();
            ShootEff1.Play();
            ShootEff2.Play();
        }
        
        public virtual void Shoot(Vector3 mouseWorldPosition)
        {
            if (!_isMultiplayerOwner) return;

            if (fireRate <= 0.0f && currentClip > 0)
            {
                Vector3 origin = bulletSpawnPoint.position;
                Vector3 aimDir = (mouseWorldPosition - origin).normalized;
               
                if (Time.time - lastShotTime > baseFireRate + spreadResetDelay)
                {
                    shotsInBurst = 0;
                }

                // Учитываем новый выстрел
                shotsInBurst++;

                // Получаем текущий разброс
                float currentSpread = GetCurrentSpread();

                Vector3 spreadDir = ApplySpread(aimDir, currentSpread);

                // Запоминаем время выстрела
                lastShotTime = Time.time;

                // HITSCAN
                if (Physics.Raycast(origin, spreadDir, out RaycastHit hit, 200f, hitMask))
                {
                    if (hit.collider.GetComponentInParent<NetworkPlayerObj>() == playerClass.npo)
                        return;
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
                    
                    playerClass.npo.SpawnHitEffectRpc(hit.point, hit.normal,
                        (damagable != null && damagable.GetSex() != IDamagable.Sex.Tech));
                } 
                playerClass.npo.SpawnTracerRpc(origin, spreadDir);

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
        
        public void ApplyPermanentUpgrades(int weaponLevel)
        {
            Debug.Log(this.name + ": ApplyPermanentUpgrades. Weapon Level: " + weaponLevel);
            var stats = WeaponStatsCalculator.GetStats(this, weaponLevel);
            damage =  stats.damage;
            baseFireRate = stats.fireRate;
            clipSize = stats.clipSize;
        }
        
        protected Vector3 ApplySpread(Vector3 direction, float maxAngle)
        {
            // Генерация случайного отклонения в пределах maxAngle
            Quaternion randomRotation = Quaternion.Euler(
                Random.Range(-maxAngle, maxAngle),
                Random.Range(-maxAngle, maxAngle),
                Random.Range(-maxAngle, maxAngle)
            );

            return randomRotation * direction;
        }

        protected float GetCurrentSpread()
        {
            if (shotsToMaxSpread <= 1)
                return spreadAngle;

            float progress = (shotsInBurst - 1f) / (shotsToMaxSpread - 1f);

            return spreadAngle * Mathf.Clamp01(progress);
        }
        
        public void SpawnTracer(Vector3 origin, Vector3 dir)
        {
            Vector3 endPoint;

            if (Physics.Raycast(origin, dir, out RaycastHit hit, 200f))
            {
                endPoint = hit.point;
            }
            else
            {
                endPoint = origin + dir * 200f;
            }
            
            GameObject tracerPf = tracerPrefab;
            if (_isDoubleDamage)
                tracerPf = tracerRedPrefab;
            
            GameObject tracer = Instantiate(
                tracerPf,
                origin,
                Quaternion.identity
            );
            float speed = Random.Range(280f, 440f);

            tracer.GetComponent<BulletTracer>()
                .Init(endPoint, speed);
        }
        
        public void SpawnHitEffect(Vector3 pos, Vector3 normal, bool isDamagable)
        {
            var obj = Instantiate(isDamagable ? damageEffect : hitEffect, pos, Quaternion.LookRotation(normal));
            Destroy(obj, 1f);
        }

        public WeaponMagazine InstantiateMagazineAtPoint(Transform point = null)
        {
            if (GetMagazineObject() != null) return GetMagazineObject();
            
            if (point == null)
                point = magazinePoint.transform;
            
            GameObject m = Instantiate(magazinePrefab, point, false);
            
            var mag = m.GetComponent<WeaponMagazine>();
            mag.DisablePhysics();
            
            return mag;
        }

        public void StartDoubleDamage()
        {
            _isDoubleDamage = true;
            redWeaponEffect.gameObject.SetActive(true);
        }

        public void StopDoubleDamage()
        {
            _isDoubleDamage = false;
            redWeaponEffect.gameObject.SetActive(false);
        }
        
        public float GetBaseDamage() => damage;
        public float GetBaseFireRate() => baseFireRate;
        public int GetBaseClipSize() => clipSize;
        
        public int GetClipSize()
        {
            return clipSize;
        }

        public int GetCurrentClip()
        {
            return currentClip;
        }

        public bool IsReloading()
        {
            return isReloading;
        }

        public void SetReloadPanel(List<Image> panels)
        {
            reloadPanels = panels;
        }

        public Image GetReloadPanel()
        {
            return reloadPanels[0];
        }
        
        protected void PlayShootSound()
        {
            if (ShootSounds.Count == 0)
            {
                return;
            }

            int index = Random.Range(0, ShootSounds.Count);
            audioSource.PlayOneShot(ShootSounds[index]);
        }

        protected void PlayReloadSound()
        {
            playerClass.PlayReloadSound(0);
        }

        public int GetGunAnimationIndex()
        {
            return AnimationIndex;
        }

        public GameObject GetGameObject()
        {
            return this.gameObject;
        }
        
        public GameObject GetBulletPrefab()
        {
            return bulletPrefab;
        }

        public Transform GetBulletSpawnPosition()
        {
            return bulletSpawnPoint;
        }
        
        public float GetReloadTime()
        {
            return baseReloadTime;
        }

        public bool HasScope()
        {
            return hasScope;
        }

        public WeaponMagazine GetMagazineObject()
        {
            return GetComponentInChildren<WeaponMagazine>();
        }

}
}