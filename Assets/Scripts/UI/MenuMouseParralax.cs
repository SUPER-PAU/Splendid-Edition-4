using UnityEngine;

public class MenuMouseParallax : MonoBehaviour
{
    [System.Serializable]
    public class HUDLayer
    {
        public RectTransform rect;
        public float followSpeed = 5f;   // скорость догоняния
        public float offsetAmount = 30f; // сила смещения
    }

    public HUDLayer[] layers;

    [Header("Общее")]
    public float smoothTime = 0.15f;
    public float maxOffset = 1f; // ограничение

    private Vector2 currentOffset;
    private Vector2 velocity;

    void Update()
    {
        // экранный центр
        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);

        // нормализованное положение мыши (-1 .. 1)
        Vector2 mouseDelta = (Input.mousePosition - (Vector3)screenCenter);
        mouseDelta.x /= screenCenter.x;
        mouseDelta.y /= screenCenter.y;

        mouseDelta = Vector2.ClampMagnitude(mouseDelta, maxOffset);

        // плавное сглаживание
        currentOffset = Vector2.SmoothDamp(
            currentOffset,
            mouseDelta,
            ref velocity,
            smoothTime
        );

        // применяем к слоям
        foreach (var layer in layers)
        {
            if (!layer.rect) continue;

            Vector2 targetPos = currentOffset * layer.offsetAmount;

            layer.rect.anchoredPosition = Vector2.Lerp(
                layer.rect.anchoredPosition,
                targetPos,
                Time.deltaTime * layer.followSpeed
            );
        }
    }
}