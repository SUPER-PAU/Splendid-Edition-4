using System;
using UnityEngine;
using TMPro;

public class MoneyTextUI : MonoBehaviour
{
    [SerializeField] private TMP_Text text;

    public void Start()
    {
        if (text == null) text = GetComponentInChildren<TMP_Text>();
    }

    void OnEnable()
    {
        SaveDatabase.OnMoneyChanged += UpdateText;
    }

    void OnDisable()
    {
        SaveDatabase.OnMoneyChanged -= UpdateText;
    }

    void UpdateText(int money)
    {
        text.text = money.ToString();
    }
}