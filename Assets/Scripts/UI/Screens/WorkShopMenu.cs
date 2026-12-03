using System;
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.Netcode;
using UnityEngine.Serialization;
using UnityEngine.SceneManagement;

public class WorkShopMenuUI : MonoBehaviour
{
    
    [Header("All upgrades List")]
    public Transform upgradeListParent;
    private Dictionary<int, UpgradeItemUI> upgradeItems = new();

    [Header("Info Panel")]
    public GameObject infoPanel;
    public Image infoIcon;
    public TMP_Text infoName;
    public TMP_Text infoDescription;
    public Image rarityBackground;
    public Button equipButton;
    public Button unequipButton;
    
    [Header("Lootbox Panel")]
    public Button openCommonLootboxButtonPoints;
    public Button openCommonLootboxButtonToken;
    public Button openPremiumLootboxButtonPoints;
    public Button openPremiumLootboxButtonToken;
    public Button openWeaponLootboxButtonPoints;
    public Button openWeaponLootboxButtonToken;
    
    [Header("PanelButtons")]
    public Button upgradesButton;
    public GameObject upgradesHoverButton;
    public GameObject upgradesPanel;
    public Button weaponsButton;
    public GameObject weaponsHoverButton;
    public GameObject weaponsPanel;

    [Header("Slots panel")]
    [FormerlySerializedAs("weaponSlotsUI")] public UpgradeSlotsUI weaponSlotsesUI;   // содержит 3 слота
    [FormerlySerializedAs("armorSlotsUI")] public UpgradeSlotsUI armorSlotsesUI;
    [FormerlySerializedAs("energySlotsUI")] public UpgradeSlotsUI energySlotsesUI;
    [FormerlySerializedAs("ammunitionSlotsUI")] public UpgradeSlotsUI ammunitionSlotsesUI;

    [Header("Refs")]
    public TMP_Text currentMoneyText;
    public TMP_Text currentPointsText;
    public UpgradeItemUI upgradeItemPrefab;
    PlayerEquipment localPlayer;

    UpgradeData selectedUpgrade;
    UpgradeItemUI selectedItemUI;
    public Button StartLocationButton;
    
    int selectedUpgradeId = -1;
    
    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip selectSound;
    
    void Start()
    {
        localPlayer = PlayerManager.Local.GetComponent<PlayerEquipment>();

        StartCoroutine(WaitForPlayerEquipment());
        
        if (NetworkManager.Singleton.IsServer)
        {
            StartLocationButton.GetComponentInChildren<TMP_Text>().text
                = LocalizationManager.Instance.GetText("ui.start_game");
            StartLocationButton.onClick.AddListener(StartGame);
        }
        else
            StartLocationButton.gameObject.SetActive(false);
        Cursor.lockState = CursorLockMode.None;
        
        EnableUpgradesPanel();
        
        upgradesButton.onClick.AddListener(EnableUpgradesPanel);
        weaponsButton.onClick.AddListener(EnableWeaponsPanel);
        
        PlayerManager.Local.money.OnValueChanged += UpdateMoneyAndLootboxes;
    }

    private void OnDestroy()
    {
        PlayerManager.Local.money.OnValueChanged -= UpdateMoneyAndLootboxes;
    }

    private void EnableUpgradesPanel()
    {
        upgradesPanel.SetActive(true);
        upgradesHoverButton.SetActive(true);
        weaponsPanel.SetActive(false);
        weaponsHoverButton.SetActive(false);
        weaponsButton.interactable = true;
        upgradesButton.interactable = false;
        
        UISoundsManager.Instance.PlayButtonSound();
    }

    private void EnableWeaponsPanel()
    {
        weaponsPanel.SetActive(true);
        weaponsHoverButton.SetActive(true);
        upgradesPanel.SetActive(false);
        upgradesHoverButton.SetActive(false);
        weaponsButton.interactable = false;
        upgradesButton.interactable = true;
        
        UISoundsManager.Instance.PlayButtonSound();
    }
    
