
using UnityEngine;
using UnityEngine.AI;
using Unity.Netcode;

namespace Enemy
{
    public class FlyingRangedEnemy : RangedEnemy
    {
        [Header("Flight Settings")]
        [SerializeField] private float flightHeight = 4f;
        [SerializeField] private float takeoffDuration = 2f;

        [Tooltip("Высота вертикального покачивания во время левитации")]
        [SerializeField] private float hoverAmplitude = 0.2f;

        [Tooltip("Скорость вертикального покачивания")]
        [SerializeField] private float hoverFrequency = 1.5f;

        [Header("Flying Movement")]
        [SerializeField] private float flyingSpeedMultiplier = 1.2f;
        [SerializeField] private float strafeRadius = 6f;
        [SerializeField] private float strafeSideOffset = 2f;
        [SerializeField] private float destinationSampleRadius = 5f;

        [Header("DeathEffects")]
        [SerializeField] private GameObject deathEffect;
        [SerializeField] private GameObject jetpackObject;
        
        private float groundBaseOffset;
        private float takeoffTimer;
        private float hoverTimer;

        private bool isFlying;
        private bool takeoffComplete;

        protected override void Start()
        {
            base.Start();

            if (agent == null)
                return;

            // Оставляем NavMeshAgent для навигации по поверхности.
            agent.updatePosition = true;
            agent.updateRotation = false;
            agent.updateUpAxis = true;

            groundBaseOffset = agent.baseOffset;
            agent.speed = moveSpeed * flyingSpeedMultiplier;

            takeoffTimer = 0f;
            hoverTimer = Random.Range(0f, 10f);

            isFlying = true;
            takeoffComplete = false;
        }

        protected override void Update()
        {
            if (!IsServer || !alive.Value || agent == null ||
                !agent.enabled || !agent.isOnNavMesh)
                return;

            UpdateFlight();

            targetTimer -= Time.deltaTime;

            if (targetTimer <= 0f)
            {
                FindClosestPlayer();
                targetTimer = targetUpdateInterval;
            }

            if (currentTarget == null)
            {
                StopFlyingMovement();
                return;
            }

            float dist = Vector3.Distance(
                transform.position,
                currentTarget.position
            );

            // Таймеры стрельбы и перезарядки базового врага.
            if (fireTimer > 0f)
                fireTimer -= Time.deltaTime;

            if (reloadTimer > 0f)
            {
                reloadTimer -= Time.deltaTime;

                if (reloadTimer <= 0f)
                {
                    if (animator)
                        animator.SetBool("Reload", false);

                    bulletCount = maxBulletCapacity;
                }
            }

            if (chaseVoiceTimer > 0f)
                chaseVoiceTimer -= Time.deltaTime;

            if (strafeVoiceTimer > 0f)
                strafeVoiceTimer -= Time.deltaTime;

            if (attackVoiceTimer > 0f)
                attackVoiceTimer -= Time.deltaTime;

            // Атака на дистанции.
            if (dist <= attackDistance &&
                bulletCount > 0 &&
                HasLineOfSight())
            {
                if (animator)
                    animator.SetBool("Aiming", true);

                FaceTarget();
                TryShoot();

                // Сохраняем поведение базового класса:
                // во время стрельбы можно маневрировать.
                if (!movingWhileShoot)
                {
                    FlySideways();
                    return;
                }
            }
            else
            {
                if (animator)
                    animator.SetBool("Aiming", false);
            }

            // Преследование цели.
            if (dist <= chaseDistance && dist > closeDistance)
            {
                if (!Mathf.Approximately(
                        chaseDistance,
                        triggeredChaseDistance))
                {
                    chaseDistance = triggeredChaseDistance;
                }

                FlyTowardsTarget();
            }
            else if (dist <= closeDistance)
            {
                FlySideways();
            }
            else
            {
                StopFlyingMovement();
            }
        }

