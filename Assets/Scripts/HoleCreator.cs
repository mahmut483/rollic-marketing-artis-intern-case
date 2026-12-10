using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class HoleCreator : MonoBehaviour
{
    public GameObject holePrefab;

    private GameObject[] panels;
    private void Start()
    {
        AddColliderToPanel();
        SpawnHoles();
        RefreshCollider();
    }
    private void AddColliderToPanel()
    {
        panels = GameObject.FindGameObjectsWithTag("Panel");

        foreach (GameObject panel in panels)
        {
            panel.AddComponent<BoxCollider2D>();
        }

    }
    private void SpawnHoles()
    {
        GameObject[] screws = GameObject.FindGameObjectsWithTag("Screw");

        foreach (var screw in screws)
        {
            Transform screwTransform = screw.transform;


            RaycastHit2D[] allHit =
                Physics2D.CircleCastAll(screwTransform.position, 0.5f, Vector2.zero);


            foreach (RaycastHit2D raycastHit in allHit)
            {
                GameObject hitObject = raycastHit.collider.gameObject;

                if (!hitObject.CompareTag("Panel"))
                    continue;
                if(hitObject.layer != screw.layer)
                    continue;
                
                GameObject hole = Instantiate(holePrefab);

                hole.transform.position = screw.transform.position;
                hole.transform.localScale = screwTransform.localScale * 0.5f;
                hole.transform.SetParent(hitObject.transform);

                int panelLayer = hitObject.GetComponent<SpriteRenderer>().sortingOrder;

                hole.GetComponentInChildren<SpriteRenderer>().sortingOrder = panelLayer;
                hole.GetComponentInChildren<SpriteMask>().frontSortingOrder = panelLayer;
            }
        }
    }
    private void RefreshCollider()
    {
        if (panels.Length == 0)
            return;

        foreach (GameObject panel in panels)
        {
            panel.GetComponent<BoxCollider2D>().enabled = false;

            PolygonCollider2D polygonCollider = panel.AddComponent<PolygonCollider2D>();
            polygonCollider.pathCount = 0;

            Sprite baseSprite = panel.GetComponent<SpriteRenderer>().sprite;
            int basePathCount = baseSprite.GetPhysicsShapeCount();
            polygonCollider.pathCount = basePathCount;

            for (int i = 0; i < basePathCount; i++)
            {
                List<Vector2> points = new List<Vector2>();
                baseSprite.GetPhysicsShape(i, points);
                polygonCollider.SetPath(i, points.ToArray());
            }

            Hole[] childHoles = panel.GetComponentsInChildren<Hole>(true);
            polygonCollider.pathCount = childHoles.Length + basePathCount;

            for (int i = 0; i < childHoles.Length; i++)
            {
                Hole hole = childHoles[i];
                Vector2[] bounds = hole.GetBounds();
                Vector2[] inverseBound = new Vector2[bounds.Length];

                for (int index = 0; index < bounds.Length; index++)
                {
                    inverseBound[index] = panel.transform.InverseTransformPoint(bounds[index]);
                }

                polygonCollider.SetPath(i + basePathCount, SortPointsClockwise(inverseBound));
            }
        }

    }
    private static Vector2[] SortPointsClockwise(Vector2[] points)
    {
        Vector2 center = Vector2.zero;

        foreach (Vector2 point in points)
        {
            center += point;
        }

        center /= points.Length;

        Array.Sort(points, (a, b) =>
        {
            float angleA = Mathf.Atan2(a.y - center.y, a.x - center.x);
            float angleB = Mathf.Atan2(b.y - center.y, b.x - center.x);
            return angleA.CompareTo(angleB);
        });

        return points;
    }
}
