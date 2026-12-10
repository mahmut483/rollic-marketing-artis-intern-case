using UnityEngine;
using UnityEditor;

[InitializeOnLoad]
public static class LayerDisplayEditor
{
    static LayerDisplayEditor()
    {
        EditorApplication.hierarchyWindowItemOnGUI += OnHierarchyWindowItemOnGUI;
    }

    private static void OnHierarchyWindowItemOnGUI(int instanceID, Rect selectionRect)
    {
        GameObject obj = EditorUtility.InstanceIDToObject(instanceID) as GameObject;

        if (obj != null)
        {
            if(obj.layer < 10)
                return;
            string layerName = LayerMask.LayerToName(obj.layer);

            Rect r = new Rect(selectionRect.x + selectionRect.width - 50, selectionRect.y, 50, selectionRect.height);
            
            GUI.Label(r, layerName);
        }
    }
}
