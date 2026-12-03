using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class MissionManager : NetworkBehaviour
{
    public static MissionManager Instance { get; private set; }

    private readonly List<MissionData> missions = new();

    private void Awake()
    {
        Instance = this;
    }
    
    public void AddMission(
        string id,
        MissionType missionType,
        MissionObjectiveType objectiveType,
        int requiredProgress)
    {
        var existing = GetMission(id);
        if (existing != null)
            return;
        
        MissionData mission = new MissionData
        {
            id = id,
            missionType = missionType,
            objectiveType = objectiveType,
            currentProgress = 0,
            requiredProgress = requiredProgress
        };

        missions.Add(mission);
        SendAllMissionsToClients();
    }
    
    public void RegisterObjective(
        string id,
        MissionType missionType,
        MissionObjectiveType objectiveType,
        int amount = 1)
    {
        if (!IsServer)
            return;

        MissionData mission = GetMissionByObjective(objectiveType);

        if (mission == null)
        {
            AddMission(id, missionType, objectiveType, amount);
            return;
        }

        mission.requiredProgress += amount;

        UpdateMissionClientRpc(
            mission.id,
            mission.currentProgress,
            mission.requiredProgress
        );
    }
    
    public void AddProgress(
        MissionObjectiveType objectiveType,
        int amount = 1)
    {
        if (!IsServer)
            return;

        foreach (MissionData mission in missions)
        {
            if (mission.objectiveType != objectiveType)
                continue;

            if (mission.IsCompleted)
                continue;

            mission.currentProgress += amount;

            mission.currentProgress = Mathf.Min(
                mission.currentProgress,
                mission.requiredProgress
            );

            UpdateMissionForClients(mission);
        }
    }
    
    private MissionData GetMission(string id)
    {
        return missions.Find(x => x.id == id);
    }

    private MissionData GetMissionByObjective(
        MissionObjectiveType objectiveType)
    {
        return missions.Find(
            x => x.objectiveType == objectiveType
        );
    }
    
    private void SendAllMissionsToClients()
    {
        foreach (MissionData mission in missions)
        {
            UpdateMissionClientRpc(
                mission.id,
                mission.currentProgress,
                mission.requiredProgress
            );
        }
    }

    private void UpdateMissionForClients(MissionData mission)
    {
        UpdateMissionClientRpc(
            mission.id,
            mission.currentProgress,
            mission.requiredProgress
        );
    }

    [Rpc(SendTo.Everyone)]
    private void UpdateMissionClientRpc(
        string missionId,
        int currentProgress,
        int requiredProgress)
    {
        StartCoroutine(WaitForUIManagerAndUpdate(missionId, currentProgress, requiredProgress));
    }

    private IEnumerator WaitForUIManagerAndUpdate(
        string missionId,
        int currentProgress,
        int requiredProgress)
    {
        while (MissionUIManager.Instance == null)
        {
            yield return new WaitForSeconds(2f);
            Debug.Log("Waiting for UI Manager");
        }
        
        MissionUIManager.Instance?.UpdateMission(
            missionId,
            currentProgress,
            requiredProgress
        );
    }
}