        private void UpdateFlight()
        {
            if (!IsServer || !isFlying)
                return;

            if (!takeoffComplete)
            {
                takeoffTimer += Time.deltaTime;

                float t = Mathf.Clamp01(
                    takeoffTimer / Mathf.Max(takeoffDuration, 0.01f)
                );

                // Плавный подъём от земли до заданной высоты.
                float smoothT = Mathf.SmoothStep(0f, 1f, t);

                agent.baseOffset =
                    groundBaseOffset + flightHeight * smoothT;

                if (t >= 1f)
                {
                    takeoffComplete = true;
                    hoverTimer = Random.Range(0f, 10f);
                }
            }
            else
            {
                // Небольшое покачивание после взлёта.
                hoverTimer += Time.deltaTime;

                agent.baseOffset =
                    groundBaseOffset +
                    flightHeight +
                    Mathf.Sin(hoverTimer * hoverFrequency) *
                    hoverAmplitude;
            }
        }

        private void FlyTowardsTarget()
        {
            if (currentTarget == null)
                return;

            PlayChaseVoice();

            agent.isStopped = false;
            SetHorizontalDestination(currentTarget.position);

            RotateTowards(agent.desiredVelocity);

            UpdateFlightAnimation();
        }

        private void FlySideways()
        {
            if (currentTarget == null)
                return;

            PlayStrafeVoice();

            strafeTimer -= Time.deltaTime;

            if (strafeTimer <= 0f)
            {
                strafeDirection = Random.value > 0.5f ? 1 : -1;
                strafeTimer = strafeChangeTime;
            }

            Vector3 away = transform.position - currentTarget.position;
            away.y = 0f;

            if (away.sqrMagnitude < 0.001f)
                away = -transform.forward;

            away.Normalize();

            Vector3 tangent =
                Vector3.Cross(Vector3.up, away) * strafeDirection;

            Vector3 destination =
                currentTarget.position +
                away * strafeRadius +
                tangent * strafeSideOffset;

            agent.isStopped = false;
            SetHorizontalDestination(destination);

            // В отличие от обычного преследования,
            // во время маневрирования смотрим на игрока.
            FaceTarget();

            UpdateFlightAnimation();
        }

        private void SetHorizontalDestination(Vector3 destination)
        {
            // Высота цели не влияет на поиск маршрута по NavMesh.
            destination.y = transform.position.y;

            if (NavMesh.SamplePosition(
                    destination,
                    out NavMeshHit hit,
                    destinationSampleRadius,
                    agent.areaMask))
            {
                agent.SetDestination(hit.position);
            }
        }

        private void FaceTarget()
        {
            if (currentTarget == null)
                return;

            Vector3 direction = currentTarget.position - transform.position;
            direction.y = 0f;

            RotateTowards(direction);
        }

        private void RotateTowards(Vector3 direction)
        {
            direction.y = 0f;

            if (direction.sqrMagnitude < 0.001f)
                return;

            Quaternion targetRotation =
                Quaternion.LookRotation(direction.normalized);

            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        private void UpdateFlightAnimation()
        {
            if (!animator)
                return;

            animator.SetFloat(
                "Speed",
                agent.velocity.magnitude
            );

            animator.SetFloat("MotionSpeed", 1f);
        }

        private void StopFlyingMovement()
        {
            if (agent != null && agent.enabled && agent.isOnNavMesh)
                agent.isStopped = true;

            if (animator)
            {
                animator.SetFloat("Speed", 0f);
                animator.SetFloat("MotionSpeed", 0f);
            }
        }
        
        [Rpc(SendTo.Everyone)]
        protected override void DieRpc()
        {
            if (IsServer)
            {
                if (agent != null)
                {
                    agent.isStopped = true;
                    agent.enabled = false;
                }
                EnemySpawnManager.Instance?.UnregisterEnemy(
                    GetComponent<NetworkObject>()
                );
                
                var go = Instantiate(deathEffect, jetpackObject.transform.position, Quaternion.identity);
                go.GetComponent<NetworkObject>().Spawn();
            }
            if (animator)
            {
                animator.SetLayerWeight(1, 0f);
                animator.SetLayerWeight(2, 0f);
                animator.enabled = false;
            }
            
            if (ragdoll)
                ragdoll.Activate();
            LayerUtils.SetLayerRecursively(gameObject, "Default");
            
            if (deathVoiceClips.Count > 0)
                audioSource.PlayOneShot(deathVoiceClips[Random.Range(0, deathVoiceClips.Count)], 2f);

            foreach (var particle in deathEffects)
            {
                particle.Play();
            }
            
            jetpackObject.SetActive(false);
            
            StartCoroutine(StartDestroy(10f));
        }
    }
}
