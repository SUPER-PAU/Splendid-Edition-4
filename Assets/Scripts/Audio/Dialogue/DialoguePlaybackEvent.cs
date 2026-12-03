using UnityEngine;

public class DialoguePlaybackEvent : MonoBehaviour
{
    [SerializeField] private DialogueSequence sequence;
    [SerializeField] private DialogueSequence sequence2;
    [SerializeField] private DialogueSequence sequence3;

    private int currentLineIndex = 0;

    // Запуск всей последовательности
    public void PlaySequence()
    {
        if (sequence == null)
            return;

        DialogueManager.Instance.PlaySequenceLocal(sequence.id);
    }

    public void PlaySequence2()
    {
        if (sequence2 == null)
        {
            Debug.LogWarning($"Dialogue sequence 2 is null");
            return;
        }

        DialogueManager.Instance.PlaySequenceLocal(sequence2.id);
    }
    
    public void PlaySequence3()
    {
        if (sequence3 == null)
        {
            Debug.LogWarning($"Dialogue sequence 3 is null");
            return;
        }

        DialogueManager.Instance.PlaySequenceLocal(sequence3.id);
    }
    
    // Запуск конкретной реплики
    public void PlayLine(int index)
    {
        if (sequence == null)
            return;

        if (index < 0 || index >= sequence.lines.Length)
            return;

        DialogueManager.Instance.PlayLineLocal(
            sequence.lines[index], sequence.sequenceReference
        );
        currentLineIndex++;
    }

    public void PlayLineInOrder()
    {
        PlayLine(currentLineIndex);
    }

    public void PlayBossMusic()
    {
        MusicManager.Instance.PlayPhase(MusicManager.Phase.Boss);
    }
    
    public void PlayBossMusic(int id)
    {
        MusicManager.Instance.PlayPhase(MusicManager.Phase.Boss, id);
    }
}