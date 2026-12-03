using System.Collections;
using UnityEngine;

public class EmissionController : MonoBehaviour
{
    [Header("Emission settings")]
    [SerializeField] private Color emissionColorCommon = Color.cyan;
    [SerializeField] private Color emissionColorRare = Color.yellow;
    [SerializeField] private Color emissionColorLegendary = Color.red;
    
    [SerializeField] private float maxIntensity = 5f;
    [SerializeField] private float fadeDuration = 0.7f;

    private Renderer rend;
    public Material mpb;
    private Coroutine fadeRoutine;

    private static readonly int EmissionColorID =
        Shader.PropertyToID("_EmissionColor");

    private void Awake()
    {
        rend = GetComponent<Renderer>();

        // гарантируем, что изначально emission выключен
        SetEmissionImmediate(Color.black);
    }


    // --------------------------------------------------
    // ПЛАВНО ВКЛЮЧИТЬ СВЕЧЕНИЕ
    // --------------------------------------------------
    public void FadeInEmission()
    {
        StartFade(0f, maxIntensity);
    }

    // --------------------------------------------------
    // ПЛАВНО ВЫКЛЮЧИТЬ
    // --------------------------------------------------
    public void FadeOutEmission()
    {
        StartFade(CurrentIntensity(), 0f);
    }

    // --------------------------------------------------
    // МОМЕНТАЛЬНО ВЫКЛЮЧИТЬ (Emission = Black)
    // --------------------------------------------------
    public void DisableEmissionImmediate()
    {
        StopFade();
        SetEmissionImmediate(Color.black);
    }

    // --------------------------------------------------
    // ВНУТРЕННЕЕ
    // --------------------------------------------------
    private void StartFade(float from, float to)
    {
        StopFade();
        fadeRoutine = StartCoroutine(FadeRoutine(from, to));
    }

    private void StopFade()
    {
        if (fadeRoutine != null)
            StopCoroutine(fadeRoutine);
    }

    private IEnumerator FadeRoutine(float from, float to)
    {
        float t = 0f;

        Color emissionColor;
        switch (LootboxController.Instance.currentUpgrade.rarity)
        {
            case (UpgradeData.Rarity.Rare):
                emissionColor = emissionColorRare;
                break;
            case (UpgradeData.Rarity.Legendary):
                emissionColor = emissionColorLegendary;
                break;
            default:
                emissionColor = emissionColorCommon;
                break;
        }
        

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float intensity = Mathf.Lerp(from, to, t / fadeDuration);
            SetEmission(emissionColor, intensity);
            yield return null;
        }

        SetEmission(emissionColor, to);
    }

    private void SetEmission(Color color, float intensity)
    {
        mpb.SetColor(EmissionColorID, color * intensity);
    }

    private void SetEmissionImmediate(Color color)
    {
        mpb.SetColor(EmissionColorID, color);
    }

    private float CurrentIntensity()
    {
        Color c = mpb.GetColor(EmissionColorID);
        return c.maxColorComponent;
    }
}
