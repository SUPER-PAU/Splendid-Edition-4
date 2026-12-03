using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;

namespace Enemy
{
    public class RangedEnemy : NetworkBehaviour, IDamagable, IEnemy
    {
        [Header("Components")]
        protected NavMeshAgent agent;
        protected Animator animator;
        protected RagdollController ragdoll;
        [Header("Health")]
        protected NetworkVariable<bool> alive = new NetworkVariable<bool>(true);
        public NetworkVariable<float> health = new NetworkVariable<float>(70f);
        public float maxHealth;
        
        [Header("Attack Settings")]
        [SerializeField] protected float attackDistance = 5f;
        [SerializeField] protected float fireCooldown = 1.0f;
        [SerializeField] protected float bulletDamage = 10f;
        [SerializeField] protected float bulletSpread = 6f;
        [SerializeField] protected int bulletShootAmount = 1; // Сколько пуль за выстрел
        
        protected float fireTimer = 0f;
        protected float reloadTimer = 0f;
        [SerializeField] protected int maxBulletCapacity;
        protected int bulletCount = 0;  // магазин
        protected bool isAttacking = false;
        
        [SerializeField] protected Transform bulletSpawnTransform;
        [SerializeField] protected GameObject bulletPrefab;
        
        [Header("Movement Settings")]
        [SerializeField] protected float chaseDistance = 10f;
        [SerializeField] protected float distanceSpread = 5f; // Разница для движения
        [SerializeField] protected float triggeredChaseDistance = 20f;
        [SerializeField] protected float closeDistance = 1.5f;
        [SerializeField] protected float moveSpeed = 3f;
        [SerializeField] protected float rotationSpeed = 8f;
        
        [SerializeField] protected float gravity = -9.81f;
        protected float velocityY = 0f;

        protected bool movingWhileShoot = false;
        protected Vector3 lastPosition;
        protected float currentSpeed = 0f;
        
        protected float strafeDistance = 6f;
        protected float strafeChangeTime = 3f;

        protected int strafeDirection = 1;
        protected float strafeTimer = 0f;

        
        [Header("Targets Settings")]
        [SerializeField] protected float targetUpdateInterval = 1f;
        protected float targetTimer;
        protected Transform currentTarget;

        protected NetworkObject networkObject;
        protected AudioSource audioSource;
        [Header("VoiceLines")]
        [SerializeField] protected List<AudioClip> attackVoiceClips;
        [SerializeField] protected List<AudioClip> chaseVoiceClips;
        [SerializeField] protected List<AudioClip> strafeVoiceClips;
        [SerializeField] protected List<AudioClip> deathVoiceClips;
        [SerializeField] protected float attackVoiceCooldown = 9f;
        [SerializeField] protected float chaseVoiceCooldown = 12f;
        [SerializeField] protected float strafeVoiceCooldown = 7f;

        protected float attackVoiceTimer = 1f;
        protected float chaseVoiceTimer = 5f;
        protected float strafeVoiceTimer = 10f;
        [Header("Effects Settings")]
        [SerializeField] protected List<AudioClip> FootstepAudioClips;
        [SerializeField] protected List<AudioClip> bulletSounds;
        [SerializeField] protected ParticleSystem bulletEffect;
        
        [SerializeField] protected List<ParticleSystem> deathEffects;
        
        [Header("Energy Drop")]
        [SerializeField] protected GameObject energyOrbPrefab;
        [SerializeField] protected float energyDropChance = 0.5f;
        [Header("Health Drop")]
        [SerializeField] protected GameObject healthOrbPrefab;

        [Header("Other Settings")] 
        [SerializeField] protected IDamagable.Sex sex;

        [SerializeField] protected string enemyName;
        [SerializeField] protected Transform headTransform;

        public override void OnNetworkSpawn()
        {
            if (IsServer)
                health.Value *= (1 + (int)(0.4 * (GameModeManager.Instance.currentLevel.Value - 1)));;
            maxHealth =  health.Value;
        }

        protected virtual void Start()
        {
            ragdoll = GetComponent<RagdollController>();
            if (ragdoll) StartCoroutine(StartRagdoll());
            
            agent = GetComponent<NavMeshAgent>();
            agent.speed = moveSpeed;
            agent.stoppingDistance = closeDistance;
            agent.updateRotation = false; // мы крутим вручную
            agent.updateUpAxis = true;
            animator = GetComponent<Animator>();
            networkObject = GetComponent<NetworkObject>();

            lastPosition = transform.position;
            
            if (animator != null)
            {
                if (animator.layerCount > 0)
                    animator.SetLayerWeight(1, 1f);
                animator.SetBool("PullOut", false);
            }
            
            audioSource = gameObject.GetComponent<AudioSource>();
            bulletCount = maxBulletCapacity;
            RandomizeDistances();
            if (IsServer)
            {
                attackVoiceTimer = Random.Range(1f, 24f);
                chaseVoiceTimer = Random.Range(9f, 29f);
                strafeVoiceTimer = Random.Range(4f, 30f);
                StartCoroutine(ChangeBehaviorCoroutine());
            }
            maxHealth = health.Value;
        }
        
