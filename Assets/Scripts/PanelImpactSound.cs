using UnityEngine;

internal sealed class PanelImpactSound : MonoBehaviour
{
    private InputDetector inputDetector;

    internal void Initialize(InputDetector detector)
    {
        inputDetector = detector;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (inputDetector != null)
            inputDetector.PlayPanelImpact(collision.relativeVelocity.magnitude,
                hitPanel: collision.collider.GetComponent<PanelImpactSound>() != null);
    }
}
