using UnityEngine;

/// <summary>Puts a panel or screw, and its children, on a physics layer and a sorting order, and tints its sprites.</summary>
public class LayerSelect : MonoBehaviour
{
    [Header("Layer Order")]
    public Layers layer;

    [Header("Colors")]
    public Color currentColor = Color.green;

    private void Start() => Apply();

    // Applied again whenever the layer or color changes in the inspector.
    private void OnValidate() => Apply();

    private void Apply()
    {
        int order = (int)layer * 10 + (CompareTag("Screw") ? 1 : 0);
        foreach (var sprite in GetComponentsInChildren<SpriteRenderer>())
        {
            sprite.sortingOrder = order;
            sprite.color = currentColor;
        }

        gameObject.layer = (int)layer + 10;
        foreach (Transform child in transform)
            child.gameObject.layer = (int)layer + 10;
    }
}

public enum Layers
{
    Layer1 = 1,
    Layer2 = 2,
    Layer3 = 3,
    Layer4 = 4,
    Layer5 = 5,
    Layer6 = 6,
    Layer7 = 7,
    Layer8 = 8,
    Layer9 = 9,
    Layer10
}
