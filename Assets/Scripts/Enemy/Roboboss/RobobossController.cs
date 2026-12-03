using System.Collections;
using System.Collections.Generic;
using Enemy;
using Unity.Netcode;
using UnityEngine;


public class RobobossController : BossController, IEnemy
{
    protected RagdollController ragdoll;
    
    [Header("Sounds")]
    [SerializeField] private List<AudioClip> movementSounds = new List<AudioClip>();
    [SerializeField] private List<AudioClip> laserStartSounds = new List<AudioClip>();
    [SerializeField] private List<AudioClip> missileLaunchSounds = new List<AudioClip>();
    
    [Header("Weak Points")]
    [SerializeField] protected List<GameObject> weakPointsFirst = new List<GameObject>();
    [SerializeField] protected List<ParticleSystem> particlesDamagedFirst = new List<ParticleSystem>();
    [SerializeField] protected List<AudioSource> audioDamagedFirst = new List<AudioSource>();
    
    [SerializeField] protected List<GameObject> weakPointsBack = new List<GameObject>();
    [SerializeField] protected List<ParticleSystem> particlesDamagedBack = new List<ParticleSystem>();
    [SerializeField] protected List<AudioSource> audioDamagedBack = new List<AudioSource>();

    [Header("Rockets")] 
    [SerializeField] protected GameObject rocketPrefab;
    [SerializeField] protected Transform rocketSpawnPoint;
    [SerializeField] protected List<Transform> rocketLandingPoints;
    [SerializeField] protected float rocketBarrageSpawnInterval = 0.2f;
    [SerializeField] protected float rocketAttackCooldown = 10f;
    protected float rocketAttackTimer = 4f;
    
    [Header("Lasers")]
    [SerializeField] protected List<GameObject> lasers = new List<GameObject>();
    
    [Header("Stomp Explosions")]
    [SerializeField] protected GameObject explosionPrefab;

    [SerializeField] protected Transform explosionSpawn0;
    [SerializeField] protected Transform explosionSpawn1;
    
    [Header("Death Effects")]
    [SerializeField] protected GameObject deathEffectPrefab;
    [SerializeField] protected List<Transform> deathEffectSpawns = new List<Transform>();
    
    
    protected virtual void Start()
    {
        DisableLasers();
        DefaultSetup();
        ragdoll = GetComponent<RagdollController>();
        StartCoroutine(StartRagdoll());
    }
    
    
    protected virtual void Update()
    {
        if (!IsServer) return;
        
        if (!alive.Value) return;
        
        playersInZone = bossRoom.GetPlayersInZone();
        if (playersInZone.Count == 0) return;

        if (!isAttacking)
        {
            rocketAttackTimer -= Time.deltaTime;

            if (rocketAttackTimer <= 0f && !isAttacking)
            {
                StartRocketBarrage();
                rocketAttackTimer = rocketAttackCooldown;
            }
            // === ATTACK TIMER ===
            if (attackTimer > 0)
                attackTimer -= Time.deltaTime;

            if (attackTimer <= 0)
                StartAttack();
        }
        
        
    }

    protected void StartRocketBarrage()
    {
        if (!IsServer) return;
        StartCoroutine(RocketBarrageCoroutine());
    }

    protected IEnumerator RocketBarrageCoroutine()
    {
        rocketLandingPoints.Shuffle();
        int numberOfPoints = (int)(rocketLandingPoints.Count * 0.1f);
        if (isThirdPhase) 
            numberOfPoints = (int)(rocketLandingPoints.Count * 0.4f);
        else if (isSecondPhase)
            numberOfPoints = (int)(rocketLandingPoints.Count * 0.2f);

        for (int i = 0; i < numberOfPoints; i++)
        {
            if (!alive.Value)
                yield break;
            
            GameObject rocket = Instantiate(
                rocketPrefab,
                rocketSpawnPoint.position,
                rocketSpawnPoint.rotation
            );

            NetworkObject netObj = rocket.GetComponent<NetworkObject>();
            netObj.Spawn(true);

            Missile projectile = rocket.GetComponent<Missile>();

            projectile.Init(rocketLandingPoints[i].position);
            
            PlayMissileSoundRpc();
            
            yield return new WaitForSeconds(rocketBarrageSpawnInterval);
        }
    }

