using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using TMPro;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;

public class PlayerHealth : NetworkBehaviour
{
    public NetworkVariable<float> health = new NetworkVariable<float>(200);
    public NetworkVariable<float> maxHealth = new NetworkVariable<float>(100f, NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner);
    public NetworkVariable<bool> isAlive = new NetworkVariable<bool>(true);
    
    private CinemachineImpulseSource impulseSource;
    
    [Header("UI")]
    public List<TMP_Text> healthText;
    public Image HealthBar;
    public Image DamageScreenEffect;

    private Coroutine damageFadeRoutine;
    public AllyUIManager allyUIManager;
    
    public PlayerStats playerStats;
    public NetworkPlayerObj networkPlayerObj;
    
    [Header("Revive")]
    public float reviveDuration = 8f;
    public float reviveDistance = 2f;
    
    public override void OnNetworkSpawn()
    {
        if (allyUIManager == null) allyUIManager = GetComponent<AllyUIManager>();
        if (networkPlayerObj == null) networkPlayerObj = GetComponent<NetworkPlayerObj>();
        if (!IsOwner) return;
        
        maxHealth.Value = playerStats.maxHealth;
        
        UpdateHealthUI();
        
        RegisterPlayerClientRpc(OwnerClientId, PlayerManager.Local.PlayerName.Value.ToString(), health.Value, maxHealth.Value,
            100, 100);
        
        health.OnValueChanged += (oldVal, newVal) =>
        {
            UpdatePlayerHpClientRpc(OwnerClientId, newVal, maxHealth.Value);
            UpdateHealthUI();
        };
        
    }
    
    public override void OnNetworkDespawn()
    {
        if (IsServer)
        {
            RemovePlayerClientRpc(OwnerClientId);
            health.Value = playerStats.maxHealth;
        }
    }

    void Awake()
    {
        playerStats = GetComponent<PlayerStats>();
        allyUIManager = GetComponent<AllyUIManager>();
        Color c = DamageScreenEffect.color;
        c.a = 0f;
        DamageScreenEffect.color = c;
        
        impulseSource = GetComponentInChildren<CinemachineImpulseSource>();
    }

    [Rpc(SendTo.Server)]
    public void HealServerRpc(float amount) => Heal(amount);
    
    public void Heal(float delta)
    {
        if (!IsServer) return;
        if (delta <= 0) return;
        if (!isAlive.Value) return;

        delta *= playerStats.allHealthRegenMult;
        
        health.Value = Mathf.Min(health.Value + delta, playerStats.maxHealth);
        if (!networkPlayerObj.healParticles.isPlaying)
            networkPlayerObj.PlayHealParticlesRpc();
    }

    [Rpc(SendTo.Server)]
    public void TakeDamageRpc(float amount)
    {
        TakeDamage(amount);
    }
    
    public bool TakeDamage(float damage)
    {
        if (!IsServer) return false;
        if (!isAlive.Value || CurrentLocationManager.Instance.playingCutscene) return false;
        
        // apply damage increase per level
        damage *= (1 + (0.02f * Mathf.Max(GameModeManager.Instance.currentLevel.Value, 0)));
        
        // apply damage resistance
        damage *= playerStats.damageReductionMultiplier;
        
        health.Value -= Mathf.Round(damage);
        
        if (health.Value <= 0)
        {
            // Revive Ability
            if (playerStats.reviveTimes >= 1)
            {
                playerStats.reviveTimes--;
                Heal(150f);
                networkPlayerObj.abilityController.GainEnergyRpc(100f);
            }
            else
                Die();
        }
        PlayDamageEffectRpc();
        return !isAlive.Value;
    }

    private void Die()
    {
        if (!IsServer) return;
        if (!isAlive.Value) return;
        
        isAlive.Value = false;
        health.Value = 0;
        
        CurrentLocationManager.Instance.OnPlayerDeath(networkPlayerObj);
        ActivateSpectatorRpc();
        DieRpc();
    }

    [Rpc(SendTo.Everyone)]
    public void DieRpc()
    {
        CharacterController cc = GetComponentInChildren<CharacterController>();
        cc.enabled = false;
        Animator animator = GetComponentInChildren<Animator>();
        animator.enabled = false;
        RagdollController ragdoll = GetComponentInChildren<RagdollController>();
        ragdoll.Activate();
        ThirdPersonShooterController shooterController = GetComponentInChildren<ThirdPersonShooterController>();
        shooterController.StopGunGrip();
    }
    
    [Rpc(SendTo.Owner)]
    private void ActivateSpectatorRpc()
    {
        var spectator = GetComponent<SpectatorController>();
        if (spectator != null)
        {
            spectator.ActivateSpectator();
        }
    }
    
