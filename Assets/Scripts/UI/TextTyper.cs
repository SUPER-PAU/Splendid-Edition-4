using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

public static class TextTyper
{
    private static readonly Dictionary<TMP_Text, Coroutine> running = new Dictionary<TMP_Text, Coroutine>();

    /// <summary>
    /// Типограф с эффектом "дешифровки".
    /// owner         - MonoBehaviour, который будет запускать корутину (this)
    /// textComp      - TMP_Text куда писать
    /// content       - строка (может содержать Rich Text)
    /// duration      - общее время печати (в секундах) для всех видимых символов
    /// onComplete    - опциональный колбэк по завершении
    /// glitch        - включить эффект мигания перед появлением каждого символа
    /// glitchDuration- длительность "мигания" для каждого символа (если <=0, авто = timePerChar*0.5)
    /// glitchInterval- интервал между сменой случайных символов (сек)
    /// charset       - строка возможных символов для "глитча" (если null используется default)
    /// </summary>
    public static Coroutine TypeText(
        MonoBehaviour owner,
        TMP_Text textComp,
        string content,
        float duration = 0.5f,
        Action onComplete = null,
        bool glitch = true,
        float glitchDuration = -1f,
        float glitchInterval = 0.03f,
        string charset = null)
    {
        if (owner == null) throw new ArgumentNullException(nameof(owner));
        if (textComp == null) throw new ArgumentNullException(nameof(textComp));
        if (content == null) content = string.Empty;
        if (string.IsNullOrEmpty(charset))
            charset = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%^&*()-=+[]{}<>?/|";

        // остановим предыдущую, если есть
        if (running.TryGetValue(textComp, out Coroutine prev) && prev != null)
        {
            owner.StopCoroutine(prev);
            running.Remove(textComp);
        }

        Coroutine coroutine = owner.StartCoroutine(TypeRoutine(textComp, content, duration, () =>
        {
            running.Remove(textComp);
            onComplete?.Invoke();
        }, glitch, glitchDuration, glitchInterval, charset));

        running[textComp] = coroutine;
        return coroutine;
    }

    public static void CompleteInstantly(MonoBehaviour owner, TMP_Text textComp, string content)
    {
        if (textComp == null) return;
        if (running.TryGetValue(textComp, out Coroutine prev) && prev != null)
        {
            if (owner != null) owner.StopCoroutine(prev);
            running.Remove(textComp);
        }
        textComp.text = content ?? string.Empty;
    }

    public static void StopTyping(MonoBehaviour owner, TMP_Text textComp)
    {
        if (textComp == null) return;
        if (running.TryGetValue(textComp, out Coroutine prev) && prev != null)
        {
            if (owner != null) owner.StopCoroutine(prev);
            running.Remove(textComp);
        }
    }

    // ---------- внутренний рутин ----------
    private static IEnumerator TypeRoutine(
        TMP_Text textComp,
        string content,
        float duration,
        Action finished,
        bool glitch,
        float glitchDuration,
        float glitchInterval,
        string charset)
    {
        int visibleCount = CountVisibleCharacters(content);

        if (duration <= 0f || visibleCount == 0)
        {
            textComp.text = content;
            finished?.Invoke();
            yield break;
        }

        float timePerChar = duration / Mathf.Max(1, visibleCount);
        if (glitch && glitchDuration <= 0f)
            glitchDuration = Mathf.Min(0.15f, timePerChar * 0.5f); // разумный дефолт

        StringBuilder sb = new StringBuilder();
        int writtenVisible = 0;
        int i = 0;

        while (i < content.Length)
        {
            // если тег — включаем его целиком сразу
            if (content[i] == '<')
            {
                int endTag = content.IndexOf('>', i);
                if (endTag == -1)
                {
                    sb.Append(content.Substring(i));
                    i = content.Length;
                }
                else
                {
                    sb.Append(content.Substring(i, endTag - i + 1));
                    i = endTag + 1;
                }
                continue;
            }

            // текущий реальный символ
            char realChar = content[i];
            i++;

            // если включён эффект "глитч" — показываем быстро мигающие символы
            if (glitch && glitchDuration > 0f)
            {
                // выбираем два случайных символа и чередуем их
                char a = RandomCharFrom(charset);
                char b = RandomCharFrom(charset);

                float elapsedGlitch = 0f;
                bool toggle = false;
                while (elapsedGlitch < glitchDuration)
                {
                    toggle = !toggle;
                    char show = toggle ? a : b;
                    textComp.text = sb.ToString() + show;
                    // ждём glitchInterval или до конца glitchDuration
                    float waited = 0f;
                    while (waited < glitchInterval && elapsedGlitch < glitchDuration)
                    {
                        float dt = Time.deltaTime;
                        waited += dt;
                        elapsedGlitch += dt;
                        yield return null;
                    }
                }
            }

            // добавляем реальный символ в буфер и показываем
            sb.Append(realChar);
            textComp.text = sb.ToString();
            writtenVisible++;

            // теперь ждём оставшееся время для одного символа (timePerChar - glitchDuration)
            float remaining = Mathf.Max(0f, timePerChar - (glitch ? glitchDuration : 0f));
            float waited2 = 0f;
            while (waited2 < remaining)
            {
                waited2 += Time.deltaTime;
                yield return null;
            }
        }

        // Удостоверимся что весь текст установлен
        textComp.text = content;
        finished?.Invoke();
    }

    private static char RandomCharFrom(string charset)
    {
        if (string.IsNullOrEmpty(charset)) return '?';
        int idx = UnityEngine.Random.Range(0, charset.Length);
        return charset[idx];
    }

    private static int CountVisibleCharacters(string s)
    {
        if (string.IsNullOrEmpty(s)) return 0;
        int count = 0;
        for (int i = 0; i < s.Length; )
        {
            if (s[i] == '<')
            {
                int end = s.IndexOf('>', i);
                if (end == -1) break;
                i = end + 1;
            }
            else
            {
                count++;
                i++;
            }
        }
        return count;
    }
}
