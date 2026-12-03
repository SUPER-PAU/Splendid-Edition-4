using UnityEngine;
using UnityEngine.UI;

public class MinimapMarkerPulse : MonoBehaviour
{
    [Header("Pulse")]
    [SerializeField] private Image pulseImage;

    [Tooltip("Минимальный масштаб пульса.")]
    [SerializeField] private float startScale = 1f;

    [Tooltip("Максимальный масштаб пульса.")]
    [SerializeField] private float maxScale = 2f;

    [Tooltip("Время одного полного пульса.")]
    [SerializeField] private float duration = 1.5f;

    [Tooltip("Начальная прозрачность.")]
    [SerializeField] private float startAlpha = 0.65f;

    [Tooltip("Прозрачность в максимальной точке.")]
    [SerializeField] private float endAlpha = 0f;

    private float timer;

    private void Awake()
    {
        if (pulseImage == null)
        {
            pulseImage = GetComponent<Image>();
        }

        ResetPulse();
    }

    public void Setup(Color pulseColor, float maxScl)
    {
        pulseImage.color = pulseColor;
        maxScale =  maxScl;
    }

    private void OnEnable()
    {
        ResetPulse();
    }

    private void Update()
    {
        if (pulseImage == null)
            return;

        if (duration <= 0f)
            return;

        timer += Time.deltaTime;

        float t = timer / duration;

        if (t >= 1f)
        {
            timer = 0f;
            t = 0f;
        }

        float smoothT = Mathf.SmoothStep(0f, 1f, t);

        float scale = Mathf.Lerp(
            startScale,
            maxScale,
            smoothT
        );

        float alpha = Mathf.Lerp(
            startAlpha,
            endAlpha,
            smoothT
        );

        pulseImage.rectTransform.localScale =
            Vector3.one * scale;

        Color color = pulseImage.color;
        color.a = alpha;
        pulseImage.color = color;
    }

    private void ResetPulse()
    {
        timer = 0f;

        if (pulseImage == null)
            return;

        pulseImage.rectTransform.localScale =
            Vector3.one * startScale;

        Color color = pulseImage.color;
        color.a = startAlpha;
        pulseImage.color = color;
    }

    public void Configure(
        float newMaxScale,
        float newDuration,
        float newStartAlpha,
        float newEndAlpha)
    {
        maxScale = newMaxScale;
        duration = newDuration;
        startAlpha = newStartAlpha;
        endAlpha = newEndAlpha;

        ResetPulse();
    }
}