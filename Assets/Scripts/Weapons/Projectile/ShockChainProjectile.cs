using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class ShockChainProjectile : NetworkBehaviour
{
    [Header("Chain Settings")]
    [SerializeField] private float chainRadius = 8f;
    [SerializeField] private float chainDelay = 0.2f;
    [SerializeField] private int maxTargets = 8;

    [Header("Damage")]
    [SerializeField] private float damage = 25f;
    [SerializeField] private float healPerHit = 5f;

    [Header("Line")]
    [SerializeField] private GameObject chainLinePrefab;

    [Header("Layers")]
    [SerializeField] private LayerMask enemyLayer;

    private NetworkPlayerObj owner;

    private readonly HashSet<ulong> hitTargets = new HashSet<ulong>();

    private bool started;

    public void Init(NetworkPlayerObj owner, float damage, float rangeMultiplier, float durationMultiplier)
    {
        this.owner = owner;
        this.damage = damage;
        this.chainRadius *= rangeMultiplier;
        this.maxTargets = (int)(maxTargets * durationMultiplier);
    }

    public void StartChain(Vector3 startPos, Vector3 direction, Vector3 endPos)
    {
        if (!IsServer || started)
            return;

        started = true;
        
        SpawnChainLine(
            startPos,
            endPos
        );

        StartCoroutine(ChainRoutine(transform.position, direction));
    }

    private IEnumerator ChainRoutine(Vector3 startPosition, Vector3 direction)
    {
        // Находим первого врага по направлению выстрела
        NetworkObject firstTarget = FindFirstTarget(startPosition, direction);
        
        if (firstTarget == null)
        {
            GetComponent<NetworkObject>().Despawn();
            yield break;
        }

        NetworkObject previousTarget = null;
        NetworkObject currentTarget = firstTarget;

        int targetCount = 0;

        while (currentTarget != null && targetCount < maxTargets)
        {
            if (hitTargets.Contains(currentTarget.NetworkObjectId))
                break;

            hitTargets.Add(currentTarget.NetworkObjectId);
            
            if (previousTarget != null)
            {
                SpawnChainLine(
                    previousTarget.transform.position + new Vector3(0, 1f, 0),
                    currentTarget.transform.position + new Vector3(0, 1f, 0)
                );
            }

            // Наносим урон
            IDamagable damagable =
                currentTarget.GetComponentInChildren<IDamagable>();

            if (damagable == null || !damagable.IsAlive())
                break;

            bool isDead = damagable.TakeDamage(damage);

            // Hitmark + лечение игрока
            owner.OnEnemyHitClientRpc(damagable.GetNetworkId(), damage, isDead);

            if (healPerHit > 0f)
            {
                owner.playerHealth.Heal(healPerHit);
            }

            targetCount++;

            // Ищем следующую цель
            NetworkObject nextTarget =
                FindNextTarget(currentTarget.transform.position);

            if (nextTarget == null)
                break;

            previousTarget = currentTarget;
            currentTarget = nextTarget;

            yield return new WaitForSeconds(chainDelay);
        }

        GetComponent<NetworkObject>().Despawn();
    }

    private NetworkObject FindFirstTarget(
        Vector3 origin,
        Vector3 direction)
    {
        Ray ray = new Ray(origin, direction);

        if (!Physics.Raycast(
                ray,
                out RaycastHit hit,
                chainRadius * 2f,
                enemyLayer))
        {
            return null;
        }

        return hit.collider
            .GetComponentInParent<NetworkObject>();
    }

    private NetworkObject FindNextTarget(Vector3 position)
    {
        Collider[] hits = Physics.OverlapSphere(
            position,
            chainRadius,
            enemyLayer
        );

        NetworkObject closest = null;
        float closestDistance = float.MaxValue;

        foreach (Collider hit in hits)
        {
            NetworkObject target =
                hit.GetComponentInParent<NetworkObject>();

            if (target == null)
                continue;

            if (target == owner.NetworkObject)
                continue;

            if (hitTargets.Contains(target.NetworkObjectId))
                continue;

            IDamagable damageable =
                target.GetComponentInChildren<IDamagable>();

            if (damageable == null || !damageable.IsAlive())
                continue;

            float distance =
                Vector3.Distance(position, target.transform.position);

            if (distance < closestDistance)
            {
                closestDistance = distance;
                closest = target;
            }
        }

        return closest;
    }

    private void SpawnChainLine(Vector3 from, Vector3 to)
    {
        if (chainLinePrefab == null)
            return;

        GameObject line =
            Instantiate(chainLinePrefab, from, Quaternion.identity);

        NetworkObject networkObject =
            line.GetComponent<NetworkObject>();

        networkObject.Spawn(true);

        ShockChainLine chain =
            line.GetComponent<ShockChainLine>();

        chain.SetPointsClientRpc(from, to);
    }
}