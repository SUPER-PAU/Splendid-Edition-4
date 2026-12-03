using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using System.IO;
using TMPro;
using Unity.Collections;
using Unity.Netcode;
using Unity.VisualScripting;
using UnityEngine.SceneManagement;

public class LobbyUI : MonoBehaviour
{
    [SerializeField] private Transform contentParent;
    [SerializeField] private GameObject playerNamePrefab;
    [SerializeField] private Button startButton;
    [SerializeField] private Button continueButton;
    [SerializeField] private Button leaveLobbyButton;

    [SerializeField] private GameObject gameManagerPrefab;
    [SerializeField] private List<TMP_Text> codeText;
    [SerializeField] private Button copyButton;
    private Dictionary<ulong, GameObject> spawnedUI = new Dictionary<ulong, GameObject>();
    private Dictionary<ulong, PlayerManager> spawnedPlayers = new Dictionary<ulong, PlayerManager>();
    
    
    public GameObject selectedColor = null;
    
    private GameObject selectedSkinButton = null;
    
    private bool isLeavingLobby;
    
    [SerializeField] private CharacterSkinManager characterSkinManager;
    
    [SerializeField] private Button equipSuitButton;
    [SerializeField] private GameObject buySuitPointImage;

    [SerializeField] private List<AbilityDescUI> suitAbilities = new List<AbilityDescUI>();
    [SerializeField] private TMP_Text suitHealthText;
    [SerializeField] private TMP_Text suitEnergyText;
    
    [SerializeField] private TMP_Text totalPointsText;
    
    private class PlayerHandlers
    {
        public NetworkVariable<FixedString32Bytes>.OnValueChangedDelegate nameChanged;
        public NetworkVariable<Color>.OnValueChangedDelegate colorChanged;
        public NetworkVariable<int>.OnValueChangedDelegate skinChanged;
    }

    private Dictionary<ulong, PlayerHandlers> playerHandlers = new();
    
