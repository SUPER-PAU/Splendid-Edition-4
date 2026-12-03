using UnityEngine;

public class UISoundsManager : MonoBehaviour
{
    [SerializeField] public AudioSource audioSource;
    
    [SerializeField] AudioClip buttonSound;
    [SerializeField] AudioClip equipSound;

    public static UISoundsManager Instance;

    public void Awake()
    {
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    public void PlayButtonSound()
    {
        audioSource.PlayOneShot(buttonSound);
    }

    public void PlayEquipSound()
    {
        audioSource.PlayOneShot(equipSound);
    }
}
