using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class MissionUIItem : MonoBehaviour
{
    [SerializeField] private Image icon;
    [SerializeField] private TMP_Text titleText;
    private string _title;

    public string MissionId { get; private set; }

    public void Initialize(
        string missionId,
        string title,
        Sprite sprite,
        int current,
        int required)
    {
        MissionId = missionId;

        icon.sprite = sprite;
        this._title = title;

        UpdateProgress(current, required);
    }

    public void UpdateProgress(int current, int required)
    {
        titleText.text = $"{LocalizationManager.Instance.GetText(GetTitle())}: {current}/{required}";
    }

    private string GetTitle()
    {
        return _title;
    }
    
    public void Complete()
    {
        Destroy(gameObject);
    }
}