    [Rpc(SendTo.Everyone)]
    protected void PlayMissileSoundRpc()
    {
        audioSource.PlayOneShot(missileLaunchSounds[Random.Range(0, missileLaunchSounds.Count)]);
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        foreach (var go in weakPointsFirst)
            go.SetActive(false);

        foreach (var p in particlesDamagedFirst)
            p.Play();
        
        foreach (var a in audioDamagedFirst)
            a.Play();
        
        isSecondPhase = true;
    }

    [Rpc(SendTo.Everyone)]
    protected override void StartThirdPhaseRpc()
    {
        foreach (var go in weakPointsBack)
            go.SetActive(false);

        foreach (var p in particlesDamagedBack)
            p.Play();
        
        foreach (var a in audioDamagedBack)
            a.Play();
        
        animator.SetFloat("AttackSpeed", 1.4f);
        
        isThirdPhase = true;
    }

    public void PlayMovementSound()
    {
        AudioClip clip = (movementSounds[Random.Range(0, movementSounds.Count)]);
        StartCoroutine(FadeToClip(clip));
    }
    
    private IEnumerator FadeToClip(AudioClip newClip)
    {
        float startVolume = 1f;
        float fadeDuration = 0.2f;
        
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            audioSource.volume = Mathf.Lerp(startVolume, 0f, t / fadeDuration);
            yield return null;
        }
        audioSource.volume = 0f;

        audioSource.clip = newClip;
        audioSource.Play();

        // Фейд-ин
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            audioSource.volume = Mathf.Lerp(0f, startVolume, t / fadeDuration);
            yield return null;
        }
        audioSource.volume = startVolume;
    }

    public void EnableLasers()
    {
        audioSource.PlayOneShot(laserStartSounds[Random.Range(0, laserStartSounds.Count)]);
        foreach (var laser in lasers)
        {
            laser.gameObject.SetActive(true);
            laser.GetComponent<Laser>().ClearAllObjects();
        }
    }

    public void DisableLasers()
    {
        foreach (var laser in lasers)
        {
            laser.gameObject.SetActive(false);
        }
    }

    public void SpawnStompExplosion(int id)
    {
        if (!IsServer) return;
        switch (id)
        {
            case 0:
                var e = Instantiate(explosionPrefab, explosionSpawn0.transform.position, Quaternion.identity);
                e.GetComponent<NetworkObject>().Spawn(true);
                break;
            case 1:
                var e1 = Instantiate(explosionPrefab, explosionSpawn1.transform.position, Quaternion.identity);
                e1.GetComponent<NetworkObject>().Spawn(true);
                break;
        }
    }
    
    protected IEnumerator StartRagdoll()
    {
        yield return new WaitForSeconds(0.5f);
        ragdoll.SetColliders(true);
    }
    
    protected virtual void StartAttack()
    {
        isAttacking = true;
        attackTimer = attackCooldown;

        SetMovement(false); // стопаем движение

        int attackType = Random.Range(1, 6); // Анимации Attack1, Attack2, Attack3, Attack 4, Attack 5

        animator.SetInteger("AttackId", attackType);
        animator.SetBool("Attack", true);
    }
    
    public virtual void EndAttack()
    {
        isAttacking = false;
        animator.SetBool("Attack", false);
        DisableLasers();
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void DieRpc()
    {
        OnBossDied();
        ragdoll.Activate();
        DisableLasers();
        StartCoroutine(ExplodingCoroutine());
    }
    
    private IEnumerator ExplodingCoroutine()
    {
        foreach (var t in deathEffectSpawns)
        {
            SpawnPrefab(deathEffectPrefab, t.position);
            yield return new WaitForSeconds(0.5f);
        }
    }
    
    private void SpawnPrefab(GameObject prefab, Vector3 position)
    {
        if (!IsServer) return;
        if (prefab == null)
        {
            Debug.LogError("Explosion prefab not assigned!");
            return;
        }

        // Создаём взрыв
        GameObject go = Instantiate(prefab, position, Quaternion.identity);
        // Очень важно — обязательно Spawn() с NetworkObject
        var netObj = go.GetComponent<NetworkObject>();
        
        if (netObj != null)
            netObj.Spawn();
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
