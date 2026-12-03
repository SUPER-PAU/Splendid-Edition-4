using UnityEngine;

using System.Collections.Generic;

public class SkinsDatabase : MonoBehaviour
{
    public static SkinsDatabase Instance;
    
    public List<CharacterSkin> skins = new List<CharacterSkin>();

    void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(this);
    }
}

[System.Serializable]
public class CharacterSkin
{
    public string skinName;
    public Mesh mesh;
    public Mesh animationMesh;
    public Material[] materials;
    public Sprite iconSprite;

    public int baseCost;

    public int baseHealth;
    public int baseEnergy;
    
    public List<AbilityData> abilities = new List<AbilityData>();
}