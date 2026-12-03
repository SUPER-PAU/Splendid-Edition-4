using UnityEngine;

[CreateAssetMenu(
    fileName = "DialogueSequence",
    menuName = "Dialogue/Sequence"
)]
public class DialogueSequence : ScriptableObject
{
    public string id;
    
    public string sequenceReference;

    public DialogueLine[] lines;
}