    private void OnEnable()
    {
        PlayerManager.OnPlayerSpawned += AddPlayerToUI;

        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
        }
    }

    private void OnDisable()
    {
        PlayerManager.OnPlayerSpawned -= AddPlayerToUI;
        
        foreach (PlayerManager player in spawnedPlayers.Values)
        {
            UnsubscribePlayer(player);
        }
        
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
        }
    }


    private void Start()
    {
        if (NetworkManager.Singleton.IsHost)
        {
            string savePath = Path.Combine(
                Application.persistentDataPath,
                "run_save.json"
            );
            
            if (!File.Exists(savePath))
                continueButton.interactable = false;
            else
            {
                continueButton.interactable = true;
                continueButton.onClick.AddListener(ContinueGameModeManager);
            }
            
            startButton.onClick.AddListener(StartGameModeManager);
            startButton.GetComponentInChildren<TMP_Text>().text = LocalizationManager.Instance.GetText("ui.start_game");
        }
        else
        {
            startButton.GetComponentInChildren<TMP_Text>().text =
                LocalizationManager.Instance.GetText("title.only_host_can_start_game");
            continueButton.interactable = false;
            startButton.interactable = false;
        }

        RefreshPlayers();
        foreach (var txt in codeText)
        {
            txt.text = string.Empty;
            txt.gameObject.SetActive(false);
        }
        
        if (NetworkManager.Singleton.IsServer)
        {
            foreach (var txt in codeText)
            {
                txt.gameObject.SetActive(true);
                txt.text = $"CODE: {RelayManager.Instance.JoinCode}";
            }
            copyButton.interactable = true;
            copyButton.onClick.AddListener(() => GUIUtility.systemCopyBuffer = RelayManager.Instance.JoinCode);
        }
        else
        {
            copyButton.interactable = false;
            copyButton.gameObject.SetActive(false);
        }
        
        leaveLobbyButton.onClick.AddListener(LeaveLobby);

        UpdateTotalPoints();
        equipSuitButton.interactable = false;
        buySuitPointImage.SetActive(false);
        equipSuitButton.GetComponentInChildren<TMP_Text>().text = 
            LocalizationManager.Instance.GetText("ui.equipped");
        suitHealthText.text = SkinsDatabase.Instance.skins[0].baseHealth.ToString();
        suitEnergyText.text = SkinsDatabase.Instance.skins[0].baseEnergy.ToString();
        for (int i = 0; i < SkinsDatabase.Instance.skins[0].abilities.Count; i++)
        {
            suitAbilities[i].SetAbility(SkinsDatabase.Instance.skins[0].abilities[i]);
        }
    }

    private void UpdateTotalPoints()
    {
        totalPointsText.text = SaveDatabase.playerData.score.ToString();
    }
    
    private void UnsubscribePlayer(PlayerManager player)
    {
        ulong id = player.OwnerClientId;

        if (!playerHandlers.TryGetValue(id, out var handlers))
            return;

        player.PlayerName.OnValueChanged -= handlers.nameChanged;
        player.playerColor.OnValueChanged -= handlers.colorChanged;
        player.skinId.OnValueChanged -= handlers.skinChanged;

        playerHandlers.Remove(id);
    }
    
    private void AddPlayerToUI(PlayerManager player)
    {
        if (spawnedUI.ContainsKey(player.OwnerClientId))
            return;
        ulong id = player.OwnerClientId;
        
        spawnedPlayers.Add(id, player);

        var go = Instantiate(playerNamePrefab, contentParent);
        go.GetComponent<PlayerUIName>().playerName.text = player.PlayerName.Value.Value;
        go.GetComponent<PlayerUIName>().playerIcon.color = player.playerColor.Value;
        go.GetComponent<PlayerUIName>().playerIcon.sprite = SkinsDatabase.Instance.skins[player.skinId.Value].iconSprite;
        
        spawnedUI[id] = go;
        
        var handlers = new PlayerHandlers();

        handlers.nameChanged = (oldValue, newValue) =>
        {
            if (spawnedUI.TryGetValue(player.OwnerClientId, out GameObject ui))
                ui.GetComponent<PlayerUIName>().playerName.text = newValue.Value;
        };

        handlers.colorChanged = (oldValue, newValue) =>
        {
            if (spawnedUI.TryGetValue(player.OwnerClientId, out GameObject ui))
                ui.GetComponent<PlayerUIName>().playerIcon.color = newValue;
        };

        handlers.skinChanged = (oldValue, newValue) =>
        {
            if (spawnedUI.TryGetValue(player.OwnerClientId, out GameObject ui))
                ui.GetComponent<PlayerUIName>().playerIcon.sprite =
                    SkinsDatabase.Instance.skins[newValue].iconSprite;
        };

        player.PlayerName.OnValueChanged += handlers.nameChanged;
        player.playerColor.OnValueChanged += handlers.colorChanged;
        player.skinId.OnValueChanged += handlers.skinChanged;

        playerHandlers[player.OwnerClientId] = handlers;
    }

    private void OnClientDisconnected(ulong clientId)
    {

        RemovePlayerFromUI(clientId);

        if (NetworkManager.Singleton == null)
            return;

        if (clientId == NetworkManager.Singleton.LocalClientId)
        {
            return;
        }
        
        if (isLeavingLobby)
            return;
        
        if (!NetworkManager.Singleton.IsHost)
        {
            StartCoroutine(ReturnToMainMenu());
        }
    }
    
    private void RemovePlayerFromUI(ulong clientId)
    {
        if (!spawnedUI.TryGetValue(clientId, out GameObject playerUI))
            return;
        
        if (spawnedPlayers.ContainsKey(clientId))
            spawnedPlayers.Remove(clientId);

        Destroy(playerUI);
        spawnedUI.Remove(clientId);

        Debug.Log($"Removed player UI: {clientId}");
    }
    
    private void StartGameModeManager()
    {
        if (NetworkManager.Singleton.IsHost)
        {
            NetworkObject gm = Instantiate(gameManagerPrefab, contentParent).GetComponent<NetworkObject>();
            gm.Spawn();
            RunSaveSystem.Instance.DeleteSave();
            gm.GetComponent<GameModeManager>().StartNextLevelServerRpc();
        }
    }
    
    private void ContinueGameModeManager()
    {
        if (NetworkManager.Singleton.IsHost)
        {
            NetworkObject gm = Instantiate(gameManagerPrefab, contentParent).GetComponent<NetworkObject>();
            gm.Spawn();
            gm.GetComponent<GameModeManager>().ContinueRun();
        }
    }
    
    private void LeaveLobby()
    {
        if (isLeavingLobby)
            return;

        isLeavingLobby = true;

        leaveLobbyButton.interactable = false;

        Debug.Log("Leaving lobby...");

        if (RelayManager.Instance != null)
        {
            RelayManager.Instance.Disconnect();
        }
        else if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.Shutdown();
        }

        StartCoroutine(ReturnToMainMenu());
    }
    
    private IEnumerator ReturnToMainMenu()
    {
        MainMenuUI.ReturningFromLobby = true;
        yield return new WaitForSeconds(0.5f);
        SceneManager.LoadScene("MainMenu");
    }
    
    private void RefreshPlayers()
    {
        foreach (var netObj in NetworkManager.Singleton.SpawnManager.SpawnedObjectsList)
        {
            var player = netObj.GetComponent<PlayerManager>();
            if (player != null)
            {
                AddPlayerToUI(player);
            }
        }
    }

    public void OnColorButtonSelected(GameObject go, Color color)
    {
        if (selectedColor != null) selectedColor.SetActive(false);
        selectedColor = go;
        go.SetActive(true);

        UISoundsManager.Instance.PlayEquipSound();
        
        PlayerManager.Local.SetPlayerColor(color);
        characterSkinManager.SetEmission(color);
    }

    public void OnSkinButtonSelected(GameObject go, int id)
    {
        if (PlayerManager.Local == null) return;
        if (selectedSkinButton != null) selectedSkinButton.SetActive(false);
        selectedSkinButton = go;
        selectedSkinButton.SetActive(true);
        characterSkinManager.SetSkin(id);
        
        suitHealthText.text = SkinsDatabase.Instance.skins[id].baseHealth.ToString();
        suitEnergyText.text = SkinsDatabase.Instance.skins[id].baseEnergy.ToString();
        for (int i = 0; i < SkinsDatabase.Instance.skins[id].abilities.Count; i++)
        {
            suitAbilities[i].SetAbility(SkinsDatabase.Instance.skins[id].abilities[i]);
        }
        
        if (!SaveDatabase.playerData.unlockedSuits.Contains(id))
        {
            // Not Bought
            equipSuitButton.interactable = false;
            if (SaveDatabase.playerData.score >= SkinsDatabase.Instance.skins[id].baseCost)
                equipSuitButton.interactable = true;
            equipSuitButton.onClick.RemoveAllListeners();
            equipSuitButton.GetComponentInChildren<TMP_Text>().text = SkinsDatabase.Instance.skins[id].baseCost.ToString();
            buySuitPointImage.SetActive(true);
            
            equipSuitButton.onClick.AddListener(() => TryButSuit(id));
        }
        else if (PlayerManager.Local.skinId.Value != id)
        {
            // Not Selected
            equipSuitButton.interactable = true;
            equipSuitButton.onClick.RemoveAllListeners();
            equipSuitButton.GetComponentInChildren<TMP_Text>().text = 
                LocalizationManager.Instance.GetText("ui.equip_suit");
            buySuitPointImage.SetActive(false);
            equipSuitButton.onClick.AddListener(() => EquipSuitButtonSelected(id));
        }
        else
        {
            // Already Selected
            equipSuitButton.interactable = false;
            buySuitPointImage.SetActive(false);
            equipSuitButton.GetComponentInChildren<TMP_Text>().text = 
                LocalizationManager.Instance.GetText("ui.equipped");
        }
    }

    private void TryButSuit(int id)
    {
        if (SaveDatabase.playerData.score >= SkinsDatabase.Instance.skins[id].baseCost)
        {
            SaveDatabase.LosePoints(SkinsDatabase.Instance.skins[id].baseCost);
            SaveDatabase.playerData.unlockedSuits.Add(id);
            SaveDatabase.Save();
            buySuitPointImage.SetActive(false);
            UpdateTotalPoints();
            EquipSuitButtonSelected(id);
        }
    }

    private void EquipSuitButtonSelected(int id)
    {
        if (PlayerManager.Local.skinId.Value != id)
        {
            UISoundsManager.Instance.PlayEquipSound();
            PlayerManager.Local.SetPlayerSkin(id);
            equipSuitButton.interactable = false;
            equipSuitButton.GetComponentInChildren<TMP_Text>().text = 
                LocalizationManager.Instance.GetText("ui.equipped");
        }
        else
            return;
    }
}

