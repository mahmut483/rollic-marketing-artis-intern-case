using System.Collections.Generic;
using System.Linq;
using UnityEngine;

[ExecuteAlways]
public class LayerSelect : MonoBehaviour
{
    [Header("Layer Order")]
    public Layers layer;

    [Header("Colors")]
    public Color currentColor = Color.green;

    private List<SpriteRenderer> allSprites = new List<SpriteRenderer>();
    private Layers previousLayer;
    private Color previousColor;

    private void Start()
    {
        SetLayerOrderAndColor();
        previousLayer = layer;
        previousColor = currentColor;
    }

    private void Update()
    {
        if (layer != previousLayer || currentColor != previousColor)
        {
            SetLayerOrderAndColor();
            previousLayer = layer;
            previousColor = currentColor;
        }
    }

    private void SetLayerOrderAndColor()
    {
        if (allSprites.Count == 0)
            allSprites = GetComponentsInChildren<SpriteRenderer>().ToList();

        foreach (var sprite in allSprites)
        {
            if (transform.CompareTag("Screw"))
            {
                sprite.sortingOrder = (int)layer * 10 + 1;
            }
            else
            {
                sprite.sortingOrder = (int)layer * 10;
            }
            sprite.color = currentColor;
        }

        transform.gameObject.layer = (int)layer + 10;
        foreach (Transform child in transform)
        {
            child.gameObject.layer = (int)layer + 10;
        }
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
