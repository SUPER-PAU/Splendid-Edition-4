using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MinimapModuleView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Image moduleImage;
    [SerializeField] private RectTransform markerRoot;
    [SerializeField] private Color moduleColor;
    [SerializeField] private CanvasGroup canvasGroup;
    
    private ModuleData moduleData;
    private MinimapManager minimapManager;

    private readonly Dictionary<string, MinimapMarkerView> markers = new();

    public ModuleData ModuleData => moduleData;
    
    private bool isRevealed;

    public bool IsRevealed => isRevealed;

    private void Awake()
    {
        if (moduleImage == null)
            moduleImage = GetComponent<Image>();

        if (markerRoot == null)
            markerRoot = transform as RectTransform;

        if (canvasGroup == null)
            canvasGroup = GetComponentInChildren<CanvasGroup>();
    }

    public void Initialize(
        ModuleData module,
        MinimapManager manager)
    {
        moduleData = module;
        minimapManager = manager;

        ApplyVisual();
    }

    private void ApplyVisual()
    {
        if (moduleData == null)
            return;

        MinimapModuleVisual visual =
            moduleData.GetComponent<MinimapModuleVisual>();

        if (visual != null)
        {
            if (moduleImage != null)
            {
                moduleImage.sprite = visual.sprite;
                moduleImage.color = moduleColor;
            }

            if (!visual.showOnMinimap)
                gameObject.SetActive(false);

            return;
        }

        // Если MinimapModuleVisual не добавлен,
        // используем стандартное отображение.
        if (moduleImage != null)
            moduleImage.color = Color.white;
    }

    public void SetSize(Vector2 size)
    {
        RectTransform rect = transform as RectTransform;

        if (rect != null)
            rect.sizeDelta = size;
    }
    
    public void SetRevealed(bool revealed)
    {
        isRevealed = revealed;

        if (canvasGroup != null)
            canvasGroup.alpha = revealed ? 1f : 0f;
    }
    
    public void Reveal()
    {
        if (isRevealed)
            return;

        isRevealed = true;

        if (markerRoot != null)
            markerRoot.gameObject.SetActive(true);

        StartCoroutine(RevealAnimation());
    }
    
    private IEnumerator RevealAnimation()
    {
        if (canvasGroup == null)
            yield break;

        float duration = 0.25f;
        float time = 0f;

        canvasGroup.alpha = 0f;

        while (time < duration)
        {
            time += Time.deltaTime;

            float t = Mathf.SmoothStep(
                0f,
                1f,
                time / duration
            );

            canvasGroup.alpha = t;

            yield return null;
        }

        canvasGroup.alpha = 1f;
    }

    public void SetMarker(
        string markerId,
        MinimapMarkerType markerType,
        MinimapManager.MarkerDefinition md)
    {
        if (string.IsNullOrEmpty(markerId))
            markerId = markerType.ToString();

        // Если маркер с таким ID уже есть — обновляем его.
        if (markers.TryGetValue(markerId, out MinimapMarkerView existing))
        {
            existing.Setup(markerId, markerType, md.sprite);
            existing.gameObject.GetComponentInChildren<MinimapMarkerPulse>().Setup(md.color, md.maxPulseScale);
            return;
        }

        if (minimapManager == null)
            return;

        GameObject prefab = minimapManager.MarkerPrefab;

        if (prefab == null)
        {
            Debug.LogError("[Minimap] Marker prefab is not assigned.");
            return;
        }
        
        GameObject markerObject =
            Instantiate(prefab, markerRoot);

        markerObject.name = $"Marker_{markerId}";

        MinimapMarkerView marker =
            markerObject.GetComponent<MinimapMarkerView>();

        if (marker == null)
        {
            Debug.LogError(
                "[Minimap] Marker prefab doesn't contain MinimapMarkerView."
            );

            Destroy(markerObject);
            return;
        }

        marker.Setup(markerId, markerType, md.sprite);
        marker.gameObject.GetComponentInChildren<MinimapMarkerPulse>().Setup(md.color, md.maxPulseScale);

        markers.Add(markerId, marker);

        UpdateMarkerPositions();
    }

    public void RemoveMarker(string markerId)
    {
        if (!markers.TryGetValue(markerId, out MinimapMarkerView marker))
            return;

        if (marker != null)
            Destroy(marker.gameObject);

        markers.Remove(markerId);
    }

    public void RemoveAllMarkers()
    {
        foreach (var marker in markers.Values)
        {
            if (marker != null)
                Destroy(marker.gameObject);
        }

        markers.Clear();
    }

    public void UpdateMarkerPositions()
    {
        int count = markers.Count;

        if (count == 0)
            return;

        int index = 0;

        foreach (var marker in markers.Values)
        {
            if (marker == null)
                continue;

            RectTransform rect =
                marker.transform as RectTransform;

            if (rect == null)
                continue;

            if (count == 1)
            {
                rect.anchoredPosition = Vector2.zero;
            }
            else
            {
                // Несколько маркеров располагаем вокруг центра.
                float angle =
                    index * Mathf.PI * 2f / count;

                float radius = 25f;

                rect.anchoredPosition =
                    new Vector2(
                        Mathf.Cos(angle) * radius,
                        Mathf.Sin(angle) * radius
                    );
            }

            index++;
        }
    }

    public void UpdateMarkerRotation(float cameraYaw)
    {
        if (markers.Count == 0)
            return;

        float moduleRotation =
            MinimapManager.Instance
                .GetModuleUIRotation(moduleData);

        foreach (var marker in markers.Values)
        {
            if (marker == null)
                continue;

            RectTransform rect =
                marker.transform as RectTransform;

            if (rect == null)
                continue;

            /*
             * MapRoot:
             *      +cameraYaw
             *
             * Module:
             *      moduleRotation
             *
             * Нужно компенсировать оба.
             */
            rect.localRotation =
                Quaternion.Euler(
                    0f,
                    0f,
                    -cameraYaw - moduleRotation
                );
        }
    }
}