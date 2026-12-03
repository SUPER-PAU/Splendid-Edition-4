using System;
using UnityEngine;
using System.Collections.Generic;
using System.Linq;
using Unity.Netcode;
using Unity.VisualScripting;
using Random = UnityEngine.Random;

public class UpgradeDatabase : MonoBehaviour
{
    public static UpgradeDatabase Instance { get; private set; }

    [SerializeField] private UpgradeData[] commonUpgrades;
    [SerializeField] private UpgradeData[] rareUpgrades;
    [SerializeField] private UpgradeData[] legendaryUpgrades;
    [SerializeField] private UpgradeData[] ammunition;
    
    private List<int> weaponIDs = new List<int>();
    private List<int> commonIDs = new List<int>();
    private List<int> rareIDs = new List<int>();
    private List<int> legendaryIDs = new List<int>();
    
    private Dictionary<int, UpgradeData> _byId = new Dictionary<int, UpgradeData>();
    private Dictionary<UpgradeData, int> _ids = new();

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        int i = 0;

        foreach (UpgradeData weapon in ammunition)
        {
            weaponIDs.Add(i);
            _byId.Add(i, weapon);
            _ids.Add(weapon, i);
            
            i++;
        }
        
        foreach (var upgrade in legendaryUpgrades)
        {
            legendaryIDs.Add(i);
            _byId.Add(i, upgrade);
            _ids.Add(upgrade, i);
            
            if (upgrade.defaultUnlocked)
                PlayerManager.Local.PlayerEquipment.UnlockedItems.Add(i);
            
            i++;
        }

        foreach (var upgrade in rareUpgrades)
        {
            rareIDs.Add(i);
            _byId.Add(i, upgrade);
            _ids.Add(upgrade, i);
            
            if (upgrade.defaultUnlocked)
                PlayerManager.Local.PlayerEquipment.UnlockedItems.Add(i);
            
            i++;
        }

