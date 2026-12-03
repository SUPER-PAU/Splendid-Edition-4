using UnityEngine;
using System.Collections;

// [RequireComponent(typeof(Renderer))]
public class DissolveObject : MonoBehaviour
{
    [Header("Настройки Dissolve")]
    [SerializeField] private float noiseStrength = 0.25f;
    [SerializeField] private float dissolveSpeed = 1.0f;

    private Material material;
    public SkinnedMeshRenderer skinnedMeshRenderer;

    private Coroutine dissolveCoroutine;

    private void Awake()
    {
        if (skinnedMeshRenderer == null) return;
        Material[] materials = skinnedMeshRenderer.materials;
        material = materials[0];

        // По умолчанию ставим Noise
        material.SetFloat("_NoiseStrength", noiseStrength);
    }

    /// <summary>
    /// Полностью растворяет объект.
    /// </summary>
    public void Dissapear()
    {
        if (skinnedMeshRenderer == null) return;
        if (dissolveCoroutine != null) StopCoroutine(dissolveCoroutine);
        dissolveCoroutine = StartCoroutine(DissolveRoutine(true));
    }

    /// <summary>
    /// Полностью восстанавливает объект.
    /// </summary>
    public void Appear()
    {
        if (skinnedMeshRenderer == null) return;
        if (dissolveCoroutine != null) StopCoroutine(dissolveCoroutine);
        dissolveCoroutine = StartCoroutine(DissolveRoutine(false));
    }

    public void DissolveFast()
    {
        dissolveSpeed = 2.2f;
        if (skinnedMeshRenderer == null) return;
        if (dissolveCoroutine != null) StopCoroutine(dissolveCoroutine);
        dissolveCoroutine = StartCoroutine(DissolveRoutine(true));
    }

    /// <summary>
    /// Корутина для плавного Dissolve.
    /// </summary>
    private IEnumerator DissolveRoutine(bool dissolveOut)
    {
        float start = material.GetFloat("_CutoffHeight");
        float end = dissolveOut ? -2f : 3f; // Значения зависят от твоего шейдера

        float t = 0f;
        while (t < 1f)
        {
            t += Time.deltaTime * dissolveSpeed;
            float height = Mathf.Lerp(start, end, t);
            material.SetFloat("_CutoffHeight", height);
            yield return null;
        }

        material.SetFloat("_CutoffHeight", end);
        dissolveSpeed = 1f;
    }

    // Если тебе не нужен пульс — убирай Update
}