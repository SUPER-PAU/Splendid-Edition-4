using Cinemachine.Utility;
using Enemy;
using Unity.Netcode;
using UnityEngine;

public class DeathTrigger : MonoBehaviour
{
    void OnTriggerEnter(Collider other)
    {
        if (!NetworkManager.Singleton.IsServer) return;
        var shooter = other.GetComponent<ThirdPersonShooterController>();
        if  (shooter != null)
            shooter.playerHealth.TakeDamage(1000000f);
        var enemy = other.GetComponent<IEnemy>();
        if (enemy != null)
            enemy.TakeDamage(1000000f);
    }
}
