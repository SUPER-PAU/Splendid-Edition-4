using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.Serialization;

public class UpgradeItemUI : MonoBehaviour
{
    public List<Sprite> bgSprites;
    public List<Sprite> hoverSprites;
    public Image icon;
    public TMP_Text nameText;
    public Image iconImage;
    public Image bgImage;
    public Image selectedImage;
    public Image hoverImage;
    
    [FormerlySerializedAs("comonColor")] public Color commonColor;
    public Color rareColor;
    public Color legendaryColor;
    
    public ParticleSystem rareParticles;
    public ParticleSystem legendaryParticles;
    
    private string nameKey;
    
    WorkShopMenuUI workshop;
    UpgradeData upgrade;
    [SerializeField] public Button button;

    public void Set(UpgradeData data, WorkShopMenuUI ui)
    {
        upgrade = data;
        workshop = ui;

        bgImage.sprite = data.category switch
        {
            UpgradeData.UpgradeCategory.Weapon => bgSprites[0],
            UpgradeData.UpgradeCategory.Ammunition => bgSprites[3],
            UpgradeData.UpgradeCategory.Armor => bgSprites[1],
            UpgradeData.UpgradeCategory.Energy => bgSprites[2],
            _ => iconImage.sprite
        };
        
        hoverImage.sprite = selectedImage.sprite = data.category switch
        {
            UpgradeData.UpgradeCategory.Weapon => hoverSprites[0],
            UpgradeData.UpgradeCategory.Ammunition => hoverSprites[3],
            UpgradeData.UpgradeCategory.Armor => hoverSprites[1],
            UpgradeData.UpgradeCategory.Energy => hoverSprites[2],
            _ => iconImage.sprite
        };

        button.interactable = true;

        icon.sprite = data.icon;
        nameKey = data.localizationKey;
        UpdateText();

        if (data.category != UpgradeData.UpgradeCategory.Ammunition)
        {
            switch (upgrade.rarity)
            {
                case UpgradeData.Rarity.Common:
                    iconImage.color = commonColor;
                    bgImage.color = commonColor;
                    hoverImage.color = commonColor;
                    selectedImage.color = commonColor;
                    break;
                case UpgradeData.Rarity.Rare:
                    iconImage.color = rareColor;
                    bgImage.color = rareColor;
                    selectedImage.color = rareColor;
                    hoverImage.color = rareColor;
                    rareParticles.Play();
                    break;
                case UpgradeData.Rarity.Legendary:
                    iconImage.color = legendaryColor;
                    bgImage.color = legendaryColor;
                    hoverImage.color = legendaryColor;
                    selectedImage.color = legendaryColor;
                    legendaryParticles.Play();
                    break;
                default:
                    iconImage.color = Color.white;
                    bgImage.color = Color.white;
                    selectedImage.color = Color.white;
                    hoverImage.color = Color.white;
                    break;
            }
        }
        else
        {
            iconImage.color = Color.white;
            bgImage.color = Color.white;
            selectedImage.color = Color.white;
            hoverImage.color = Color.white;
        }
        

        Unselect();

        if (workshop != null)
        {
            button.onClick.AddListener(() =>
            {
                workshop.OnUpgradeSelected(data, this);
            });
        }
        
    }

    public void Select()
    {
        selectedImage.gameObject.SetActive(true);
    }

    public void Unselect()
    {
        selectedImage.gameObject.SetActive(false);
    }

    private void UpdateText()
    {
        nameText.text = LocalizationManager.Instance.GetText($"{nameKey}.name");
    }
    
    private void OnEnable()
    {
        LocalizationManager.Instance.OnLanguageChanged += UpdateText;
    }

    private void OnDisable()
    {
        LocalizationManager.Instance.OnLanguageChanged -= UpdateText;
    }
}