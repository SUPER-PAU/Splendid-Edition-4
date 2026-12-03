using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;

public class AbilityController : NetworkBehaviour
{
    private NetworkPlayerObj _npo;
    private PlayerHealth _playerHealth;
    private PlayerStats _playerStats;

    public NetworkVariable<float> energy = new NetworkVariable<float>(100f, NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner);
    public NetworkVariable<float> maxEnergy = new NetworkVariable<float>(100f, NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner);
    
    [SerializeField] private Image energyBar;
    [SerializeField] private List<TMP_Text> energyText;
    
    private List<AbilityData> _abilities;
    private List<float> _abilityCosts = new List<float>() {1f, 2f, 3f};
    
    private bool canUseAbility = true;
    
    [SerializeField] private List<Image> abilityIcons;
    [SerializeField] private List<Image> abilityBackgrounds;
    [SerializeField] private List<TMP_Text> abilityCostsTexts;
    
    [Header("Ability Prefabs")]
    public GameObject turretPrefab;
    public GameObject healingTurretPrefab;
    public float turretSpawnDistance = 1.5f;
    
    [Header("Zapper")] 
    public GameObject shockChainPrefab;
    [SerializeField] private AudioClip energizeSound;
    
    [SerializeField] private GameObject shockwavePrefab;
    
    [SerializeField] private float shockwaveBaseRadius = 2f;
    [SerializeField] private float shockwaveRadiusPerEnergy = 0.3f;

    [SerializeField] private float shockwaveBaseDamage = 20f;
    [SerializeField] private float shockwaveDamagePerEnergy = 1.2f;

    [SerializeField] private float shockwaveSpeed = 10f;

    [SerializeField] private float shockwaveAllyEnergyPercent = 0.5f;
    
    [Header("Dash Attack")]
    public GameObject clawJumpAttackPrefab;
    public GameObject clawAttackPrefab;
    public float clawJumpDistance = 1.5f;
    
    
    [Header("Speed Aura")]
    public float speedAuraRadius = 20f;
    public float speedAuraDuration = 20f;
    public float speedBonus = 0.5f;
    public float shootSpeedBonus = 0.5f;

    private int speedCoroutineAmount = 0;
    

    void Awake()
    {
        _npo = GetComponent<NetworkPlayerObj>();
        _playerHealth = GetComponent<PlayerHealth>();
        _playerStats =  GetComponent<PlayerStats>();
    }

    public override void OnNetworkSpawn()
    {
        if (!IsOwner) return;
        energy.OnValueChanged += (oldVal, newVal) =>
        {
            UpdatePlayerEnergyBarClientRpc(OwnerClientId, newVal, maxEnergy.Value);
            UpdateAbilityUI();
        };
    }
    
    public void Init()
    {
        if (!IsOwner) return;
        var skin = SkinsDatabase.Instance.skins[PlayerManager.Local.skinId.Value];
        _abilities = skin.abilities;

        for (int i = 0; i < _abilities.Count; i++)
        {
            _abilityCosts[i] = Mathf.Round(_abilities[i].abilityCost / _playerStats.abilityCostReduction);
            abilityCostsTexts[i].text = _abilityCosts[i].ToString();
            abilityIcons[i].sprite = _abilities[i].icon;
        }
        
        maxEnergy.Value = _playerStats.maxEnergy;
        energy.Value = maxEnergy.Value;
        UpdateAbilityUI();
    }

    public bool UseAbility(int  abilityIndex)
    {
        AbilityData.AbilityType abilityType = _abilities[abilityIndex].type;
        
        if (_abilityCosts[abilityIndex] > energy.Value || !canUseAbility) return false;
        energy.Value -= _abilityCosts[abilityIndex];
        
        switch (abilityType)
        {
            case AbilityData.AbilityType.ConstantHeal:
                _npo.shooterController.StartAbilityAnimation(5, 4);
                break;
            case AbilityData.AbilityType.GrenadeThrow:
                _npo.shooterController.StartAbilityAnimation(1);
                break;
            case AbilityData.AbilityType.DoubleDamage:
                _npo.shooterController.StartAbilityAnimation(6, _npo.shooterController.CurrentGun.GetGunAnimationIndex(), showWeapon: true);
                DamageBoostAbilityRpc();
                break;
            
            case AbilityData.AbilityType.HealingDrone:
                SpawnHealingTurret();
                _npo.shooterController.StopAbilityUse();
                break;
            case AbilityData.AbilityType.TurretDrone:
                SpawnTurret();
                _npo.shooterController.StopAbilityUse();
                break;
            
            case AbilityData.AbilityType.InstantHeal:
                HealAbilityRpc(40);
                _npo.shooterController.StopAbilityUse();
                break;
            
            case AbilityData.AbilityType.ClawJumpAttack:
                _npo.shooterController.StartAbilityAnimation(2, 5);
                break;
            
            case AbilityData.AbilityType.ClawAttack:
                _npo.shooterController.StartAbilityAnimation(3, 5);
                break;
            case AbilityData.AbilityType.SpeedBoost:
                _npo.shooterController.StartAbilityAnimation(4, 4);
                break;
            
            case AbilityData.AbilityType.EnergyRegen:
                _npo.shooterController.StartAbilityAnimation(7, 4);
                break;
            case AbilityData.AbilityType.Zap:
                _npo.shooterController.StartAbilityAnimation(8, 4);
                break;
            case AbilityData.AbilityType.ZapExplosion:
                _npo.shooterController.StartAbilityAnimation(9, 5);
                break;
        }
        
        return true;
    }