        protected IEnumerator StartRagdoll()
        {
            yield return new WaitForSeconds(0.5f);
            ragdoll.SetColliders(true);
        }

        protected virtual void Update()
        {
            if (!IsServer) return;
            if (!alive.Value) return;

            // ApplyGravity();
            // UpdateSpeedForAnimator();

            targetTimer -= Time.deltaTime;
            if (targetTimer <= 0f)
            {
                FindClosestPlayer();
                targetTimer = targetUpdateInterval;
            }
            if (currentTarget == null) return;

            float dist = Vector3.Distance(transform.position, currentTarget.position);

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
            
            if (chaseVoiceTimer > 0f)
                chaseVoiceTimer -= Time.deltaTime;
            if (strafeVoiceTimer > 0f)
                strafeVoiceTimer -= Time.deltaTime;
            if (attackVoiceTimer > 0f)
                attackVoiceTimer -= Time.deltaTime;

            // !=== ATTACK LOGIC ===!
            if (dist <= attackDistance && bulletCount > 0 && HasLineOfSight())
            {
                animator.SetBool("Aiming", true);
                StopAndLook();
                TryShoot();
                if (!movingWhileShoot)
                {
                    MoveSideways();
                    return;
                }
            }
            else
                animator.SetBool("Aiming", false);
            // !=== CHASE LOGIC ===!
            if (dist <= chaseDistance && dist > closeDistance)
            {
                if (!Mathf.Approximately(chaseDistance, triggeredChaseDistance))
                    chaseDistance = triggeredChaseDistance;
                
                ChasePlayer();
            }
            else if (dist <= closeDistance)
            {
                MoveSideways();
            }
            else
            {
                animator.SetFloat("Speed", 0f);
                animator.SetFloat("MotionSpeed", 0f);
            }
            
        }
        
        protected virtual void TryShoot()
        {
            if (fireTimer > 0f) return;   // ждём перезарядку
            if (isAttacking) return;
            if (bulletCount <= 0) return;
            
            PlayAttackVoice();
            
            isAttacking = true;
            fireTimer = fireCooldown;
            bulletCount--;

            // выстрел произойдёт чуть позже, через Event
            Invoke(nameof(ShootBullet), 0.2f); // задержка совпадает с анимацией
            if (bulletCount <= 0)
            {
                reloadTimer = 2f;
                animator.SetBool("Reload", true);
            }
        }
        
        protected virtual void ShootBullet()
        {
            if (!IsServer) return;
            if (!alive.Value) return;
            if (currentTarget == null) return;

            for (int i = 0; i < bulletShootAmount; i++)
            {
                Vector3 dir = (currentTarget.position + new Vector3(0f, +1f, 0f)) - (bulletSpawnTransform.position);
                Quaternion targetRot = Quaternion.LookRotation(dir.normalized, Vector3.up);
                bulletSpawnTransform.rotation = targetRot;
                
                Quaternion direction = ApplySpread(bulletSpawnTransform.rotation, bulletSpread);
                // создаём пулю на сервере
                GameObject bullet = Instantiate(bulletPrefab, bulletSpawnTransform.position, direction);
    
                NetworkObject bulletNetObj = bullet.GetComponent<NetworkObject>();
                // задаём урон
                BulletProjectile projectile = bullet.GetComponent<BulletProjectile>();
                projectile.SetDamage(bulletDamage);
                
                bulletNetObj.Spawn();
            }
            
            PlayBulletEffectsRpc();
            
            isAttacking = false;
        }

        [Rpc(SendTo.Everyone)]
        protected void PlayBulletEffectsRpc()
        {
            PlayShootSoundRpc();
            if (bulletEffect != null) 
                bulletEffect.Play();
        }
        
        protected Quaternion ApplySpread(Quaternion direction, float maxAngle)
        {
            // Генерация случайного отклонения в пределах maxAngle
            Quaternion randomRotation = Quaternion.Euler(
                Random.Range(-maxAngle, maxAngle),
                Random.Range(-maxAngle, maxAngle),
                0f
            );
            return randomRotation * direction;
        }

