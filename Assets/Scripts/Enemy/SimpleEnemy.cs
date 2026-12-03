using UnityEngine;

public class SimpleEnemy : MonoBehaviour, IDamagable
{
    private float health;
    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        health = 100f;
    }

    public bool TakeDamage(float damage, bool armorBreak = false)
    {
        health -= damage;
        if (health <= 0)
        {
            Destroy(gameObject);
            return true;
        }
        return false;
    }

    public bool IsAlive()
    {
        return health <= 0f;
    }
    
    public GameObject GetGameObject()
    {
        return gameObject;
    }

    public ulong GetNetworkId() => 1;
}
