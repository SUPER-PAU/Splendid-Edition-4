using System;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class DialogueTrigger : MonoBehaviour
{
    [Header("Dialogue")]
    [SerializeField] private string triggerId;
    [SerializeField] private string dialogueId;

    private void OnValidate()
    {
        // Создаём уникальный ID для каждого триггера
        if (string.IsNullOrEmpty(triggerId))
            triggerId = Guid.NewGuid().ToString();
    }

    private void Reset()
    {
        GetComponent<Collider>().isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        NetworkPlayerObj player =
            other.GetComponentInParent<NetworkPlayerObj>();

        if (player == null)
            return;

        // Каждый клиент отслеживает только своего игрока
        if (!player.IsOwner)
            return;

        DialogueManager.Instance.RequestTriggeredDialogue(
            triggerId,
            dialogueId
        );
    }
    
    
}