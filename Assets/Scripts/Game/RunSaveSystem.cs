using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

public class RunSaveSystem : MonoBehaviour
{
    public static RunSaveSystem Instance { get; private set; }

    private RunSaveData saveData;
    private string SavePath => Path.Combine(
        Application.persistentDataPath,
        "run_save.json"
    );

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);

        LoadFile();
    }

    private void LoadFile()
    {
        if (!File.Exists(SavePath))
        {
            saveData = new RunSaveData();
            return;
        }

        try
        {
            string json = File.ReadAllText(SavePath);
            saveData = JsonUtility.FromJson<RunSaveData>(json);

            if (saveData == null || saveData.version != 1)
                saveData = new RunSaveData();
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[RunSave] Failed to load: {e}");
            saveData = new RunSaveData();
        }
    }

    public bool HasSave()
    {
        return File.Exists(SavePath) &&
               saveData != null &&
               saveData.currentLevel > -1;
    }

    public int GetSavedLevel()
    {
        return saveData.currentLevel;
    }

    public void SaveRun(int currentLevel = -1)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        RunSaveData data;
        if (currentLevel == -1)
        {
            if (HasSave())
                data = new RunSaveData
                {
                    currentLevel = saveData.currentLevel,
                };
            else
            {
                data = new RunSaveData
                {
                    currentLevel = 0,
                };
            }
        }
        else
        {
            data = new RunSaveData
            {
                currentLevel = currentLevel
            };
        }
        

        var managers = FindObjectsByType<PlayerManager>(
            FindObjectsInactive.Include,
            FindObjectsSortMode.None
        );

        foreach (var pm in managers)
        {
            if (!pm.IsSpawned || pm.PlayerEquipment == null)
                continue;

            string guid = pm.PlayerGuid.Value.ToString();

            if (string.IsNullOrEmpty(guid))
            {
                Debug.LogWarning(
                    $"[RunSave] Player {pm.OwnerClientId} has no GUID. Skipped."
                );
                continue;
            }
            
            var equipment = pm.PlayerEquipment;

            data.players.Add(new PlayerRunData
            {
                playerGuid = guid,

                money = pm.money.Value,
                playerColor = pm.playerColor.Value,
                skinId = pm.skinId.Value,
                
                weaponSlots = ConvertList(equipment.WeaponSlots),
                armorSlots = ConvertList(equipment.ArmorSlots),
                energySlots = ConvertList(equipment.EnergySlots),
                ammunitionSlots = ConvertList(equipment.AmmuinitionSlots),

                unlockedItems = ConvertList(equipment.UnlockedItems),
                openedLootboxes = ConvertList(equipment.OpenedLootboxes)
            });
        }

        saveData = data;

        try
        {
            string json = JsonUtility.ToJson(saveData, true);
            File.WriteAllText(SavePath, json);

            Debug.Log($"[RunSave] Saved level {currentLevel}, " +
                      $"{data.players.Count} players.");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[RunSave] Failed to write file: {e}");
        }
    }

    public void RestorePlayer(PlayerManager pm)
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        string guid = pm.PlayerGuid.Value.ToString();

        PlayerRunData data = GetPlayerData(guid);

        if (data == null)
        {
            Debug.Log($"[RunSave] No saved data for player {guid}");
            pm.InitializeNewPlayerRpc();
            return;
        }

        pm.RestoreRunDataRpc(
            data.money,
            data.playerColor,
            data.skinId,
            data.weaponSlots.ToArray(),
            data.armorSlots.ToArray(),
            data.energySlots.ToArray(),
            data.ammunitionSlots.ToArray(),
            data.unlockedItems.ToArray(),
            data.openedLootboxes.ToArray()
        );
    }
    
    private List<int> ConvertList(NetworkList<int> networkList)
    {
        List<int> targetList = new List<int>();
        foreach (int value in networkList)
        {
            targetList.Add(value);
        }
        return targetList;
    }

    public PlayerRunData GetPlayerData(string guid)
    {
        if (saveData == null || string.IsNullOrEmpty(guid))
            return null;

        return saveData.players.FirstOrDefault(p => p.playerGuid == guid);
    }

    public void DeleteSave()
    {
        if (!NetworkManager.Singleton.IsServer)
            return;

        saveData = new RunSaveData();

        if (File.Exists(SavePath))
            File.Delete(SavePath);

        Debug.Log("[RunSave] Save deleted.");
    }
}