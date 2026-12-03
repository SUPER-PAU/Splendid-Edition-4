using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AllyHPBar : MonoBehaviour
{
    public List<TMP_Text> nameTexts;
    public List<TMP_Text> hpTexts;
    public List<Image> healthBars;
    public List<Image> energyBars;

    public void SetName(string name)
    {
        foreach (var nameText in nameTexts)
            nameText.text = name;
    }

    public void SetValue(float current, float max)
    {
        foreach (var hpText in hpTexts)
            hpText.text = $"{Mathf.Round(current)}/{max}";
        foreach (var healthBar in healthBars)
            healthBar.fillAmount = current / max;
    }

    public void SetValueEnergy(float current, float max)
    {
        foreach (var healthBar in energyBars)
            healthBar.fillAmount = current / max;
    }
}