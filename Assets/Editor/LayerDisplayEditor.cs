using UnityEditor;
using UnityEngine;

/// <summary>Shows the physics layer name (Layer1..Layer10) at the right edge of each hierarchy row.</summary>
[InitializeOnLoad]
public static class LayerDisplayEditor
{
    static LayerDisplayEditor()
    {
        EditorApplication.hierarchyWindowItemOnGUI += (instanceID, rect) =>
        {
            if (EditorUtility.EntityIdToObject(instanceID) is GameObject obj && obj.layer >= 10)
                GUI.Label(new Rect(rect.xMax - 50, rect.y, 50, rect.height), LayerMask.LayerToName(obj.layer));
        };
    }
}
