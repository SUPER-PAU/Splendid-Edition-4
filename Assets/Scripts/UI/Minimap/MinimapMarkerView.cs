using UnityEngine;
using UnityEngine.UI;

public class MinimapMarkerView : MonoBehaviour
{
    [SerializeField] private Image image;

    public string MarkerId { get; private set; }
    public MinimapMarkerType MarkerType { get; private set; }

    private void Awake()
    {
        if (image == null)
            image = GetComponent<Image>();
    }

    public void Setup(
        string markerId,
        MinimapMarkerType markerType,
        Sprite sprite)
    {
        MarkerId = markerId;
        MarkerType = markerType;

        if (image != null)
            image.sprite = sprite;
    }
}