    public void EnergyRegenAbility()
    {
        if (!IsOwner) return;
        StartCoroutine(EnergyRegenAbilityCoroutine());
    }

    private IEnumerator EnergyRegenAbilityCoroutine()
    {
        _npo.shooterController.GetComponent<AudioSource>().PlayOneShot(energizeSound);
        SetElectricityParticlesRpc(true);
        canUseAbility = false;
        UpdateAbilityUI();
        while (energy.Value < maxEnergy.Value)
        {
            yield return new WaitForSeconds(1f);

            if (energy.Value >= maxEnergy.Value)
                break;

            GainEnergyRpc(7f * Mathf.Max((
                _playerStats.abilityDurationMultiplier
                + _playerStats.allEnergyRegenMult
                + _playerStats.abilityDamageMultiplier
                + _playerStats.abilityCostReduction
                - 3), 1f));
        }
        SetElectricityParticlesRpc(false);
        canUseAbility = true;
        UpdateAbilityUI();
    }

    [Rpc(SendTo.Everyone)]
    private void SetElectricityParticlesRpc(bool enable)
    {
        if (enable) _npo.shooterController.PlayElectricityParticles();
        else _npo.shooterController.StopElectricityParticles();
    }
    
    public void ShockChainAbility(Vector3 mouseWorldPosition)
    {
        _npo.shooterController.GetComponent<AudioSource>().PlayOneShot(energizeSound);
        if (!IsOwner)
            return;

        Vector3 spawnPosition =
            _npo.shooterController.transform.position +
            _npo.shooterController.transform.forward +
            new Vector3(0f, 1f, 0f);

        Vector3 direction =
            (mouseWorldPosition - spawnPosition).normalized;

        ShockChainServerRpc(
            spawnPosition,
            direction,
            mouseWorldPosition,
            60f * _playerStats.abilityDamageMultiplier,
            _playerStats.abilityRangeMultiplier,
            _playerStats.abilityDurationMultiplier
        );
    }
    
    [Rpc(SendTo.Server)]
    private void ShockChainServerRpc(
        Vector3 position,
        Vector3 direction,
        Vector3 mouseWorldPosition,
        float damage,
        float rangeMultiplier,
        float durationMultiplier)
    {
        GameObject obj =
            Instantiate(
                shockChainPrefab,
                position,
                Quaternion.LookRotation(direction)
            );

        NetworkObject networkObject =
            obj.GetComponent<NetworkObject>();

        networkObject.Spawn(true);

        ShockChainProjectile chain =
            obj.GetComponent<ShockChainProjectile>();

        chain.Init(_npo, damage, rangeMultiplier, durationMultiplier);
        chain.StartChain(position, direction, mouseWorldPosition);
    }
    
    public void ShockwaveAbility()
    {
        if (!IsOwner)
            return;

        float spentEnergy = energy.Value;

        if (spentEnergy <= 0f)
            return;

        energy.Value = 0f;
        UpdateAbilityUI();

        Vector3 spawnPosition =
            _npo.shooterController.transform.position + new Vector3(0f, 1f, 0f);

        float radius =
            shockwaveBaseRadius +
            spentEnergy * shockwaveRadiusPerEnergy
                        * _playerStats.abilityRangeMultiplier
                        * _playerStats.abilityDurationMultiplier;

        float damage =
            shockwaveBaseDamage +
            spentEnergy * shockwaveDamagePerEnergy
                        * _playerStats.abilityDamageMultiplier;

        float allyEnergy =
            spentEnergy * shockwaveAllyEnergyPercent
                        * _playerStats.abilityDamageMultiplier
                        * _playerStats.abilityCostReduction;

        ShockwaveServerRpc(
            spawnPosition,
            radius,
            damage,
            shockwaveSpeed,
            allyEnergy
        );
    }
    
