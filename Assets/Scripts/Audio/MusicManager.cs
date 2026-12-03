using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

public class MusicManager : MonoBehaviour
{
    public static MusicManager Instance;

    [Header("Audio Source")]
    public AudioSource musicSource;

    [Header("Music Lists")]
    public List<AudioClip> ambientClips = new List<AudioClip>();
    public List<AudioClip> actionClips = new List<AudioClip>();
    public List<AudioClip> bossClips = new List<AudioClip>();

    public AudioClip levelCompletedClip;
    public AudioClip levelStartClip;
    [Header("Transition Settings")]
    public float fadeDuration = 2f;

    private List<AudioClip> currentList;
    private AudioClip currentClip;

    private Coroutine fadeCoroutine;
    
    private bool canSwitch = true;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
        StartCoroutine(PlayLevelStartRoutine());
    }

    public enum Phase
    {
        Ambient,
        Action,
        Boss,
    }

    public void SetSwitchState(bool state)
    {
        canSwitch = state;
    }
    
    private IEnumerator PlayLevelStartRoutine()
    {
        if (levelStartClip == null)  yield break;
        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        canSwitch = false;
        
        musicSource.clip = levelStartClip;
        musicSource.volume = 1f;
        musicSource.Play();
        

        // Ждём пока трек закончится
        yield return new WaitForSeconds(levelStartClip.length);

        canSwitch = true;
        // После этого запускаем обычную музыку
        PlayPhase(Phase.Ambient);
    }

    public void StopBossMusic()
    {
        musicSource.loop = false;
        canSwitch = true;
        PlayPhase(MusicManager.Phase.Ambient);
    }

    public void PlayLevelCompletedMusic()
    {
        canSwitch = false;
        musicSource.clip = levelCompletedClip;
        musicSource.Play();
    }

    public void PlayPhase(Phase phase, int id = -1)
    {
        if (!canSwitch) return;
        List<AudioClip> newList = null;

        switch (phase)
        {
            case Phase.Ambient: newList = ambientClips; break;
            case Phase.Action: newList = actionClips; break;
            case Phase.Boss:
                newList = bossClips;
                canSwitch = false;
                musicSource.loop = true;
                break;
        }

        if (newList == null || newList.Count == 0)
        {
            Debug.LogWarning("Music list for phase " + phase + " is empty!");
            return;
        }

        if (currentList == newList && musicSource.isPlaying) return;

        currentList = newList;
        if (id < 0 || id >= currentList.Count)
            id = Random.Range(0, currentList.Count);
        AudioClip nextClip = currentList[id];

        if (fadeCoroutine != null) StopCoroutine(fadeCoroutine);
        fadeCoroutine = StartCoroutine(FadeToClip(nextClip));
    }

    private IEnumerator FadeToClip(AudioClip newClip)
    {
        // float startVolume = musicSource.volume;
        float startVolume = 1f;

        // Фейд-аут
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(startVolume, 0f, t / fadeDuration);
            yield return null;
        }
        musicSource.volume = 0f;

        // Смена клипа
        musicSource.clip = newClip;
        musicSource.Play();

        // Фейд-ин
        for (float t = 0; t < fadeDuration; t += Time.deltaTime)
        {
            musicSource.volume = Mathf.Lerp(0f, startVolume, t / fadeDuration);
            yield return null;
        }
        musicSource.volume = startVolume;

        currentClip = newClip;
        fadeCoroutine = null;
    }
}
