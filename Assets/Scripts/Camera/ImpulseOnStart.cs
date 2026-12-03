using Cinemachine;
using Unity.Netcode;
using UnityEngine;

public class ImpulseOnStart : NetworkBehaviour
{
    CinemachineImpulseSource impulse;


    public override void OnNetworkSpawn()
    {
        impulse = GetComponent<CinemachineImpulseSource>();
        StartRpc();
    }
    
    [Rpc(SendTo.Everyone)]
    void StartRpc()
    {
        impulse.GenerateImpulseAt(transform.position, Vector3.up);
    }
}