    // ========================================= REVIVE =============================================
    [Rpc(SendTo.Server)]
    public void RequestReviveServerRpc()
    {
        Debug.Log("Requesting revive server");
        if (isAlive.Value) return;
        
        Revive();
    }
    
    private IEnumerator ServerReviveRoutine(NetworkObject reviver)
    {
        float timer = 0f;

        while (timer < (reviveDuration / playerStats.interactSpeedMultiplier))
        {
            if (reviver == null) yield break;

            float distance = Vector3.Distance(
                reviver.transform.position,
                networkPlayerObj.shooterController.transform.position
            );

            if (distance > reviveDistance)
                yield break;

            timer += Time.deltaTime;
            yield return null;
        }

        Revive();
    }
    
    private void Revive()
    {
        if (!IsServer) return;

        isAlive.Value = true;
        health.Value = Mathf.Min(50f, playerStats.maxHealth);

        CurrentLocationManager.Instance.RegisterRevivedPlayer(
            GetComponent<NetworkObject>().OwnerClientId
        );

        ReviveClientRpc();
    }
    
    [Rpc(SendTo.Everyone)]
    private void ReviveClientRpc()
    {
        // Включаем контроллер
        CharacterController cc = GetComponentInChildren<CharacterController>();
        cc.enabled = true;

        Animator animator = GetComponentInChildren<Animator>();
        animator.enabled = true;

        RagdollController ragdoll = GetComponentInChildren<RagdollController>();
        ragdoll.Deactivate();
        ragdoll.SetColliders(false);
        
        networkPlayerObj.shooterController.EnableGunGrip();

        // Отключаем spectator если это владелец
        if (IsOwner)
        {
            var spectator = GetComponent<SpectatorController>();
            if (spectator != null)
                spectator.DisableSpectator();
        }
    }
    
    [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
    private void PlayDamageEffectRpc()
    {
        HintManager.Instance.ShowHint(HintManager.HintType.UseAbility);
        
        impulseSource.GenerateImpulse();
        
        if (damageFadeRoutine != null)
            StopCoroutine(damageFadeRoutine);

        damageFadeRoutine = StartCoroutine(DamageFade());
    }

    public bool IsAlive()
    {
        return isAlive.Value;
    }
    
    // ---------------------------------------------------
    // DAMAGE FADE EFFECT
    // ---------------------------------------------------
    private IEnumerator DamageFade()
    {
        DamageScreenEffect.gameObject.SetActive(true);
        Color c = DamageScreenEffect.color;

        // Ставим сильный эффект
        c.a = 0.3f;
        DamageScreenEffect.color = c;

        // Быстро гасим
        for (float t = 0; t < 0.4f; t += Time.deltaTime)
        {
            c.a = Mathf.Lerp(0.3f, 0, t / 0.4f);
            DamageScreenEffect.color = c;
            yield return null;
        }

        c.a = 0;
        DamageScreenEffect.color = c;
        DamageScreenEffect.gameObject.SetActive(false);
    }


    // ---------------------------------------------------
    // UPDATE LOCAL UI HP
    // ---------------------------------------------------
    private void UpdateHealthUI()
    {
        if (HealthBar != null)
        {
            HealthBar.fillAmount = health.Value / playerStats.maxHealth;
        }

        if (healthText != null)
        {
            foreach (var txt in healthText)
            {
                txt.text = $"{Mathf.Round(health.Value)}/{playerStats.maxHealth}";
            }
        }
    }
    
    // ----------------------------------------------------
    // UPDATE RPC UI
    // ----------------------------------------------------
    [Rpc(SendTo.Everyone)]
    public void RegisterPlayerClientRpc(ulong playerId, string playerName, float hp, float maxHp, float energy, float maxEnergy)
    {
        if (IsOwner) return;
        StartCoroutine(WaitForAllyUIManager(playerId, playerName, hp, maxHp, energy, maxEnergy));
    }
    
    private IEnumerator WaitForAllyUIManager(ulong playerId, string playerName, float hp, float maxHp, float energy, float maxEnergy)
    {
        while (AllyUIManager.Instance == null)
            yield return null;
        
        AllyUIManager.Instance.SpawnBar(playerId, playerName, hp, maxHp, energy, maxEnergy);
    }

    [Rpc(SendTo.Everyone)]
    public void UpdatePlayerHpClientRpc(ulong playerId, float hp, float maxHp)
    {
        if (IsOwner)
            return;
        if (AllyUIManager.Instance == null) return;
        AllyUIManager.Instance.UpdateHpBar(playerId, hp, maxHp);
    }

    [Rpc(SendTo.Everyone)]
    public void RemovePlayerClientRpc(ulong playerId)
    {
        if (AllyUIManager.Instance == null) return;
        AllyUIManager.Instance.RemoveBar(playerId);
    }

    public void ResetHealthToMax()
    {
        if (!IsServer) return;
        health.Value = playerStats.maxHealth;
    }
}