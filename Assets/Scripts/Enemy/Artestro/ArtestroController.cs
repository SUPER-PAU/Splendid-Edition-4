using System.Collections.Generic;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

public class ArtestroController : BossMelee
{
    [Header("Knife Attack")]
    [SerializeField] protected GameObject bulletPrefab;
    [SerializeField] protected Transform bulletSpawnPoint1;
    [SerializeField] protected Transform bulletSpawnPoint2;
    [SerializeField] protected float bulletDamage;
    [SerializeField] protected List<AudioClip> bulletSounds;
    
    [Header("Slash Attack")]
    [SerializeField] protected GameObject bulletSlashPrefab;
    [SerializeField] protected float bulletSlashDamage;

    [Header("Delayed Explosion")] 
    [SerializeField] protected GameObject delayedExplosionPrefab;
    
    [Header("Jump Settings")]
    [SerializeField] protected float jumpGravity = -18f;
    [SerializeField] protected float jumpForwardSpeed = 4f;

    protected bool isJumping = false;
    protected Vector3 jumpDirection;
    protected float jumpVelocity;
    
    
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
        
        // If already attacking — wait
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
        moveSpeed += 25f;
        SetMovement(true);
    }

    public void EndFastDash()
    {
        moveSpeed -= 25f;
        SetMovement(false);
    }

    public void Jump()
    { 
        StartJump(1f);
    }

    public void HighJump()
    {
        StartJump(5f);
    }
    
    public void StartGliding()
    {
        isJumping = false;
        applyGravity = false;
    }

    public void StopGliding()
    {
        isJumping = true;
        applyGravity = true;
        jumpVelocity = -5f;
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        isSecondPhase = true;

        moveSpeed *= 1.2f;
        attackCooldown /= 2f;
        
        animator.SetFloat("AttackSpeed", 1.5f);
    }

    public void ShootBulletAttack(int spawnPoint)
    {
        switch (spawnPoint)
        {
            case 0: ShootBullet(bulletSpawnPoint1);
                break;
            case 1: ShootBullet(bulletSpawnPoint2);
                break;
        }
    }
    
    protected override void StartAttack()
    {
        isAttacking = true;
        attackTimer = attackCooldown;

        SetMovement(false);

        int maxAttacks = 5;
        int attackType = Random.Range(1, maxAttacks); // Анимации Attack1, Attack2, Attack3, Attack4

        animator.SetInteger("AttackId", attackType);
        animator.SetBool("Attack", true);
    }
    
    protected void ShootBullet(Transform spawnPoint)
    {
        if (!IsServer) return;
        if (!alive.Value) return;
        if (currentTarget == null) return;
            
        Vector3 dir = (currentTarget.position + new Vector3(0f, +1f, 0f)) - (spawnPoint.position);
        Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
        spawnPoint.rotation = targetRot;
        
        GameObject bullet = Instantiate(bulletPrefab, spawnPoint.position, targetRot);

        NetworkObject bulletNetObj = bullet.GetComponent<NetworkObject>();
        
        BulletProjectile projectile = bullet.GetComponent<BulletProjectile>();
        projectile.SetDamage(bulletDamage);
            
        bulletNetObj.Spawn();
            
        PlayShootSoundRpc();
        
        isAttacking = false;
    }
    
    [Rpc(SendTo.Everyone)]
    protected void PlayShootSoundRpc()
    {
        if (bulletSounds.Count == 0)
        {
            return;
        }

        int index = Random.Range(0, bulletSounds.Count);
        audioSource.PlayOneShot(bulletSounds[index]);
    }
    
    public void SpawnSlashes()
    {
        if (!IsServer) return;
        foreach (var player in bossRoom.GetPlayersInZone())
        {
            Vector3 dir = (player.position - transform.position).normalized;
            Quaternion baseRot = Quaternion.LookRotation(dir, Vector3.up);

            baseRot.x = 0;
            baseRot.z = 0;

            SpawnSlash(baseRot);

        }
    }
    
    protected void SpawnSlash(Quaternion rot)
    {
        GameObject bullet = Instantiate(
            bulletSlashPrefab,
            transform.position,
            rot
        );

        SlashBullet projectile = bullet.GetComponent<SlashBullet>();
        projectile.SetDamage(bulletSlashDamage);

        NetworkObject netObj = bullet.GetComponent<NetworkObject>();
        netObj.Spawn(true);
    }
    
    public void SpawnExplosion()
    {
        if (!IsServer) return;
        var e = Instantiate(delayedExplosionPrefab, transform.position, Quaternion.identity);
        e.GetComponent<DelayedExplosion>().FollowTarget(gameObject);
        e.GetComponent<NetworkObject>().Spawn(true);
    }
    
    
    public override void PlayVoice()
    {
        if (isSecondPhase)
            PlayRandomClip(voiceClips);
    }

    
}
