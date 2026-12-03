using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;

public class CreditsScroller : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private RectTransform viewport;
    [SerializeField] private RectTransform content;
    [SerializeField] private TMP_Text creditsText;

    [Header("Settings")]
    [SerializeField] private float scrollSpeed = 40f;
    [SerializeField] private float startDelay = 1f;

    private Coroutine scrollRoutine;

    public void StartCredits(MainMenuUI mainMenuUI)
    {
        if (scrollRoutine != null)
            StopCoroutine(scrollRoutine);

        scrollRoutine = StartCoroutine(ScrollRoutine(mainMenuUI));
    }

    public void StopCredits()
    {
        if (scrollRoutine != null)
        {
            StopCoroutine(scrollRoutine);
            scrollRoutine = null;
        }
    }

    private IEnumerator ScrollRoutine(MainMenuUI mainMenuUI)
    {
        // Обновляем layout, чтобы получить корректную высоту текста
        Canvas.ForceUpdateCanvases();

        LayoutRebuilder.ForceRebuildLayoutImmediate(content);

        yield return null;

        float textHeight = creditsText.preferredHeight;

        // Высота Content под весь текст
        content.sizeDelta = new Vector2(
            content.sizeDelta.x,
            textHeight
        );

        // Начинаем за нижней границей Viewport
        content.anchoredPosition = new Vector2(
            0f,
            -viewport.rect.height
        );

        yield return new WaitForSeconds(startDelay);

        float endY = textHeight;

        while (content.anchoredPosition.y < endY)
        {
            content.anchoredPosition += Vector2.up * scrollSpeed * Time.deltaTime;

            yield return null;
        }

        mainMenuUI.HideCredits();
    }
}