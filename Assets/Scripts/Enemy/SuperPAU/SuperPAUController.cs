using System.Collections;
using System.Collections.Generic;
using Enemy;
using Unity.Netcode;
using UnityEngine;

public class SuperPAUController : BossController, IEnemy
{
    [Header("Sounds")]
    [SerializeField] private List<AudioClip> movementSounds = new List<AudioClip>();
    
    [SerializeField] protected List<GameObject> clawLandingPointGroups;
    [SerializeField] protected GameObject clawExplosionPrefab;
    
    [Header("Stomp Explosions")]
    [SerializeField] protected GameObject explosionPrefab;

    [SerializeField] protected List<Transform> explosionSpawns;
    
    [Header("Boss Backup Attack")]
    [SerializeField] protected List<GameObject> bossPrefabs = new List<GameObject>();
    [SerializeField] protected List<Transform> bossSpawns;
    
    [Header("Boss Backup Attack Lock")]
    [SerializeField] private float backupAttackLockDuration = 40f;

    private float backupAttackLockTimer;
    private bool isBackupAttackLocked;

    private List<BossController> summonedBosses = new List<BossController>();
    
    [Header("Dialogue")]
    
    [SerializeField] protected DialoguePlaybackEvent dialogue;
    
    protected virtual void Start()
    {
        DefaultSetup();
    }

    protected virtual void Update()
    {
        if (!IsServer) return;
        if (!alive.Value) return;

        playersInZone = bossRoom.GetPlayersInZone();
        if (playersInZone.Count == 0) return;

        // Проверяем блокировку после призыва боссов
        if (isBackupAttackLocked)
        {
            UpdateBackupAttackLock();
            return;
        }

        if (!isAttacking)
        {
            if (attackTimer > 0)
                attackTimer -= Time.deltaTime;

            if (attackTimer <= 0)
                StartAttack();
        }
    }
    
    private void UpdateBackupAttackLock()
    {
        // Уменьшаем таймер
        backupAttackLockTimer -= Time.deltaTime;

        // Удаляем погибших боссов из списка
        summonedBosses.RemoveAll(boss =>
            boss == null || !boss.IsAlive()
        );

        // Все призванные боссы побеждены
        if (summonedBosses.Count == 0)
        {
            UnlockAttacks();
            return;
        }

        // Время блокировки истекло
        if (backupAttackLockTimer <= 0f)
        {
            UnlockAttacks();
        }
        
    }
    
    private void UnlockAttacks()
    {
        isBackupAttackLocked = false;
        backupAttackLockTimer = 0f;

        // Начинаем новый отсчёт перед следующей атакой
        attackTimer = attackCooldown;
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        dialogue.PlayLineInOrder();
        SpawnBossGroup(3);
        animator.SetFloat("AttackSpeed", 1.2f);
        attackCooldown /= 1.3f;
        isSecondPhase = true;
    }

    [Rpc(SendTo.Everyone)]
    protected override void StartThirdPhaseRpc()
    {
        dialogue.PlayLineInOrder();
        SpawnBossGroup(4);
        animator.SetFloat("AttackSpeed", 1.5f);
        
        attackCooldown /= 1.5f;
        
        isThirdPhase = true;
    }
    
    public void PlayMovementSound()
    {
        if (movementSounds.Count == 0) return;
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

    public void SpawnClawGroup(int groupId)
    {
        if (!IsServer) return;

        foreach (var t in clawLandingPointGroups[groupId].GetComponentsInChildren<Transform>())
        {
            var e = Instantiate(clawExplosionPrefab, t.transform.position, Quaternion.identity);
            e.GetComponent<NetworkObject>().Spawn(true);
        }
    }
    
    public void SpawnStompExplosion(int id)
    {
        if (!IsServer) return;
        
        var e = Instantiate(explosionPrefab, explosionSpawns[id].transform.position, Quaternion.identity);
        e.GetComponent<NetworkObject>().Spawn(true);
        
    }
    
    protected virtual void StartAttack()
    {
        if (isBackupAttackLocked) return;

        isAttacking = true;
        attackTimer = attackCooldown;

        SetMovement(false);

        int attackType = Random.Range(1, 6);

        animator.SetInteger("AttackId", attackType);
        animator.SetBool("Attack", true);
    }
    
    
    public virtual void EndAttack()
    {
        isAttacking = false;
        animator.SetBool("Attack", false);
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void DieRpc()
    {
        OnBossDied();
    }
    
    public float GetHealth()
    {
        return health.Value;
    }

    public float GetMaxHealth()
    {
        return maxHealth.Value;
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
        
        MissionManager.Instance.AddProgress(MissionObjectiveType.KillBosses, 1);
        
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

    public void SpawnBossGroup(int bossesToSpawn)
    {
        if (!IsServer) return;
        if (bossPrefabs.Count == 0 || bossSpawns.Count == 0) return;

        bossPrefabs.Shuffle();
        
        summonedBosses.Clear();

        for (int i = 0; i < bossesToSpawn; i++)
        {
            GameObject prefab = bossPrefabs[i % bossPrefabs.Count];

            GameObject boss = Instantiate(
                prefab,
                bossSpawns[i % bossSpawns.Count].position,
                Quaternion.identity
            );

            boss.GetComponent<NetworkObject>().Spawn(true);

            BossController ctrl = boss.GetComponent<BossController>();
            ctrl.SetZone(bossRoom);

            bossRoom.spawnedBosses.Add(ctrl);
            summonedBosses.Add(ctrl);

            CurrentLocationManager.Instance.bossesLeft++;
        }

        // Блокируем атаки после призыва группы
        if (summonedBosses.Count > 0)
        {
            isBackupAttackLocked = true;
            backupAttackLockTimer = backupAttackLockDuration;

            // Сбрасываем текущий таймер атаки
            attackTimer = attackCooldown;
        }
    }
}
