using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using UnityEngine.Rendering;            // для Volume
using UnityEngine.Rendering.Universal;
using TMPro;
using Unity.Netcode;
using UnityEngine.SceneManagement;


public class SettingsManager : MonoBehaviour
{
    public static bool SettingsOpen = false;
    
    public static float Sensitivity;
    
    public GameObject settingsOBJ;
    [Header("Sensitivity")]
    public Slider sensitivitySlider;
    [Header("Volume Sliders")]
    public Slider masterVolumeSlider;
    public Slider musicVolumeSlider;
    public Slider sfxVolumeSlider;
    public Slider dialogVolumeSlider;
    [Header("Mixer")]
    public AudioMixer masterMixer;
    
    [Header("Post-Processing")]
    [SerializeField] private Volume volume;
    
    public Toggle motionBlurToggle;
    private MotionBlur motionBlur;
    
    [Header("Other settings")]
    public TMP_Dropdown fpsDropdown;
    public Toggle vSyncToggle;
    public TMP_Dropdown screenModeDropdown;
    // public Toggle vibrationToggle;
    public TMP_Dropdown languageDropdown;
    
    [Header("Disconnect")]
    private bool isLeavingLobby;
    public Button leaveLobbyButton;
    
    private void Awake()
    {
        if (volume != null)
            volume.profile.TryGet(out motionBlur);
    }
    
