using System.Collections;
using TMPro;
using UnityEngine;

public class HintManager : MonoBehaviour
{
    public static HintManager Instance { get; private set; }

    [Header("UI")]
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private TMP_Text hintText;

    [Header("Settings")]
    [SerializeField] private float fadeInDuration = 0.4f;
    [SerializeField] private float visibleDuration = 5f;
    [SerializeField] private float fadeOutDuration = 0.4f;
    
    [Header("Text Keys")]
    [SerializeField] private string changeWeaponKey;
    [SerializeField] private string useAbilityKey;
    [SerializeField] private string dashKey;
    [SerializeField] private string jumpKey;

    private Coroutine hintCoroutine;

    public enum HintType
    {
        ChangeWeapon,
        UseAbility,
        Dash,
        Jump
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        canvasGroup.alpha = 0f;
        canvasGroup.interactable = false;
        canvasGroup.blocksRaycasts = false;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // =====================================================
    // SHOW HINT
    // =====================================================

    public void ShowHint(HintType hintType)
    {
        if (PlayerManager.Local == null) return;
        
        if (PlayerManager.Local.showedHints.Contains(hintType)) return;
        
        ShowHint(hintType, visibleDuration);
        
        PlayerManager.Local.showedHints.Add(hintType);
    }

    public void ShowHint(HintType hintType, float duration)
    {
        string key = hintType switch
        {
            HintType.ChangeWeapon => changeWeaponKey,
            HintType.UseAbility => useAbilityKey,
            HintType.Dash => dashKey,
            HintType.Jump => jumpKey,
            _ => string.Empty
        };
        
        if (string.IsNullOrEmpty(key))
            return;

        if (hintCoroutine != null)
            StopCoroutine(hintCoroutine);

        hintText.text = LocalizationManager.Instance.GetText(key);

        hintCoroutine = StartCoroutine(
            ShowHintRoutine(duration)
        );
    }

    // =====================================================
    // ANIMATION
    // =====================================================

    private IEnumerator ShowHintRoutine(float duration)
    {
        // Fade In
        yield return Fade(0f, 1f, fadeInDuration);

        // Wait
        yield return new WaitForSeconds(duration);

        // Fade Out
        yield return Fade(1f, 0f, fadeOutDuration);

        hintCoroutine = null;
    }

    private IEnumerator Fade(float start, float end, float duration)
    {
        if (duration <= 0f)
        {
            canvasGroup.alpha = end;
            yield break;
        }

        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float t = Mathf.Clamp01(timer / duration);
            canvasGroup.alpha = Mathf.Lerp(start, end, t);

            yield return null;
        }

        canvasGroup.alpha = end;
    }

    // =====================================================
    // HIDE
    // =====================================================

    public void HideHint()
    {
        if (hintCoroutine != null)
            StopCoroutine(hintCoroutine);

        hintCoroutine = StartCoroutine(
            FadeOutRoutine()
        );
    }

    private IEnumerator FadeOutRoutine()
    {
        yield return Fade(canvasGroup.alpha, 0f, fadeOutDuration);
        hintCoroutine = null;
    }
}