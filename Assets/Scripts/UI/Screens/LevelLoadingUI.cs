using System.Collections;
using TMPro;
using UnityEngine;

public class LevelLoadingUI : MonoBehaviour
{
    bool isActive = true;
    public TMP_Text levelText;
    [SerializeField] private string textKey;
    public TMP_Text loadingText;
    
    void Start() 
    {
        StartCoroutine(EndInSeconds(GameModeManager.Instance.LevelLoadingTime));
        TextTyper.TypeText(this, levelText, LocalizationManager.Instance.GetText(textKey), 3f);
    }

    private IEnumerator EndInSeconds(float seconds)
    {
        yield return new WaitForSeconds(seconds);
        CurrentLocationManager.Instance.PlayEnterCutscene();
        gameObject.SetActive(false);
    }
}
