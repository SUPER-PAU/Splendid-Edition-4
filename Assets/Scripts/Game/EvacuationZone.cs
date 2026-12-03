using Unity.Netcode;
using UnityEngine;

public class EvacuationZone : NetworkBehaviour
{
    private bool evacOpen = false;

    
    public void SetEvacOpen(bool open)
    {
        evacOpen = open;
        if (evacOpen)
        {
            MeshRenderer rend = GetComponent<MeshRenderer>();
            rend.enabled = true;
        }
        // визуальные эффекты, UI подсказки, двери и т.д.
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!IsServer || !evacOpen || !other.CompareTag("Player")) return;

        var no = other.GetComponentInParent<NetworkObject>();
        if (no == null) return;

        CurrentLocationManager.Instance.PlayerEnteredEvac(no.OwnerClientId);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!IsServer || !evacOpen || !other.CompareTag("Player")) return;

        var no = other.GetComponentInParent<NetworkObject>();
        if (no == null) return;

        CurrentLocationManager.Instance.PlayerLeftEvac(no.OwnerClientId);
    }
}