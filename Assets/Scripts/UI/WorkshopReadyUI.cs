using System.Collections;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class WorkshopReadyUI : MonoBehaviour
{
    [Header("Player Icons")]
    [SerializeField] private Transform playerIconsContainer;
    [SerializeField] private GameObject playerIconPrefab;

    [Header("Ready Button")]
    [SerializeField] private Button startLocationButton;
    [SerializeField] private TMP_Text buttonText;

    [Header("Colors")]
    [SerializeField] private Color hostColor = new Color(1f, 0.55f, 0.1f);
    [SerializeField] private Color readyColor = Color.green;
    [SerializeField] private Color notReadyColor = Color.red;

    private readonly Dictionary<ulong, Image> playerIcons = new();

    private IEnumerator Start()
    {
        yield return new WaitUntil(() =>
            NetworkManager.Singleton.IsConnectedClient &&
            NetworkManager.Singleton.ConnectedClientsList.Count > 0
        );
        yield return new WaitUntil(() =>
        {
            foreach (var clientId in GameModeManager.Instance.connectedPlayers)
            {
                if (NetworkManager.Singleton.ConnectedClients.TryGetValue(clientId, out var client))
                    return false;
            }

            return true;
        });

        CreatePlayerIcons();

        startLocationButton.onClick.AddListener(OnButtonPressed);

        if (NetworkManager.Singleton.IsServer)
        {
            buttonText.text = LocalizationManager.Instance.GetText("ui.start_game");
            startLocationButton.interactable = false;
        }
        else
        {
            buttonText.text = LocalizationManager.Instance.GetText("ui.ready");
        }

        RefreshReadyState();
    }

    private void CreatePlayerIcons()
    {
        foreach (Transform child in playerIconsContainer)
            Destroy(child.gameObject);

        playerIcons.Clear();

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            PlayerManager player = client.PlayerObject
                .GetComponent<PlayerManager>();
            
            if (player == null)
                continue;

            GameObject iconObject = Instantiate(
                playerIconPrefab,
                playerIconsContainer
            );
            
            Image icon = iconObject.GetComponent<Image>();

            if (icon == null)
                continue;

            icon.sprite = SkinsDatabase.Instance
                .skins[player.skinId.Value]
                .iconSprite;

            playerIcons.Add(
                client.ClientId,
                icon
            );
            
            player.OnPlayerReady += RefreshReadyState;
        }
    }

    private void RefreshReadyState(PlayerManager pm = null)
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            PlayerManager player = client.PlayerObject
                .GetComponent<PlayerManager>();

            if (player == null)
                continue;

            if (!playerIcons.TryGetValue(client.ClientId, out Image icon))
                continue;

            // HOST
            if (client.ClientId == NetworkManager.ServerClientId)
            {
                icon.color = hostColor;
            }
            // READY CLIENT
            else if (player.IsReady.Value)
            {
                icon.color = readyColor;
            }
            // NOT READY CLIENT
            else
            {
                icon.color = notReadyColor;
            }
        }

        UpdateButton();
    }

    private void UpdateButton()
    {
        if (!NetworkManager.Singleton.IsServer)
        {
            buttonText.text = PlayerManager.Local.IsReady.Value
                ? "READY!"
                : LocalizationManager.Instance.GetText("ui.ready");

            return;
        }

        bool allReady = true;

        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            // Host не обязан нажимать Ready
            if (client.ClientId == NetworkManager.ServerClientId)
                continue;

            PlayerManager player = client.PlayerObject
                .GetComponent<PlayerManager>();

            if (player == null || !player.IsReady.Value)
            {
                allReady = false;
                break;
            }
        }

        startLocationButton.interactable = allReady;
    }

    private void OnButtonPressed()
    {
        if (NetworkManager.Singleton.IsServer)
        {
            if (!AllClientsReady())
                return;

            GameModeManager.Instance.StartNextLevelServerRpc();
        }
        else
        {
            PlayerManager.Local.SetIsReady(true);
            startLocationButton.interactable = false;
        }
    }

    private bool AllClientsReady()
    {
        foreach (var client in NetworkManager.Singleton.ConnectedClientsList)
        {
            if (client.ClientId == NetworkManager.ServerClientId)
                continue;

            PlayerManager player = client.PlayerObject
                .GetComponent<PlayerManager>();

            if (player == null || !player.IsReady.Value)
                return false;
        }

        return true;
    }
}