    void UpdateMoneyAndLootboxes(int oldVal, int newVal)
    {
        UpdateLootboxButtons();
        UpdateCurrentMoney();
    }

    IEnumerator WaitForPlayerEquipment()
    {
        while (!localPlayer.initialized.Value)
        {
            yield return new WaitForSeconds(0.1f);
        }
        PopulateUpgradeList();
        UpdateAllSlots();
        LootboxController.Instance.CalculateLootboxPrices();
        SetLootboxButtons();
        UpdateCurrentMoney();
        infoPanel.SetActive(false);
    }

    private void StartGame()
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        StartLocationButton.interactable = false;

        StartLocationButton.GetComponentInChildren<TMP_Text>().text = "LOADING...";

        GameModeManager.Instance.StartNextLevelServerRpc();
    }

    
    // ========================================= UPGRADE LIST =========================================
    void PopulateUpgradeList()
    {
        // Загружаем все апгрейды
        foreach (int unlockedUpgradeID in UpgradeDatabase.Instance.GetUnlockedItems())
        {
            if (IsEquipped(unlockedUpgradeID))
                continue;
            CreateUpgradeListItem(unlockedUpgradeID);
        }
    }
    
    void CreateUpgradeListItem(int upgradeId)
    {
        if (upgradeItems.ContainsKey(upgradeId))
            return;

        UpgradeData upgrade = UpgradeDatabase.Instance.GetById(upgradeId);
        var item = Instantiate(upgradeItemPrefab, upgradeListParent);
        item.Set(upgrade, this);

        upgradeItems.Add(upgradeId, item);
    }

    public void CreateUpgradeListItem(UpgradeData upgrade)
    {
        int upgradeId = UpgradeDatabase.Instance.GetId(upgrade);
        if (upgradeItems.ContainsKey(upgradeId))
            return;

        var item = Instantiate(upgradeItemPrefab, upgradeListParent);
        item.Set(upgrade, this);

        upgradeItems.Add(upgradeId, item);
    }
    
    void RemoveFromUpgradeList(int upgradeId)
    {
        if (!upgradeItems.TryGetValue(upgradeId, out var item))
            return;

        if (selectedItemUI == item)
        {
            selectedItemUI = null;
            selectedUpgrade = null;
            infoPanel.SetActive(false);
        }

        Destroy(item.gameObject);
        upgradeItems.Remove(upgradeId);
    }

    void ReturnToUpgradeList(int upgradeId)
    {
        if (upgradeItems.ContainsKey(upgradeId))
            return;

        CreateUpgradeListItem(upgradeId);
    }

    
    // ========================================= UpgradeItemUI =========================================
    public void OnUpgradeSelected(UpgradeData upgrade, UpgradeItemUI upgradeItemUI)
    {
        UISoundsManager.Instance.PlayButtonSound();
        
        infoPanel.SetActive(true);
        if (selectedItemUI != null)
            selectedItemUI.Unselect();
        selectedItemUI = upgradeItemUI;
        selectedItemUI.Select();
        selectedUpgrade = upgrade;
        selectedUpgradeId = UpgradeDatabase.Instance.GetId(upgrade);

        infoIcon.sprite = upgrade.icon;
        rarityBackground.color = upgrade.rarity switch
        {
            UpgradeData.Rarity.Common => new Color(0f, 1f, 1f, 0.1f),
            UpgradeData.Rarity.Rare => new Color(1f, 1f, 0f, 0.1f),
            UpgradeData.Rarity.Legendary => new Color(1f, 0f, 0f, 0.1f),
            _ => new Color(1f, 1f, 1f, 0.1f)
        };
        
        UpdateText();
        UpdateEquipButtons();
    }

    private void UpdateText()
    {
        infoName.text = LocalizationManager.Instance.GetText($"{selectedUpgrade.localizationKey}.name");
        infoDescription.text = LocalizationManager.Instance.GetText($"{selectedUpgrade.localizationKey}.desc");;
    }

    void UpdateEquipButtons()
    {
        if (selectedUpgrade == null) return;

        bool isEquiped = IsEquipped(selectedUpgradeId);
        if (!isEquiped && IsUpgradeSlotListFull(selectedUpgrade))
        {
            equipButton.gameObject.SetActive(false);
            unequipButton.gameObject.SetActive(false);
        }
        else
        {
            equipButton.gameObject.SetActive(!isEquiped);
            unequipButton.gameObject.SetActive(isEquiped);
        }
        

        equipButton.onClick.RemoveAllListeners();
        unequipButton.onClick.RemoveAllListeners();

        equipButton.onClick.AddListener(() =>
        {
            localPlayer.EquipUpgradeServerRpc(selectedUpgradeId);
            RemoveFromUpgradeList(selectedUpgradeId);
            UpdateAllSlots();
        });

        unequipButton.onClick.AddListener(() =>
        {
            localPlayer.UnequipUpgradeServerRpc(selectedUpgradeId);
            ReturnToUpgradeList(selectedUpgradeId);
            UpdateAllSlots();
        });
    }

    

    bool IsEquipped(int upgradeId)
    {
        UpgradeData upgrade = UpgradeDatabase.Instance.GetById(upgradeId);
        var list = upgrade.category switch
        {
            UpgradeData.UpgradeCategory.Weapon => localPlayer.WeaponSlots,
            UpgradeData.UpgradeCategory.Armor  => localPlayer.ArmorSlots,
            UpgradeData.UpgradeCategory.Energy => localPlayer.EnergySlots,
            UpgradeData.UpgradeCategory.Ammunition => localPlayer.AmmuinitionSlots,
            _ => null
        };

        if (list == null) return false;
        return list.Contains(upgradeId);
    }
    
    // ========================================= Slots =========================================
    bool IsUpgradeSlotListFull(UpgradeData upgrade)
    {
        var list = upgrade.category switch
        {
            UpgradeData.UpgradeCategory.Weapon => localPlayer.WeaponSlots,
            UpgradeData.UpgradeCategory.Armor  => localPlayer.ArmorSlots,
            UpgradeData.UpgradeCategory.Energy => localPlayer.EnergySlots,
            UpgradeData.UpgradeCategory.Ammunition => localPlayer.AmmuinitionSlots,
            _ => null
        };
        if (list != null)
            foreach (var upgradeId in list)
            {
                if (upgradeId == -1)
                {
                    return false;
                }
            }
        return true;
    }
    
    void OnEnable()
    {
        if (localPlayer != null)
        {
            localPlayer.WeaponSlots.OnListChanged += _ => UpdateAllSlots();
            localPlayer.ArmorSlots.OnListChanged  += _ => UpdateAllSlots();
            localPlayer.EnergySlots.OnListChanged += _ => UpdateAllSlots();
            localPlayer.AmmuinitionSlots.OnListChanged += _ => UpdateAllSlots();
        }
    }
    
    void UpdateAllSlots()
    {
        weaponSlotsesUI.SetSlots(localPlayer.WeaponSlots);
        armorSlotsesUI.SetSlots(localPlayer.ArmorSlots);
        energySlotsesUI.SetSlots(localPlayer.EnergySlots);
        ammunitionSlotsesUI.SetSlots(localPlayer.AmmuinitionSlots);

        if (selectedUpgrade != null)
            UpdateEquipButtons();
    }
    
    // ======================================= LOOTBOX AND MONEY ====================================
    private void SetLootboxButtons()
    {
        
        openCommonLootboxButtonPoints.onClick.AddListener(() =>
        {
            if (PlayerManager.Local.money.Value >= LootboxController.Instance.commonUpgradeLootboxCost)
            {
                PlayerManager.Local.RemoveMoneyRpc(LootboxController.Instance.commonUpgradeLootboxCost);
                LootboxController.Instance.OpenLootbox(LootboxController.LootBoxType.Upgrade);
                
                UISoundsManager.Instance.PlayEquipSound();
                
                UpdateCurrentMoney();
                UpdateLootboxButtons();
            }
            
        });
        
        openCommonLootboxButtonToken.onClick.AddListener(() =>
        {
            if (SaveDatabase.playerData.score >= LootboxController.Instance.commonUpgradeLootboxCost)
            {
                SaveDatabase.LosePoints(LootboxController.Instance.commonUpgradeLootboxCost *
                                        LootboxController.Instance.tokenCostMultiplier);
                LootboxController.Instance.OpenLootbox(LootboxController.LootBoxType.Upgrade);
                
                UISoundsManager.Instance.PlayEquipSound();
                
                UpdateCurrentMoney();
                UpdateLootboxButtons();
            }
            
        });
        
        // premium
        openPremiumLootboxButtonPoints.onClick.AddListener(() =>
        {
            if (PlayerManager.Local.money.Value >= LootboxController.Instance.premiumUpgradeLootboxCost)
            {
                PlayerManager.Local.RemoveMoneyRpc(LootboxController.Instance.premiumUpgradeLootboxCost);
                LootboxController.Instance.OpenLootbox(LootboxController.LootBoxType.PremiumUpgrade);
                
                UISoundsManager.Instance.PlayEquipSound();
                
                UpdateCurrentMoney();
                UpdateLootboxButtons();
            }
            
        });
        
        openPremiumLootboxButtonToken.onClick.AddListener(() =>
        {
            if (SaveDatabase.playerData.score >= LootboxController.Instance.premiumUpgradeLootboxCost)
            {
                SaveDatabase.LosePoints(LootboxController.Instance.premiumUpgradeLootboxCost * LootboxController.Instance.tokenCostMultiplier);
                LootboxController.Instance.OpenLootbox(LootboxController.LootBoxType.PremiumUpgrade);
                
                UISoundsManager.Instance.PlayEquipSound();
                
                UpdateCurrentMoney();
                UpdateLootboxButtons();
            }
            
        });
        
        // weapon
        openWeaponLootboxButtonPoints.onClick.AddListener(() =>
        {
            if  (PlayerManager.Local.money.Value >= LootboxController.Instance.weaponLootboxCost)
            {
                PlayerManager.Local.RemoveMoneyRpc(LootboxController.Instance.weaponLootboxCost);
                LootboxController.Instance.OpenLootbox(LootboxController.LootBoxType.Weapon);
                
                UISoundsManager.Instance.PlayEquipSound();
                
                UpdateCurrentMoney();
                UpdateLootboxButtons();
            }
        });
        
        openWeaponLootboxButtonToken.onClick.AddListener(() =>
        {
            if  (SaveDatabase.playerData.score >= LootboxController.Instance.weaponLootboxCost)
            {
                SaveDatabase.LosePoints(LootboxController.Instance.weaponLootboxCost * LootboxController.Instance.tokenCostMultiplier);
                LootboxController.Instance.OpenLootbox(LootboxController.LootBoxType.Weapon);
                
                UISoundsManager.Instance.PlayEquipSound();
                
                UpdateCurrentMoney();
                UpdateLootboxButtons();
            }
        });


        UpdateLootboxButtons();
    }

    public void UpdateLootboxButtons()
    {
        string openTxtLocalized = LocalizationManager.Instance.GetText("ui.open");
        
        if (LootboxController.Instance.commonUpgradeLootboxCost == -1)
        {
            openCommonLootboxButtonToken.GetComponentInChildren<TMP_Text>().text = "SOLD OUT";
            openCommonLootboxButtonToken.interactable = false;
            openCommonLootboxButtonPoints.GetComponentInChildren<TMP_Text>().text = "SOLD OUT";
            openCommonLootboxButtonPoints.interactable = false;
        }
        else
        {
            openCommonLootboxButtonToken.GetComponentInChildren<TMP_Text>().text =
                $"{openTxtLocalized} x{LootboxController.Instance.commonUpgradeLootboxCost * LootboxController.Instance.tokenCostMultiplier}";
            openCommonLootboxButtonPoints.GetComponentInChildren<TMP_Text>().text =
                $"{openTxtLocalized} x{LootboxController.Instance.commonUpgradeLootboxCost}";
        }
        
        if (LootboxController.Instance.premiumUpgradeLootboxCost == -1)
        {
            openPremiumLootboxButtonToken.GetComponentInChildren<TMP_Text>().text = "SOLD OUT";
            openPremiumLootboxButtonToken.interactable = false;
            openPremiumLootboxButtonPoints.GetComponentInChildren<TMP_Text>().text = "SOLD OUT";
            openPremiumLootboxButtonPoints.interactable = false;
        }
        else
        {
            openPremiumLootboxButtonToken.GetComponentInChildren<TMP_Text>().text =
                $"{openTxtLocalized} x{LootboxController.Instance.premiumUpgradeLootboxCost * LootboxController.Instance.tokenCostMultiplier}";
            openPremiumLootboxButtonPoints.GetComponentInChildren<TMP_Text>().text =
                $"{openTxtLocalized} x{LootboxController.Instance.premiumUpgradeLootboxCost}";
        }

        if (LootboxController.Instance.weaponLootboxCost == -1)
        {
            openWeaponLootboxButtonToken.GetComponentInChildren<TMP_Text>().text = "SOLD OUT";
            openWeaponLootboxButtonToken.interactable = false;
            openWeaponLootboxButtonPoints.GetComponentInChildren<TMP_Text>().text = "SOLD OUT";
            openWeaponLootboxButtonPoints.interactable = false;
        }
        else
        {
            openWeaponLootboxButtonToken.GetComponentInChildren<TMP_Text>().text =
                $"{openTxtLocalized} x{LootboxController.Instance.weaponLootboxCost * LootboxController.Instance.tokenCostMultiplier}";
            openWeaponLootboxButtonPoints.GetComponentInChildren<TMP_Text>().text =
                $"{openTxtLocalized} x{LootboxController.Instance.weaponLootboxCost}";
        }
        
    }
    
    private void UpdateCurrentMoney()
    {
        currentMoneyText.text = PlayerManager.Local.money.Value.ToString();
        currentPointsText.text = SaveDatabase.playerData.score.ToString();
        if (PlayerManager.Local.money.Value < LootboxController.Instance.commonUpgradeLootboxCost)
            openCommonLootboxButtonPoints.interactable = false;
        if (PlayerManager.Local.money.Value < LootboxController.Instance.premiumUpgradeLootboxCost)
            openPremiumLootboxButtonPoints.interactable = false;
        if  (PlayerManager.Local.money.Value < LootboxController.Instance.weaponLootboxCost)
            openWeaponLootboxButtonPoints.interactable = false;
        if (SaveDatabase.playerData.score < LootboxController.Instance.commonUpgradeLootboxCost * LootboxController.Instance.tokenCostMultiplier)
            openCommonLootboxButtonToken.interactable = false;
        if  (SaveDatabase.playerData.score < LootboxController.Instance.premiumUpgradeLootboxCost * LootboxController.Instance.tokenCostMultiplier)
            openPremiumLootboxButtonToken.interactable = false;
        if  (SaveDatabase.playerData.score < LootboxController.Instance.weaponLootboxCost * LootboxController.Instance.tokenCostMultiplier)
            openWeaponLootboxButtonToken.interactable = false;
        
    }
    
    // ======================================= AUDIO Playback =======================================

    public void PlaySelectedSound()
    {
        audioSource.PlayOneShot(selectSound);
    }
}
