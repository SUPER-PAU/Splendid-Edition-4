using System.Collections;
using System.Collections.Generic;
using StarterAssets;
using TMPro;
using UnityEngine;
using Unity.Netcode;
using UnityEngine.Serialization;
using Weapons;

public class NetworkPlayerObj : NetworkBehaviour
{
    public NetworkVariable<int> weaponIndex = new NetworkVariable<int>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner
        );
    
    public ThirdPersonController  thirdPersonController;
    public ThirdPersonShooterController shooterController;
    public PlayerManager LinkedPlayerManager;
    public PlayerStats playerStats;
    public PlayerHealth playerHealth;
    public AbilityController abilityController;

    [Header("Effects")]
    public ParticleSystem damageBoostParticles;
    public ParticleSystem healParticles;
    public ParticleSystem energyParticles;
    public ParticleSystem speedParticles;

    [Header("Visibility Game Objects")]
    public List<GameObject> visibilityObjects;
    
    public bool isActive = false;

    
    public override void OnNetworkSpawn()
    {
        playerStats = GetComponent<PlayerStats>();
        playerHealth =  GetComponent<PlayerHealth>();
        abilityController = GetComponent<AbilityController>();
        shooterController = GetComponentInChildren<ThirdPersonShooterController>();
        thirdPersonController  = GetComponentInChildren<ThirdPersonController>();
        weaponIndex.OnValueChanged += (prev, next) => shooterController.OnWeaponChanged();
        
        if (IsOwner)
        {
            GetComponent<BossUIManager>().Init();
            StartCoroutine(ActivateInSeconds(GameModeManager.Instance.LevelLoadingTime));
        }

        StartCoroutine(InitializePlayer());
    }
    
    private IEnumerator InitializePlayer()
    {
        float timeout = 15f;
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            var managers = FindObjectsByType<PlayerManager>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None
            );

            foreach (var pm in managers)
            {
                if (pm.OwnerClientId == OwnerClientId &&
                    pm.IsSpawned &&
                    pm.PlayerEquipment != null &&
                    pm.PlayerEquipment.initialized.Value)
                {
                    LinkedPlayerManager = pm;
                    break;
                }
            }

            if (LinkedPlayerManager != null)
                break;

            elapsed += Time.deltaTime;
            yield return null;
        }

        if (LinkedPlayerManager == null)
        {
            Debug.LogError(
                $"[NetworkPlayerObj] PlayerManager not found for {OwnerClientId}"
            );

            yield break;
        }

        Debug.Log(
            $"[NetworkPlayerObj] Linked PlayerManager for {OwnerClientId}"
        );

        playerStats.maxHealth = SkinsDatabase.Instance.skins[LinkedPlayerManager.skinId.Value].baseHealth;
        playerStats.maxEnergy = SkinsDatabase.Instance.skins[LinkedPlayerManager.skinId.Value].baseEnergy;
        
        LinkedPlayerManager.PlayerEquipment.ApplyAllUpgrades(playerStats);
        
        abilityController.Init();
        shooterController.Init();
    }

    [Rpc(SendTo.Everyone)]
    public void SetPlayerVisibilityRpc(bool visibility)
    {
        foreach (var go in visibilityObjects)
        {
            go.SetActive(visibility);
        }
        shooterController.GetComponent<Animator>().enabled = visibility;
    }
    
    private IEnumerator ActivateInSeconds(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        isActive = true;
    }
    
    public bool IsClientOwner()
    {
        return IsOwner;
    }

    [Rpc(SendTo.Everyone)]
    public void PlayWeaponShootEffectsRpc()
    {
        shooterController.CurrentGun.PlayEffects();
    }

    public float ApplyAllDamageStats(float startDmg, float weakPointMult, IDamagable.Sex sex)
    {
        float totalDamage = (startDmg + playerStats.damageIncrease) * playerStats.damageMultiplier;

        if (playerStats.weapOnDamageMult > 1f)
        {
            totalDamage *= playerStats.weapOnDamageMult;
            playerHealth.TakeDamageRpc(2f);
        }
        if (thirdPersonController.IsMoving())
            totalDamage *= playerStats.weapOnMoveMult;
        else
            totalDamage *= playerStats.weapOnStillMult;
        
        float sexBonus = sex == IDamagable.Sex.Male ? 
            playerStats.feminoMatriarkhatMult : playerStats.feminoStrategyMult;
        totalDamage = totalDamage * weakPointMult * sexBonus;
        
        return totalDamage;
    }
    
    [ServerRpc]
    public void ReportHitServerRpc(ulong targetId, float damage = 10f, ServerRpcParams rpcParams = default)
    {
        // Проверяем, существует ли цель
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(
                targetId, out NetworkObject target))
            return;

        IDamagable damagable = target.GetComponentInChildren<IDamagable>();
        if (damagable == null || !damagable.IsAlive())
            return;
        // Проверяем стрелка
        NetworkObject shooterObj =
            NetworkManager.Singleton.ConnectedClients[rpcParams.Receive.SenderClientId].PlayerObject;
        if (shooterObj == null)
            return;
        // Наносим урон
        bool isDead = damagable.TakeDamage(damage);
        // OnHit Effects
        shooterObj.GetComponent<NetworkPlayerObj>()
            .OnEnemyHitClientRpc(targetId, damage, isDead);
    }
    
    public void ApplyHit(ulong targetId, float damage)
    {
        if (!NetworkManager.Singleton.SpawnManager.SpawnedObjects.TryGetValue(
                targetId, out NetworkObject target))
            return;

        IDamagable damagable = target.GetComponentInChildren<IDamagable>();
        if (damagable == null || !damagable.IsAlive())
            return;

        bool isDead = damagable.TakeDamage(damage);

        // вызываем эффект у владельца
        OnEnemyHitClientRpc(targetId, damage, isDead);
    }

    
    [Rpc(SendTo.Owner)]
    public void OnEnemyHitClientRpc(ulong targetId, float damage, bool isDead)
    {
        if (IsOwner)
        {
            shooterController.DoHitMark(isDead);
            shooterController.SpawnDamage(damage);
            
            shooterController.ShowEnemyHealthBar(targetId);
        }

        if (playerStats.energyOnHit > 0f)
            abilityController.GainEnergyRpc(playerStats.energyOnHit);
        if (playerStats.healOnHit > 0f)
            playerHealth.HealServerRpc(playerStats.healOnHit);
        
        if (isDead)
        {
            CurrentLocationManager.Instance.enemiesKilled += 1;
            if (playerStats.healthRegenOnKill > 0f)
                playerHealth.HealServerRpc(playerStats.healthRegenOnKill);
            if (playerStats.energyRegenOnKill > 0f)
                abilityController.GainEnergyRpc(playerStats.energyRegenOnKill);
        }
    }

    [Rpc(SendTo.Everyone)]
    public void SpawnHitEffectRpc(Vector3 pos, Vector3 normal, bool isDamagable)
    {
        shooterController.CurrentGun.SpawnHitEffect(pos, normal, isDamagable);
    }

    [Rpc(SendTo.Everyone)]
    public void SpawnTracerRpc(Vector3 origin, Vector3 dir)
    {
        shooterController.CurrentGun.SpawnTracer(origin, dir);
    }
    
    // ========================================= ABILITY =========================================
    [ServerRpc]
    public void GrenadeServerRpc(Vector3 pos, Vector3 dir, float damage, float rangeMult)
    {
        GameObject grenade = Instantiate(
            shooterController.abilityInstances[0].GetBulletPrefab(), 
            pos, 
            Quaternion.LookRotation(dir)
        );
        
        GrenadeProjectile bp = grenade.GetComponent<GrenadeProjectile>();
        bp.SetDamage(damage * playerStats.abilityDamageMultiplier);
        bp.SetRangeMult(rangeMult);
        if (shooterController != null)
            bp.SetOwner(this);
        
        grenade.GetComponent<NetworkObject>().Spawn(true);
    }
    
    
    [Rpc(SendTo.Everyone)]
    public void PlayDamageBoostParticlesRpc()
    {
        if (damageBoostParticles != null)
            damageBoostParticles.Play();
    }
    
    [Rpc(SendTo.Everyone)]
    public void PlayHealParticlesRpc()
    {
        if (healParticles != null)
            healParticles.Play();
    }
    
    [Rpc(SendTo.Everyone)]
    public void PlayEnergyParticlesRpc()
    {
        if (energyParticles != null)
            energyParticles.Play();
    }
    
    [Rpc(SendTo.Everyone)]
    public void PlaySpeedParticlesRpc()
    {
        if (speedParticles != null)
            speedParticles.Play();
    }
    
    [Rpc(SendTo.Everyone)]
    public void StopSpeedParticlesRpc()
    {
        if (speedParticles != null)
            speedParticles.Stop();
    }
}
