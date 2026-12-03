using System.Collections;
using System.Collections.Generic;
using Enemy;
using Unity.Netcode;
using UnityEngine;

public class TankMovement : RangedEnemy
{

    public GameObject explosionPrefab;
    public List<Transform> explosionsTransforms = new List<Transform>();
    [SerializeField] protected List<TurretController> turrets;
    [SerializeField] protected List<Rigidbody> rigidbodies = new List<Rigidbody>();
    [SerializeField] protected GameObject removeObjectOnDeath;

    protected override void Update()
    {
        if (!IsServer) return;
        if (!alive.Value) return;

        if (targetTimer <= 0f)
        {
            FindClosestPlayer();
            if (turrets.Count > 0)
            {
                foreach (var turret in turrets)
                {
                    turret.SetTarget(currentTarget);
                }
            }
            
            targetTimer = targetUpdateInterval;
        }
        
        if (currentTarget == null) return;

        float dist = Vector3.Distance(transform.position, currentTarget.position);
        
        if (!HasLineOfSight()) return;
        // !=== CHASE LOGIC ===!
        if (dist <= chaseDistance && dist > closeDistance)
        {
            if (!Mathf.Approximately(chaseDistance, triggeredChaseDistance))
                chaseDistance = triggeredChaseDistance;

            ChasePlayer();
        }
        else if (dist <= closeDistance)
        {
            if (animator != null)
                animator.SetFloat("Speed", 0f);
            
            //  StopAndLook();
        }
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void DieRpc()
    {
        
        if (NetworkManager.Singleton.IsServer)
        {
            if (animator != null)
                animator.SetBool("Death", true);
            alive.Value = false;
            if (explosionsTransforms.Count <= 0)
                SpawnPrefab(explosionPrefab, transform.position);
            else
                StartCoroutine(StartExplodingCoroutine());
            if (agent != null)
            {
                agent.isStopped = true;
                agent.enabled = false;
            }
        }
        
        // controller.enabled = false;
        StartCoroutine(StartDestroy(30f));
        foreach (var turret in turrets)
        {
            turret.Disable();
            Rigidbody rb = turret.gameObject.GetComponent<Rigidbody>();
            if (rb == null) continue;
            rb.isKinematic = false;
            rb.useGravity = true;
        }
        
        foreach (var rb in rigidbodies)
        {
            rb.isKinematic = false;
            rb.useGravity = true;
        }

        var anim = GetComponent<Animation>();
        if (anim != null)
            anim.Stop();
            
        
        if (removeObjectOnDeath != null)
            removeObjectOnDeath.SetActive(false);
        
        foreach (var particle in deathEffects)
        {
            particle.Play();
        }
        LayerUtils.SetLayerRecursively(gameObject, "Default");
    }
    
    protected void SpawnPrefab(GameObject prefab, Vector3 position)
    {
        if (!IsServer) return;
        if (prefab == null)
        {
            Debug.LogError("Explosion prefab not assigned!");
            return;
        }

        GameObject go = Instantiate(prefab, position, Quaternion.identity);
        
        var netObj = go.GetComponent<NetworkObject>();
        
        if (netObj != null)
            netObj.Spawn();
    }

    protected IEnumerator StartExplodingCoroutine()
    {
        foreach (var t in explosionsTransforms)
        {
            SpawnPrefab(explosionPrefab, t.position);
            yield return new WaitForSeconds(0.5f);
        }
    }
}
