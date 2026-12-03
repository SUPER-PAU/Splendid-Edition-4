using Enemy;
using Unity.Netcode;
using UnityEngine;

public class HomingProjectile : NetworkBehaviour, IDamagable, IEnemy
{
    [Header("Target")]
    private Transform target;
    
    [Header("Damage")]
    public NetworkVariable<float> health = new NetworkVariable<float>(30f);
    private float maxHealth;
    protected NetworkVariable<bool> alive = new NetworkVariable<bool>(true);
    
    [Header("Particles")]

    [SerializeField] protected GameObject DeathParticles;
    
    [Header("Movement")]
    [SerializeField] private float speed = 6f;
    [SerializeField] private float rotateSpeed = 720f;
    [SerializeField] private float hitDistance = 0.6f;

    [Header("Attack")]
    [SerializeField] private float damage = 30f;

    private CharacterController controller;
    private bool hit;

    [Header("Energy")]
    [SerializeField] protected GameObject energyOrbPrefab;
    [SerializeField] protected float energyDropChance = 0.5f;
    
    [Header("Other Settings")]
    [SerializeField] protected string enemyName;
    [SerializeField] protected Transform headTransform;

    public void Init(Transform targetPlayer)
    {
        target = targetPlayer;
    }

    public override void OnNetworkSpawn()
    {
        maxHealth = health.Value;
        controller = GetComponent<CharacterController>();

        if (!IsServer)
            controller.enabled = false; // клиенты — только визуал
    }

    private void Update()
    {
        if (!IsServer || hit) return;
        if (target == null)
        {
            Despawn();
            return;
        }

        MoveToTarget();
    }

    // ================= MOVEMENT =================

    private void MoveToTarget()
    {
        Vector3 targetPos = target.position + Vector3.up * 1.5f; // центр игрока
        Vector3 dir = (targetPos - transform.position).normalized;

        // Поворот к цели
        Quaternion targetRot = Quaternion.LookRotation(dir);
        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRot,
            rotateSpeed * Time.deltaTime
        );

        // Движение
        controller.Move(transform.forward * speed * Time.deltaTime);

        // Проверка попадания
        float dist = Vector3.Distance(transform.position, targetPos);
        if (dist <= hitDistance)
        {
            HitTarget();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsServer) return;
        if (collision.gameObject.CompareTag("Player"))
            HitTarget();
        else
        {
            PlayHitEffectClientRpc();
            Despawn();
        }
    }

    // ================= HIT =================

    private void HitTarget()
    {
        hit = true;

        IDamagable damagable = target.GetComponentInParent<IDamagable>();
        if (damagable != null && damagable.IsAlive())
        {
            damagable.TakeDamage(damage);
        }

        PlayHitEffectClientRpc();
        Despawn();
    }

    private void Despawn()
    {
        if (IsServer)
        {
            GetComponent<NetworkObject>().Despawn();
        }
    }

    // ================= VISUAL =================

    [Rpc(SendTo.Everyone)]
    private void PlayHitEffectClientRpc()
    {
        var p  = Instantiate(DeathParticles, transform.position, Quaternion.identity);
    }
    
    // ================== Damage ================

    public bool IsAlive()
    {
        return alive.Value;
    }

    public bool TakeDamage(float dmg, bool armorBreak = false)
    {
        if (!alive.Value) return true;
        health.Value -= dmg;
        if (health.Value <= 0)
        {
            alive.Value = false;
            SpawnEnergyOrb();
            PlayHitEffectClientRpc();
            Despawn();
            return true;
        }
        return false;
    }
    
    protected void SpawnEnergyOrb()
    {
        if (Random.value > energyDropChance)
            return;
        Vector3 pos = transform.position;
        pos.y += 1f;
        GameObject orb = Instantiate(energyOrbPrefab, pos, Quaternion.identity);
        orb.GetComponent<NetworkObject>().Spawn(true);
    }

    public GameObject GetGameObject()
    {
        return gameObject;
    }

    public ulong GetNetworkId() => NetworkObjectId;
    
    public float GetHealth()
    {
        return health.Value;
    }

    public float GetMaxHealth()
    {
        return maxHealth;
    }
    
    public Transform GetHeadTransform()
    {
        return headTransform;
    }

    public string GetName()
    {
        return enemyName;
    }

    public IDamagable.Sex GetSex() => IDamagable.Sex.Tech;
}
