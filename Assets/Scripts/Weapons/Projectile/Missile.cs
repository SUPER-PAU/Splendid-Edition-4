using Enemy;
using Unity.Netcode;
using UnityEngine;

public class Missile : NetworkBehaviour, IDamagable, IEnemy
{
    [Header("Target")]
    private Vector3 destination;
    private bool destinationInitialized;

    [Header("Damage")]
    public NetworkVariable<float> health = new NetworkVariable<float>(30f);
    private float maxHealth;
    protected NetworkVariable<bool> alive = new NetworkVariable<bool>(true);

    [Header("Particles")]
    [SerializeField] protected GameObject DeathParticles;

    [Header("Movement")]
    [SerializeField] private float flightDuration = 3f;
    [SerializeField] private float rotateSpeed = 180f;
    [SerializeField] private float hitDistance = 0.6f;

    [Tooltip("Насколько высоко ракета поднимется над точкой старта.")]
    [SerializeField] private float arcHeight = 8f;

    [Tooltip("Доля времени полёта, отведённая на подъём.")]
    [Range(0.1f, 0.8f)]
    [SerializeField] private float ascentFraction = 0.4f;

    [Header("Attack")]
    private CharacterController controller;
    private bool hit;

    private Vector3 startPosition;
    private Vector3 previousPosition;
    private float flightTime;

    [Header("Energy")]
    [SerializeField] protected GameObject energyOrbPrefab;
    [SerializeField] protected float energyDropChance = 0.5f;

    [Header("Other Settings")]
    [SerializeField] protected string enemyName;
    [SerializeField] protected Transform headTransform;

    public void Init(Vector3 targetPosition)
    {
        if (!IsServer)
            return;

        destination = targetPosition;
        destinationInitialized = true;
    }


    public override void OnNetworkSpawn()
    {
        maxHealth = health.Value;
        controller = GetComponent<CharacterController>();

        if (!IsServer && controller != null)
            controller.enabled = false;

        if (IsServer)
        {
            startPosition = transform.position;
            previousPosition = startPosition;
            flightTime = 0f;

            if (!destinationInitialized)
            {
                destination = startPosition + transform.forward * 10f;
            }

            transform.rotation = Quaternion.LookRotation(Vector3.up);
        }
    }

    private void Update()
    {
        if (!IsServer || hit || !alive.Value)
            return;

        if (controller == null || !controller.enabled)
            return;

        MoveAlongArc();
    }

    private void MoveAlongArc()
    {
        previousPosition = transform.position;
        flightTime += Time.deltaTime;

        float duration = Mathf.Max(0.1f, flightDuration);
        float t = Mathf.Clamp01(flightTime / duration);

        float ascentT = Mathf.Clamp01(t / ascentFraction);
        float horizontalT = Mathf.Clamp01(
            (t - ascentFraction) / (1f - ascentFraction)
        );

        float smoothAscent = ascentT * ascentT * (3f - 2f * ascentT);

        Vector3 horizontalStart = new Vector3(
            startPosition.x, 0f, startPosition.z
        );

        Vector3 horizontalEnd = new Vector3(
            destination.x, 0f, destination.z
        );

        Vector3 horizontalPosition = Vector3.Lerp(
            horizontalStart,
            horizontalEnd,
            horizontalT * horizontalT * (3f - 2f * horizontalT)
        );

        float arc = arcHeight * 4f * t * (1f - t);

        float y = Mathf.Lerp(
            startPosition.y,
            destination.y,
            t
        ) + arc;

        Vector3 desiredPosition = new Vector3(
            horizontalPosition.x,
            y,
            horizontalPosition.z
        );

        Vector3 trajectoryDirection = desiredPosition - transform.position;

        if (trajectoryDirection.sqrMagnitude > 0.0001f)
        {
            Quaternion desiredRotation =
                Quaternion.LookRotation(trajectoryDirection.normalized);

            float rotationMultiplier = Mathf.Lerp(
                0.15f,
                1f,
                Mathf.SmoothStep(0f, 1f, t)
            );

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                desiredRotation,
                rotateSpeed * rotationMultiplier * Time.deltaTime
            );
        }

        Vector3 movement = desiredPosition - transform.position;
        controller.Move(movement);

        Vector3 moved = transform.position - previousPosition;

        if (moved.sqrMagnitude > 0.0001f)
        {
            if (Physics.SphereCast(
                    previousPosition,
                    hitDistance,
                    moved.normalized,
                    out RaycastHit hitInfo,
                    moved.magnitude,
                    Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Collide))
            {
                if (hitInfo.collider.CompareTag("Player"))
                {
                    Explode();
                    return;
                }
            }
        }

        if (t >= 1f ||
            Vector3.Distance(transform.position, destination) <= hitDistance)
        {
            Explode();
        }
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (!IsServer || hit)
            return;

        if (collision.collider.CompareTag("Player"))
        {
            Explode();
        }
    }
    
    private void Explode()
    {
        if (!IsServer || hit)
            return;

        hit = true;

        if (DeathParticles != null)
        {
            var go = Instantiate(DeathParticles, transform.position, Quaternion.identity);
            go.GetComponent<NetworkObject>().Spawn(true);
        }

        Despawn();
    }

    private void Despawn()
    {
        if (IsServer && NetworkObject != null && NetworkObject.IsSpawned)
            NetworkObject.Despawn();
    }

    // ================== DAMAGE ==================

    public bool IsAlive()
    {
        return alive.Value;
    }

    public bool TakeDamage(float dmg, bool armorBreak = false)
    {
        if (!IsServer || !alive.Value)
            return !alive.Value;

        health.Value -= dmg;

        if (health.Value <= 0)
        {
            health.Value = 0;
            alive.Value = false;

            SpawnEnergyOrb();
            Explode();
            Despawn();

            return true;
        }

        return false;
    }

    protected void SpawnEnergyOrb()
    {
        if (Random.value > energyDropChance || energyOrbPrefab == null)
            return;

        Vector3 pos = transform.position + Vector3.up;

        GameObject orb = Instantiate(
            energyOrbPrefab,
            pos,
            Quaternion.identity
        );

        orb.GetComponent<NetworkObject>().Spawn(true);
    }

    public GameObject GetGameObject() => gameObject;

    public ulong GetNetworkId() => NetworkObjectId;

    public float GetHealth() => health.Value;

    public float GetMaxHealth() => maxHealth;

    public Transform GetHeadTransform() => headTransform;

    public string GetName() => enemyName;

    public IDamagable.Sex GetSex() => IDamagable.Sex.Tech;
}