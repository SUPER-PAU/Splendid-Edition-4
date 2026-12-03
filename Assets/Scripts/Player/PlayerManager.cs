using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerManager : NetworkBehaviour
{
    public static PlayerManager Local;
    
    [SerializeField] private GameObject playerPrefab;
    
    public static event System.Action<PlayerManager> OnPlayerSpawned;
    
    private Transform _playerSpawnTransform;
    
    public NetworkVariable<FixedString32Bytes> PlayerName =
        new NetworkVariable<FixedString32Bytes>(
            default,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Owner);

    public NetworkVariable<FixedString64Bytes> PlayerGuid = new(
        default,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
    );
    
    public PlayerEquipment PlayerEquipment;
    public NetworkVariable<int> money = new NetworkVariable<int>(0,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);


    public NetworkVariable<Color> playerColor = new NetworkVariable<Color>(Color.cyan,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner);

    public NetworkVariable<int> skinId = new NetworkVariable<int>(0, 
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner);
    
    public NetworkVariable<bool> IsReady = new NetworkVariable<bool>(
        false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Owner
    );
    
    public event System.Action<PlayerManager> OnPlayerReady;
    
    public List<HintManager.HintType> showedHints = new List<HintManager.HintType>();
    
    public override void OnNetworkSpawn()
    {
        if (IsOwner)
        {
            Local = this;
            DontDestroyOnLoad(gameObject);
            
            string guid = PlayerPrefs.GetString("PlayerGuid", "");

            if (string.IsNullOrEmpty(guid))
            {
                guid = Guid.NewGuid().ToString();
                PlayerPrefs.SetString("PlayerGuid", guid);
                PlayerPrefs.Save();
            }

            PlayerGuid.Value = guid;
            
            NetworkManager.Singleton.OnClientConnectedCallback += SetNameWhenReady;
        }

        PlayerEquipment = GetComponent<PlayerEquipment>();
        if (IsServer)
        {
            StartCoroutine(WaitAndRestorePlayer());
        }
        OnPlayerSpawned?.Invoke(this);
    }
    
    private IEnumerator WaitAndRestorePlayer()
    {
        float timeout = 15f;
        float elapsed = 0f;

        while (elapsed < timeout)
        {
            if (SceneManager.GetActiveScene().name == "MainMenu")
            {
                yield return null;
                continue;
            }
            if ((PlayerEquipment != null &&
                 !PlayerGuid.Value.IsEmpty) && RunSaveSystem.Instance)
            {
                RunSaveSystem.Instance.RestorePlayer(this);
                yield break;
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        Debug.LogError(
            $"[PlayerManager] Failed to restore player {OwnerClientId}: GUID timeout."
        );
    }

    private void SetNameWhenReady(ulong clientId)
    {
        if (clientId != OwnerClientId) return;
        
        if (SaveDatabase.playerData != null) PlayerName.Value = SaveDatabase.playerData.playerName;
        else PlayerName.Value = "Unnamed Fighter";
        
        // Отписываемся
        NetworkManager.Singleton.OnClientConnectedCallback -= SetNameWhenReady;
    }

    [Rpc(SendTo.Server)]
    public void AddMoneyRpc(int amount)
    {
        money.Value += amount;
    }

    [Rpc(SendTo.Server)]
    public void RemoveMoneyRpc(int amount)
    {
        money.Value = Mathf.Max(0, money.Value - amount);
    }
    
    [Rpc(SendTo.Owner)]
    public void RestoreRunDataRpc(
        int savedMoney,
        Color savedColor,
        int savedSkinId,
        int[] weapons,
        int[] armor,
        int[] energy,
        int[] ammunition,
        int[] unlocked,
        int[] lootboxes)
    {
        AddMoneyRpc(savedMoney);
        playerColor.Value = savedColor;
        skinId.Value = savedSkinId;

        ReplaceList(PlayerEquipment.WeaponSlots, weapons);
        ReplaceList(PlayerEquipment.ArmorSlots, armor);
        ReplaceList(PlayerEquipment.EnergySlots, energy);
        ReplaceList(PlayerEquipment.AmmuinitionSlots, ammunition);
        ReplaceList(PlayerEquipment.UnlockedItems, unlocked);
        ReplaceList(PlayerEquipment.OpenedLootboxes, lootboxes);

        PlayerEquipment.initialized.Value = true;
        
        Debug.Log("[PlayerManager] Run data restored.");
    }

    [Rpc(SendTo.Owner)]
    public void InitializeNewPlayerRpc()
    {
        var equipment = PlayerEquipment;

        if (equipment.initialized.Value)
            return;

        equipment.WeaponSlots.Clear();
        equipment.ArmorSlots.Clear();
        equipment.EnergySlots.Clear();
        equipment.AmmuinitionSlots.Clear();
        equipment.UnlockedItems.Clear();
        equipment.OpenedLootboxes.Clear();

        for (int i = 0; i < PlayerEquipment.MaxSlotsPerCategory; i++)
        {
            equipment.WeaponSlots.Add(-1);
            equipment.ArmorSlots.Add(-1);
            equipment.EnergySlots.Add(-1);
        }

        equipment.AmmuinitionSlots.Add(-1);
        equipment.AmmuinitionSlots.Add(0);

        // Добавляем предметы, открытые по умолчанию.
        foreach (var upgrade in UpgradeDatabase.Instance.GetDefaultUnlockedIds())
            equipment.UnlockedItems.Add(upgrade);

        equipment.OpenedLootboxes.Add(0);
        equipment.OpenedLootboxes.Add(0);
        equipment.OpenedLootboxes.Add(0);

        equipment.initialized.Value = true;

        SavePlayerServerRpc();
    }

    [Rpc(SendTo.Server)]
    public void SavePlayerServerRpc()
    {
        StartCoroutine(SaveCoroutine());
    }

    public IEnumerator SaveCoroutine()
    {
        yield return new WaitForSeconds(10f);
        Debug.Log("Saving players to server.");
        RunSaveSystem.Instance.SaveRun();
    }
    
    private void ReplaceList(NetworkList<int> target, int[] source)
    {
        target.Clear();

        if (source == null)
            return;

        foreach (int value in source)
            target.Add(value);
    }
    
    // ========================================= Set Color =========================================
    public void SetPlayerColor(Color colorType)
    {
        playerColor.Value = colorType;
    }

    public void SetPlayerSkin(int id)
    {
        skinId.Value = id;
    }

    public void SetIsReady(bool isReady)
    {
        OnPlayerReady?.Invoke(this);
        IsReady.Value = isReady;
    }
}
