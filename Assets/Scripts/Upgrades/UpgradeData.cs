using UnityEngine;

[CreateAssetMenu(menuName = "Upgrades/Upgrade Data")]
public class UpgradeData : ScriptableObject
{
    public enum UpgradeType
    {
        Weapon, WeaponDamage, WeaponRecoil, MaxHpIncrease, MaxEnergyIncrease, BaseDamageIncrease,
        ShootSpeed, ReloadSpeed, FeminoStrategy, FeminoMatriarkhat, WeapDamageByHealth, WeapDamageOnStill, WeakPointDamage,
        AllHealthRegenMult, AllEnergyRegenMult, HealthRegenOnEnergSphere, HealthRegenOnStill, HealthRegenOnKill,
        EnergyRegenOnStill, EnergyRegenOnKill, HealthRegenPerSec, EnergyRegenPerSec, AbilityDamageMult, AbilityCostReduction,
        MovementSpeed, WeaponDamageOnMove, ClipSize, EnergyOnHit, HealOnHit, Revive, AbilityCastSpeed, AbilityRange, Equilibrium, AbilityDuration,
        DamageReduction, InteractSpeed
    }
    public enum Rarity
    { Common, Rare, Legendary, None }

    public enum UpgradeCategory
    {
        Weapon,
        Armor,
        Energy,
        Ammunition
    }

    public string upgradeName;
    [TextArea]
    public string upgradeDescription;

    public string localizationKey;
    
    public Sprite icon;               // для UI
    
    public UpgradeType type; // тип - что дает дамаг, защита
    public UpgradeCategory category;
    public Rarity rarity;
    public float valueIncrease;       // на сколько увеличивает
    
    public bool defaultUnlocked = false; // Открыт ли апгрейд изначально 
}
