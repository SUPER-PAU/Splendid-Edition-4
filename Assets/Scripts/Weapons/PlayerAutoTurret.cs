using System.Collections;
using Enemy;
using Unity.Netcode;
using UnityEngine;

public class PlayerAutoTurret : NetworkBehaviour
{
    public float lifetime = 20f;
    
    [Header("Targeting")]
    public float radius = 15f;
    public float fireRate = 0.2f;
    public LayerMask enemyLayer;
    public LayerMask obstacleLayer;

    [Header("Damage")]
    public float damage = 15f;
    
    [Header("Rotation")]
    public Transform headTransform;
    public float rotationSpeed = 8f;

    [Header("Visual")]
    public GameObject tracerPrefab;
    public Transform shootPoint;

    public ParticleSystem shootEffect;
    public AudioClip shootSound;
    
    [Header("Settings")]
    [SerializeField] protected float gravity = -9.81f;

    private float velocityY = 0f;
    private Vector3 shootDiffY = new Vector3() { x = 0, y = 0.6f, z = 0 };
    
    private CharacterController controller;
    private float fireTimer;
    private NetworkPlayerObj owner;
    private AudioSource audioSource;
    private Rigidbody rb;
    
    private Collider[] hits = new Collider[20];
    private Transform currentTarget;
    
    private void Awake()
    {
        audioSource =  GetComponent<AudioSource>();
        rb = GetComponent<Rigidbody>();
        controller = GetComponent<CharacterController>();
    }

    public void Init(NetworkPlayerObj ownerPlayer, float damageBoost, float rangeBoost, float timeBoost)
    {
        owner = ownerPlayer;
        damage *= damageBoost;
        radius *= rangeBoost;
        lifetime *= timeBoost;
        if (IsServer)
        {
            StartCoroutine(LifetimeRoutine());
        }
    }

    private void Update()
    {
        if (!IsServer) return;

        ApplyGravity();
        UpdateTarget();
        RotateToTarget();

        fireTimer += Time.deltaTime;

        if (currentTarget != null && fireTimer >= fireRate)
        {
            fireTimer = 0f;
            Shoot(currentTarget);
        }
    }
// ===================== TARGET =====================
    void UpdateTarget()
    {
        int count = Physics.OverlapSphereNonAlloc(
            transform.position,
            radius,
            hits,
            enemyLayer
        );

        float closestDist = float.MaxValue;
        Transform bestTarget = null;

        for (int i = 0; i < count; i++)
        {
            Transform t = hits[i].transform;

            // if (!IsVisible(t)) continue;

            float dist = Vector3.Distance(transform.position, t.position);
            if (dist < closestDist)
            {
                closestDist = dist;
                bestTarget = t;
            }
        }

        currentTarget = bestTarget;
    }

    // ===================== ROTATION =====================
    void RotateToTarget()
    {
        if (currentTarget == null || headTransform == null) return;

        Vector3 direction = (currentTarget.position + shootDiffY - headTransform.position);

        if (direction == Vector3.zero) return;

        Quaternion targetRot = Quaternion.LookRotation(direction, Vector3.up);

        headTransform.rotation = Quaternion.Slerp(
            headTransform.rotation,
            targetRot,
            Time.deltaTime * rotationSpeed
        );
    }

    // ===================== VISIBILITY =====================
    bool IsVisible(Transform target)
    {
        Vector3 dir = (target.position + shootDiffY - shootPoint.position).normalized;

        if (Physics.Raycast(
                shootPoint.position,
                dir,
                out RaycastHit hit,
                radius,
                obstacleLayer))
        {
            if (hit.transform != target)
                return false;
        }

        return true;
    }

    // ===================== SHOOT =====================
    void Shoot(Transform target)
    {
        Vector3 origin = shootPoint.position;
        Vector3 dir = (target.position + shootDiffY - origin).normalized;

        if (Physics.Raycast(origin, dir, out RaycastHit hit, radius))
        {
            var enemy = hit.collider.GetComponentInParent<IEnemy>();

            if (enemy != null && owner != null)
            {
                owner.ApplyHit(enemy.GetNetworkId(), damage);
                SpawnTracerClientRpc(origin, hit.point);
            }
            
        }
    }

    // ===================== VISUAL =====================
    [Rpc(SendTo.Everyone)]
    void SpawnTracerClientRpc(Vector3 start, Vector3 end)
    {
        audioSource.PlayOneShot(shootSound);
        shootEffect.Play();
        SpawnTracer(start, end);
    }
    
    public void SpawnTracer(Vector3 origin, Vector3 endPoint)
    {
        GameObject tracer = Instantiate(
            tracerPrefab,
            origin,
            Quaternion.identity
        );
        float speed = Random.Range(280f, 440f);

        tracer.GetComponent<BulletTracer>()
            .Init(endPoint, speed);
    }
    
    // ===================== LIFETIME =====================
    IEnumerator LifetimeRoutine()
    {
        yield return new WaitForSeconds(lifetime);

        if (IsServer)
        {
            GetComponent<NetworkObject>().Despawn();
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
        Gizmos.DrawWireSphere(transform.position, radius);
    }
}
