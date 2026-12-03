using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class SkipCutsceneUI : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private GameObject root;
    [SerializeField] private CanvasGroup canvasGroup;
    [SerializeField] private Image progressImage;

    [Header("Settings")]
    [SerializeField] private float holdDuration = 2f;
    [SerializeField] private float hideDelay = 2f;
    [SerializeField] private float fadeDuration = 0.5f;

    private StoryLocationTrigger currentTrigger;
    private float holdTimer;
    private float hideTimer;
    private bool alreadySent;
    private bool isFading;
    private bool isHolding;

    private void Awake()
    {
        Hide();
    }

    private void Update()
    {
        if (!root.activeSelf || alreadySent)
            return;

        Debug.Log("Skip Controller Active");
        // Если игрок начал нажимать Space — отменяем автоисчезновение
        if (Input.GetKey(KeyCode.Space))
        {
            Debug.Log("Holding Space");
            isHolding = true;
            isFading = false;
            hideTimer = 0f;

            canvasGroup.alpha = 1f;

            holdTimer += Time.deltaTime;
            progressImage.fillAmount = Mathf.Clamp01(holdTimer / holdDuration);

            if (holdTimer >= holdDuration)
            {
                alreadySent = true;
                currentTrigger.RequestSkipCutscene();
            }
        }
        else
        {
            isHolding = false;
            ResetProgress();

            // UI еще не начал исчезать
            if (!isFading)
            {
                hideTimer += Time.deltaTime;

                if (hideTimer >= hideDelay)
                    isFading = true;
            }
        }

        if (isFading)
        {
            canvasGroup.alpha -= Time.deltaTime / fadeDuration;

            if (canvasGroup.alpha <= 0f)
            {
                canvasGroup.alpha = 0f;
            }
        }
    }

    public void Show(StoryLocationTrigger trigger)
    {
        currentTrigger = trigger;

        holdTimer = 0f;
        hideTimer = 0f;
        alreadySent = false;
        isFading = false;
        isHolding = false;

        progressImage.fillAmount = 0f;
        canvasGroup.alpha = 1f;

        root.SetActive(true);
    }

    public void Hide()
    {
        root.SetActive(false);

        holdTimer = 0f;
        hideTimer = 0f;
        alreadySent = false;
        isFading = false;
        isHolding = false;

        if (progressImage != null)
            progressImage.fillAmount = 0f;

        if (canvasGroup != null)
            canvasGroup.alpha = 1f;

        currentTrigger = null;
    }

    private void ResetProgress()
    {
        holdTimer = 0f;

        if (progressImage != null)
            progressImage.fillAmount = 0f;
    }
}