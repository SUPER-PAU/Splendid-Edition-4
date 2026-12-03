using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    // ============================================ Health ============================================
    [Header("Health")] 
    private float baseMaxHealth = 200f;
    public float maxHealth = 200f;
    
    private float baseMovementSpeed = 1f;
    public float movementSpeed = 1f;

    private float baseAllHealthRegenMult = 1f;
    public float allHealthRegenMult = 1f;
    
    private float baseHealthRegenPerSec = 0f;
    public float healthRegenPerSec = 0f;
    
    private float baseHealthRegenOnStill = 0f;
    public float healthRegenOnStill = 0f;
    
    private float baseHealthRegenOnKill = 0f;
    public float healthRegenOnKill = 0f;

    private float baseHealthRegenOnEnergyOrb = 0f;
    public float healthRegenOnEnergyOrb = 0f;

    private int baseReviveTimes = 0;
    public int reviveTimes = 0;
    
    private float baseHealOnHit = 0f;
    public float healOnHit = 0f;
    
    private float baseDamageReductionMultiplier = 1f;
    public float damageReductionMultiplier = 1f;
    
    private float baseInteractSpeedMultiplier = 1f;
    public float interactSpeedMultiplier = 1f;
    
    // ============================================ Energy ============================================
    
    [Header("Energy")] 
    private float baseMaxEnergy = 100f;
    public float maxEnergy;
    
    private float baseEquilibrium = 0f;
    public float equilibrium = 0f;
    
    private float baseAbilityDamageMultiplier = 1f;
    public float abilityDamageMultiplier = 1f;
    
    private float baseAbilityCastSpeedMultiplier = 1f;
    public float abilityCastSpeedMultiplier = 1f;
    
    private float baseAbilityDurationMultiplier = 1f;
    public float abilityDurationMultiplier = 1f;
    
    private float baseAbilityRangeMultiplier = 1f;
    public float abilityRangeMultiplier = 1f;
    
    private float baseMaxAbilityCostReduction = 1f;
    public float abilityCostReduction = 1f;

    private float baseAllEnergyRegenMult = 1f;
    public float allEnergyRegenMult = 1f;
    
    private float baseEnergyRegenPerSec = 0f;
    public float energyRegenPerSec = 0f;
    
    private float baseEnergyRegenOnStill = 0f;
    public float energyRegenOnStill = 0f;
    
    private float baseEnergyRegenOnKill = 0f;
    public float energyRegenOnKill = 0f;
    
    private float baseEnergyOnHit = 0f;
    public float energyOnHit = 0f;
    
    // ============================================ GUNS ============================================
    [Header("Guns")] 
    private float baseDamageMuliplier = 1f;
    public float damageMultiplier = 1f;
    
    private float baseDamageIncrease = 0f;
    public float damageIncrease = 0f;
    
    private float baseRecoilControl = 1f;
    public float recoilControl = 1f;
    
    private float baseReloadSpeedMult = 1f;
    public float reloadSpeedMult = 1f;
    
    private float baseShootSpeedMult = 1f;
    public float shootSpeedMult = 1f;

    private float baseClipSizeMult = 1f;
    public float clipSizeMult = 1f;
    
    private float baseFeminoMatriarkhatMult = 1f;
    public float feminoMatriarkhatMult = 1f;
    
    private float baseFeminoStrategyMult = 1f;
    public float feminoStrategyMult = 1f;
    
    private float baseWeapOnDamageMult = 1f;
    public float weapOnDamageMult = 1f;
    
    private float baseWeapOnStillMult = 1f;
    public float weapOnStillMult = 1f;
    
    private float baseWeapOnMoveMult = 1f;
    public float weapOnMoveMult = 1f;
    
    void Awake()
    {
        
        ResetToDefaults();
    }

    public void ResetToDefaults()
    {
        maxHealth = baseMaxHealth;
        movementSpeed = baseMovementSpeed;
        maxEnergy = baseMaxEnergy;
        damageMultiplier = baseDamageMuliplier;
        recoilControl = baseRecoilControl;
        abilityDamageMultiplier = baseAbilityDamageMultiplier;
        abilityCostReduction = baseMaxAbilityCostReduction;
        abilityCastSpeedMultiplier = baseAbilityCastSpeedMultiplier;
        abilityRangeMultiplier = baseAbilityRangeMultiplier;
        abilityDurationMultiplier =  baseAbilityDurationMultiplier;
        
        allHealthRegenMult = baseAllHealthRegenMult;
        allEnergyRegenMult = baseAllEnergyRegenMult;
        
        equilibrium =  baseEquilibrium;
        interactSpeedMultiplier = baseInteractSpeedMultiplier;
        
        healthRegenPerSec = baseHealthRegenPerSec;
        healthRegenOnStill =  baseHealthRegenOnStill;
        healthRegenOnKill = baseHealthRegenOnKill;
        energyRegenPerSec = baseEnergyRegenPerSec;
        energyRegenOnStill = baseEnergyRegenOnStill;
        energyRegenOnKill = baseEnergyRegenOnKill;
        damageReductionMultiplier = baseDamageReductionMultiplier;
        
        
        energyOnHit = baseEnergyOnHit;
        healOnHit = baseHealOnHit;
        
        healthRegenOnEnergyOrb =   baseHealthRegenOnEnergyOrb;
        reviveTimes = baseReviveTimes;
        
        
        damageIncrease = baseDamageIncrease;
        reloadSpeedMult = baseReloadSpeedMult;
        shootSpeedMult = baseShootSpeedMult;
        clipSizeMult = baseClipSizeMult;
        
        feminoMatriarkhatMult =  baseFeminoMatriarkhatMult;
        feminoStrategyMult = baseFeminoStrategyMult;

        weapOnDamageMult = baseWeapOnDamageMult;
        weapOnStillMult = baseWeapOnStillMult;
        weapOnMoveMult = baseWeapOnMoveMult;

    }

}
