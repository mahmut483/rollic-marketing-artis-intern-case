using UnityEngine;

/// <summary>A trigger below the view: a loose panel that falls into it is destroyed.</summary>
internal sealed class KillZone : MonoBehaviour
{
    private const float Height = 4f;

    /// <param name="margin">How far below the view the zone starts, so a panel is out of sight when it goes.</param>
    internal static void Create(Transform parent, Camera camera, float margin)
    {
        var zone = new GameObject("Kill Zone").AddComponent<KillZone>();
        zone.transform.SetParent(parent, false);
        float halfHeight = camera.orthographicSize;
        Vector3 center = camera.transform.position;
        zone.transform.position = new Vector3(center.x, center.y - halfHeight - margin - Height / 2f, parent.position.z);

        var box = zone.gameObject.AddComponent<BoxCollider2D>();
        box.isTrigger = true;
        box.size = new Vector2(halfHeight * camera.aspect * 6f, Height);
        // A panel only touches its own layer and the screws; outrank that filter so it reaches every panel.
        box.layerOverridePriority = 2;
        box.includeLayers = ~0;
        box.excludeLayers = 0;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        var panel = other.GetComponentInParent<Panel>();
        if (panel != null && !panel.IsMounted)
            Destroy(panel.gameObject);
    }
}
