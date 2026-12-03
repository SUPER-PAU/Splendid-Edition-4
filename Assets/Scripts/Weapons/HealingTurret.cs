using System.Collections;
using UnityEngine;
using Unity.Netcode;

public class HealingTurret : NetworkBehaviour
{
    [Header("Heal Settings")]
    public float healRadius = 6f;
    public float healPerSecond = 25f;
    public float tickRate = 0.5f;

    [Header("Lifetime")]
    public float lifetime = 12f;

    
    [SerializeField] protected float gravity = -9.81f;

    private float velocityY = 0f;
    
    private float timer;
    private CharacterController controller;
    private void Awake()
    {
        controller = GetComponent<CharacterController>();
    }
    
    public void Init(float healBoost, float rangeBoost, float timeBoost)
    {
        healPerSecond *= healBoost;
        healRadius *= rangeBoost;
        lifetime *= timeBoost;
        if (IsServer)
        {
            
            StartCoroutine(HealRoutine());
            StartCoroutine(LifetimeRoutine());
        }
    }

    public void Update()
    {
        if (!IsServer) return;
        ApplyGravity();
    }

    // ===================== HEAL =====================
    IEnumerator HealRoutine()
    {
        while (true)
        {
            HealPlayers();
            yield return new WaitForSeconds(tickRate);
        }
    }

    void HealPlayers()
    {
        if (CurrentLocationManager.Instance == null) return;

        var players = CurrentLocationManager.Instance.AlivePlayersTransforms;

        foreach (var t in players)
        {
            if (t == null) continue;

            float dist = Vector3.Distance(transform.position, t.position);
            if (dist <= healRadius)
            {
                var health = t.GetComponentInParent<PlayerHealth>();
                if (health != null && health.IsAlive())
                {
                    health.Heal(healPerSecond * tickRate);
                }
            }
        }
    }

    // ===================== LIFETIME =====================
    IEnumerator LifetimeRoutine()
    {
        yield return new WaitForSeconds(lifetime);

        if (IsServer)
        {
            GetComponent<NetworkObject>().Despawn(true);
        }
    }

    // ===================== GROUND =====================
    protected void ApplyGravity()
    {
        if (controller.isGrounded)
        {
            velocityY = -2f; // прижатие к земле
        }
        else
        {
            velocityY += gravity * Time.deltaTime;
        }

        controller.Move(new Vector3(0, velocityY, 0) * Time.deltaTime);
    }
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, healRadius);
    }
}