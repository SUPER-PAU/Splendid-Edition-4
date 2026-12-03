using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class GrenadeProjectile : BulletProjectile
{
    
    [SerializeField] private GameObject explosion;
    [SerializeField] private float explosionTime = 2.5f;
    [SerializeField] private float rangeMult = 1f;
    
    
    public void Start()
    {
        rb = GetComponent<Rigidbody>();
        networkObject = GetComponent<NetworkObject>();
        rb.linearVelocity = transform.forward * speed;
        StartCoroutine(StartDestroy(explosionTime));
    }
    
    protected override IEnumerator StartDestroy(float seconds = 0.05f)
    {
        yield return new WaitForSeconds(seconds);
        SpawnExplosion();
        yield return new WaitForSeconds(0.1f);
        if (NetworkManager.Singleton.IsServer)
        {
            networkObject.Despawn();
        }
    }

    public override void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("IgnoreBullet") || hit) return;
        if (owner != null)
            if (owner == collision.gameObject.GetComponentInParent<NetworkPlayerObj>()) return;

        OnBulletHit();
        StartCoroutine(StartDestroy(0.5f));
    }

    public void SetRangeMult(float mult)
    {
        rangeMult = mult;
    }
    
    private void SpawnExplosion()
    {
        if (!NetworkManager.Singleton.IsServer) return;
        if (explosion == null)
        {
            Debug.LogError("Explosion prefab not assigned!");
            return;
        }

        // Создаём взрыв
        GameObject go = Instantiate(explosion, transform.position, Quaternion.identity);
        // Очень важно — обязательно Spawn() с NetworkObject
        var netObj = go.GetComponent<NetworkObject>();
        var expl = go.GetComponent<Explosion>();
        expl.SetOwner(owner);
        expl.SetDamage(damage);
        expl.SetRange(rangeMult);
        if (netObj != null)
            netObj.Spawn();
        
    }

}
