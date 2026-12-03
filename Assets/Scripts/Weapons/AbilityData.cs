using UnityEngine;

[CreateAssetMenu(menuName = "Abilities/Ability Data")]
public class AbilityData : ScriptableObject
{
    public enum AbilityType
    {
        GrenadeThrow, ConstantHeal, DoubleDamage, InstantHeal, HealingDrone, TurretDrone, ClawJumpAttack, ClawAttack, SpeedBoost,
        EnergyRegen, Zap, ZapExplosion
    }

    public string abilityName;
    [TextArea]
    public string abilityDescription;
    
    public string localizationKey;
    
    public int abilityCost;
    
    public Sprite icon;               // для UI
    
    public AbilityType type;
}