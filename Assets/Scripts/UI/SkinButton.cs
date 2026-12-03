using UnityEngine;
using UnityEngine.UI;

public class SkinButton : MonoBehaviour
{
    public int skinId;
    public GameObject bgImage;
    public Image frontImage;
    public Button button;
    public LobbyUI lobbyUI;

    void Start()
    {
        bgImage.SetActive(false);
        
        UpdateFrontImage();
        
        if (button == null) button = GetComponentInChildren<Button>();
        if (lobbyUI == null) lobbyUI = GetComponentInParent<LobbyUI>();
        button.onClick.AddListener(OnButtonClick);
        
        if (skinId == 0)
        {
            OnButtonClick();
        }
    }

    public void UpdateFrontImage()
    {
        if (SaveDatabase.playerData.unlockedSuits.Contains(skinId))
        {
            frontImage.color = Color.white;
            GetComponent<Image>().color = Color.white;
        }
        else
        {
            frontImage.color = Color.gray;
            GetComponent<Image>().color = Color.gray;
        }
    }
    
    void OnButtonClick()
    {
        lobbyUI.OnSkinButtonSelected(bgImage, skinId);
        UISoundsManager.Instance.PlayButtonSound();
        // PlayerManager.Local.SetPlayerColor(color);
    }
    
    
}