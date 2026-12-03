using Unity.Netcode;
using UnityEngine;

public class TankProjectile : BulletProjectile
{
    [SerializeField] private GameObject explosionPrefab;
    
    
    public override void OnCollisionEnter(Collision collision)
    {
        if (!IsServer) return;
        if (collision.gameObject.CompareTag("IgnoreBullet") || hit || collision.gameObject.layer == LayerMask.GetMask("Enemy")) return;
        
        hit = true;
        
        rb.linearVelocity = transform.forward * 0f;
        gameObject.GetComponent<MeshRenderer>().enabled = false;
        SpawnExplosion();
        StartCoroutine(StartDestroy(0f));
    }
    
    private void SpawnExplosion()
    {
        if (explosionPrefab == null)
        {
            Debug.LogError("Explosion prefab not assigned!");
            return;
        }

        // Создаём взрыв
        GameObject go = Instantiate(explosionPrefab, transform.position, Quaternion.identity);
        // Очень важно — обязательно Spawn() с NetworkObject
        var netObj = go.GetComponent<NetworkObject>();
        
        if (netObj != null)
            netObj.Spawn();
    }

    
}
