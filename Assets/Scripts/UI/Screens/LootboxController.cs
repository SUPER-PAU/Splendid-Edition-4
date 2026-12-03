using UnityEngine;
using Unity.Netcode;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Linq;

public class LootboxController : MonoBehaviour
{
    public enum LootBoxType
    {
        Weapon,
        Upgrade,
        PremiumUpgrade,
    }
    [Header("Lootbox Stats")]
    private readonly int _baseCommonUpgradeLootboxCost = 1;
    private readonly int _baseWeaponLootboxCost = 3;
    private readonly int _basePremiumUpgradeLootboxCost = 3;
    [HideInInspector] public int commonUpgradeLootboxCost = 1;
    [HideInInspector] public int weaponLootboxCost = 3;
    [HideInInspector] public int premiumUpgradeLootboxCost = 3;
    
    public int tokenCostMultiplier = 100;
    
    [Header("UI")]
    public GameObject rootPanel;
    public GameObject resultPanel;
    public RawImage cameraImage;
    
    public UpgradeItemUI upgradeItemUI;
    public TMP_Text resultDescription;
    public Button continueButton;

    [Header("Animation")]
    public Animator commonLootboxAnimator;
    public Animator weaponLootboxAnimator;
    public Animator premiumUpgradeLootboxAnimator;
    public float revealDelay = 3f;
    
    public UpgradeData currentUpgrade;

    int rolledUpgradeId;
    
    public WorkShopMenuUI workShopMenuUI;

    public static LootboxController Instance;

    void Awake()
    {
        Instance = this;
        rootPanel.SetActive(false);
        resultPanel.SetActive(false);
    }

    public void CalculateLootboxPrices()
    {
        var openedLootboxesCount = PlayerManager.Local.PlayerEquipment.OpenedLootboxes;
        commonUpgradeLootboxCost = _baseCommonUpgradeLootboxCost + (openedLootboxesCount[0] / 2);
        premiumUpgradeLootboxCost =  _basePremiumUpgradeLootboxCost + openedLootboxesCount[2];
        if (UpgradeDatabase.Instance.GetLockedUpgrades().ToList().Count == 0)
        {
            commonUpgradeLootboxCost = -1;
            premiumUpgradeLootboxCost =  -1;
        }
        weaponLootboxCost = _baseWeaponLootboxCost + (openedLootboxesCount[1] * 2);
        if (UpgradeDatabase.Instance.GetLockedWeapons().ToList().Count == 0)
            weaponLootboxCost = -1;
    }
    
    // вызывается из Workshop UI
    public void OpenLootbox(LootBoxType lootBoxType)
    {
        currentUpgrade = null;
        rootPanel.SetActive(true);
        resultPanel.SetActive(false);

        switch (lootBoxType)
        {
            case LootBoxType.Upgrade:
                commonLootboxAnimator.SetBool("Open", true);
                PlayerManager.Local.PlayerEquipment.OpenedLootboxes[0]++;
                break;
            case LootBoxType.Weapon:
                weaponLootboxAnimator.SetBool("Open", true);
                PlayerManager.Local.PlayerEquipment.OpenedLootboxes[1]++;
                break;
            case LootBoxType.PremiumUpgrade:
                premiumUpgradeLootboxAnimator.SetBool("Open", true);
                PlayerManager.Local.PlayerEquipment.OpenedLootboxes[2]++;
                break;
        }
        
        RollLoot(lootBoxType);
        
        CalculateLootboxPrices();
    }

    void RollLoot(LootBoxType lootType = LootBoxType.Upgrade)
    {
        rolledUpgradeId = lootType switch
        {
            LootBoxType.Upgrade => UpgradeDatabase.Instance.RollRandomLockedUpgrade(),
            LootBoxType.Weapon => UpgradeDatabase.Instance.RollRandomLockedWeapon(),
            LootBoxType.PremiumUpgrade => UpgradeDatabase.Instance.RollRandomLockedUpgrade(1f, 0.35f),
            _ => rolledUpgradeId
        };
        currentUpgrade = UpgradeDatabase.Instance.GetById(rolledUpgradeId);
        workShopMenuUI.CreateUpgradeListItem(currentUpgrade);
        StartCoroutine(RevealRoutine());
    }
    
    IEnumerator RevealRoutine()
    {
        yield return new WaitForSeconds(revealDelay);
        
        UpgradeDatabase.Instance.UnlockItem(currentUpgrade);
        resultPanel.SetActive(true);
        upgradeItemUI.Set(currentUpgrade, null);
        resultDescription.text = LocalizationManager.Instance.GetText($"{currentUpgrade.localizationKey}.desc");

        continueButton.onClick.RemoveAllListeners();
        continueButton.onClick.AddListener(CloseLootbox);
    }

    void CloseLootbox()
    {
        CalculateLootboxPrices();
        workShopMenuUI.UpdateLootboxButtons();
        
        rootPanel.SetActive(false);
        resultPanel.SetActive(false);
        commonLootboxAnimator.SetBool("Open", false);
        weaponLootboxAnimator.SetBool("Open", false);
        premiumUpgradeLootboxAnimator.SetBool("Open", false);
    }
    
}