using System.Collections;
using Unity.Netcode;
using UnityEngine;

public class ShockChainLine : NetworkBehaviour
{
    private MeshRenderer meshRenderer;

    private void Awake()
    {
        meshRenderer = GetComponent<MeshRenderer>();
    }

    [Rpc(SendTo.Everyone)]
    public void SetPointsClientRpc(Vector3 from, Vector3 to)
    {
        
        Vector3 direction = to - from;

        transform.position = from;
        transform.rotation = Quaternion.LookRotation(direction);

        float distance = direction.magnitude;

        transform.localScale = new Vector3(
            transform.localScale.x,
            transform.localScale.y,
            distance
        );
        
        StartCoroutine(DestroyAfterDelay());
    }
    
    private IEnumerator DestroyAfterDelay()
    {
        yield return new WaitForSeconds(0.4f);

        if (IsServer)
            GetComponent<NetworkObject>().Despawn();
    }
}