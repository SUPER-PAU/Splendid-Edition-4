using UnityEngine;

[System.Serializable]
public class DialogueLine
{
    [Header("Character")]
    public string characterNameKey;

    [Header("Localization")]
    public string localizationKey;

    [Header("Audio")]
    public AudioClip audioClip;
}