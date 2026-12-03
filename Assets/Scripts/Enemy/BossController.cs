using System.Collections;
using System.Collections.Generic;
using Enemy;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Serialization;

public abstract class BossController : NetworkBehaviour, IBoss
{
    [Header("Settings")]
    [SerializeField] protected float gravity = -9.81f;
    protected float velocityY = 0f;
    // protected float jumpVelocity = 0f;
    
    [Header("Attack Settings")]
    [SerializeField] protected float attackCooldown = 1.4f;
    protected float attackTimer = 0f;
    protected bool isAttacking = false;
    protected bool canMove = true;
    protected bool canRotate = true;
    
    [Header("Refs")]
    protected Animator animator;
    protected CharacterController controller;
    protected NavMeshAgent navMeshAgent;
    public BossRoomController bossRoom;
    protected AudioSource audioSource;
    
    protected List<Transform> playersInZone = new List<Transform>();
    protected Transform currentTarget;
    
    protected Shield _shield;
    [SerializeField] protected GameObject shieldPrefab;
    
    [Header("Health Settings")]
    protected NetworkVariable<bool> alive = new NetworkVariable<bool>(true);
    public NetworkVariable<float> health = new NetworkVariable<float>(2000f);
    public NetworkVariable<float> maxHealth = new NetworkVariable<float>(2000f);
    [SerializeField] protected float secondPhaseThreshold = 0.5f; // 50%
    protected bool isSecondPhase = false;
    [SerializeField] protected float thirdPhaseThreshold = 0.1f; // 10%
    protected bool isThirdPhase = false;
    [SerializeField] protected int baseHealth = 600;
    
    [Header("Drop")]
    [SerializeField] protected GameObject dropPrefab;
    
    [Header("Boss Name Settings")]
    [SerializeField] protected string bossName;
    [SerializeField] protected IDamagable.Sex bossSex = IDamagable.Sex.Male;
    [FormerlySerializedAs("headTransform")] [SerializeField] protected Transform nameplateTransform;
    
    
    
    protected void DefaultSetup()
    {
        controller = GetComponent<CharacterController>();
        navMeshAgent = GetComponent<NavMeshAgent>();
        attackTimer = attackCooldown;
        animator = GetComponent<Animator>();
        audioSource = GetComponent<AudioSource>();
        
        attackTimer = attackCooldown;
        
        if (IsServer) {
            maxHealth.Value = (baseHealth * GameModeManager.Instance.PlayerCount) + (250 *
                (GameModeManager.Instance.currentLevel.Value - 1));
            health.Value = maxHealth.Value;
            SpawnBossBarClient();
            OnHealthChanged(maxHealth.Value, maxHealth.Value);
            StartCoroutine(OnBossStartedCoroutine());
            
            GameObject shieldObj = Instantiate(shieldPrefab, transform.position, Quaternion.identity);

            NetworkObject shieldNet = shieldObj.GetComponent<NetworkObject>();
            shieldNet.Spawn(true);
            _shield = shieldObj.GetComponent<Shield>();
            
            // прикрепляем к боссу
            shieldNet.transform.SetParent(transform);
            _shield.SetSizeRpc(transform.localScale.x, transform.localScale.y);
                        
        }
        health.OnValueChanged += OnHealthChanged;
        
        
    }
    
    protected void SpawnBossBarClient()
    {
        foreach (var PlayerUI in CurrentLocationManager.Instance.plaeyrsBossUI)
        {
            PlayerUI.SpawnBossBarRpc(NetworkObjectId, maxHealth.Value, bossName);
        }
        
    }
    
    // =======================================================================
    //                                 Health
    // =======================================================================

    
    
    public virtual bool TakeDamage(float damage, bool armorBreak = false)
    {
        if (!alive.Value) return true;
        health.Value -= damage;
        
        if (!isSecondPhase && health.Value <= maxHealth.Value * secondPhaseThreshold)
            StartSecondPhaseRpc();

        if (!isThirdPhase && health.Value <= maxHealth.Value * thirdPhaseThreshold)
            StartThirdPhaseRpc();
        
        if (health.Value <= 0)
        {
            alive.Value = false;
            DieRpc();
            return true;
        }
        return false;
    }

    [Rpc(SendTo.Everyone)]
    protected virtual void DieRpc()
    {
        OnBossDied();
    }

    protected virtual void OnBossDied()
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
        StartCoroutine(DestroyAfterSeconds(25f));
    }
    
    [Rpc(SendTo.Everyone)]
    public void FleeRpc()
    {
        foreach (var PlayerUI in CurrentLocationManager.Instance.plaeyrsBossUI)
        {
            PlayerUI.RemoveBossBarClientRpc(NetworkObjectId);
        }
        StartCoroutine(DestroyAfterSeconds(1f));
    }
    
    protected System.Collections.IEnumerator DestroyAfterSeconds(float sec)
    {
        yield return new WaitForSeconds(sec);
        if (NetworkManager.Singleton.IsServer)
            GetComponent<NetworkObject>().Despawn();
    }
    
    [Rpc(SendTo.Everyone)]
    protected virtual void StartSecondPhaseRpc()
    {
        isSecondPhase = true;
    }
    
    [Rpc(SendTo.Everyone)]
    protected virtual void StartThirdPhaseRpc()
    {
        isThirdPhase = true;
    }
    
    // =======================================================================
    //                                 EXTERNAL
    // =======================================================================

    protected void SpawnDrop()
    {
        if (!IsServer) return;
        Vector3 pos = transform.position;
        pos.y += 1f;
        GameObject orb = Instantiate(dropPrefab, pos, Quaternion.identity);
        orb.GetComponent<NetworkObject>().Spawn(true);
    }
    
    public bool IsAlive() => alive.Value;
    
    public Transform GetCurrentTarget() => currentTarget;

    public IDamagable.Sex GetSex() => bossSex;
    
    public void SetZone(BossRoomController bc)
    {
        bossRoom = bc;
    }
    
    public GameObject GetGameObject()
    {
        return gameObject;
    }

    public ulong GetNetworkId() => NetworkObjectId;

    public void OnHealthChanged(float oldValue, float newValue)
    {
        if (!IsServer) return;
        foreach (var PlayerUI in CurrentLocationManager.Instance.plaeyrsBossUI)
            PlayerUI.UpdateBossHPClientRpc(NetworkObjectId, newValue);
    }
    
    protected void ApplyGravity()
    {
        if (controller.isGrounded)
        {
            velocityY = -2f; // прижатие к земле
        }
        else
        {
            velocityY += gravity * Time.deltaTime;
        }

        controller.Move(new Vector3(0, velocityY, 0) * Time.deltaTime);
    }

    protected virtual void SetMovement(bool enabled)
    {
        canMove = enabled;
    }
    
    public IEnumerator OnBossStartedCoroutine()
    {
        if (!IsServer) yield return null;
        playersInZone = bossRoom.GetPlayersInZone();
        currentTarget = playersInZone[0];
        if (currentTarget == null) yield return null;
        Vector3 dir = currentTarget.position - transform.position;
        dir.y = 0;
        dir.Normalize();

        transform.rotation = Quaternion.LookRotation(dir);
        
        SetMovement(false);
        isAttacking = true;
        yield return new WaitForSeconds(1.7f);
        SetMovement(true);
        isAttacking = false;
    }

    public void ActivateShield()
    {
        if (!IsServer) return;
        if (_shield != null)
            _shield.EnableShieldRpc();
    }
    
    public Transform GetHeadTransform()
    {
        return nameplateTransform;
    }

    public string GetName()
    {
        return bossName;
    }
    
}