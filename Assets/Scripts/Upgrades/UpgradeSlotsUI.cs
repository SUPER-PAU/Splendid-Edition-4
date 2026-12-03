using UnityEngine;
using Unity.Netcode;

public class UpgradeSlotsUI : MonoBehaviour
{
    [Header("3 слота, каждый — UpgradeItemUI")]
    public UpgradeItemUI[] slotItems;   // 3 UI-элемента
    public Sprite emptySlotSprite;

    private WorkShopMenuUI workshopUI;

    private void Awake()
    {
        // ищем WorkShopMenuUI наверху
        workshopUI = GetComponentInParent<WorkShopMenuUI>();
    }

    /// <summary>
    /// Обновляет UI слотов по NetworkList<int>
    /// </summary>
    public void SetSlots(NetworkList<int> list)
    {
        for (int i = 0; i < slotItems.Length; i++)
        {
            UpdateSlot(slotItems[i], list[i]);
        }
    }

    private void UpdateSlot(UpgradeItemUI itemUI, int upgradeId)
    {
        // Пустой слот
        if (upgradeId < 0)
        {
            itemUI.icon.sprite = emptySlotSprite;
            itemUI.icon.color = Color.white;
            itemUI.hoverImage.color = Color.white;
            itemUI.selectedImage.color = Color.white;

            itemUI.nameText.text = "";
            
            itemUI.rareParticles.Stop();
            itemUI.legendaryParticles.Stop();
            
            itemUI.Unselect();
            itemUI.button.interactable = false;
            return;
        }

        // Получаем UpgradeData
        UpgradeData data = UpgradeDatabase.Instance.GetById(upgradeId);

        // Заполняем поля UpgradeItemUI
        itemUI.Set(data, workshopUI);
    }
}