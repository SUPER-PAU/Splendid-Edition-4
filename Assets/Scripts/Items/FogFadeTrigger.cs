using System.Collections;
using UnityEngine;

public class FogFadeTrigger : MonoBehaviour
{
    [SerializeField] bool TriggerEnablesFog = false;
    [Header("Fade settings")]
    [SerializeField] private float fadeDuration = 1f;
    [SerializeField] private float fogDensity_ = 0.04f;

    private Coroutine fogRoutine;
    private bool triggered;

    private void OnTriggerEnter(Collider other)
    {
        if (triggered) return;
        if (!other.CompareTag("Player")) return;
        if (!other.gameObject.GetComponentInParent<NetworkPlayerObj>().IsOwner) return;
        
        triggered = true;

        if (fogRoutine != null)
            StopCoroutine(fogRoutine);

        fogRoutine = StartCoroutine(FadeFogOut());
    }

    private IEnumerator FadeFogOut()
    {
        if (!RenderSettings.fog)
            yield break;

        FogMode mode = RenderSettings.fogMode;

        float startDensity = RenderSettings.fogDensity;
        float startEnd = RenderSettings.fogEndDistance;

        float t = 0f;

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            float k = t / fadeDuration;

            if (mode == FogMode.Exponential || mode == FogMode.ExponentialSquared)
            {
                RenderSettings.fogDensity = Mathf.Lerp(startDensity, 0f, k);
            }
            else // Linear
            {
                RenderSettings.fogEndDistance = Mathf.Lerp(startEnd, 100000f, k);
            }

            yield return null;
        }

        RenderSettings.fogDensity = 0f;
        RenderSettings.fog = false;
    }
    
    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player")) return;
        if (!other.gameObject.GetComponentInParent<NetworkPlayerObj>().IsOwner) return;
        
        
        if (fogRoutine != null)
            StopCoroutine(fogRoutine);
        triggered = false;
        fogRoutine = StartCoroutine(FadeFogIn());
    }

    private IEnumerator FadeFogIn()
    {
        RenderSettings.fog = true;

        float t = 0f;
        float targetDensity = fogDensity_;

        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            RenderSettings.fogDensity = Mathf.Lerp(0f, targetDensity, t / fadeDuration);
            yield return null;
        }

        RenderSettings.fogDensity = targetDensity;
    }


    public void DisableFog()
    {
        RenderSettings.fog = false;
        RenderSettings.reflectionIntensity = 0;
    }
    
    public void EnableFog()
    {
        RenderSettings.fog = true;
        RenderSettings.reflectionIntensity = 1;
    }
}
