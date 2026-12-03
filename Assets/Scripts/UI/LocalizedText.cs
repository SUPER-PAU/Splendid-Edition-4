using TMPro;
using UnityEngine;

public class LocalizedText : MonoBehaviour
{
    [SerializeField] private string key;

    private TMP_Text text;

    private void Awake()
    {
        text = GetComponent<TMP_Text>();
    }

    private void Start()
    {
        UpdateText();
    }

    public void UpdateText()
    {
        text.text =
            LocalizationManager.Instance.GetText(key);
    }

    public string GetTextKey() => key;
    
    private void OnEnable()
    {
        LocalizationManager.Instance.OnLanguageChanged += UpdateText;
    }

    private void OnDisable()
    {
        LocalizationManager.Instance.OnLanguageChanged -= UpdateText;
    }
}