using System.Collections;
using System.Collections.Generic;
using Cinemachine;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;

public class Explosion : NetworkBehaviour
{
    public enum EntityType
    {
        Player,
        Enemy,
        Everyone
    }

    public enum BuffType
    {
        None,
        Heal,
        Energy
    }
    [Header("Damage Settings")]
    public EntityType targetEntity;
    public BuffType buffType;
    public float baseDamage = 100f;
    public float maxRadius = 8f;
    public float force = 25f;

    [Header("Components")]
    public SphereCollider triggerCollider; // сделай IsTrigger = true
    public SphereCollider shockwaveCollider;

    private HashSet<GameObject> alreadyHit = new HashSet<GameObject>();
    
    private NetworkPlayerObj playerController;

    [SerializeField] private ParticleSystem explosionParticle;
    [SerializeField] private ParticleSystem smokeParticle;

    protected void Start()
    {
        if (!IsServer)
            return;
        
        explosionParticle.Play();
        smokeParticle.Play();
        
        ImpulseRPC();
        StartCoroutine(ExplosionRoutine());
    }

    [Rpc(SendTo.Everyone)]
    public void ImpulseRPC()
    {
        GetComponent<CinemachineImpulseSource>().GenerateImpulseAt(transform.position, Vector3.up);
    }

    public void SetOwner(NetworkPlayerObj owner)
    {
        playerController = owner;
    }

    public void SetDamage(float damage)
    {
        baseDamage = damage;
    }
    
    public void SetRange(float rangeMult)
    {
        maxRadius *= rangeMult;
        triggerCollider.radius *= rangeMult;
    }
    
    protected IEnumerator ExplosionRoutine()
    {
        yield return new WaitForFixedUpdate(); 
        
        DealInitialDamage();

        yield return StartCoroutine(Shockwave());

        Destroy(gameObject, 2f);
    }

    protected void DealInitialDamage()
    {
        Collider[] hits = Physics.OverlapSphere(transform.position, triggerCollider.radius);

        foreach (var hit in hits)
        {
            TryDealDamage(hit);
        }
    }

    protected IEnumerator Shockwave()
    {
        float startRadius = shockwaveCollider.radius;
        float time = 0f;
        float duration = 0.15f;

        while (time < duration)
        {
            float t = time / duration;
            float currentRadius = Mathf.Lerp(startRadius, maxRadius, t);

            shockwaveCollider.radius = currentRadius;

            time += Time.deltaTime;

            yield return null;
        }

        shockwaveCollider.radius = maxRadius;
        shockwaveCollider.enabled = false;
    }

    protected void OnTriggerEnter(Collider other)
    {
        if (!IsServer) return;
        TryKnockback(other);
    }

    protected void TryDealDamage(Collider col)
    {
        IDamagable dmg = col.GetComponentInParent<IDamagable>();
        if (dmg != null && dmg.IsAlive() && !alreadyHit.Contains(dmg.GetGameObject()))
        {
            float damage = baseDamage;
            bool isPlayer = dmg.GetGameObject().CompareTag("Player");
            if (isPlayer)
            {
                if (targetEntity == EntityType.Enemy) return;
                damage /= 6f;
            }
            else if (targetEntity == EntityType.Player) return;
            
            bool dead = dmg.TakeDamage(damage, armorBreak: true);
            alreadyHit.Add(dmg.GetGameObject());
            if (playerController)
            {
                float finalDamage = playerController.ApplyAllDamageStats(
                    damage, 1f, dmg.GetSex());
                playerController.OnEnemyHitClientRpc(dmg.GetNetworkId(), finalDamage, dead);
                if (buffType == BuffType.Heal)
                {
                    playerController.playerHealth.Heal(25f);
                    if (dead)
                        playerController.abilityController.GainEnergyRpc(15f);
                }
                if (buffType == BuffType.Energy)
                    playerController.abilityController.GainEnergyRpc(10f);
            }
            
        }
    }

    protected void TryKnockback(Collider col)
    {
        Rigidbody rb = col.attachedRigidbody;
        if (rb != null)
        {
            Vector3 dir = (col.transform.position - transform.position).normalized;
            rb.AddForce(dir * force, ForceMode.Impulse);
        }
    }
    
    protected void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, maxRadius);
    }
}
