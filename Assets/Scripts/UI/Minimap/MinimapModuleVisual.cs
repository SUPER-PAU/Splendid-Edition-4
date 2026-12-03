using UnityEngine;

public class MinimapModuleVisual : MonoBehaviour
{
    [Header("Minimap")]
    public Sprite sprite;

    [Tooltip("Если включено, размер берётся из BoxCollider модуля.")]
    public bool useColliderSize = true;
    public BoxCollider box;

    [Tooltip("Используется, если BoxCollider отсутствует или useColliderSize выключен.")]
    public Vector2 customSize = new Vector2(100f, 100f);

    public Color color = Color.white;

    [Tooltip("Показывать этот модуль на миникарте.")]
    public bool showOnMinimap = true;
    
    public bool isStartModule = false;
}