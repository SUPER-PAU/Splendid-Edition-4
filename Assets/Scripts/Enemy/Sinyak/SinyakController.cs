using Unity.Netcode;
using UnityEngine;

public class SinyakController : BossMelee
{
    [SerializeField] protected GameObject delayedExplosionPrefab;
    
    protected override void StartAttack()
    {
        if (isSecondPhase)
        {
            AppearRpc();
        }
        isAttacking = true;
        attackTimer = attackCooldown;

        SetMovement(false);

        int attackType = Random.Range(1, 3);

        animator.SetInteger("AttackId", attackType);
        animator.SetBool("Attack", true);
    }
    
    public void SpawnExplosion()
    {
        if (!IsServer) return;
        var e = Instantiate(delayedExplosionPrefab, transform.position, Quaternion.identity);
        e.GetComponent<DelayedExplosion>().FollowTarget(gameObject);
        e.GetComponent<NetworkObject>().Spawn(true);
    }
    
    public void StartFastDash()
    {
        moveSpeed += 11f;
        SetMovement(true);
    }

    public void EndFastDash()
    {
        moveSpeed -= 11f;
        SetMovement(false);
    }
    
}
