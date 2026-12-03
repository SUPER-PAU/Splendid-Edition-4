using UnityEngine;

namespace Enemy
{
    public class EnemyHitbox : MonoBehaviour, IDamagable
    {
        public IEnemy enemy; // ссылка на "главного" врага
        public float damageMultiplier = 1f;

        void Awake()
        {
            enemy = GetComponentInParent<IEnemy>();
        }
        
        public bool TakeDamage(float baseDamage, bool armorBreak = false)
        {
            float totalDamage = baseDamage;
            if (!armorBreak)
                totalDamage *= damageMultiplier;
            bool isDead = enemy.TakeDamage(totalDamage);
            if (isDead)
            {
                CharacterController cc = gameObject.GetComponent<CharacterController>();
                if (cc) cc.enabled = false;
            }
            return isDead;
        }

        public bool IsAlive()
        {
            return enemy.IsAlive();
        }

        public GameObject GetGameObject()
        {
            return enemy.GetGameObject();
        }
        
        public ulong GetNetworkId()
        {
            return enemy.GetNetworkId();
        }
        
        public float GetDamageMultiplier() => damageMultiplier;

        public IDamagable.Sex GetSex()
        {
            return enemy != null ? enemy.GetSex() : IDamagable.Sex.Tech;
        }
    }
}