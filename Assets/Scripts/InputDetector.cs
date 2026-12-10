using UnityEngine;


[RequireComponent(typeof(AudioSource))]
public class InputDetector : MonoBehaviour
{
    private Camera mainCamera;


    private AudioSource audioSource;

    private void Start()
    {
        mainCamera = Camera.main;
        audioSource = GetComponent<AudioSource>();
    }

    private void Update()
    {
        if (Input.GetMouseButtonDown(0))
        {
            DetectScrew(Input.mousePosition);
        }
    }

    private void DetectScrew(Vector2 screenPosition)
    {
        Vector2 rayOrigin = mainCamera.ScreenToWorldPoint(screenPosition);
        RaycastHit2D[] hits = new RaycastHit2D[10];

        int hitCount = Physics2D.RaycastNonAlloc(rayOrigin, Vector2.zero, hits);

        if (hitCount > 0)
        {
            GameObject highestLayerObject = null;
            int highestLayer = -1; 

            foreach (var hit in hits)
            {
                if (hit.collider != null)
                {
                    GameObject clickedObject = hit.collider.gameObject;
                    int objectLayer = clickedObject.layer;

                    if (objectLayer > highestLayer)
                    {
                        highestLayer = objectLayer;
                        highestLayerObject = clickedObject;
                    }
                }
            }

            if (highestLayerObject != null && highestLayerObject.TryGetComponent(out ScrewBody screw))
            {
                HandleScrewClick(screw);
                return;
            }
        }

    }

    private void HandleScrewClick(ScrewBody screw)
    {
        screw.Unscrew();
        if (Settings.Instance.unscrewSFX != null)
            audioSource.PlayOneShot(Settings.Instance.unscrewSFX);
    }
}
