using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;
public class ClientBulletProjectile : MonoBehaviour
{
    [SerializeField] protected Rigidbody rb;
    [SerializeField] protected Collider bulletCollider;
    [SerializeField] protected float speed = 10f;
    protected float damage = 1;
    
    [SerializeField] protected ParticleSystem particles;
    [SerializeField] protected ParticleSystem particles2;
    [SerializeField] protected ParticleSystem damageEffect;
    [SerializeField] protected ParticleSystem damageEffect2;
    protected NetworkPlayerObj owner;
    protected bool IsOwner = false;
    [SerializeField] protected Material invisibleMaterial;
    
    protected bool hit = false;
    
    protected float FemMatrMult = 1f;
    protected float FemStratMult = 1f;

    public virtual void Start()
    {
        if (!rb) rb = GetComponent<Rigidbody>();
        if (!bulletCollider) bulletCollider = GetComponent<Collider>();
        rb.linearVelocity = transform.forward * speed;
        StartCoroutine(StartDestroy(3f));
    }
    
    public void SetOwner(NetworkPlayerObj parent, bool isOwner)
    {
        owner = parent;
        IsOwner = isOwner;
    }

    public virtual void OnCollisionEnter(Collision collision)
    {
        
        if (collision.gameObject.CompareTag("IgnoreBullet") || hit) return;
        if (owner != null)
            if (owner == collision.gameObject.GetComponentInParent<NetworkPlayerObj>()) return;

        OnBulletHit();
        
        
        IDamagable damagable = collision.gameObject.GetComponent<IDamagable>();
        if (damagable != null && damagable.IsAlive())
        {
            PlayDamageEffects(transform.position);
            if (!IsOwner) return;
            
            if (collision.gameObject.CompareTag("Player"))
                damage /= 2;
            
            if (owner != null)
            {
                float sexBonus = damagable.GetSex() == IDamagable.Sex.Male ? FemMatrMult : FemStratMult;
                damage = damage * damagable.GetDamageMultiplier() * sexBonus;
                owner.ReportHitServerRpc(
                    damagable.GetNetworkId(), damage);
            }
            
            return;
        }

        PlayParticles(transform.position);
        
        StartCoroutine(StartDestroy(0.5f));

    }
    
    
    protected virtual IEnumerator StartDestroy(float seconds = 0.05f)
    {
        yield return new WaitForSeconds(seconds);
        
        Destroy(gameObject);
    }

    public void SetDamage(float _damage, float _femStratMult = 1f, float _femMatrMult = 1f)
    {
        damage = _damage;
        FemMatrMult = _femMatrMult;
        FemStratMult = _femStratMult;
    }

    // [Rpc(SendTo.Everyone)]
    protected virtual void OnBulletHit()
    {
        if (invisibleMaterial)
            gameObject.GetComponent<MeshRenderer>().material = invisibleMaterial;
        hit = true;
        rb.useGravity = false;
        rb.isKinematic = true;
        bulletCollider.enabled = false;
        gameObject.GetComponent<MeshRenderer>().enabled = false;
    }
    
    
    // [Rpc(SendTo.Everyone)]
    protected void PlayDamageEffects(Vector3 position)
    {
        transform.position = position;
        if (damageEffect != null)
            damageEffect.Play();
        if (damageEffect2 != null)
            damageEffect2.Play();
    }


    // [Rpc(SendTo.Everyone)]
    protected void PlayParticles(Vector3 position)
    {
        transform.position = position;
        if (particles != null) particles.Play();
    }
}