    [Rpc(SendTo.Server)]
    private void ShockwaveServerRpc(
        Vector3 position,
        float radius,
        float damage,
        float speed,
        float allyEnergy)
    {
        GameObject obj = Instantiate(
            shockwavePrefab,
            position,
            Quaternion.identity
        );

        NetworkObject networkObject =
            obj.GetComponent<NetworkObject>();

        networkObject.Spawn(true);

        ShockwaveAbility shockwave =
            obj.GetComponent<ShockwaveAbility>();

        shockwave.Init(
            _npo,
            radius,
            damage,
            speed,
            allyEnergy
        );
    }
    
    public void SpawnHealingTurret()
    {
        if (!IsOwner) return;

        Vector3 spawnPos = _npo.shooterController.transform.position + _npo.shooterController.transform.forward * turretSpawnDistance;

        SpawnHealingTurretServerRpc(spawnPos, _playerStats.abilityDamageMultiplier, 
            _playerStats.abilityRangeMultiplier, _playerStats.abilityDurationMultiplier);
    }
    
    [Rpc(SendTo.Server)]
    void SpawnHealingTurretServerRpc(Vector3 position, float healBoost, float radiusBoost, float lifetimeBoost)
    {
        GameObject turret = Instantiate(healingTurretPrefab, position, Quaternion.identity);

        var netObj = turret.GetComponent<NetworkObject>();
        netObj.Spawn(true);
        
        netObj.GetComponent<HealingTurret>().Init(healBoost, radiusBoost, lifetimeBoost);
    }
    
    
    public void SpawnTurret()
    {
        if (!IsOwner) return;

        Vector3 spawnPos = _npo.shooterController.transform.position + _npo.shooterController.transform.forward * turretSpawnDistance;

        SpawnTurretServerRpc(spawnPos, _playerStats.abilityDamageMultiplier, 
            _playerStats.abilityRangeMultiplier, _playerStats.abilityDurationMultiplier);
    }
    
    [Rpc(SendTo.Server)]
    void SpawnTurretServerRpc(Vector3 position, float damageBoost, float radiusBoost, float lifetimeBoost)
    {
        GameObject turret = Instantiate(turretPrefab, position, Quaternion.identity);

        var netObj = turret.GetComponent<NetworkObject>();
        netObj.Spawn(true);

        turret.GetComponent<PlayerAutoTurret>().Init(_npo, damageBoost, radiusBoost, lifetimeBoost);
    }
    
    [Rpc(SendTo.Everyone)]
    public void DamageBoostAbilityRpc()
    {
        StartCoroutine(DamageBoostCoroutine());
    }
    
    private IEnumerator DamageBoostCoroutine()
    {
        yield return new WaitForSeconds(.4f);
        StartDoubleDamageEffectsRpc();
        float addedMult = (1f * _npo.playerStats.abilityDamageMultiplier);
        _npo.playerStats.damageMultiplier += addedMult;

        yield return new WaitForSeconds(12f * _npo.playerStats.abilityDurationMultiplier);

        _npo.playerStats.damageMultiplier -= addedMult;
        StopDoubleDamageEffectsRpc();
    }

    [Rpc(SendTo.Everyone)]
    private void StartDoubleDamageEffectsRpc()
    {
        foreach (var weapon in _npo.shooterController.gunInstances)
        {
            weapon.StartDoubleDamage();
        }
    }
    
    [Rpc(SendTo.Everyone)]
    private void StopDoubleDamageEffectsRpc()
    {
        foreach (var weapon in _npo.shooterController.gunInstances)
        {
            weapon.StopDoubleDamage();
        }
    }
    
    [Rpc(SendTo.Server)]
    public void HealAbilityContiniousRpc()
    {
        StartCoroutine(HealOverTimeCoroutine(250f * _npo.playerStats.abilityDamageMultiplier * _npo.playerStats.abilityDurationMultiplier,
            10f * _npo.playerStats.abilityDurationMultiplier));
    }

    [Rpc(SendTo.Server)]
    public void HealAbilityRpc(float amount)
    {
        _playerHealth.Heal(amount * _npo.playerStats.abilityDamageMultiplier);
    }
    
    private IEnumerator HealOverTimeCoroutine(float totalHeal, float duration)
    {
        float healed = 0f;
        float healPerSecond = totalHeal / duration;

        while (healed < totalHeal)
        {
            float delta = healPerSecond * Time.deltaTime;
            if (healed + delta > totalHeal)
                delta = totalHeal - healed + 2f;
            healed += delta;
            _playerHealth.Heal(delta);

            yield return null;
        }
    }
    
