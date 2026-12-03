using UnityEngine;
using UnityEngine.UI;

public class MinimapPlayerView : MonoBehaviour
{
    [SerializeField] private Image iconImage;

    private NetworkPlayerObj playerObject;

    private bool subscribed;

    public NetworkPlayerObj PlayerObject =>
        playerObject;

    // ============================================================
    // INITIALIZE
    // ============================================================

    public void Initialize(
        NetworkPlayerObj player,
        MinimapManager minimap)
    {
        Unsubscribe();

        playerObject = player;

        RefreshVisual();

        Subscribe();
    }

    // ============================================================
    // VISUAL
    // ============================================================

    public void RefreshVisual()
    {
        if (playerObject == null)
        {
            return;
        }

        if (playerObject.LinkedPlayerManager == null)
        {
            return;
        }

        // --------------------------------------------------------
        // COLOR
        // --------------------------------------------------------

        Color playerColor =
            playerObject.LinkedPlayerManager
                .playerColor.Value;

        if (iconImage != null)
        {
            iconImage.color = playerColor;
        }

        // --------------------------------------------------------
        // SKIN
        // --------------------------------------------------------

        int skinId =
            playerObject.LinkedPlayerManager
                .skinId.Value;

        ApplySkin(skinId);
    }

    private void ApplySkin(int skinId)
    {
        if (iconImage == null)
            return;

        if (SkinsDatabase.Instance == null)
            return;

        if (SkinsDatabase.Instance.skins == null)
            return;

        if (skinId < 0 ||
            skinId >= SkinsDatabase.Instance.skins.Count)
        {
            Debug.LogWarning(
                $"[Minimap] Invalid skin ID " +
                $"{skinId} for player."
            );

            return;
        }

        Sprite sprite =
            SkinsDatabase.Instance
                .skins[skinId]
                .iconSprite;

        iconImage.sprite = sprite;
    }

    // ============================================================
    // NETWORK VARIABLE EVENTS
    // ============================================================

    private void Subscribe()
    {
        if (subscribed)
            return;

        if (playerObject == null)
            return;

        if (playerObject.LinkedPlayerManager == null)
            return;

        playerObject.LinkedPlayerManager
            .playerColor.OnValueChanged +=
            OnPlayerColorChanged;

        playerObject.LinkedPlayerManager
            .skinId.OnValueChanged +=
            OnPlayerSkinChanged;

        subscribed = true;
    }

    private void Unsubscribe()
    {
        if (!subscribed)
            return;

        if (playerObject == null)
            return;

        if (playerObject.LinkedPlayerManager == null)
            return;

        playerObject.LinkedPlayerManager
            .playerColor.OnValueChanged -=
            OnPlayerColorChanged;

        playerObject.LinkedPlayerManager
            .skinId.OnValueChanged -=
            OnPlayerSkinChanged;

        subscribed = false;
    }

    private void OnDestroy()
    {
        Unsubscribe();
    }

    private void OnPlayerColorChanged(
        Color previous,
        Color current)
    {
        if (iconImage != null)
            iconImage.color = current;
    }

    private void OnPlayerSkinChanged(
        int previous,
        int current)
    {
        ApplySkin(current);
    }

    // ============================================================
    // TRANSFORM
    // ============================================================

    public void SetPosition(Vector2 position)
    {
        RectTransform rect =
            transform as RectTransform;

        if (rect == null)
            return;

        rect.anchoredPosition =
            position;
    }

    public void SetRotation(float angle)
    {
        RectTransform rect =
            transform as RectTransform;

        if (rect == null)
            return;

        rect.localRotation =
            Quaternion.Euler(
                0f,
                0f,
                angle
            );
    }
}