using System.Collections;
using System.Collections.Generic;
using Enemy;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.Serialization;

public class BossMelee : BossController, IEnemy
{
    [Header("Move Settings")]
    [SerializeField] protected float moveSpeed = 5f;
    [SerializeField] protected float rotationSpeed = 6f;
    [SerializeField] protected float closeDistance = 0.8f;
    protected bool applyGravity = true;
    
    [Header("Attack Settings")]
    
    [SerializeField] protected int meleeDamage = 40;
    public float meleeRadius = 2f;           // радиус удара
    public float meleeAngle = 120f;          // угол "перед собой"
    [SerializeField] protected float attackDistance = 2f;
    
    [Header("Refs")]
    protected RagdollController ragdoll;
    
    [SerializeField] protected DissolveObject dissolveBody;
    [SerializeField] protected DissolveObject dissolveWeapon;
    
    [SerializeField] protected List<ParticleSystem> attackSlashList;
    [SerializeField] protected List<AudioClip> voiceClips;
    [SerializeField] protected List<AudioClip> attackClips;
    [SerializeField] protected List<AudioClip> footstepClips;
    
    
    protected virtual void Start()
    {
        DefaultSetup();
        ragdoll = GetComponent<RagdollController>();
        if (ragdoll != null)
            StartCoroutine(StartRagdoll());

        if (IsServer)
            moveSpeed += (1.5f * (GameModeManager.Instance.PlayerCount - 1));
    }

    protected IEnumerator StartRagdoll()
    {
        if (ragdoll == null) yield break;
        yield return new WaitForSeconds(0.5f);
        ragdoll.SetColliders(true);
    }

    // === MAIN UPDATE ===
    protected virtual void Update()
    {
        if (!IsServer) return;
        
        if (!alive.Value) return;
        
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

    // =======================================================================
    //                               TARGET LOGIC
    // =======================================================================

    /// <summary>
    /// Выбрать случайного игрока.
    /// </summary>
    public virtual void PickRandomTarget()
    {
        if (playersInZone.Count == 0) return;
        int index = Random.Range(0, playersInZone.Count);

        currentTarget = playersInZone[index];
    }

    // =======================================================================
    //                               MOVEMENT
    // =======================================================================

    protected void ChaseTarget()
    {
        if (currentTarget == null) return;
        
        if (canRotate)
        {
            Vector3 dir = currentTarget.position - transform.position;
            dir.y = 0;
            dir.Normalize();

            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationSpeed * Time.deltaTime);
        }
        
        if (Vector3.Distance(transform.position, currentTarget.position) <= closeDistance)
        {
            animator.SetBool("isRunning", false);
            return;
        }
        
        controller.Move(transform.forward * moveSpeed * Time.deltaTime);
        animator.SetBool("isRunning", true);
    }

    /// <summary>
    /// Для анимаций — включить/выключить движение.
    /// </summary>
    protected override void SetMovement(bool enabled)
    {
        canMove = enabled;
        animator.SetBool("isRunning", canMove);
    }

    public virtual void StartDash()
    {
        SetMovement(true);
    }

    public virtual void EndDash()
    {
        SetMovement(false);
    }

    public void DisableRotation()
    {
        canRotate = false;
    }

    public void EnableRotation()
    {
        canRotate = true;
    }
    
    // =======================================================================
    //                                   ATTACK
    // =======================================================================

    protected virtual void StartAttack()
    {
        if (isSecondPhase)
        {
            AppearRpc();
        }
        isAttacking = true;
        attackTimer = attackCooldown;

        SetMovement(false); // стопаем движение

        int attackType = Random.Range(1, 4); // Анимации Attack1, Attack2, Attack3

        animator.SetInteger("AttackId", attackType);
        animator.SetBool("Attack", true);
    }

