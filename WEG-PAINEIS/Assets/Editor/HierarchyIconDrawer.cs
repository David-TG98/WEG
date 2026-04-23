using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public class HierarchyIconDrawer
{
    private static Dictionary<string, Texture2D> _iconCache = new Dictionary<string, Texture2D>();

    static HierarchyIconDrawer()
    {
        EditorApplication.hierarchyWindowItemOnGUI += DrawHierarchyIcon;
    }

    static void DrawHierarchyIcon(int instanceID, Rect selectionRect)
    {
        var obj = EditorUtility.InstanceIDToObject(instanceID) as GameObject;
        if (obj == null) return;

        var component = obj.GetComponent<IIconDraw>();
        if (component == null) return;

        if (component.HasIcon == false)
            return;

        if (_iconCache.ContainsKey(component.IconName) == false)
        {
            var iconPath = $"Assets/Editor/Resources/{component.IconName}.png";
            _iconCache .Add(component.IconName, AssetDatabase.LoadAssetAtPath<Texture2D>(iconPath));
        }

        if (_iconCache != null)
        {
            var iconRect = new Rect(
                selectionRect.x,// + selectionRect.width - 16,
                selectionRect.y,
                16,
                16
            );
            EditorGUI.DrawTextureTransparent(iconRect, _iconCache[component.IconName]);

            var iconRect2 = new Rect(
                selectionRect.x + selectionRect.width - 16,
                selectionRect.y,
                16,
                16
            );
            EditorGUI.DrawTextureTransparent(iconRect2, _iconCache[component.IconName]);
        }
    }
}