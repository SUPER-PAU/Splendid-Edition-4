using System.Collections;
using TMPro;
using UnityEngine;

public class PostLevelUI : MonoBehaviour
{
    public static PostLevelUI Instance;
    
    [SerializeField] GameObject postLevelUI;
     float postLevelUIDuration = 5.2f;
    
    [SerializeField] TMP_Text enemiesKilledText;
    [SerializeField] TMP_Text enemyKillsText;
    [SerializeField] TMP_Text gainedPointsStaticText;
    [SerializeField] TMP_Text gainedPointsText;
    
    [SerializeField] TMP_Text bossesKilledText;
    [SerializeField] TMP_Text bossKillsText;
    [SerializeField] TMP_Text gainedMoneyStaticText;
    [SerializeField] TMP_Text gainedMoneyText;
    
    [SerializeField] TMP_Text returningInText;
    
    void Awake()
    {
        Instance = this;
        enemyKillsText.text = "";
        enemiesKilledText.text = "";
        
        bossKillsText.text = "";
        bossesKilledText.text = "";
        
        gainedPointsStaticText.text = "";
        gainedPointsText.text = "";
        gainedPointsText.gameObject.SetActive(false);
        
        gainedMoneyText.text = "";
        gainedMoneyText.gameObject.SetActive(false);
        gainedMoneyStaticText.text = "";
        
        
        returningInText.text = "";
        returningInText.gameObject.SetActive(false);
        postLevelUI.SetActive(false);
    }

    public void EnablePostLevelUI()
    {
        StartCoroutine(PostLevelUIBehaviour());
    }

    private IEnumerator PostLevelUIBehaviour()
    {
        yield return new WaitForSeconds(0.2f);
        enemyKillsText.text = "";
        enemiesKilledText.text = "";
        
        bossKillsText.text = "";
        bossesKilledText.text = "";
        
        gainedPointsStaticText.text = "";
        gainedPointsText.text = "";
        gainedPointsText.gameObject.SetActive(false);
        
        gainedMoneyText.text = "";
        gainedMoneyText.gameObject.SetActive(false);
        gainedMoneyStaticText.text = "";
        
        
        returningInText.text = "";
        returningInText.gameObject.SetActive(false);
        
        postLevelUI.SetActive(true);
        MusicManager.Instance.PlayLevelCompletedMusic();

        yield return StartCoroutine(RevealEnemyKills());

        yield return StartCoroutine(ReturnCountdown());

        GameModeManager.Instance.FinishRun();
    }
    
    private IEnumerator ReturnCountdown()
    {
        returningInText.gameObject.SetActive(true);
        string returnTxtLocalized =
            LocalizationManager.Instance.GetText(returningInText.gameObject.GetComponent<LocalizedText>().GetTextKey());

        int seconds = Mathf.CeilToInt(postLevelUIDuration);

        while (seconds > 0)
        {
            returningInText.text = $"{returnTxtLocalized}: {seconds}";
            yield return new WaitForSeconds(1f);
            seconds--;
        }
        
        returningInText.text = $"{returnTxtLocalized}: 0";
    }

    private IEnumerator RevealEnemyKills()
    {
        TextTyper.TypeText(this, enemiesKilledText, 
            LocalizationManager.Instance.GetText(enemiesKilledText.GetComponent<LocalizedText>().GetTextKey()));
        
        yield return new WaitForSeconds(0.5f);
        
        TextTyper.TypeText(this, enemyKillsText, CurrentLocationManager.Instance.enemiesKilled.ToString());
        
        yield return new WaitForSeconds(0.5f);
        
        TextTyper.TypeText(this, gainedPointsStaticText, 
            LocalizationManager.Instance.GetText(gainedPointsStaticText.GetComponent<LocalizedText>().GetTextKey()));
        
        yield return new WaitForSeconds(0.5f);
        
        gainedPointsText.gameObject.SetActive(true);
        TextTyper.TypeText(this, gainedPointsText, CurrentLocationManager.Instance.gainedPoints.ToString(), 0.5f);
        
        yield return new WaitForSeconds(1f);
        
        TextTyper.TypeText(this, bossesKilledText, 
            LocalizationManager.Instance.GetText(bossesKilledText.GetComponent<LocalizedText>().GetTextKey()));
        
        yield return new WaitForSeconds(0.5f);
        
        TextTyper.TypeText(this, bossKillsText, GameModeManager.Instance.currentBossesCount.Value.ToString());
        
        yield return new WaitForSeconds(0.5f);
        
        TextTyper.TypeText(this, gainedMoneyStaticText, 
            LocalizationManager.Instance.GetText(gainedMoneyStaticText.GetComponent<LocalizedText>().GetTextKey()));
        
        yield return new WaitForSeconds(0.5f);
        
        string gainedMoney = $"{GameModeManager.Instance.currentBossesCount.Value.ToString()}";
        if (CurrentLocationManager.Instance.gainedAbooba > 0)
            gainedMoney  += $" + {CurrentLocationManager.Instance.gainedAbooba.ToString()}";
        
        gainedMoneyText.gameObject.SetActive(true);
        TextTyper.TypeText(this, gainedMoneyText, gainedMoney, 0.2f);

    }
}