        foreach (var upgrade in commonUpgrades)
        {
            commonIDs.Add(i);
            _byId.Add(i, upgrade);
            _ids.Add(upgrade, i);
            
            if (upgrade.defaultUnlocked)
                PlayerManager.Local.PlayerEquipment.UnlockedItems.Add(i);
            
            i++;
        }
    }


    public void UnlockItem(UpgradeData upgrade)
    {
        PlayerManager.Local.PlayerEquipment.UnlockedItems.Add(_ids[upgrade]);
    }

    public int RollRandomLockedUpgrade(float rareChance = 0.35f, float legendaryChance = 0.08f)
    {
        float roll = Random.Range(0f, 1f);

        List<int> lockedUpgrades;

        if (roll <= legendaryChance)
        {
            lockedUpgrades = GetLockedUpgrades(legendaryIDs);

            if (lockedUpgrades.Count == 0)
                lockedUpgrades = GetLockedUpgrades(rareIDs);

            if (lockedUpgrades.Count == 0)
                lockedUpgrades = GetLockedUpgrades(commonIDs);
        }
        else if (roll <= rareChance)
        {
            lockedUpgrades = GetLockedUpgrades(rareIDs);

            if (lockedUpgrades.Count == 0)
                lockedUpgrades = GetLockedUpgrades(commonIDs);

            if (lockedUpgrades.Count == 0)
                lockedUpgrades = GetLockedUpgrades(legendaryIDs);
        }
        else
        {
            lockedUpgrades = GetLockedUpgrades(commonIDs);

            if (lockedUpgrades.Count == 0)
                lockedUpgrades = GetLockedUpgrades(rareIDs);

            if (lockedUpgrades.Count == 0)
                lockedUpgrades = GetLockedUpgrades(legendaryIDs);
        }

        if (lockedUpgrades.Count == 0)
            return 0;

        return lockedUpgrades[Random.Range(0, lockedUpgrades.Count)];
    }
    
    private List<int> GetLockedUpgrades(List<int> ids)
    {
        return ids
            .Where(id => !PlayerManager.Local.PlayerEquipment.UnlockedItems.Contains(id))
            .ToList();
    }

    public int RollRandomLockedWeapon()
    {
        var lockedWeapons = GetLockedWeapons().ToList();
        if (lockedWeapons.Count == 0) return 1;
        return lockedWeapons[Random.Range(0, lockedWeapons.Count)];
    }

    public NetworkList<int> GetUnlockedItems() => PlayerManager.Local.PlayerEquipment.UnlockedItems;
    
    public IEnumerable<int> GetLockedWeapons() =>
        weaponIDs.Where(id => !PlayerManager.Local.PlayerEquipment.UnlockedItems.Contains(id));
    
    public IEnumerable<int> GetLockedUpgrades()
    { 
        List<int> lockedUpgrades = new List<int>();
        lockedUpgrades.AddRange(commonIDs.Where(id => !PlayerManager.Local.PlayerEquipment.UnlockedItems.Contains(id)));
        lockedUpgrades.AddRange(rareIDs.Where(id => !PlayerManager.Local.PlayerEquipment.UnlockedItems.Contains(id)));
        lockedUpgrades.AddRange(legendaryIDs.Where(id => !PlayerManager.Local.PlayerEquipment.UnlockedItems.Contains(id)));
        return lockedUpgrades;
    }

    public IEnumerable<int> GetLockedUpgrades(UpgradeData.Rarity rarity)
    {
        List<int> lockedUpgrades = new List<int>();
        switch (rarity)
        {
            case UpgradeData.Rarity.Common:
                return GetLockedUpgrades(commonIDs);
            case UpgradeData.Rarity.Rare:
                return GetLockedUpgrades(rareIDs);
            case UpgradeData.Rarity.Legendary:
                return GetLockedUpgrades(legendaryIDs);
            case UpgradeData.Rarity.None:
                return GetLockedUpgrades(weaponIDs);
        }
        return null;
    }

    public int GetId(UpgradeData data) => _ids.TryGetValue(data, out int id) ? id : -1;
    public UpgradeData GetById(int id) => _byId.TryGetValue(id, out var data) ? data : null;

    public List<int> GetDefaultUnlockedIds()
    {
        var result = new List<int>();

        foreach (var pair in _byId)
        {
            if (pair.Value.defaultUnlocked)
                result.Add(pair.Key);
        }

        return result;
    }

    public void ApplyUpgrade(PlayerStats ps, UpgradeData upgrade)
    {
        switch (upgrade.type)
        {
            // ========================== Weapon ===========================
            case (UpgradeData.UpgradeType.WeaponDamage):
                ps.damageMultiplier += upgrade.valueIncrease;
                break;
            case (UpgradeData.UpgradeType.WeaponRecoil):
                ps.recoilControl  += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.BaseDamageIncrease:
                ps.damageIncrease += upgrade.valueIncrease;
                break;
            
            case  UpgradeData.UpgradeType.ReloadSpeed:
                ps.reloadSpeedMult += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.ShootSpeed:
                ps.shootSpeedMult  += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.FeminoStrategy:
                ps.feminoStrategyMult += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.FeminoMatriarkhat:
                ps.feminoMatriarkhatMult += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.WeapDamageByHealth:
                ps.weapOnDamageMult += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.WeapDamageOnStill:
                ps.weapOnStillMult += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.WeaponDamageOnMove:
                ps.weapOnMoveMult += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.ClipSize:
                ps.clipSizeMult += upgrade.valueIncrease;
                break;
            
            // ========================== Health ===========================
            case (UpgradeData.UpgradeType.MaxHpIncrease):
                ps.maxHealth += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.AllHealthRegenMult:
                ps.allHealthRegenMult += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.HealthRegenPerSec:
                ps.healthRegenPerSec += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.HealthRegenOnStill:
                ps.healthRegenOnStill += upgrade.valueIncrease;
                break;
            
            case  UpgradeData.UpgradeType.HealthRegenOnKill:
                ps.healthRegenOnKill += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.HealthRegenOnEnergSphere:
                ps.healthRegenOnEnergyOrb += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.MovementSpeed:
                ps.movementSpeed += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.Revive:
                ps.reviveTimes += Convert.ToInt32(upgrade.valueIncrease);
                break;
            
            case UpgradeData.UpgradeType.HealOnHit:
                ps.healOnHit += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.DamageReduction:
                ps.damageReductionMultiplier = Math.Max(ps.damageReductionMultiplier - upgrade.valueIncrease, 0.25f);
                break;
            
            case UpgradeData.UpgradeType.InteractSpeed:
                ps.interactSpeedMultiplier += upgrade.valueIncrease;
                break;
            
            // ========================== Energy ===========================
            case (UpgradeData.UpgradeType.MaxEnergyIncrease):
                ps.maxEnergy += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.AbilityDamageMult:
                ps.abilityDamageMultiplier += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.AbilityCostReduction:
                ps.abilityCostReduction += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.AbilityRange:
                ps.abilityRangeMultiplier += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.AbilityCastSpeed:
                ps.abilityCastSpeedMultiplier += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.Equilibrium:
                ps.equilibrium += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.AbilityDuration:
                ps.abilityDurationMultiplier += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.AllEnergyRegenMult:
                ps.allEnergyRegenMult += upgrade.valueIncrease;
                break;
                
            case UpgradeData.UpgradeType.EnergyRegenPerSec:
                ps.energyRegenPerSec += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.EnergyRegenOnStill:
                ps.energyRegenOnStill += upgrade.valueIncrease;
                break;
            case UpgradeData.UpgradeType.EnergyRegenOnKill:
                ps.energyRegenOnKill += upgrade.valueIncrease;
                break;
            
            case UpgradeData.UpgradeType.EnergyOnHit:
                ps.energyOnHit += upgrade.valueIncrease;
                break;
        }
    }

    public void ClearUnlockedItems()
    {
        PlayerManager.Local.PlayerEquipment.UnlockedItems.Clear();
        AddDefault();
    }

    private void AddDefault()
    {
        int i = 0;

        foreach (UpgradeData weapon in ammunition)
        {
            if (weapon.defaultUnlocked)
                PlayerManager.Local.PlayerEquipment.UnlockedItems.Add(i);
            i++;
        }
        
        foreach (var upgrade in legendaryUpgrades)
        {
            if (upgrade.defaultUnlocked)
                PlayerManager.Local.PlayerEquipment.UnlockedItems.Add(i);
            i++;
        }

        foreach (var upgrade in rareUpgrades)
        {
            if (upgrade.defaultUnlocked)
                PlayerManager.Local.PlayerEquipment.UnlockedItems.Add(i);
            i++;
        }

        foreach (var upgrade in commonUpgrades)
        {
            if (upgrade.defaultUnlocked)
                PlayerManager.Local.PlayerEquipment.UnlockedItems.Add(i);
            i++;
        }
    }
}