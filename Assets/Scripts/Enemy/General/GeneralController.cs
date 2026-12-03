using Unity.Netcode;
using UnityEngine;

public class GeneralController : BossMelee
{
    [SerializeField] private float shieldAttackCooldown = 13f;
    private float shieldAttackTimer = 5f;
    
    protected new void Update()
    {
        base.Update();

        if (!IsServer) return;
        if (!alive.Value) return;

        shieldAttackTimer -= Time.deltaTime;

        if (shieldAttackTimer <= 0f && !isAttacking)
        {
            StartShieldAttack();
            shieldAttackTimer = shieldAttackCooldown;
        }
    }
    
    protected override void StartAttack()
    {
        if (isSecondPhase)
        {
            AppearRpc();
        }
        isAttacking = true;
        attackTimer = attackCooldown;

        SetMovement(false); // стопаем движение

        int attackType = Random.Range(1, 3); // Анимации Attack1, Attack2

        animator.SetInteger("AttackId", attackType);
        animator.SetBool("Attack", true);
    }
    
    private void StartShieldAttack()
    {
        isAttacking = true;
        SetMovement(false);

        animator.SetInteger("AttackId", 3);
        animator.SetBool("Attack", true);
    }
    
    public void ShieldAttack()
    {
        if (!IsServer) return;
        if (isSecondPhase)
        {
            foreach (var bossController in bossRoom.GetBosses())
            {
                bossController.ActivateShield();
            }
        }
        else
            ActivateShield();
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        isSecondPhase = true;
        attackCooldown /= 2f;
        shieldAttackCooldown -= 5f;
        animator.SetBool("SecondPhase", true);
    }
    
    public override void StartDash()
    {
        moveSpeed *= 1.7f;
        SetMovement(true);
    }

    public override void EndDash()
    {
        moveSpeed /= 1.7f;
        SetMovement(false);
    }
    
    public override void PickRandomTarget()
    {
        if (playersInZone == null || playersInZone.Count == 0)
            return;

        float closestDist = float.MaxValue;
        Transform closest = null;

        foreach (var player in playersInZone)
        {
            float dist = Vector3.Distance(transform.position, player.position);

            if (dist < closestDist)
            {
                closestDist = dist;
                closest = player;
            }
        }

        currentTarget = closest;
    }
}
