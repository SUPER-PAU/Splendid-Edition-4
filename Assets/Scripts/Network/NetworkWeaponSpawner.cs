using Unity.Netcode;
using UnityEngine;

public class NetworkWeaponSpawner : NetworkBehaviour
{
    public static NetworkWeaponSpawner Instance;

    private void Awake()
    {
        Instance = this;
    }
    
}
