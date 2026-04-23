using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TechDemo.EletricPanel
{

    public class EditorWindow_GridComponents : EditorWindow
    {
        // Window settings
        private const float MIN_WIDTH = 400f;
        private const float MIN_HEIGHT = 300f;

        //Statics
        private static GameObject holder;
        private static readonly Dictionary<Transform, (Transform parent, Vector3 localPosition)> savedPositions = new();

        //Variables
        private static int lines = 20; // Number of components per row
        private static Vector2 spacing = new Vector2(.5f, .5f);
        private static Vector3 offset = Vector3.up * 8;

        [MenuItem("Window/GridComponents")]
        public static void ShowWindow()
        {
            EditorWindow_GridComponents window = GetWindow<EditorWindow_GridComponents>("Grid components");
            window.minSize = new Vector2(MIN_WIDTH, MIN_HEIGHT);
            window.Show();
        }

        private void OnDisable()
        {
            ReturnComponentsToOriginalPosition();
        }

        private void OnGUI()
        {
            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Grid Settings", EditorStyles.boldLabel);

            EditorGUI.BeginChangeCheck();

            lines = EditorGUILayout.IntField("Components Per Row", lines);
            lines = Mathf.Max(1, lines); // Ensure at least 1 component per row

            spacing = EditorGUILayout.Vector2Field("Spacing", spacing);
            offset = EditorGUILayout.Vector3Field("Offset", offset);

            if (EditorGUI.EndChangeCheck())
            {
                if (holder != null)
                {
                    UpdateComponentsPosition();
                }
            }

            EditorGUILayout.Space(10);

            // Display info
            if (holder != null)
            {
                EditorGUILayout.HelpBox($"Grid active with {savedPositions.Count} components arranged in rows of {lines}", MessageType.Info);
            }

            EditorGUILayout.Space(5);
            EditorGUILayout.BeginHorizontal();

            if (holder != null)
                GUI.enabled = false;

            if (GUILayout.Button("Set to Grid"))
            {
                SaveComponentPositions();
            }

            GUI.enabled = holder != null;

            if (GUILayout.Button("Return to Original Position"))
            {
                ReturnComponentsToOriginalPosition();
            }

            GUI.enabled = true;
            EditorGUILayout.EndHorizontal();
        }

        private void SaveComponentPositions()
        {
            holder = new GameObject() { name = "(TEMP) Components Holder" };
            savedPositions.Clear();

            //GameObject[] components = Selection.gameObjects;
            var components = GameObject.FindObjectsByType<OriginalComponent>(FindObjectsInactive.Include, FindObjectsSortMode.InstanceID);
            int iterations = 0;

            for (int i = 0; i < components.Length; i++)
            {
                //if (components[i].TryGetComponent(out MeshRenderer meshRenderer) == false)
                //    continue;

                var c = components[i];

                savedPositions.Add(c.transform, (c.transform.parent, c.transform.localPosition));

                c.transform.SetParent(holder.transform);
                c.transform.position = GetGridPosition();
            }

            Vector3 GetGridPosition()
            {
                int row = iterations / lines;
                int col = iterations % lines;

                iterations++;

                return offset + new Vector3(
                    col * spacing.x / 100,  // X: column
                    -row * spacing.y / 100, // Y: row (negative to go down)
                    0f              // Z: keep flat
                );
            }

            Debug.Log($"Arranged {components.Length} components in a grid ({lines} per row)");
        }

        private void ReturnComponentsToOriginalPosition()
        {
            foreach (var c in savedPositions)
            {
                if (c.Key != null)
                {
                    c.Key.transform.SetParent(c.Value.parent);
                    c.Key.transform.localPosition = c.Value.localPosition;
                }
            }

            if (holder != null)
            {
                DestroyImmediate(holder);
                holder = null;
            }

            savedPositions.Clear();
        }

        private void UpdateComponentsPosition()
        {
            int i = 0;
            foreach (var c in savedPositions)
            {
                if (c.Key != null)
                {
                    int row = i / lines;
                    int col = i % lines;

                    Vector3 gridPosition = offset + new Vector3(
                        col * spacing.x / 100,
                        -row * spacing.y / 100,
                        0f
                    );

                    c.Key.transform.position = gridPosition;
                }
                i++;
            }
        }
    }
}