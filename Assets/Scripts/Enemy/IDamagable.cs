using Unity.Netcode;
using UnityEngine;

public interface IDamagable
{
    public enum Sex
    {
        Male,
        Female,
        Tech
    }
    bool TakeDamage(float damage, bool armorBreak = false);
    
    bool IsAlive();
    
    GameObject GetGameObject();
    
    ulong GetNetworkId();
    public float GetDamageMultiplier() => 1f;
    
    public Sex GetSex() => Sex.Tech;
}
