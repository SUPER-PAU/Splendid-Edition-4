using System.Collections.Generic;
using UnityEngine;
using Cinemachine;
using StarterAssets;
using Unity.Netcode;

public class SpectatorController : MonoBehaviour
{
    public CinemachineVirtualCamera spectatorCamera;

    private List<ThirdPersonController> alivePlayers = new();
    private int currentIndex = 0;

    private NetworkPlayerObj ownerPlayer;

    private void Start()
    {
        ownerPlayer = GetComponentInParent<NetworkPlayerObj>();

        if (!ownerPlayer.IsOwner)
        {
            spectatorCamera.gameObject.SetActive(false);
        }
    }

    public void ActivateSpectator()
    {
        if (!ownerPlayer.IsOwner) return;

        RefreshAlivePlayers();

        if (alivePlayers.Count == 0) return;

        spectatorCamera.gameObject.SetActive(true);
        spectatorCamera.Priority = 20;

        currentIndex = 0;
        SetTarget();
    }
    
    public void DisableSpectator()
    {
        spectatorCamera.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!ownerPlayer.IsOwner) return;
        if (!spectatorCamera.gameObject.activeSelf) return;

        if (Input.GetKeyDown(KeyCode.Mouse0))
        {
            NextPlayer();
        }

        if (Input.GetKeyDown(KeyCode.Mouse1))
        {
            PreviousPlayer();
        }
    }

    private void RefreshAlivePlayers()
    {
        alivePlayers.Clear();

        var players = FindObjectsByType<ThirdPersonController>(FindObjectsSortMode.None);
        
        foreach (var p in players)
        {
            var shooter = p.GetComponent<ThirdPersonShooterController>();

            if (shooter == null || !shooter.IsAlive()) continue;
            
            alivePlayers.Add(p);
        }
    }

    private void NextPlayer()
    {
        if (alivePlayers.Count == 0) return;

        currentIndex++;
        if (currentIndex >= alivePlayers.Count)
            currentIndex = 0;

        SetTarget();
    }

    private void PreviousPlayer()
    {
        if (alivePlayers.Count == 0) return;

        currentIndex--;
        if (currentIndex < 0)
            currentIndex = alivePlayers.Count - 1;

        SetTarget();
    }

    private void SetTarget()
    {
        spectatorCamera.Follow =
            alivePlayers[currentIndex].CinemachineCameraTarget.transform;

        spectatorCamera.LookAt =
            alivePlayers[currentIndex].CinemachineCameraTarget.transform;
    }
}