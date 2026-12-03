using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class SlashBullet : NetworkBehaviour
{

    [SerializeField] protected Rigidbody rb;
    [SerializeField] protected NetworkObject networkObject;
    [SerializeField] protected float speed = 10f;
    protected float damage = 25f;
    protected bool hit = false;

    public override void OnNetworkSpawn()
    {
        if (!rb) rb = GetComponent<Rigidbody>();
        rb.linearVelocity = transform.forward * speed;
        rb.useGravity = false;
        if (IsServer)
            StartCoroutine(StartDestroy(3f));
    }

    public void OnCollisionEnter(Collision collision)
    {
        Debug.Log("collis");
        if (collision.gameObject.CompareTag("IgnoreBullet") || !collision.gameObject.CompareTag("Player") ||
            hit) return;
        Debug.Log(collision.gameObject.name);

        OnBulletHitRpc();

        IDamagable damagable = collision.gameObject.GetComponent<IDamagable>();
        if (damagable != null && damagable.IsAlive())
        {
            if (!IsServer) return;
            damagable.TakeDamage(damage);
            StartCoroutine(StartDestroy(0f));
            return;
        }
        StartCoroutine(StartDestroy(0f));

    }

    protected void OnBulletHitRpc()
    {
        hit = true;
    }


    protected virtual IEnumerator StartDestroy(float seconds = 0.05f)
    {
        yield return new WaitForSeconds(seconds);

        if (NetworkManager.Singleton.IsServer)
        {
            networkObject.Despawn();
        }
    }

    public void SetDamage(float damage)
    {
        this.damage = damage;
    }
}
