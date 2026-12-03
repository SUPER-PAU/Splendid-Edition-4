using System;
using System.Threading.Tasks;
using UnityEngine;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;

public class RelayManager : MonoBehaviour
{
    public static RelayManager Instance;

    public string JoinCode { get; private set; }

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private async Task InitUnityServices()
    {
        if (UnityServices.State == ServicesInitializationState.Initialized)
            return;

        await UnityServices.InitializeAsync();

        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
    }

    public async Task<bool> StartHostWithRelay(int maxPlayers = 6)
    {
        try
        {
            await InitUnityServices();

            Allocation allocation =
                await RelayService.Instance.CreateAllocationAsync(maxPlayers);

            JoinCode =
                await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

            Debug.Log($"Relay Join Code: {JoinCode}");

            UnityTransport transport =
                NetworkManager.Singleton.GetComponent<UnityTransport>();

            if (transport == null)
            {
                Debug.LogError("UnityTransport not found!");
                return false;
            }

            transport.SetRelayServerData(
                allocation.RelayServer.IpV4,
                (ushort)allocation.RelayServer.Port,
                allocation.AllocationIdBytes,
                allocation.Key,
                allocation.ConnectionData
            );

            bool started = NetworkManager.Singleton.StartHost();

            if (!started)
            {
                Debug.LogError("Failed to start Host.");
                return false;
            }

            return true;
        }
        catch (Exception e)
        {
            Debug.LogError($"Host connection error: {e}");

            return false;
        }
    }

    public async Task<bool> StartClientWithRelay(
    string joinCode,
    float connectionTimeout = 15f)
{
    try
    {
        if (string.IsNullOrWhiteSpace(joinCode))
        {
            Debug.LogWarning("Join Code is empty.");
            return false;
        }

        joinCode = joinCode.Trim().ToUpperInvariant();

        await InitUnityServices();

        JoinAllocation allocation =
            await RelayService.Instance.JoinAllocationAsync(joinCode);

        UnityTransport transport =
            NetworkManager.Singleton.GetComponent<UnityTransport>();

        if (transport == null)
        {
            Debug.LogError("UnityTransport not found!");
            return false;
        }

        transport.SetRelayServerData(
            allocation.RelayServer.IpV4,
            (ushort)allocation.RelayServer.Port,
            allocation.AllocationIdBytes,
            allocation.Key,
            allocation.ConnectionData,
            allocation.HostConnectionData
        );

        // Ждём реального подключения

        TaskCompletionSource<bool> connectionTask =
            new TaskCompletionSource<bool>();

        void OnConnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null)
                return;

            if (clientId == NetworkManager.Singleton.LocalClientId)
            {
                Debug.Log("[Relay] Client connected successfully.");

                connectionTask.TrySetResult(true);
            }
        }

        void OnDisconnected(ulong clientId)
        {
            if (NetworkManager.Singleton == null)
                return;

            if (clientId == NetworkManager.Singleton.LocalClientId)
            {
                Debug.LogWarning("[Relay] Client disconnected while connecting.");

                connectionTask.TrySetResult(false);
            }
        }

        NetworkManager.Singleton.OnClientConnectedCallback += OnConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback += OnDisconnected;

        bool started = NetworkManager.Singleton.StartClient();

        if (!started)
        {
            NetworkManager.Singleton.OnClientConnectedCallback -= OnConnected;
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnDisconnected;

            Debug.LogError("[Relay] Failed to start client.");

            return false;
        }

        Task timeoutTask =
            Task.Delay(TimeSpan.FromSeconds(connectionTimeout));

        Task completedTask =
            await Task.WhenAny(connectionTask.Task, timeoutTask);

        NetworkManager.Singleton.OnClientConnectedCallback -= OnConnected;
        NetworkManager.Singleton.OnClientDisconnectCallback -= OnDisconnected;

        // Подключение успешно

        if (completedTask == connectionTask.Task)
        {
            return await connectionTask.Task;
        }

        // Таймаут

        Debug.LogWarning(
            $"[Relay] Connection timeout after {connectionTimeout} seconds."
        );

        if (NetworkManager.Singleton != null &&
            (NetworkManager.Singleton.IsClient ||
             NetworkManager.Singleton.IsHost))
        {
            NetworkManager.Singleton.Shutdown();
        }

        return false;
    }
    catch (RelayServiceException e)
    {
        Debug.LogError($"[Relay] Relay error: {e}");
        return false;
    }
    catch (AuthenticationException e)
    {
        Debug.LogError($"[Relay] Authentication error: {e}");
        return false;
    }
    catch (ServicesInitializationException e)
    {
        Debug.LogError($"[Relay] Services initialization error: {e}");
        return false;
    }
    catch (Exception e)
    {
        Debug.LogError($"[Relay] Connection error: {e}");
        return false;
    }
}
    
    public void Disconnect()
    {
        JoinCode = null;

        if (NetworkManager.Singleton != null &&
            (NetworkManager.Singleton.IsHost ||
             NetworkManager.Singleton.IsClient))
        {
            NetworkManager.Singleton.Shutdown();
        }
    }
}
