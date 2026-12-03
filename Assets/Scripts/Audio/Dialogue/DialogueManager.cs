using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine;

public class DialogueManager : NetworkBehaviour
{
    public static DialogueManager Instance { get; private set; }

    [Header("Database")]
    [SerializeField] private DialogueDatabase database;

    [Header("UI")]
    [SerializeField] private DialogueUI dialogueUI;

    [Header("Audio")]
    [SerializeField] private AudioSource audioSource;

    [SerializeField] private float defaultLineDuration = 3f;

    private Queue<PlaybackItem> dialogueQueue = new();

    private Coroutine playbackCoroutine;

    // Защита от повторного запуска одного триггера
    private HashSet<string> triggeredIds = new();
    
    private class PlaybackItem
    {
        public DialogueLine line;
        public Action callback;

        public bool IsCallback => callback != null;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;

        if (database != null)
        {
            database.Initialize();
        }
        dialogueUI.Hide();
    }

    public override void OnNetworkSpawn()
    {
        base.OnNetworkSpawn();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    // =====================================================
    // TRIGGERS
    // =====================================================

    public void RequestTriggeredDialogue(
        string triggerId,
        string sequenceId)
    {
        if (!IsSpawned)
            return;

        RequestTriggeredDialogueServerRpc(
            triggerId,
            sequenceId
        );
    }

    [Rpc(SendTo.Server)]
    private void RequestTriggeredDialogueServerRpc(
        string triggerId,
        string sequenceId)
    {
        // Один триггер запускается только один раз
        if (!triggeredIds.Add(triggerId))
            return;

        // Проверяем существование диалога
        if (database.GetSequence(sequenceId) == null)
        {
            Debug.LogWarning($"Dialogue not found: {sequenceId}");
            triggeredIds.Remove(triggerId);
            return;
        }

        PlaySequenceClientRpc(sequenceId);
    }

    // =====================================================
    // NETWORK PLAYBACK
    // =====================================================

    [Rpc(SendTo.Everyone)]
    private void PlaySequenceClientRpc(string sequenceId)
    {
        PlaySequenceLocal(sequenceId);
    }

    // =====================================================
    // LOCAL PLAYBACK
    // =====================================================

    public void PlaySequenceLocal(
        string sequenceId,
        System.Action onComplete = null)
    {
        DialogueSequence sequence = database.GetSequence(sequenceId);

        if (sequence == null)
        {
            Debug.LogWarning($"Dialogue not found: {sequenceId}");
            onComplete?.Invoke();
            return;
        }

        foreach (var line in sequence.lines)
        {
            if (line == null)
                continue;

            DialogueLine newLine = new DialogueLine
            {
                audioClip = line.audioClip,
                characterNameKey = line.characterNameKey,
                localizationKey = $"{sequence.sequenceReference}.{line.localizationKey}"
            };

            dialogueQueue.Enqueue(new PlaybackItem
            {
                line = newLine
            });
        }

        // Маркер завершения последовательности
        if (onComplete != null)
        {
            dialogueQueue.Enqueue(new PlaybackItem
            {
                callback = onComplete
            });
        }

        if (playbackCoroutine == null)
            playbackCoroutine = StartCoroutine(PlaybackRoutine());
    }

    public void PlayLineLocal(DialogueLine line, string sequenceReference)
    {
        if (line == null) return;

        DialogueLine newLine = new DialogueLine
        {
            audioClip = line.audioClip,
            characterNameKey = line.characterNameKey,
            localizationKey = $"{sequenceReference}.{line.localizationKey}"
        };
        
        EnqueueLine(newLine);
    }
    

    private void EnqueueLine(DialogueLine line)
    {
        if (line == null)
            return;

        dialogueQueue.Enqueue(new PlaybackItem
        {
            line = line
        });

        if (playbackCoroutine == null)
            playbackCoroutine = StartCoroutine(PlaybackRoutine());
    }
    
    private IEnumerator PlaybackRoutine()
    {
        while (dialogueQueue.Count > 0)
        {
            PlaybackItem item = dialogueQueue.Dequeue();
            
            if (item.IsCallback)
            {
                item.callback.Invoke();
                continue;
            }

            DialogueLine line = item.line;
            
            // Получаем локализованные значения
            string characterName = LocalizationManager.Instance.GetText("dialogue.name." + line.characterNameKey);
            string text = GetLocalizedText(line.localizationKey);

            // Показываем UI
            dialogueUI.Show(characterName, text);

            // Проигрываем аудио
            float duration = defaultLineDuration;

            if (line.audioClip != null)
            {
                audioSource.PlayOneShot(line.audioClip);

                duration = Mathf.Max(
                    duration,
                    line.audioClip.length
                );
            }

            yield return new WaitForSeconds(duration);

            dialogueUI.Hide();
        }

        playbackCoroutine = null;
    }

    // =====================================================
    // LOCALIZATION
    // =====================================================

    private string GetLocalizedText(string key)
    {
        if (string.IsNullOrEmpty(key))
            return "";

        return LocalizationManager.Instance.GetDialogueText(key);
    }
}