        // === НАХОДИМ БЛИЖАЙШЕГО ИГРОКА ===
        protected void FindClosestPlayer()
        {
            Transform closest = null;
            float minDist = Mathf.Infinity;

            CurrentLocationManager.Instance.AlivePlayersTransforms
                .RemoveAll(t => t == null);
            
            foreach (var player in CurrentLocationManager.Instance.AlivePlayersTransforms)
            {
                float dist = Vector3.Distance(transform.position, player.transform.position);

                if (dist < minDist)
                {
                    minDist = dist;
                    closest = player.transform;
                }
            }

            currentTarget = closest;
        }
        
        protected bool HasLineOfSight()
        {
            if (currentTarget == null) return false;

            Vector3 origin = bulletSpawnTransform.position;
            Vector3 direction = (currentTarget.position + Vector3.up * 1.4f) - origin; 
            float distance = direction.magnitude;

            // проверяем, не заблокирована ли линия обзора
            if (Physics.Raycast(origin, direction.normalized, out RaycastHit hit, distance, LayerMask.GetMask("Default")))
            {
                // если попали в препятствие — игрок скрыт
                return false;
            }

            return true; // ничего не мешает
        }

        protected void ChasePlayer()
        {
            if (currentTarget == null) return;
            
            PlayChaseVoice();
            
            if (!agent.updateRotation) agent.updateRotation = true;
            agent.isStopped = false;
            agent.SetDestination(currentTarget.position);

            RotateToTarget();

            if (animator)
            {
                animator.SetFloat("Speed", agent.velocity.magnitude);
                animator.SetFloat("MotionSpeed", 1f);
            }
        }
        
        protected void RotateToTarget()
        {
            Vector3 dir = agent.desiredVelocity;
            dir.y = 0;

            if (dir.sqrMagnitude < 0.01f) return;

            Quaternion targetRot = Quaternion.LookRotation(dir);
            transform.rotation = Quaternion.Slerp(
                transform.rotation,
                targetRot,
                rotationSpeed * Time.deltaTime
            );
        }

        protected void StopAndLook()
        {
            agent.isStopped = true;

            if (currentTarget == null) return;

            Vector3 dir = (currentTarget.position - transform.position);
            dir.y = 0;

            if (dir.sqrMagnitude > 0.01f)
            {
                Quaternion rot = Quaternion.LookRotation(dir);
                transform.rotation = Quaternion.Slerp(
                    transform.rotation,
                    rot,
                    rotationSpeed * Time.deltaTime
                );
            }

            animator.SetFloat("Speed", 0f);
            animator.SetFloat("MotionSpeed", 0f);
        }

        protected void MoveSideways()
        {
            if (currentTarget == null) return;
            if (agent.updateRotation) agent.updateRotation = false;
            
            PlayStrafeVoice();
            
            // Таймер смены направления
            strafeTimer -= Time.deltaTime;
            if (strafeTimer <= 0f)
            {
                strafeDirection = Random.value > 0.5f ? 1 : -1;
                strafeTimer = strafeChangeTime;
            }
            
            // Целевая точка сбоку
            Vector3 circleDir = (transform.position - currentTarget.position).normalized;
            Vector3 tangent = Vector3.Cross(Vector3.up, circleDir) * strafeDirection;
            Vector3 targetPos = currentTarget.position + circleDir * closeDistance + tangent * 1.5f;


            NavMeshHit hit;
            if (NavMesh.SamplePosition(targetPos, out hit, 2f, NavMesh.AllAreas))
            {
                agent.isStopped = false;
                agent.SetDestination(hit.position);
            }
            RotateToTarget();
            animator.SetFloat("Speed", agent.velocity.magnitude);
            animator.SetFloat("MotionSpeed", 1f);
        }


        protected IEnumerator ChangeBehaviorCoroutine()
        {
            while (alive.Value)
            {
                movingWhileShoot = !movingWhileShoot;
                yield return new WaitForSeconds(6f);
            }
        }


        // === СКОРОСТЬ ДЛЯ АНИМАЦИЙ ===
        protected void UpdateSpeedForAnimator()
        {
            Vector3 horizontalMove = transform.position - lastPosition;
            horizontalMove.y = 0; // не учитываем падение

            currentSpeed = horizontalMove.magnitude / Time.deltaTime;
            lastPosition = transform.position;

            animator.SetFloat("Speed", currentSpeed);
        }

        public bool TakeDamage(float damage, bool armorBreak = false)
        {
            if (!alive.Value) return true;
            health.Value -= damage;
            if (health.Value <= 0)
            {
                alive.Value = false;
                SpawnEnergyOrb();
                DieRpc();
                return true;
            }
            if (!Mathf.Approximately(chaseDistance, triggeredChaseDistance))
                chaseDistance = triggeredChaseDistance;
            if (animator && animator.layerCount > 1)
                StartCoroutine(HitReactionAmination());
            return false;
        }

