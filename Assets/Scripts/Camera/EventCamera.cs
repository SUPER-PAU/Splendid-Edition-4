using UnityEngine;

public class EventCamera : MonoBehaviour
{
    public Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
        DisableCam();
    }

    void OnEnable()
    {
        EnableCam();
    }

    public void EnableCam()
    {
        cam.enabled = true;
    }

    public void DisableCam()
    {
        cam.enabled = false;
    }
}
