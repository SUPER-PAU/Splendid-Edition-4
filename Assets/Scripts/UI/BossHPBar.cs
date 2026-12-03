using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class BossHPBar : MonoBehaviour
{
    [SerializeField] private List<Image> bars;
    [SerializeField] private List<TMP_Text> healthText;
    [SerializeField] private List<TMP_Text> bossName;

    private float maxHP;

    public void SetMaxHP(float max)
    {
        maxHP = max;
        foreach (Image bar in bars)
            bar.fillAmount = max / maxHP;
        foreach (TMP_Text txt in healthText)
            txt.text = $"{Mathf.Round(max)}/{maxHP}";
    }

    public void SetHP(float hp)
    {
        foreach (Image bar in bars)
            bar.fillAmount = hp / maxHP;
        foreach (TMP_Text txt in healthText)
            txt.text = $"{Mathf.Round(hp)}/{maxHP}";
    }

    public void SetBossName(string name)
    {
        foreach (TMP_Text nameTxt in bossName)
            nameTxt.text = name;
    }
}