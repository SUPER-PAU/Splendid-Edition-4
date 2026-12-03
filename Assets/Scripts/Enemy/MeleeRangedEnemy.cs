
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Enemy
{
    public class MeleeRangedEnemy : RangedEnemy
    {
        [Header("Melee Attack")]
        [SerializeField] private int meleeDamage = 25;
        [SerializeField] private float meleeAttackDistance = 2f;
        [SerializeField] private float meleeRadius = 2f;
        [SerializeField] private float meleeAngle = 120f;
        [SerializeField] private float meleeAttackCooldown = 1.5f;
        
        
        [SerializeField] protected List<ParticleSystem> attackSlashList;
        [SerializeField] protected List<AudioClip> meleeSlashSounds;

        [Header("Rush")]
        [SerializeField] private float rushCooldown = 8f;
        [SerializeField] private float rushSpeedMultiplier = 2.5f;
        [SerializeField] private float rushRotationSpeed = 12f;
        [SerializeField] private float maxRushDuration = 8f;

        [Header("Hybrid Settings")]
        [SerializeField] private bool canUseRangedWeapon = true;

        private bool isRushing;
        private bool isMeleeAttacking;

        private float rushTimer;
        private float rushDurationTimer;
        private float meleeAttackTimer;

        private float normalAgentSpeed;

        protected override void Start()
        {
            base.Start();

            if (agent != null)
            {
                normalAgentSpeed = moveSpeed;
                agent.speed = normalAgentSpeed;
            }

            rushTimer = rushCooldown * (Random.Range(0.2f, 1.5f));
            meleeAttackTimer = 0f;
        }

        protected override void Update()
        {
            if (!IsServer || !alive.Value)
                return;

            if (agent == null || !agent.enabled)
                return;

            targetTimer -= Time.deltaTime;

            if (targetTimer <= 0f)
            {
                FindClosestPlayer();
                targetTimer = targetUpdateInterval;
            }

            if (currentTarget == null)
            {
                StopMovement();
                return;
            }

            float distance = Vector3.Distance(
                transform.position,
                currentTarget.position
            );

            if (rushTimer > 0f)
                rushTimer -= Time.deltaTime;

            if (meleeAttackTimer > 0f)
                meleeAttackTimer -= Time.deltaTime;

            if (fireTimer > 0f)
                fireTimer -= Time.deltaTime;

            if (reloadTimer > 0f)
            {
                reloadTimer -= Time.deltaTime;

                if (reloadTimer <= 0f)
                {
                    animator.SetBool("Reload", false);
                    bulletCount = maxBulletCapacity;
                }
            }

            if (isRushing)
            {
                if (distance <= meleeAttackDistance)
                {
                    EndRush();
                    TryStartMeleeAttack();
                    ChaseMeleeTarget();
                    return;
                }

                rushDurationTimer -= Time.deltaTime;

                if (rushDurationTimer <= 0f)
                {
                    EndRush();
                    rushTimer = rushCooldown;
                }
                else
                {
                    UpdateRush();
                    return;
                }
            }

            if (distance <= meleeAttackDistance)
            {
                animator.SetBool("Aiming", false);

                TryStartMeleeAttack();
                ChaseMeleeTarget();
                return;
            }

            if (rushTimer <= 0f)
            {
                StartRush();
                UpdateRush();
                return;
            }

            if (canUseRangedWeapon &&
                !isRushing &&
                distance <= attackDistance &&
                bulletCount > 0 &&
                HasLineOfSight())
            {
                animator.SetBool("Aiming", true);
                StopAndLook();
                TryShoot();

                if (!movingWhileShoot)
                {
                    return;
                }

                MoveSideways();
                return;
            }

            animator.SetBool("Aiming", false);

            if (canUseRangedWeapon &&
                bulletCount <= 0 &&
                reloadTimer <= 0f)
            {
                reloadTimer = 2f;
                animator.SetBool("Reload", true);
            }

            ChasePlayer();
        }


        private void StartRush()
        {
            if (currentTarget == null || isRushing)
                return;

            isRushing = true;
            rushDurationTimer = maxRushDuration;

            animator.SetBool("Aiming", false);
            
            CancelInvoke("ShootBullet");
            isAttacking = false;

            if (agent != null && agent.enabled)
            {
                agent.speed = normalAgentSpeed * rushSpeedMultiplier;
                agent.isStopped = false;
                agent.SetDestination(currentTarget.position);
            }

            animator.SetFloat("Speed", rushSpeedMultiplier);
            animator.SetFloat("MotionSpeed", 1f);
        }

        private void UpdateRush()
        {
            if (currentTarget == null)
                return;

            if (agent == null || !agent.enabled)
                return;

            agent.speed = normalAgentSpeed * rushSpeedMultiplier;
            agent.isStopped = false;
            agent.SetDestination(currentTarget.position);

            RotateTowardsTarget(rushRotationSpeed);

            animator.SetFloat("Speed", agent.velocity.magnitude);
            animator.SetFloat("MotionSpeed", 1f);
        }

        private void EndRush()
        {
            isRushing = false;

            if (agent != null && agent.enabled)
            {
                agent.speed = normalAgentSpeed;
            }

        }

        private void TryStartMeleeAttack()
        {
            if (isMeleeAttacking || meleeAttackTimer > 0f)
                return;

            isMeleeAttacking = true;
            meleeAttackTimer = meleeAttackCooldown;

            animator.SetBool("MeleeAttack", true);

        }
        
        public void PerformMeleeAttack()
        {
            if (!IsServer || !alive.Value)
                return;

            Collider[] hits = Physics.OverlapSphere(
                transform.position,
                meleeRadius
            );

            HashSet<int> damagedPlayers = new HashSet<int>();

            foreach (Collider col in hits)
            {
                if (!col.CompareTag("Player"))
                    continue;

                IDamagable damagable =
                    col.GetComponentInParent<IDamagable>();

                if (damagable == null || !damagable.IsAlive())
                    continue;

                GameObject playerObject = damagable.GetGameObject();

                if (playerObject == null)
                    continue;

                if (!damagedPlayers.Add(playerObject.GetInstanceID()))
                    continue;

                Vector3 toTarget =
                    playerObject.transform.position - transform.position;

                float distance = toTarget.magnitude;

                if (distance > meleeRadius)
                    continue;

                toTarget.y = 0f;

                if (toTarget.sqrMagnitude < 0.001f)
                    continue;

                float angle = Vector3.Angle(
                    transform.forward,
                    toTarget.normalized
                );

                if (angle > meleeAngle * 0.5f)
                    continue;

                damagable.TakeDamage(meleeDamage);
            }
        }
        
        public void PlayMeleeSlashEffect(int id)
        {
            attackSlashList[id].Play();
            audioSource.PlayOneShot(meleeSlashSounds[Random.Range(0, meleeSlashSounds.Count)]);
        }

        public void EndMeleeAttack()
        {
            if (!IsServer)
                return;
            
            Debug.Log("end melee");
            isMeleeAttacking = false;
            animator.SetBool("MeleeAttack", false);
            
            
            rushTimer = rushCooldown;
        }

        private void ChaseMeleeTarget()
        {
            if (currentTarget == null ||
                agent == null ||
                !agent.enabled)
                return;

            agent.isStopped = false;
            agent.speed = normalAgentSpeed;
            agent.SetDestination(currentTarget.position);

            RotateTowardsTarget(rotationSpeed);

            animator.SetFloat("Speed", agent.velocity.magnitude);
            animator.SetFloat("MotionSpeed", 1f);
        }

        private void RotateTowardsTarget(float rotation)
        {
            if (currentTarget == null)
                return;

            Vector3 direction =
                currentTarget.position - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
                return;

            Quaternion targetRotation =
                Quaternion.LookRotation(direction.normalized);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotation * Time.deltaTime
            );
        }

        private void StopMovement()
        {
            if (agent != null && agent.enabled)
                agent.isStopped = true;

            animator.SetFloat("Speed", 0f);
            animator.SetFloat("MotionSpeed", 0f);
            animator.SetBool("Aiming", false);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(
                transform.position,
                meleeAttackDistance
            );

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(
                transform.position,
                meleeRadius
            );

            Vector3 left = Quaternion.Euler(
                0f, -meleeAngle * 0.5f, 0f
            ) * transform.forward;

            Vector3 right = Quaternion.Euler(
                0f, meleeAngle * 0.5f, 0f
            ) * transform.forward;

            Gizmos.DrawLine(
                transform.position,
                transform.position + left * meleeRadius
            );

            Gizmos.DrawLine(
                transform.position,
                transform.position + right * meleeRadius
            );
        }
    }
}