    /// <summary>
    /// Вызывается событием анимации
    /// </summary>
    public void PerformMeleeAttack()
    {
        if (!IsServer) return;

        // Находим всех игроков поблизости
        Collider[] hits = Physics.OverlapSphere(transform.position, meleeRadius);

        foreach (var col in hits)
        {
            if (!col.CompareTag("Player")) continue;
            IDamagable dmg = col.GetComponentInParent<IDamagable>();
            if (dmg == null || !dmg.IsAlive()) continue;

            Transform target = col.transform;

            // 1. Проверяем расстояние
            float dist = Vector3.Distance(transform.position, target.position);
            if (dist > meleeRadius) continue;

            // 2. Проверяем угол (атака только вперед)
            Vector3 toTarget = (target.position - transform.position).normalized;
            float angle = Vector3.Angle(transform.forward, toTarget);
            if (angle > meleeAngle / 2f) continue;

            // 3. Наносим урон
            dmg.TakeDamage(meleeDamage);
        }
    }


    /// <summary>
    /// Вызывается в конце анимации атаки.
    /// </summary>
    public virtual void EndAttack()
    {
        isAttacking = false;
        SetMovement(true);

        // после атаки выбираем нового случайного игрока
        PickRandomTarget();
        if (isSecondPhase)
        {
            DisappearRpc();
        }
        animator.SetBool("Attack", false);
        
    }
    
    [Rpc(SendTo.Everyone)]
    public virtual void DisappearRpc()
    {
        if (dissolveWeapon && dissolveBody)
        {
            dissolveBody.Dissapear();
            dissolveWeapon.Dissapear();
        }
    }
    [Rpc(SendTo.Everyone)]
    public virtual void AppearRpc()
    {
        if (dissolveWeapon && dissolveBody)
        {
            dissolveBody.Appear();
            dissolveWeapon.Appear();
        }
    }
    
    public void PlayMeleeSlashEffect(int id)
    {
        attackSlashList[id].Play();
    }

    public void DissolveWeapon()
    {
        if (dissolveWeapon)
            dissolveWeapon.Dissapear();
    }

    public void AppearWeapon()
    {
        if (dissolveWeapon)
            dissolveWeapon.Appear();
    }

    // =======================================================================
    //                                   HP
    // =======================================================================
    
    
    [Rpc(SendTo.Everyone)]
    protected override void DieRpc()
    {
        OnBossDied();
        if (dissolveBody)
            dissolveBody.Appear();
        if (ragdoll)
            ragdoll.Activate();
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        isSecondPhase = true;

        // исчезаем при входе в фазу
        DisappearRpc();
        // можно увеличить скорость атаки / движения
        moveSpeed *= 1.2f;
        attackCooldown /= 2f;
    }
    

    // =======================================================================
    //                                 AUDIO
    // =======================================================================
    
    public virtual void PlayVoice()
    {
        PlayRandomClip(voiceClips);
    }

    public void PlayAttack()
    {
        PlayRandomClip(attackClips);
    }

    public void PlayFootstep()
    {
        PlayRandomClip(footstepClips, 0.8f); // можно уменьшить громкость шагов
    }
    
    protected void PlayRandomClip(List<AudioClip> clips, float volume = 1f)
    {
        if (audioSource == null) return;
        if (clips == null || clips.Count == 0) return;

        AudioClip clip = clips[UnityEngine.Random.Range(0, clips.Count)];
        if (clip == null) return;

        audioSource.PlayOneShot(clip, volume);
    }
    
    // ===================================== Melee Range =====================================
    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;

        // радиус удара
        Gizmos.DrawWireSphere(transform.position, meleeRadius);

        // угол атаки
        Vector3 left = Quaternion.Euler(0, -meleeAngle / 2f, 0) * transform.forward;
        Vector3 right = Quaternion.Euler(0, meleeAngle / 2f, 0) * transform.forward;

        Gizmos.color = Color.yellow;

        Gizmos.DrawLine(transform.position, transform.position + left * meleeRadius);
        Gizmos.DrawLine(transform.position, transform.position + right * meleeRadius);
    }
    
    public float GetHealth()
    {
        return health.Value;
    }

    public float GetMaxHealth()
    {
        return maxHealth.Value;
    }
}
