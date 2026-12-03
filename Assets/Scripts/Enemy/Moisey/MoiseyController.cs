using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class MoiseyController : BossMelee
{
    [Header("Delayed Explosion")] 
    [SerializeField] protected GameObject delayedExplosionPrefab;
    
    [Header("Jump Settings")]
    [SerializeField] protected float jumpGravity = -18f;
    [SerializeField] protected float jumpForwardSpeed = 4f;

    protected bool isJumping = false;
    protected Vector3 jumpDirection;
    protected float jumpVelocity;

    protected int prevAttack = -1;
    private int totalAttacks = 4;
    
    [Header("Small Explosions")]
    [SerializeField] protected List<Transform>  smallExplosionsTransforms = new List<Transform>();
    [SerializeField] protected GameObject smallExplosionPrefab;
    
    
    protected override void Update()
    {
        if (!IsServer) return;
        
        if (!alive.Value) return;

        if (isJumping)
        {
            UpdateJump();
            return;
        }
        if (applyGravity)
            ApplyGravity();
        
        playersInZone = bossRoom.GetPlayersInZone();
        if (playersInZone.Count == 0) return;

        if (currentTarget == null)
            PickRandomTarget();
        
        if (!isAttacking)
        {
            // === ATTACK TIMER ===
            if (attackTimer > 0)
                attackTimer -= Time.deltaTime;

            // === Start attack if close enough ===
            float dist = Vector3.Distance(transform.position, currentTarget.position);
            if (dist <= attackDistance && attackTimer <= 0)
            {
                StartAttack();
                return;
            }
        }
        
        // === Move towards target ===
        if (canMove)
            ChaseTarget();
    }
    
    protected override void StartAttack()
    {
        isAttacking = true;
        attackTimer = attackCooldown;
        
        SetMovement(false);
        
        int attackType = Random.Range(1, totalAttacks + 1); // Анимации Attack1, Attack2, Attack3, Attack4
        
        if (attackType == prevAttack)
        {
            attackType = (attackType % totalAttacks) + 1;
        }
        
        prevAttack = attackType;
        
        animator.SetInteger("AttackId", attackType);
        animator.SetBool("Attack", true);
    }
    
    protected void StartJump(float jumpHeight)
    {
        if (!IsServer)
            return;

        if (!controller.enabled)
            return;

        Vector3 direction = currentTarget.transform.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude > 0.01f)
        {
            jumpDirection = direction.normalized;

            transform.rotation = Quaternion.LookRotation(jumpDirection);
        }
        else
        {
            jumpDirection = transform.forward;
        }

        isJumping = true;

        jumpVelocity = Mathf.Sqrt(jumpHeight * -2f * jumpGravity);

    }
    
    protected void UpdateJump()
    {
        if (!IsServer)
            return;

        if (!isJumping)
            return;

        jumpVelocity += jumpGravity * Time.deltaTime;

        Vector3 movement = jumpDirection * jumpForwardSpeed;
        movement.y = jumpVelocity;

        CollisionFlags flags = controller.Move(
            movement * Time.deltaTime
        );

        if (controller.isGrounded && jumpVelocity <= 0f)
        {
            isJumping = false;
            jumpVelocity = 0f;
        }
    }
    
    public void StartFastDash()
    {
        moveSpeed += 5f;
        SetMovement(true);
    }

    public void EndFastDash()
    {
        moveSpeed -= 5f;
        SetMovement(false);
    }

    public override void StartDash()
    {
        moveSpeed += 3f;
        SetMovement(true);
    }
    
    public override void EndDash()
    {
        moveSpeed -= 3f;
        SetMovement(false);
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        isSecondPhase = true;

        moveSpeed *= 1.25f;
        attackCooldown /= 3f;
        
        animator.SetFloat("AttackSpeed", 1.25f);
    }
    
    public void SpawnExplosion()
    {
        if (!IsServer) return;
        var e = Instantiate(delayedExplosionPrefab, transform.position, Quaternion.identity);
        e.GetComponent<DelayedExplosion>().FollowTarget(gameObject);
        e.GetComponent<NetworkObject>().Spawn(true);
    }

    public void SpawnExplosionId(int pointId)
    {
        if (!IsServer) return;
        
        var e = Instantiate(smallExplosionPrefab, smallExplosionsTransforms[pointId].position, Quaternion.identity);
        e.GetComponent<NetworkObject>().Spawn(true);
    }
    
    public override void PlayVoice()
    {
        if (isSecondPhase)
            PlayRandomClip(voiceClips);
    }
    
    protected override void OnBossDied()
    {
        
        if (animator) animator.enabled = false;
        
        if (controller) controller.enabled = false;
        if (navMeshAgent)
        {
            navMeshAgent.isStopped = true;
            navMeshAgent.enabled = false;
        }
        if (!NetworkManager.Singleton.IsServer) return;
        SpawnDrop();
        foreach (var PlayerUI in CurrentLocationManager.Instance.plaeyrsBossUI)
        {
            PlayerUI.RemoveBossBarClientRpc(NetworkObjectId);
        }
        if (IsServer)
            CurrentLocationManager.Instance.OnBossDied();
        if (bossRoom)
            bossRoom.OnBossDied();
        LayerUtils.SetLayerRecursively(gameObject, "Default");
        StartCoroutine(DestroyAfterSeconds(1f));
    }
}
