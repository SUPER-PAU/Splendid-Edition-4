using TMPro;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class MainMenuUI : MonoBehaviour
{
    [Header("UI Elements")]
    [Header("Start Panel UI Buttons")]
    [SerializeField] private Button hostButton;
    [SerializeField] private Button clientButton;
    [SerializeField] private Button settingsButton;
    [SerializeField] private Button quitButton;
    
    [Header("Code Panel UI Elements")]
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Button connectButton;
    [SerializeField] private Button backButton;
    [SerializeField] private TMP_Text connectionStatusText;
    
    [Header("Panels")]
    [SerializeField] private GameObject createNamePanel;
    [SerializeField] private GameObject startPanel;
    [SerializeField] private GameObject connectCodePanel;
    
    [SerializeField] private GameObject LobbyScreen;
    [SerializeField] private GameObject MainScreen;
    
    [SerializeField] private SettingsManager settingsManager;
    
    [Header("Credits")]
    [SerializeField] private Button creditsButton;
    [SerializeField] private GameObject creditsPanel;
    [SerializeField] private Button closeCreditsButton;
    [SerializeField] private CreditsScroller creditsScroller;
    
    [Header("Music")]
    [SerializeField] private AudioClip mainMusic;
    [SerializeField] private AudioClip creditsMusic;
    [SerializeField] private AudioSource musicSource;
    
    public static bool ReturningFromLobby { get; set; }
    public static bool ShowCreditsOnLoad;
    private bool isConnecting;

    void Awake()
    {
        LobbyScreen.SetActive(false);
        createNamePanel.SetActive(false);
        connectCodePanel.SetActive(false);
        startPanel.SetActive(true);
        creditsPanel.SetActive(false);
    }
    
    void Start()
    {
        hostButton.onClick.AddListener(HostButtonOnClick);
        clientButton.onClick.AddListener(ClientButtonOnClick);
        settingsButton.onClick.AddListener(SettingsButtonOnClick);
        quitButton.onClick.AddListener(QuitButtonOnClick);
        connectButton.onClick.AddListener(ConnectButtonOnClick);
        backButton.onClick.AddListener(BackButtonOnClick);
        
        creditsButton.onClick.AddListener(ShowCredits);
        closeCreditsButton.onClick.AddListener(HideCredits);
        
        connectionStatusText.text = "";
        
        Cursor.lockState = CursorLockMode.None;
        
        var save = SaveDatabase.Load();
        if (save == null)
        {
            createNamePanel.SetActive(true);
            startPanel.SetActive(false);
        }
        
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback += OnClientDisconnected;
            NetworkManager.Singleton.OnClientConnectedCallback += OnClientConnected;
        }
        
        if (ShowCreditsOnLoad)
        {
            ShowCredits();
            ShowCreditsOnLoad = false;
        }
    }
    
    private void OnDestroy()
    {
        if (NetworkManager.Singleton != null)
        {
            NetworkManager.Singleton.OnClientDisconnectCallback -= OnClientDisconnected;
            NetworkManager.Singleton.OnClientConnectedCallback -= OnClientConnected;
        }
    }
    
    private void ShowCredits()
    {
        creditsPanel.SetActive(true);
        MainScreen.SetActive(false);
        creditsScroller.StartCredits(this);
        musicSource.clip = creditsMusic;
        musicSource.Play();
    }

    public void HideCredits()
    {
        MainScreen.SetActive(true);
        creditsScroller.StopCredits();
        creditsPanel.SetActive(false);
        musicSource.clip = mainMusic;
        musicSource.Play();
    }

    private async void HostButtonOnClick()
    {
        if (isConnecting)
            return;

        if (RelayManager.Instance == null)
        {
            ShowConnectionError("message.relay_manager_not_found");
            return;
        }

        if (NetworkManager.Singleton == null)
        {
            ShowConnectionError("message.network_manager_not_found");
            return;
        }

        isConnecting = true;

        SetButtonsInteractable(false);

        MainScreen.SetActive(false);

        ShowStatus("message.creating_room");

        bool success =
            await RelayManager.Instance.StartHostWithRelay();

        if (!success)
        {
            isConnecting = false;

            SetButtonsInteractable(true);

            MainScreen.SetActive(true);

            ShowConnectionError(
                "message.create_room_failed"
            );

            return;
        }

        isConnecting = false;

        LobbyScreen.SetActive(true);

        ShowStatus("");
    }


    private void ClientButtonOnClick()
    {
        MainScreen.SetActive(false);
        connectCodePanel.SetActive(true);

        connectionStatusText.text = "";

        inputField.Select();
        inputField.ActivateInputField();
    }

    private void BackButtonOnClick()
    {
        connectCodePanel.SetActive(false);
        ShowStatus("");
        MainScreen.SetActive(true);
    }

    private async void ConnectButtonOnClick()
    {
        if (isConnecting)
            return;

        string joinCode = inputField.text.Trim();

        if (string.IsNullOrWhiteSpace(joinCode))
        {
            ShowConnectionError("message.no_room_code");
            return;
        }

        if (RelayManager.Instance == null)
        {
            ShowConnectionError("message.relay_manager_not_found");
            return;
        }

        if (NetworkManager.Singleton == null)
        {
            ShowConnectionError("message.network_manager_not_found");
            return;
        }

        isConnecting = true;

        SetButtonsInteractable(false);

        ShowStatus("message.connecting");

        bool success =
            await RelayManager.Instance.StartClientWithRelay(joinCode);

        if (!success)
        {
            isConnecting = false;

            SetButtonsInteractable(true);

            ShowConnectionError(
                "message.connection_failed"
            );

            return;
        }
    }
    
    private void OnClientConnected(ulong clientId)
    {
        if (NetworkManager.Singleton == null)
            return;

        if (clientId != NetworkManager.Singleton.LocalClientId)
            return;

        Debug.Log("Successfully connected to server.");

        isConnecting = false;

        SetButtonsInteractable(true);

        connectCodePanel.SetActive(false);
        LobbyScreen.SetActive(true);

        ShowStatus("");
    }

    private void OnClientDisconnected(ulong clientId)
    {
        if (MainMenuUI.ReturningFromLobby)
            return;
        if (NetworkManager.Singleton == null)
            return;

        if (clientId != NetworkManager.Singleton.LocalClientId)
            return;

        Debug.LogWarning("Client disconnected from server.");

        isConnecting = false;

        SetButtonsInteractable(true);

        LobbyScreen.SetActive(false);
        connectCodePanel.SetActive(true);

        ShowConnectionError(
            "message.server_connection_failed"
        );
    }
    
    private void SetButtonsInteractable(bool interactable)
    {
        hostButton.interactable = interactable;
        clientButton.interactable = interactable;
        settingsButton.interactable = interactable;
        quitButton.interactable = interactable;

        connectButton.interactable = interactable;
        backButton.interactable = interactable;
    }

    private void ShowStatus(string message)
    {
        if (connectionStatusText == null) return;

        connectionStatusText.text = string.IsNullOrWhiteSpace(message)
            ? message
            : LocalizationManager.Instance.GetText(message);
    }

    private void ShowConnectionError(string message)
    {
        if (connectionStatusText == null) return;
        
        connectionStatusText.text = string.IsNullOrWhiteSpace(message)
            ? message
            : LocalizationManager.Instance.GetText(message);

        Debug.LogWarning(message);
    }

    private void SettingsButtonOnClick()
    {
        settingsManager.ShowSettings();
    }

    private void QuitButtonOnClick()
    {
        Application.Quit();
    }
}
