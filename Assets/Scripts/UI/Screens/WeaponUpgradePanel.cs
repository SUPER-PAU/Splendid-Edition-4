using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Weapons;

public class WeaponUpgradePanel : MonoBehaviour
{
    [SerializeField] int weaponId;
    [SerializeField] private TMP_Text costText;
    [SerializeField] private Button upgradeButton;
    
    [SerializeField] private List<Image> levelRects;
    

    [SerializeField] private Color activeColor;     // светло-серый
    [SerializeField] private Color nextColor;       // зелёный
    [SerializeField] private Color lockedColor;     // тёмный

    [SerializeField] private TMP_Text damageText;
    [SerializeField] private TMP_Text fireRateText;
    [SerializeField] private TMP_Text clipText;

    [SerializeField] private AssaultRifle weaponPrefab; // ссылка для расчёта

    [SerializeField] private int maxLevel = 12;

    void Start()
    {
        Refresh();
        UpdateButton(SaveDatabase.playerData.score);
        upgradeButton.onClick.AddListener(OnUpgradeClicked);
    }
    
    void Refresh()
    {
        int level = SaveDatabase.GetWeaponLevel(weaponId);
        
        UpdateLevelRects(level);
        
        GetNextUpgradePreview(
            weaponPrefab,
            level,
            out string dmg,
            out string fire,
            out string clip);

        damageText.text = dmg;
        fireRateText.text = fire;
        clipText.text = clip;

        if (level >= maxLevel)
        {
            upgradeButton.interactable = false;
            costText.text = LocalizationManager.Instance.GetText("title.max");
            return;
        }
        
        costText.text = SaveDatabase.GetUpgradeCost(level).ToString();
    }

    void UpdateLevelRects(int level)
    {
        for (int i = 0; i < levelRects.Count; i++)
        {
            if (i < level)
            {
                levelRects[i].color = activeColor;
            }
            else if (i == level && level < maxLevel)
            {
                levelRects[i].color = nextColor;
            }
            else
            {
                levelRects[i].color = lockedColor;
            }
        }
    }

    void GetNextUpgradePreview(
        AssaultRifle weapon,
        int level,
        out string damageText,
        out string fireRateText,
        out string clipText)
    {
        var current = WeaponStatsCalculator.GetStats(weapon, level);
        var next = WeaponStatsCalculator.GetStats(weapon, level + 1);

        var nextType = SaveDatabase.GetUpgradeType(level + 1);

        damageText = $"{current.damage:F1}";
        fireRateText = $"{current.fireRate:F2}";
        clipText = $"{current.clipSize}";
        
        if (level >= maxLevel) return;
        
        if (nextType == SaveDatabase.WeaponUpgradeType.Damage)
        {
            float diff = next.damage - current.damage;
            damageText += $" <color=green>+{diff:F1}</color>";
        }

        if (nextType == SaveDatabase.WeaponUpgradeType.FireRate)
        {
            float diff = next.fireRate - current.fireRate;
            fireRateText += $" <color=green>{diff:F2}</color>"; // будет отрицательное → ок
        }

        if (nextType == SaveDatabase.WeaponUpgradeType.ClipSize)
        {
            int diff = next.clipSize - current.clipSize;
            clipText += $" <color=green>+{diff}</color>";
        }
    }
    
    void OnUpgradeClicked()
    {
        int level = SaveDatabase.GetWeaponLevel(weaponId);
        
        if (level >= maxLevel) return;
        
        int cost = SaveDatabase.GetUpgradeCost(level);

        if (SaveDatabase.playerData.score < cost) return;
        
        UISoundsManager.Instance.PlayEquipSound();

        SaveDatabase.LosePoints(cost);

        SaveDatabase.UpgradeWeapon(weaponId);
        SaveDatabase.Save();

        Refresh();
    }

    void OnEnable()
    {
        SaveDatabase.OnMoneyChanged += UpdateButton;
    }

    void OnDisable()
    {
        SaveDatabase.OnMoneyChanged -= UpdateButton;
    }

    void UpdateButton(int money)
    {
        int level = SaveDatabase.GetWeaponLevel(weaponId);
        if (money >= SaveDatabase.GetUpgradeCost(SaveDatabase.GetWeaponLevel(weaponId)) && level < maxLevel)
        {
            upgradeButton.interactable = true;
        }
        else
        {
            upgradeButton.interactable = false;
        }
    }
}