    void Start()
    {
        LoadSettings();
        
        if (GameModeManager.Instance != null)
            leaveLobbyButton.onClick.AddListener(LeaveLobby);
        else
            leaveLobbyButton.gameObject.SetActive(false);
        
        sensitivitySlider.onValueChanged.AddListener(SetSensitivity);
        masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        sfxVolumeSlider.onValueChanged.AddListener(SetSFXVolume);
        dialogVolumeSlider.onValueChanged.AddListener(SetDialogVolume);
        
        fpsDropdown.onValueChanged.AddListener(SetFPSLimit);
        screenModeDropdown.onValueChanged.AddListener(SetScreenMode);
        vSyncToggle.onValueChanged.AddListener(SetVSync);
        motionBlurToggle.onValueChanged.AddListener(SetMotionBlur);
        languageDropdown.onValueChanged.AddListener(SetLanguage);
    }
    
    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape))
        {
             TriggerSettings();
        }
    }

    
    void LoadSettings()
    {
        // Sensetivity
        sensitivitySlider.value = PlayerPrefs.GetFloat("Sensitivity", 1f);
        Sensitivity = sensitivitySlider.value;
        // Master
        float master = PlayerPrefs.GetFloat("Master", 0.75f);
        masterVolumeSlider.value = master;
        SetMasterVolume(master);

        // Music
        float music = PlayerPrefs.GetFloat("Music", 0.75f);
        musicVolumeSlider.value = music;
        SetMusicVolume(music);

        // SFX
        float sfx = PlayerPrefs.GetFloat("Sounds", 0.75f);
        sfxVolumeSlider.value = sfx;
        SetSFXVolume(sfx);
        
        float dialog = PlayerPrefs.GetFloat("Dialog", 0.75f);
        dialogVolumeSlider.value = dialog;
        SetDialogVolume(dialog);
        
        
        // FPS
        int fpsIndex = PlayerPrefs.GetInt("FPSLimit", 1);
        fpsDropdown.value = fpsIndex;
        SetFPSLimit(fpsIndex);
        // Screen mode
        int modeIndex = PlayerPrefs.GetInt("ScreenMode", 0);
        screenModeDropdown.value = modeIndex;
        SetScreenMode(modeIndex);
        // VSync
        bool vSync = PlayerPrefs.GetInt("VSync", 0) == 1;
        vSyncToggle.isOn = vSync;
        SetVSync(vSync);
        
        // Motion Blur
        bool mb = PlayerPrefs.GetInt("MotionBlur", 1) == 1;
        motionBlurToggle.isOn = mb;
        SetMotionBlur(mb);
        
        // Language
        int defaultLanguage = 0;
        if (Application.systemLanguage == SystemLanguage.Russian)
        {
            defaultLanguage = 1;
        }
        int language = PlayerPrefs.GetInt("Language", defaultLanguage);
        languageDropdown.value = language;
        SetLanguage(language);
    }
    
    void SetSensitivity(float value)
    {
        PlayerPrefs.SetFloat("Sensitivity", value);
        Sensitivity = value;
    }

    public void SetMasterVolume(float value)
    {
        PlayerPrefs.SetFloat("Master", value);
        float db = Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
        masterMixer.SetFloat("Master", db);
    }

    public void SetMusicVolume(float value)
    {
        PlayerPrefs.SetFloat("Music", value);
        float db = Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
        masterMixer.SetFloat("Music", db);
    }

    public void SetSFXVolume(float value)
    {
        PlayerPrefs.SetFloat("Sounds", value);
        float db = Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
        masterMixer.SetFloat("Sounds", db);
    }
    
    public void SetDialogVolume(float value)
    {
        PlayerPrefs.SetFloat("Dialog", value);
        float db = Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f;
        masterMixer.SetFloat("Dialogue", db);
    }
    
    // Motion Blur callback
    public void SetMotionBlur(bool enabled)
    {
        PlayerPrefs.SetInt("MotionBlur", enabled ? 1 : 0);
        if (motionBlur != null)
        {
            motionBlur.active = enabled;
        }
    }

    public void SetFPSLimit(int index)
    {
        PlayerPrefs.SetInt("FPSLimit", index);
        switch (index)
        {
            case 0: Application.targetFrameRate = 30; break;
            case 1: Application.targetFrameRate = 60; break;
            case 2: Application.targetFrameRate = -1; break; // unlimited
        }
    }

    public void SetScreenMode(int index)
    {
        PlayerPrefs.SetInt("ScreenMode", index);
        switch (index)
        {
            case 0: Screen.fullScreenMode = FullScreenMode.FullScreenWindow; break;
            case 1: Screen.fullScreenMode = FullScreenMode.Windowed; break;
            case 2: Screen.fullScreenMode = FullScreenMode.MaximizedWindow; break;
        }
    }

    public void SetVSync(bool enabled)
    {
        PlayerPrefs.SetInt("VSync", enabled ? 1 : 0);
        QualitySettings.vSyncCount = enabled ? 1 : 0;
    }
    
    public void SetLanguage(int index)
    {
        PlayerPrefs.SetInt("Language", index);
        string language = "en";
        switch (index)
        {
            case 0: language = "en"; break;
            case 1: language = "ru"; break;
        }
        LocalizationManager.Instance.SetLanguage(language);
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

        BackFromSettings();
        
        StartCoroutine(ReturnToMainMenu());
    }
        
    private IEnumerator ReturnToMainMenu()
    {
        MainMenuUI.ReturningFromLobby = true;
        yield return new WaitForSeconds(0.5f);
        SceneManager.LoadScene("MainMenu");
    }
    
    public void TriggerSettings()
    {
        if (!SettingsOpen)
        {
            ShowSettings();
        }
        else
        {
            BackFromSettings();
        }
    }
    
    public void ShowSettings()
    {
        // MusicManager.Instance.PlayButtonSound();
        settingsOBJ.SetActive(true);
        SettingsOpen = true;
        if (CurrentLocationManager.Instance != null)
        {
            Debug.Log("Opened in Match");
            Cursor.lockState = CursorLockMode.None;
        }
    }
    

    public void BackFromSettings()
    {
        // MusicManager.Instance.PlayButtonSound();
        SettingsOpen = false;
        settingsOBJ.SetActive(false);
        PlayerPrefs.Save();
        if (CurrentLocationManager.Instance != null)
        {
            Debug.Log("Opened in Match");
            Cursor.lockState = CursorLockMode.Locked;
        }
    }
    
    
}
