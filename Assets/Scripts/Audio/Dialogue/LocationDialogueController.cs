using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class LocationDialogueController : MonoBehaviour
{
    [Header("Location Introduction")]
    [SerializeField] private DialogueSequence kazanIntroduction;
    [SerializeField] private DialogueSequence usaIntroduction;
    [SerializeField] private DialogueSequence africaIntroduction;

    [Header("Mission Briefings")]
    [SerializeField] private DialogueSequence[] missionSequences;
    
    [SerializeField] private DialogueSequence[] bossDefeatedSequences;

    private bool hasStarted;

    public void PlayBossesDefeatedDialogue()
    {
        DialogueSequence sequence = bossDefeatedSequences[
            Mathf.Max((GameModeManager.Instance.currentLevel.Value - 1), 0)];
        if (sequence != null)
            DialogueManager.Instance.PlaySequenceLocal(sequence.id);
    }

    // Вызывается в начале локации
    public void StartLocationDialogue()
    {
        if (hasStarted)
            return;

        hasStarted = true;

        int locationId = GetCurrentLocationId();

        if (locationId == -1)
        {
            Debug.LogWarning("Unknown location!");
            return;
        }

        Debug.Log($"Starting location {locationId}");
        
        // Если локация ещё не посещалась
        if (!GameModeManager.Instance.visitedLocations.Contains(locationId))
        {
            Debug.Log($"1");
            DialogueSequence introduction = GetIntroduction(locationId);

            if (introduction != null)
            {
                Debug.Log($"2");
                // Запускаем знакомство
                DialogueManager.Instance.PlaySequenceLocal(
                    introduction.id,
                    OnIntroductionFinished
                );
            }
            else
            {
                Debug.Log($"3");
                // Если знакомства нет, сразу переходим к миссии
                PlayRandomMission();
            }
        }
        else
        {
            Debug.Log($"4");
            // Локация уже посещалась
            PlayRandomMission();
        }
    }

    // =====================================================
    // LOCATION
    // =====================================================

    private int GetCurrentLocationId()
    {
        switch (SceneManager.GetActiveScene().name)
        {
            case "Kazan":
                return 1;

            case "USA":
                return 2;

            case "Africa":
                return 3;

            default:
                return -1;
        }
    }

    private DialogueSequence GetIntroduction(int locationId)
    {
        switch (locationId)
        {
            case 1:
                return kazanIntroduction;

            case 2:
                return usaIntroduction;

            case 3:
                return africaIntroduction;

            default:
                return null;
        }
    }

    // =====================================================
    // INTRODUCTION COMPLETE
    // =====================================================

    private void OnIntroductionFinished()
    {
        PlayRandomMission();
    }

    // =====================================================
    // MISSION
    // =====================================================

    private void PlayRandomMission()
    {
        if (missionSequences == null || missionSequences.Length == 0)
        {
            Debug.LogWarning("Mission dialogue list is empty!");
            return;
        }

        List<DialogueSequence> validSequences = new List<DialogueSequence>();

        foreach (var sequence in missionSequences)
        {
            if (sequence != null)
                validSequences.Add(sequence);
        }

        if (validSequences.Count == 0)
        {
            Debug.LogWarning("No valid mission dialogues!");
            return;
        }

        int randomIndex = Random.Range(0, validSequences.Count);

        DialogueSequence selectedSequence = validSequences[randomIndex];

        DialogueManager.Instance.PlaySequenceLocal(selectedSequence.id);
    }
}