    private void UpdateAbilityUI(float oldHealth = 0f, float newHealth = 0f)
    {
        if (!IsOwner) return;
        
        energyBar.fillAmount = Mathf.Round(energy.Value) / Mathf.Round(maxEnergy.Value);
        foreach (var txt in energyText)
        {
            txt.text = $"{Mathf.Round(energy.Value)}/{Mathf.Round(maxEnergy.Value)}";
        }

        if (!canUseAbility)
        {
            for (int i = 0; i < _abilityCosts.Count; i++)
            {
                abilityIcons[i].color = Color.gray;
                abilityBackgrounds[i].color = Color.gray;
            }
            return;
        }

        for (int i = 0; i < _abilityCosts.Count; i++)
        {
            abilityIcons[i].color = energy.Value >= _abilityCosts[i] ? Color.white : Color.gray;
            abilityBackgrounds[i].color = energy.Value >= _abilityCosts[i] ? Color.white : Color.gray;
        }
    }
    
    [Rpc(SendTo.Owner)]
    public void GainEnergyRpc(float amount)
    {
        if (amount <= 0) return;
        amount = Mathf.Round(amount * _playerStats.allEnergyRegenMult);
        _npo.PlayEnergyParticlesRpc();
        energy.Value = Mathf.Min(energy.Value + amount, maxEnergy.Value);
        UpdateAbilityUI();
    }
    
    
    [Rpc(SendTo.Server)]
    public void SpawnJumpClawAttackServerRpc(Vector3 pos, int attackId = 0)
    {
        GameObject prefab = attackId == 0 ? clawJumpAttackPrefab : clawAttackPrefab;
        GameObject attack = Instantiate(
            prefab,
            pos,
            Quaternion.identity
        );

        var expl = attack.GetComponent<Explosion>();
        expl.SetOwner(_npo);
        expl.SetDamage(expl.baseDamage * _playerStats.abilityDamageMultiplier);
        expl.SetRange(_playerStats.abilityRangeMultiplier);
        attack.GetComponent<NetworkObject>().Spawn(true);
    }
    
    [Rpc(SendTo.Server)]
    public void SpeedAuraAbilityRpc()
    {
        StartCoroutine(SpeedAuraCoroutine());
    }
    
    private IEnumerator SpeedAuraCoroutine()
    {
        List<NetworkPlayerObj> affectedPlayers = new List<NetworkPlayerObj>();
        foreach (var player in CurrentLocationManager.Instance.AlivePlayersTransforms)
        {
            float dist = Vector3.Distance(_npo.shooterController.transform.position, player.position);

            if (dist <= speedAuraRadius * _npo.playerStats.abilityRangeMultiplier)
            {
                var allyNpo = player.GetComponentInParent<NetworkPlayerObj>();
                affectedPlayers.Add(allyNpo);
                
                allyNpo.abilityController.ApplySpeedBuffRpc();
            }
        }

        yield return new WaitForSeconds(speedAuraDuration * _npo.playerStats.abilityDurationMultiplier);

        foreach (var player in affectedPlayers)
        {
            if (player != null)
                player.abilityController.RemoveSpeedBuffRpc();
        }
    }
    
    [Rpc(SendTo.Owner)]
    private void ApplySpeedBuffRpc()
    {
        _playerStats.movementSpeed += (speedBonus * _npo.playerStats.abilityDamageMultiplier);
        _playerStats.shootSpeedMult += (shootSpeedBonus * _npo.playerStats.abilityDamageMultiplier);
        
        _npo.PlaySpeedParticlesRpc();

        speedCoroutineAmount++;
    }
    
    [Rpc(SendTo.Owner)]
    private void RemoveSpeedBuffRpc()
    {
        _playerStats.movementSpeed -= (speedBonus * _npo.playerStats.abilityDamageMultiplier);
        _playerStats.shootSpeedMult -= (shootSpeedBonus * _npo.playerStats.abilityDamageMultiplier);

        if (speedCoroutineAmount <= 1)
            _npo.StopSpeedParticlesRpc();
        speedCoroutineAmount--;
    }
    
    
    [Rpc(SendTo.Everyone)]
    public void UpdatePlayerEnergyBarClientRpc(ulong playerId, float hp, float maxHp)
    {
        if (IsOwner)
            return;

        AllyUIManager.Instance.UpdateEnergyBar(playerId, hp, maxHp);
    }
}
