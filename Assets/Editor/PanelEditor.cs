using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(Panel))]
public class PanelProviderEditor : Editor
{
    public override void OnInspectorGUI()
    {
        GUILayout.Space(10);

        EditorGUILayout.LabelField("Panel Shape", EditorStyles.boldLabel);

        Panel panel = (Panel)target;

        Sprite newShape = (Sprite)EditorGUILayout.ObjectField("Shape", panel.shape, typeof(Sprite), false);

        if (newShape != panel.shape)
        {
            panel.shape = newShape;

            SpriteRenderer spriteRenderer = panel.GetComponentInChildren<SpriteRenderer>();
            if (spriteRenderer != null)
            {
                spriteRenderer.sprite = newShape;

                EditorUtility.SetDirty(panel);
            }
        }

        GUILayout.Space(5);

        SerializedProperty property = serializedObject.GetIterator();
        property.NextVisible(true); 
        while (property.NextVisible(false))
        {
            EditorGUILayout.PropertyField(property, true);
        }

        serializedObject.ApplyModifiedProperties();
    }
}
