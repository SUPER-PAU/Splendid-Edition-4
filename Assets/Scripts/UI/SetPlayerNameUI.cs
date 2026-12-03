using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SetPlayerNameUI : MonoBehaviour
{
    [SerializeField] private TMP_InputField playerNameInput;
    [SerializeField] private Button saveButton;
    [SerializeField] private GameObject startPanel;

    void Start()
    {
        saveButton.onClick.AddListener(() =>
        {
            if (playerNameInput.text != "")
            {
                SaveDatabase.CreateSave(playerNameInput.text);
                startPanel.SetActive(true);
                gameObject.SetActive(false);
            }
        });
    }
}
