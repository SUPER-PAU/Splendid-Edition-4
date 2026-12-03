using UnityEngine;

public static class LayerUtils
{
    /// <summary>
    /// Меняет слой объекта и всех его дочерних объектов рекурсивно
    /// </summary>
    /// <param name="obj">Корневой объект</param>
    /// <param name="layer">Имя слоя</param>
    public static void SetLayerRecursively(GameObject obj, string layer)
    {
        int layerIndex = LayerMask.NameToLayer(layer);
        if (layerIndex == -1)
        {
            Debug.LogWarning($"Слой {layer} не найден!");
            return;
        }
        SetLayerRecursively(obj, layerIndex);
    }

    private static void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;
        foreach (Transform child in obj.transform)
        {
            SetLayerRecursively(child.gameObject, layer);
        }
    }
}