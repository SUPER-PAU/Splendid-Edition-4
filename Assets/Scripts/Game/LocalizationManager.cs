using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;

public class LocalizationManager : MonoBehaviour
{
    public static LocalizationManager Instance { get; private set; }

    private LocalizationData data;

    private LocalizationData dialogueData;

    private string currentLanguage = "ru";
    
    public event System.Action OnLanguageChanged;
    
    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadLocalization();
    }

    private void LoadLocalization()
    {
        TextAsset json =
            Resources.Load<TextAsset>("Localization/localization");

        if (json == null)
        {
            Debug.LogError("Localization JSON not found!");
            return;
        }

        data = JsonConvert.DeserializeObject<LocalizationData>(
            json.text
        );
        
        json =
            Resources.Load<TextAsset>("Localization/DialogueLocalization");
        if (json == null)
        {
            Debug.LogError("Dialogue localization JSON not found!");
            return;
        }
        
        dialogueData = JsonConvert.DeserializeObject<LocalizationData>(
            json.text
        );
    }

    public string GetText(string key)
    {
        Dictionary<string, string> language;

        if (currentLanguage == "ru")
            language = data.ru;
        else
            language = data.en;

        if (language.TryGetValue(key, out string value))
            return value;

        Debug.LogWarning(
            $"Localization key not found: {key}"
        );

        return $"[{key}]";
    }

    public string GetDialogueText(string key)
    {
        Dictionary<string, string> language;

        if (currentLanguage == "ru")
            language = dialogueData.ru;
        else
            language = dialogueData.en;

        if (language.TryGetValue(key, out string value))
            return value;

        Debug.LogWarning(
            $"Localization key not found: {key}"
        );

        return $"[{key}]";
    }

    public void SetLanguage(string language)
    {
        if (currentLanguage == language) return;
        currentLanguage = language;
        OnLanguageChanged?.Invoke();
    }

    public string GetCurrentLanguage()
    {
        return currentLanguage;
    }
}