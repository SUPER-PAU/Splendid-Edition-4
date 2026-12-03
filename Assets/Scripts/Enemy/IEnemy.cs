using UnityEngine;

namespace Enemy
{
    public interface IEnemy
    {
        public bool TakeDamage(float damage, bool armorBreak = false);
        public bool IsAlive();
        
        public GameObject GetGameObject();
        
        public ulong GetNetworkId();
        
        float GetHealth();
        float GetMaxHealth();

        Transform GetHeadTransform();
        
        string GetName();
        
        IDamagable.Sex GetSex();
    }
}