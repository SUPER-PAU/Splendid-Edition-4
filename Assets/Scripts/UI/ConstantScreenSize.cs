using UnityEngine;

public class ConstantScreenSize : MonoBehaviour
{
    [SerializeField] private Camera targetCamera;
    [SerializeField] private float referenceDistance = 10f;

    private Vector3 initialScale;

    private void Awake()
    {
        initialScale = transform.localScale;

        if (targetCamera == null)
            targetCamera = Camera.main;
    }

    private void LateUpdate()
    {
        if (targetCamera == null)
            targetCamera = Camera.main;

        float distance = Vector3.Distance(
            targetCamera.transform.position,
            transform.position
        );

        transform.localScale = initialScale * (distance / referenceDistance);
    }
}