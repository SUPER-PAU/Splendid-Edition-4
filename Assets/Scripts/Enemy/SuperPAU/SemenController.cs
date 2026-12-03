using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using Random = UnityEngine.Random;

public class SemenController : BossMelee
{
    protected int prevAttack = -1;
    private int totalAttacks = 4;
    
    [Header("Small Explosions")]
    [SerializeField] protected List<Transform>  smallExplosionsTransforms = new List<Transform>();
    [SerializeField] protected GameObject smallExplosionPrefab;
    
    [Header("Big Explosion")]
    [SerializeField] protected GameObject bigExplosionPrefab;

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
    
    public override void StartDash()
    {
        moveSpeed += 9f;
        SetMovement(true);
    }
    
    public override void EndDash()
    {
        moveSpeed -= 9f;
        SetMovement(false);
    }
    
    public void StartFastDash()
    {
        moveSpeed += 60f;
        SetMovement(true);
    }

    public void EndFastDash()
    {
        moveSpeed -= 60f;
        SetMovement(false);
    }
    
    [Rpc(SendTo.Everyone)]
    protected override void StartSecondPhaseRpc()
    {
        isSecondPhase = true;

        moveSpeed *= 1.2f;
        attackCooldown /= 2f;
        
        animator.SetFloat("AttackSpeed", 1.25f);
    }
    
    public void SpawnExplosionId(int pointId)
    {
        if (!IsServer) return;
        
        var e = Instantiate(smallExplosionPrefab, smallExplosionsTransforms[pointId].position, Quaternion.identity);
        e.GetComponent<NetworkObject>().Spawn(true);
    }
    
    public void SpawnBigExplosion()
    {
        if (!IsServer) return;
        
        var e = Instantiate(bigExplosionPrefab, transform.position, Quaternion.identity);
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

        if (bossRoom.locationTrigger)
            bossRoom.locationTrigger.StartStoryEvent();
        
        bossRoom.OnBossDied();
        LayerUtils.SetLayerRecursively(gameObject, "Default");
        StartCoroutine(DestroyAfterSeconds(1f));
    }
}
