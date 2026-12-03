
using UnityEngine;

public class WeaponMagazine : MonoBehaviour
{
    Rigidbody rb;
    BoxCollider boxCollider;
    
    [SerializeField] Vector3 worldScale;
    
    public void Awake()
    {
        rb = GetComponent<Rigidbody>();
        boxCollider = GetComponent<BoxCollider>();
    }

    public void EnablePhysics()
    {
        
        rb.isKinematic = false;
        rb.useGravity = true;
        boxCollider.enabled = true;
    }

    public void DisablePhysics()
    {
        rb.isKinematic = true;
        rb.useGravity = false;
        boxCollider.enabled = false;
    }

    public void ApplyWorldScale()
    {
        transform.localScale = worldScale;
    }

    public void ResetWorldScale()
    {
        transform.localPosition = Vector3.zero;
        transform.localScale = Vector3.one;
    }
}
