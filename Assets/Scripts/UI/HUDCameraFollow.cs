using Unity.VisualScripting;
using UnityEngine;

public class HUDCameraFollow : MonoBehaviour
{
    
    
    [System.Serializable]
    public class HUDLayer
    {
        public RectTransform rect;
        public float followSpeed = 5f;   // скорость догоняния
        public float offsetAmount = 30f; // сила смещения
    }
    
    public static HUDCameraFollow Instance;
    [SerializeField] private NetworkPlayerObj npo;
    [SerializeField] GameObject HUDRoot;

    public Transform cameraTransform;
    public HUDLayer[] layers;

    private Vector2 smoothedOffset;
    private Vector2 offsetVelocity;

    private Vector3 lastCamForward;

    public void Start()
    {
        if (npo != null)
        {
            if (npo.IsOwner)
            {
                Instance = this;
            }
            else gameObject.SetActive(false);
        }
        
        if (cameraTransform == null)
        {
            if (Camera.main == null) return;
            cameraTransform = Camera.main.transform;
        }

        lastCamForward = cameraTransform.forward;
    }

    void Update()
    {
        // Разница направления камеры
        if (!cameraTransform) return;
        Vector3 camForward = cameraTransform.forward;
        Vector3 delta = camForward - lastCamForward;

        // Переводим поворот камеры в 2D-смещение
        Vector2 targetOffset = new Vector2(
            delta.x,
            delta.y
        ) * 100f; // множитель "инерции"

        // Плавное догоняние
        smoothedOffset = Vector2.SmoothDamp(
            smoothedOffset,
            targetOffset,
            ref offsetVelocity,
            0.15f
        );

        // Применяем к каждому слою
        foreach (var layer in layers)
        {
            if (!layer.rect) continue;

            Vector2 finalOffset = smoothedOffset * layer.offsetAmount;
            layer.rect.anchoredPosition = Vector2.Lerp(
                layer.rect.anchoredPosition,
                finalOffset,
                Time.deltaTime * layer.followSpeed
            );
        }

        lastCamForward = camForward;
    }

    public void SetCamera(Camera cam)
    {
        cameraTransform = cam.transform;
    }

    public void Disable()
    {
        HUDRoot.SetActive(false);
    }

    public void Enable()
    {
        HUDRoot.SetActive(true);
    }
}