        protected void SpawnEnergyOrb()
        {
            if (Random.value > energyDropChance)
                return;
            Vector3 pos = transform.position;
            pos.y += 1f;
            GameObject orb;
            if (Random.value >= 0.5)
                orb = Instantiate(energyOrbPrefab, pos, Quaternion.identity);
            else
                orb = Instantiate(healthOrbPrefab, pos, Quaternion.identity);
            orb.GetComponent<NetworkObject>().Spawn(true);
        }
        
        [Rpc(SendTo.Everyone)]
        protected virtual void DieRpc()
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
            
            StartCoroutine(StartDestroy(10f));
        }

        protected IEnumerator StartDestroy(float seconds = 8f)
        {
            yield return new WaitForSeconds(seconds);

            if (NetworkManager.Singleton.IsServer)
            {
                networkObject.Despawn();
            }
        }

        protected void OnFootstep(AnimationEvent animationEvent)
        {
            if (animationEvent.animatorClipInfo.weight > 0.5f)
            {
                if (FootstepAudioClips.Count > 0)
                {
                    var index = Random.Range(0, FootstepAudioClips.Count);
                    audioSource.PlayOneShot(FootstepAudioClips[index], 0.8f);
                }
            }
        }

        protected IEnumerator HitReactionAmination()
        {
            animator.SetLayerWeight(3, 1f);
            yield return new WaitForSeconds(0.3f);
            animator.SetLayerWeight(3, 0f);
        }
        
        [Rpc(SendTo.Everyone)]
        protected void PlayShootSoundRpc()
        {
            if (bulletSounds.Count == 0) return;

            int index = Random.Range(0, bulletSounds.Count);
            audioSource.PlayOneShot(bulletSounds[index], 0.9f);
        }

        protected void PlayAttackVoice()
        {
            if  (attackVoiceClips.Count <= 0) return;
            if (attackVoiceTimer > 0 ) return;
            attackVoiceTimer = attackVoiceCooldown;
            strafeVoiceTimer += 6f;
            chaseVoiceTimer += 5f;
            PlayAttackVoiceRpc();
        }

        [Rpc(SendTo.Everyone)]
        protected void PlayAttackVoiceRpc()
        {
            audioSource.PlayOneShot(attackVoiceClips[Random.Range(0, attackVoiceClips.Count)], 2.5f);
        }

        protected void PlayChaseVoice()
        {
            if  (chaseVoiceClips.Count <= 0) return;
            if (chaseVoiceTimer > 0 ) return;
            chaseVoiceTimer = chaseVoiceCooldown;
            strafeVoiceTimer += 6f;
            attackVoiceTimer += 4f;
            PlayChaseVoiceRpc();
        }
        
        [Rpc(SendTo.Everyone)]
        protected void PlayChaseVoiceRpc()
        {
            audioSource.PlayOneShot(chaseVoiceClips[Random.Range(0, chaseVoiceClips.Count)], 2.5f);
        }

        protected void PlayStrafeVoice()
        {
            if  (strafeVoiceClips.Count <= 0) return;
            if (strafeVoiceTimer > 0 ) return;
            strafeVoiceTimer = strafeVoiceCooldown;
            chaseVoiceTimer += 5f;
            attackVoiceTimer += 4f;
            PlayStrafeVoiceRpc();
        }
        
        [Rpc(SendTo.Everyone)]
        protected void PlayStrafeVoiceRpc()
        {
            audioSource.PlayOneShot(strafeVoiceClips[Random.Range(0, strafeVoiceClips.Count)], 2.5f);
        }

        protected void RandomizeDistances()
        {
            chaseDistance = Random.Range(Mathf.Max(chaseDistance - distanceSpread, 2), chaseDistance + distanceSpread);
            closeDistance = Random.Range(Mathf.Max(closeDistance - distanceSpread, 2), closeDistance + distanceSpread);
            attackDistance = Random.Range(Mathf.Max(attackDistance - distanceSpread, 1), attackDistance + distanceSpread);
            triggeredChaseDistance = Random.Range(Mathf.Max(triggeredChaseDistance - distanceSpread, 4), triggeredChaseDistance + distanceSpread);
        }

        public Transform GetCurrentTarget()
        {
            return currentTarget;
        }

        public bool IsAlive()
        {
            return alive.Value;
        }

        public GameObject GetGameObject()
        {
            return gameObject;
        }

        public ulong GetNetworkId()
        {
            return networkObject.NetworkObjectId;
        }

        public IDamagable.Sex GetSex()
        {
            return sex;
        }
        
        public float GetHealth()
        {
            return health.Value;
        }

        public float GetMaxHealth()
        {
            return maxHealth;
        }

        public Transform GetHeadTransform()
        {
            return headTransform;
        }

        public string GetName()
        {
            return enemyName;
        }
    }
}
