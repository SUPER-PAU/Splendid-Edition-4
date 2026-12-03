using System;
using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class BulletProjectile : NetworkBehaviour
{
    [SerializeField] protected float lifeTime = 1.2f;
    [SerializeField] protected Rigidbody rb;
    [SerializeField] protected Collider bulletCollider;
    [SerializeField] protected NetworkObject networkObject;
    [SerializeField] protected float speed = 10f;
    
    protected float damage = 1;
    protected bool hit = false;
    
    [SerializeField] protected ParticleSystem particles;
    [SerializeField] protected ParticleSystem particles2;
    [SerializeField] protected ParticleSystem damageEffect;
    [SerializeField] protected ParticleSystem damageEffect2;
    protected NetworkPlayerObj owner;
    [SerializeField] protected Material invisibleMaterial;
    
    [Header("TracerDissolve")]
    [SerializeField] protected TrailRenderer tracerLine;
    private static readonly int DissolveID =
        Shader.PropertyToID("_Dissolve");
    private MaterialPropertyBlock propertyBlock;
    
    private void Awake()
    {
        if (tracerLine)
            propertyBlock = new MaterialPropertyBlock();
    }

    public override void OnNetworkSpawn()
    {
        if (!rb) rb = GetComponent<Rigidbody>();
        if (!bulletCollider) bulletCollider = GetComponent<Collider>();
        rb.linearVelocity = transform.forward * speed;
        
        if (tracerLine)
        {
            SetDissolve(0f);
            StartCoroutine(DissolveRoutine());
        }
        
        if (IsServer)
            StartCoroutine(StartDestroy(lifeTime));
    }
    
    private IEnumerator DissolveRoutine()
    {
        float timer = 0f;

        while (timer < lifeTime)
        {
            timer += Time.deltaTime;

            float progress = timer / lifeTime;

            float dissolve = Mathf.Lerp(0f, 1f, progress);

            SetDissolve(dissolve);

            yield return null;
        }

        SetDissolve(1f);
    }

    private void SetDissolve(float value)
    {
        tracerLine.GetPropertyBlock(propertyBlock);

        propertyBlock.SetFloat(DissolveID, value);

        tracerLine.SetPropertyBlock(propertyBlock);
    }
    
    public void SetOwner(NetworkPlayerObj parent)
    {
        owner = parent;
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
            PlayDamageEffectsRpc(transform.position);
            if (!IsServer) return;
            if (collision.gameObject.CompareTag("Player"))
                damage /= 2;
            bool isDead = damagable.TakeDamage(damage);
            
            if (owner != null)
            {
                owner.OnEnemyHitClientRpc(damagable.GetNetworkId(), damage, isDead);
            }
            
            return;
        }

        PlayParticlesRpc(transform.position);
        
        StartCoroutine(StartDestroy(0.3f));
    }
    
    
    protected virtual IEnumerator StartDestroy(float seconds = 0.05f)
    {
        yield return new WaitForSeconds(seconds);

        if (NetworkManager.Singleton.IsServer)
        {
            if (!networkObject) networkObject = GetComponent<NetworkObject>();
            if (networkObject && networkObject.IsSpawned)
                networkObject.Despawn();
        }
    }

    public void SetDamage(float damage)
    {
        this.damage = damage;
    }

    // [Rpc(SendTo.Everyone)]
    protected void OnBulletHit()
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
    protected void PlayDamageEffectsRpc(Vector3 position)
    {
        transform.position = position;
        if (damageEffect != null)
            damageEffect.Play();
        if (damageEffect2 != null)
            damageEffect2.Play();
    }


    // [Rpc(SendTo.Everyone)]
    protected void PlayParticlesRpc(Vector3 position)
    {
        transform.position = position;
        if (particles != null) particles.Play();
    }
    
}
