using UnityEngine;

public enum MissionType
{
    Main,
    Additional
}

public enum MissionObjectiveType
{
    KillBosses,
    FindHiddenCrates,
    KillEnemies,
    ReachLocation,
    Extract
}

[System.Serializable]
public class MissionData
{
    public string id;

    public MissionType missionType;

    public MissionObjectiveType objectiveType;

    [TextArea]
    public string title;

    public Sprite icon;

    public int currentProgress;
    public int requiredProgress;

    public bool IsCompleted =>
        currentProgress >= requiredProgress;
}