using System.Collections.Generic;
using Enemy;
using Unity.Netcode;
using UnityEngine;

public class ShockwaveAbility : NetworkBehaviour
{
    private NetworkPlayerObj owner;

    private float maxRadius;
    private float damage;
    private float speed;
    private float allyEnergy;

    private float currentRadius;

    private bool initialized;

    private readonly HashSet<ulong> affectedObjects =
        new HashSet<ulong>();

    public void Init(
        NetworkPlayerObj owner,
        float maxRadius,
        float damage,
        float speed,
        float allyEnergy)
    {
        this.owner = owner;
        this.maxRadius = maxRadius * 1.5f;
        this.damage = damage;
        this.speed = speed * 1.5f;
        this.allyEnergy = allyEnergy;

        initialized = true;
        
        affectedObjects.Add(owner.NetworkObjectId);
    }
    
    private void Start()
    {
        transform.localScale = new Vector3(0.1f, 0.1f, 0.1f);
    }

    private void Update()
    {
        if (!IsServer || !initialized)
            return;

        currentRadius += speed * Time.deltaTime;
        currentRadius = Mathf.Min(currentRadius, maxRadius);
        
        transform.localScale = new Vector3(currentRadius, currentRadius, currentRadius);
        
        if (currentRadius >= maxRadius)
        {
            GetComponent<NetworkObject>().Despawn();
        }
    }
    
    public void OnTriggerEnter(Collider other)
    {
        if (!IsServer || !initialized) return;
        Debug.Log("OnTriggerEnter" +  other.gameObject.name);
        CheckObject(other);
    }

    private void CheckObject(Collider hit)
    {
        ThirdPersonShooterController player = hit.GetComponentInParent<ThirdPersonShooterController>();

        if (player != null)
        {
            if (affectedObjects.Contains(player.npo.NetworkObjectId)) return;
            AffectAlly(player.npo);
            affectedObjects.Add( player.npo.NetworkObjectId );
            return;
        }

        IEnemy enemy = hit.GetComponentInParent<IEnemy>();
        if (enemy != null)
        {
            Debug.Log(enemy.GetGameObject().name);
            var no = enemy.GetGameObject().GetComponent<NetworkObject>();
            
            if (no == null) return;
            if (affectedObjects.Contains(no.NetworkObjectId)) return;
            
            AffectEnemy(no);
            affectedObjects.Add( no.NetworkObjectId );
        }
    }

    private void AffectEnemy(NetworkObject enemy)
    {
        IDamagable damagable =
            enemy.GetComponentInChildren<IDamagable>();
        Debug.Log(damagable);
        if (damagable == null)
            return;
        if (!damagable.IsAlive())
            return;

        bool dead = damagable.TakeDamage(damage);

        owner.OnEnemyHitClientRpc(
            damagable.GetNetworkId(),
            damage,
            dead
        );
    }

    private void AffectAlly(NetworkPlayerObj ally)
    {
        if (ally == owner)
            return;

        if (ally.shooterController == null)
            return;

        ally.shooterController.abilityController.GainEnergyRpc(allyEnergy);
    }
}