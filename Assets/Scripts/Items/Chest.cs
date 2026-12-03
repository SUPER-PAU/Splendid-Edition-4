using Items;using Unity.Netcode;
using UnityEngine;

public class Chest : NetworkBehaviour, IInteractable
{
    [SerializeField]  private GameObject lockedEffectsParent;
    [SerializeField]  private ParticleSystem unlockedEffects;
    [SerializeField]  private AudioClip unlockedSound;
    [SerializeField]  private GameObject lootPrefab;
    
    [SerializeField] private Animator animator;
    [SerializeField]  private AudioSource audioSource;
    [SerializeField]  private ModuleData parentModuleData;

    
    public NetworkVariable<bool> opened =  new NetworkVariable<bool>(false,
        NetworkVariableReadPermission.Everyone,
        NetworkVariableWritePermission.Server);

    void Awake()
    {
        if (animator == null) animator = GetComponent<Animator>();
        if (audioSource == null) audioSource = GetComponent<AudioSource>();
        if (parentModuleData == null) parentModuleData = GetComponentInParent<ModuleData>();
    }
    void Start()
    {
        if (IsServer)
        {
            if (MinimapManager.Instance)
                MinimapManager.Instance.SetMarkerForAllClients(
                    parentModuleData, MinimapMarkerType.Loot, $"Loot: {GetComponent<NetworkObject>().NetworkObjectId}");
            if (MissionManager.Instance)
                MissionManager.Instance.RegisterObjective("Chest", MissionType.Additional, MissionObjectiveType.FindHiddenCrates, 1);
        }
    }
    

    [Rpc(SendTo.Everyone)]
    void PlayOpenEffectsRpc()
    {
        if (unlockedEffects != null)
            unlockedEffects.Play();
        
        if (unlockedSound != null)
            audioSource.PlayOneShot(unlockedSound);
        
        animator.SetBool("Open", true);
        
        CurrentLocationManager.Instance.gainedAbooba += 1;
    }

    [Rpc(SendTo.Server)]
    public void InteractRpc()
    {
        if (opened.Value) return;
        opened.Value = true;
        PlayOpenEffectsRpc();
        if (MinimapManager.Instance)
            MinimapManager.Instance.RemoveMarkerForAllClients(parentModuleData, $"Loot: {GetComponent<NetworkObject>().NetworkObjectId}");
        if (MissionManager.Instance)
            MissionManager.Instance.AddProgress(MissionObjectiveType.FindHiddenCrates);
    }

    public bool IsUsed()
    {
        return opened.Value;
    }

    public void SetModuleData(ModuleData moduleData)
    {
        parentModuleData = moduleData;
    }

    public void DisableParent()
    {
        lockedEffectsParent.SetActive(false);
    }
}
