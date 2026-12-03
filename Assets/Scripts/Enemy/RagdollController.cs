using System;
using System.Collections.Generic;
using Unity.Netcode.Components;
using UnityEngine;

public class RagdollController : MonoBehaviour
{
    [SerializeField] private List<Collider> Colliders;


    public void Start()
    {
        foreach (Collider collider in Colliders)
        {

            Rigidbody rb = collider.gameObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }
            collider.enabled = false;
        }
            
    }

    public void SetColliders(bool colliderActive)
    {
        foreach (Collider collider in Colliders)
        {
            collider.enabled = colliderActive;
        }
    }

    public void Activate()
    {
        foreach (Collider collider in Colliders)
        {

            Rigidbody rb = collider.gameObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = false;
                rb.useGravity = true;
            }
            collider.enabled = true;
        }
    }

    public void Deactivate()
    {
        foreach (Collider collider in Colliders)
        {

            Rigidbody rb = collider.gameObject.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.isKinematic = true;
                rb.useGravity = false;
            }
        }
    }
}
