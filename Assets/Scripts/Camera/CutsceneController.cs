using System;
using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

public class CutsceneController : MonoBehaviour
{
    [SerializeField] private Animator animator;
    [SerializeField] Camera actionCamera;
    
    [SerializeField] List<ParticleSystem> particleSystems;
    public float cutsceneDuration = 2f;
    public float endCutsceneDuration = 2f;
    
    [SerializeField] List<TrailRenderer> trails;
    
    [Header("Timeline Cutscenes Settings")]
    [SerializeField] GameObject cutsceneStart;
    [SerializeField] GameObject cutsceneEnd;
    [SerializeField] private bool stopMusic =  false;

    public void Awake()
    {
        animator = GetComponent<Animator>();
        if (!actionCamera) actionCamera = GetComponentInChildren<Camera>();
        actionCamera.gameObject.SetActive(false);
    }

    public void PlayStartCutscene()
    {
        if (cutsceneStart != null)
        {
            MusicManager.Instance.musicSource.Stop();
            StartCoroutine(TimelineCutsceneRoutine(cutsceneStart, cutsceneDuration));
            return;
        }
        EnableCamera();
        animator.SetTrigger("Start");
        OnCutsceneStarted();
    }

    public void DisableCamera()
    {
        actionCamera.gameObject.SetActive(false);
    }

    public void EnableCamera()
    {
        actionCamera.gameObject.SetActive(true);
    }

    public void StopCutscene()
    {
        Debug.Log("Cutscene Ended");
        CurrentLocationManager.Instance.playingCutscene = false;
        DisableCamera();
        if (HUDCameraFollow.Instance != null)
            HUDCameraFollow.Instance.Enable();
    }

    public void PlayParticleByIndex(int index)
    {
        particleSystems[index].Play();
    }

    public void PlayExitCutscene()
    {
        if (cutsceneEnd != null)
        {
            StartCoroutine(TimelineCutsceneRoutine(cutsceneEnd, endCutsceneDuration));
            return;
        }
        SetPlayersVisibility(false);
        EnableCamera();
        animator.SetTrigger("Exit");
        OnCutsceneStarted();
    }

    private IEnumerator TimelineCutsceneRoutine(GameObject cutscene, float duration)
    {
        SetCutsceneState(true);
        PlayTimelineCutscene(cutscene);
        SetPlayersVisibility(false);
        yield return new WaitForSeconds(duration);
        
        StopTimelineCutscene(cutscene);
        SetCutsceneState(false);
        SetPlayersVisibility(true);
    }

    private void OnCutsceneStarted()
    {
        StartCoroutine(ClearTrailsCoroutine());
        if (HUDCameraFollow.Instance != null)
            HUDCameraFollow.Instance.Disable();
        CurrentLocationManager.Instance.playingCutscene = true;
    }

    private IEnumerator ClearTrailsCoroutine()
    {
        foreach (var trail in trails)
        {
            trail.emitting = false;
            trail.Clear();
        }

        yield return null;
        
        foreach (var trail in trails)
        {
            trail.Clear();
            trail.emitting = true;
        }
    }
    
    private void SetCutsceneState(bool state)
    {
        if (CurrentLocationManager.Instance != null)
            CurrentLocationManager.Instance.playingCutscene = state;
        if (stopMusic)
        {
            MusicManager.Instance.SetSwitchState(!state);
            MusicManager.Instance.musicSource.Stop();
        }
    }
    
    void SetPlayersVisibility(bool state)
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            NetworkPlayerObj player =
                client.PlayerObject.GetComponent<NetworkPlayerObj>();
            if (player != null)
                player.SetPlayerVisibilityRpc(state);
        }
    }
    
    private void PlayTimelineCutscene(GameObject cutscene)
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null)
                continue;

            NetworkPlayerObj player =
                client.PlayerObject.GetComponent<NetworkPlayerObj>();

            if (player == null)
                continue;

            AudioListener listener =
                player.GetComponentInChildren<AudioListener>();
            if (listener != null)
                listener.enabled = false;
        }
        
        if (cutscene != null)
        {
            cutscene.gameObject.SetActive(true);
        }
        
        if (HUDCameraFollow.Instance != null)
            HUDCameraFollow.Instance.Disable();
    }

    private void StopTimelineCutscene(GameObject cutscene)
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.PlayerObject == null || !client.PlayerObject.IsOwner)
                continue;

            NetworkPlayerObj player =
                client.PlayerObject.GetComponent<NetworkPlayerObj>();

            if (player == null)
                continue;

            AudioListener listener =
                player.GetComponentInChildren<AudioListener>();
            if (listener != null)
                listener.enabled = true;
        }
        
        
        if (HUDCameraFollow.Instance != null)
            HUDCameraFollow.Instance.Enable();
        
        if (cutscene != null)
        {
            cutscene.gameObject.SetActive(false);
        }
    }
}
