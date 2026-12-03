using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class RunSaveData
{
    public int version = 1;
    public int currentLevel = 0;
    
    public List<PlayerRunData> players = new();
}

[Serializable]
public class PlayerRunData
{
    public string playerGuid;

    public int money;
    public Color playerColor;
    public int skinId;

    public List<int> weaponSlots = new();
    public List<int> armorSlots = new();
    public List<int> energySlots = new();
    public List<int> ammunitionSlots = new();

    public List<int> unlockedItems = new();
    public List<int> openedLootboxes = new();
}