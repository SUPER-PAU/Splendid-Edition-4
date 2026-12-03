using UnityEngine;
using UnityEngine.UI;

public class ColorButton : MonoBehaviour
{
    public Color color;
    public GameObject bgImage;
    public Image frontImage;
    public Button button;
    public LobbyUI lobbyUI;

    void Start()
    {
        bgImage.SetActive(false);
        frontImage.color = color;
        if (button == null) button = GetComponentInChildren<Button>();
        if (lobbyUI == null) lobbyUI = GetComponentInParent<LobbyUI>();
        button.onClick.AddListener(OnButtonClick);
    }

    void OnButtonClick()
    {
        lobbyUI.OnColorButtonSelected(bgImage, color);
        
        // PlayerManager.Local.SetPlayerColor(color);
    }
}