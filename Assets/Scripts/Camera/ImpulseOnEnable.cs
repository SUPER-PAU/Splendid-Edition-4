using Cinemachine;
using UnityEngine;

public class ImpulseOnEnable : MonoBehaviour
{
    void OnEnable()
    {
        GetComponent<CinemachineImpulseSource>().GenerateImpulseAt(transform.position, Vector3.up);
    }
}
