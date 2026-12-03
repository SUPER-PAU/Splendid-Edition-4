using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class PlayerEquipment : NetworkBehaviour
{
    public const int MaxSlotsPerCategory = 3;
    public NetworkList<int> WeaponSlots = new NetworkList<int>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkList<int> ArmorSlots = new NetworkList<int>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public NetworkList<int> EnergySlots = new NetworkList<int>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    
    public NetworkList<int> AmmuinitionSlots = new NetworkList<int>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    public const int MaxWeaponSlots = 2;
    
    public NetworkList<int> OpenedLootboxes = new NetworkList<int>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    
    public NetworkList<int> UnlockedItems = new NetworkList<int>(
        default,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
    );

    public NetworkVariable<bool> initialized = new NetworkVariable<bool>(false, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);

    public void EnsureLength(NetworkList<int> list)
    {
        while (list.Count < MaxSlotsPerCategory) list.Add(-1); // -1 = пустой слот
    }


    void EnsureWeaponLength(NetworkList<int> list)
    {
        while (list.Count < MaxWeaponSlots) list.Add(-1); // -1 = пустой слот
    }

    [Rpc(SendTo.Owner)]
    public void EquipUpgradeServerRpc(int upgradeId)
    {
        var upgrade = UpgradeDatabase.Instance.GetById(upgradeId);
        if (upgrade == null) return;

        var list = GetList(upgrade.category);
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == -1)
            {
                list[i] = upgradeId;
                return;
            }
        }
        // опционально: если слоты заняты — заменить/ответить ошибкой
    }

    [Rpc(SendTo.Owner)]
    public void UnequipUpgradeServerRpc(int upgradeId)
    {
        var upgrade = UpgradeDatabase.Instance.GetById(upgradeId);
        if (upgrade == null) return;

        var list = GetList(upgrade.category);
        for (int i = 0; i < list.Count; i++)
        {
            if (list[i] == upgradeId)
            {
                list[i] = -1;
                return;
            }
        }
    }

    NetworkList<int> GetList(UpgradeData.UpgradeCategory categ)
    {
        return categ switch
        {
            UpgradeData.UpgradeCategory.Weapon => WeaponSlots,
            UpgradeData.UpgradeCategory.Armor  => ArmorSlots,
            UpgradeData.UpgradeCategory.Energy => EnergySlots,
            UpgradeData.UpgradeCategory.Ammunition => AmmuinitionSlots,
            _ => WeaponSlots
        };
    }

    public void ApplyAllUpgrades(PlayerStats ps)
    {
        foreach (var upgradeId in WeaponSlots)
        {
            if (upgradeId == -1) continue;
            UpgradeData upgrade = UpgradeDatabase.Instance.GetById(upgradeId);
            if (upgrade != null)
                UpgradeDatabase.Instance.ApplyUpgrade(ps, upgrade);

        }
        foreach (var upgradeId in ArmorSlots)
        {
            if (upgradeId == -1) continue;
            UpgradeData upgrade = UpgradeDatabase.Instance.GetById(upgradeId);
            if (upgrade != null)
                UpgradeDatabase.Instance.ApplyUpgrade(ps, upgrade);
        }
        foreach (var upgradeId in EnergySlots)
        {
            if (upgradeId == -1) continue;
            UpgradeData upgrade = UpgradeDatabase.Instance.GetById(upgradeId);
            if (upgrade != null)
                UpgradeDatabase.Instance.ApplyUpgrade(ps, upgrade);
        }
    }
}
