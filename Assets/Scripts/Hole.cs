using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Hole : MonoBehaviour
{
    public int pointCount;
    public float radius;

    public Vector2[] GetBounds() => GetBoundsArray();

    private Vector2[] GetBoundsArray()
    {
        Vector2[] originalVertices = CircleVertexPositions(pointCount, radius);
        Transform spriteTransform = transform;
        
        Vector2[] transformedVertices = new Vector2[originalVertices.Length];
        Vector2[] bounds = new Vector2[originalVertices.Length];
        for (int i = 0; i < originalVertices.Length; i++)
        {
            transformedVertices[i] = spriteTransform.TransformPoint(originalVertices[i]);
            bounds[i]=(transformedVertices[i]);
        }
        
        return bounds;
    }
    
    public static Vector2[] CircleVertexPositions(int pointCount, float radius)
    {
        Vector2[] result = new Vector2[pointCount];
        float angle = Mathf.Deg2Rad * 360 / pointCount;
        for (int i = 0; i < pointCount; i++)
        {
            float x = Mathf.Cos(angle * i) * radius;
            float y = Mathf.Sin(angle * i) * radius;
            result[i] = new Vector2(x, y);
        }

        return result;
    }
}