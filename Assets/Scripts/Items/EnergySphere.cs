using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class EnergyOrb : NetworkBehaviour
{
    [Header("Settings")]
    [SerializeField] private float initialSpeed = 2f;      // Начальная скорость
    [SerializeField] private float maxAttractionSpeed = 25f; // Максимальная скорость
    [SerializeField] private float acceleration = 15f;
    [SerializeField] private float pickupDistance = 1f;
    [SerializeField] private float EnergyGain = 10f;

    private ThirdPersonShooterController targetPlayer;
    private bool isAttracting;
    private float currentSpeed;

    private void Update()
    {
        if (!IsServer || !isAttracting || targetPlayer == null)
            return;

        currentSpeed = Mathf.MoveTowards(
            currentSpeed, 
            maxAttractionSpeed, 
            acceleration * Time.deltaTime
        );
        
        Vector3 targetPos = targetPlayer.transform.position;
        targetPos.y += 1f;

        transform.position = Vector3.MoveTowards(
            transform.position,
            targetPos,
            currentSpeed * Time.deltaTime
        );

        if (Vector3.Distance(transform.position, targetPos) <= pickupDistance)
        {
            ApplyEffectAndDestroy();
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || isAttracting)
            return;

        
        
        if (other.TryGetComponent(out ThirdPersonShooterController player))
        {
            if (player.abilityController.energy.Value < player.abilityController.maxEnergy.Value)
                StartAttraction(player);
        }
    }

    public override void OnNetworkSpawn()
    {
        if (!IsServer)
            return;
        
        StartCoroutine(DestroyInSeconds(80));
        
        // Проверка: игрок уже был в зоне при спавне
        Collider[] hits = Physics.OverlapSphere(transform.position, 2f);
        foreach (var hit in hits)
        {
            if (hit.TryGetComponent(out ThirdPersonShooterController player))
            {
                if (player.abilityController.energy.Value < player.abilityController.maxEnergy.Value)
                {
                    StartAttraction(player);
                    break;
                }
            }
        }
    }

    private void StartAttraction(ThirdPersonShooterController player)
    {
        // Debug.Log("StartAttraction");
        Rigidbody rb = gameObject.GetComponent<Rigidbody>();
        rb.isKinematic = true;
        rb.useGravity = false;
        targetPlayer = player;
        isAttracting = true;
    }

    private void ApplyEffectAndDestroy()
    {
        // Debug.Log("Attached");
        if (targetPlayer.TryGetComponent(out ThirdPersonShooterController player))
        {
            player.abilityController.GainEnergyRpc(EnergyGain);
            player.playerHealth.Heal(EnergyGain * player.npo.playerStats.equilibrium);
        }

        NetworkObject.Despawn();
    }
    
    private IEnumerator DestroyInSeconds(float seconds)
    {
        if (!IsServer) yield break;
        yield return new WaitForSeconds(seconds);
        if (isAttracting)
            yield break;
        
        NetworkObject.Despawn();
    }
}