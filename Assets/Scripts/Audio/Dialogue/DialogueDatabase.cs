using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(
    fileName = "DialogueDatabase",
    menuName = "Dialogue/Database"
)]
public class DialogueDatabase : ScriptableObject
{
    public List<DialogueSequence> sequences;

    private Dictionary<string, DialogueSequence> lookup;

    public void Initialize()
    {
        lookup = new Dictionary<string, DialogueSequence>();

        foreach (var sequence in sequences)
        {
            if (sequence == null || string.IsNullOrEmpty(sequence.id))
                continue;

            if (!lookup.TryAdd(sequence.id, sequence))
                Debug.LogWarning($"Duplicate dialogue ID: {sequence.id}");
        }
    }

    public DialogueSequence GetSequence(string id)
    {
        if (lookup == null)
            Initialize();

        lookup.TryGetValue(id, out var sequence);

        return sequence;
    }
}