using UnityEngine;
using UnityEditor;
using System.IO;

[CustomEditor(typeof(SO_Activity))]
public class Editor_SOActivity : Editor
{
    private SO_Activity script;
    private int currentSelectedBlueprint = 0;
    private GUIStyle buttonStyle;

    private void OnEnable()
    {
        script = (SO_Activity)target;
    }

    public override bool HasPreviewGUI()
    {
        return script.blueprints != null;
    }

    public override void OnPreviewGUI(Rect r, GUIStyle background)
    {
        DrawTexture(r);
        DrawButtons();
    }

    private void DrawTexture(Rect r)
    {
        if (script.blueprints == null)
            return;

        Texture previewTexture = script.blueprints[currentSelectedBlueprint].texture;
        float aspectRatio = (float)previewTexture.width / previewTexture.height;

        float previewWidth = r.width;
        float previewHeight = r.width / aspectRatio;

        if (previewHeight > r.height)
        {
            previewHeight = r.height;
            previewWidth = r.height * aspectRatio;
        }

        Rect centeredRect = new Rect(
            r.x + (r.width - previewWidth) / 2,
            r.y + (r.height - previewHeight) / 2,
            previewWidth,
            previewHeight
        );

        EditorGUI.DrawPreviewTexture(centeredRect, previewTexture, null, ScaleMode.ScaleToFit);
    }

    private void DrawButtons()
    {
        buttonStyle ??= new GUIStyle(GUI.skin.button)
        {
            fontStyle = FontStyle.Bold,
            fontSize = 12,
            alignment = TextAnchor.MiddleCenter,
            fixedHeight = 25,
            margin = new RectOffset(5, 5, 5, 5)
        };

        GUILayout.BeginHorizontal();

        var c = GUI.backgroundColor;
        GUI.backgroundColor = new Color(0.1098039f, 0.3176471f, 0.5568628f, 1);

        if (GUILayout.Button("Previous", buttonStyle))
        {
            currentSelectedBlueprint--;
            if (currentSelectedBlueprint < 0)
                currentSelectedBlueprint = script.blueprints.Length - 1;
        }

        if (GUILayout.Button("Open", buttonStyle))
        {
            OpenInExplorer();
        }

        if (GUILayout.Button("Next", buttonStyle))
        {
            currentSelectedBlueprint++;
            if (currentSelectedBlueprint >= script.blueprints.Length)
                currentSelectedBlueprint = 0;
        }

        GUI.backgroundColor = c;
        GUILayout.EndHorizontal();
    }

    public void OpenInExplorer()
    {
        string assetPath = AssetDatabase.GetAssetPath(script.blueprints[currentSelectedBlueprint]);
        EditorUtility.OpenWithDefaultApp(assetPath);
    }
}