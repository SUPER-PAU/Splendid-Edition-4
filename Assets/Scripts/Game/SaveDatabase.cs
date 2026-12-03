using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public static class SaveDatabase
{
    
    public static PlayerData playerData;
    public static event System.Action<int> OnMoneyChanged;
    
    private static string SavePath => Application.persistentDataPath + "/player_save.json";

    public static void Save(PlayerData data)
    {
        string json = JsonUtility.ToJson(data, true); // true = красиво форматированный json
        File.WriteAllText(SavePath, json);
        Debug.Log("Game saved to: " + SavePath);
    }

    public static void Save()
    {
        string json = JsonUtility.ToJson(playerData, true);
        File.WriteAllText(SavePath, json);
        Debug.Log("Game saved to: " + SavePath);
    }
    
    public static PlayerData Load()
    {
        if (!File.Exists(SavePath))
        {
            Debug.Log("Save file not found!");
            return null;
        }

        string json = File.ReadAllText(SavePath);
        PlayerData data = JsonUtility.FromJson<PlayerData>(json);
        playerData = data;
        return data;
    }

    public static void DeleteSave()
    {
        if (File.Exists(SavePath))
            File.Delete(SavePath);
    }

    public static void CreateSave(string playerName)
    {
        playerData = new PlayerData(playerName, 2500);
        Save(playerData);
    }

    public static int GetPoints()
    {
        return playerData.score;
    }

    public static void GainPoints(int points)
    {
        playerData.score += points;
        OnMoneyChanged?.Invoke(playerData.score);
        Save();
    }

    public static void LosePoints(int points)
    {
        playerData.score -= points;
        OnMoneyChanged?.Invoke(playerData.score);
        Save();
    }
    
    public static int GetWeaponLevel(int weaponId)
    {
        if (playerData == null)
            return 0;

        if (playerData.weaponProgress == null)
            playerData.weaponProgress = new List<WeaponProgressData>();

        var data = playerData.weaponProgress
            .Find(w => w.weaponId == weaponId);

        return data != null ? data.level : 0;
    }
    
    public static void UpgradeWeapon(int weaponId)
    {
        var data = playerData.weaponProgress
            .Find(w => w.weaponId == weaponId);

        if (data == null)
        {
            data = new WeaponProgressData { weaponId = weaponId, level = 0 };
            playerData.weaponProgress.Add(data);
        }

        if (data.level >= 12) return;

        data.level++;
    }
    
    public enum WeaponUpgradeType
    {
        Damage,
        FireRate,
        ClipSize
    }

    public static WeaponUpgradeType GetUpgradeType(int level)
    {
        int index = (level - 1) % 3;

        return index switch
        {
            0 => WeaponUpgradeType.Damage,
            1 => WeaponUpgradeType.FireRate,
            2 => WeaponUpgradeType.ClipSize,
            _ => WeaponUpgradeType.Damage
        };
    }
    
    public static int GetUpgradeCost(int level)
    {
        return 100 + level * 100;
    }
}


[Serializable]
public class PlayerData
{
    public string playerName;
    public int score;
    public List<int> unlockedSuits;
    public List<WeaponProgressData> weaponProgress;

    public PlayerData(string name, int score)
    {
        this.playerName = name;
        this.score = score;
        unlockedSuits = new List<int>() {0};
        List<WeaponProgressData> weaponProgress = new();
    }
}

[System.Serializable]
public class WeaponProgressData
{
    public int weaponId;
    public int level; // 0–12
}