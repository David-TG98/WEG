using System.Collections.Generic;
using UnityEngine;
using UnityEditor;

namespace TechDemo.EletricPanel
{

    [CustomEditor(typeof(CableHolderUtility))]
    public class CableHolderUtilityEditor : Editor
    {
        private List<string> foundedCodes = new List<string>();
        private List<string> missingCodes = new List<string>();
        private string searchFilter = "";
        private Vector2 scrollPosition;
        private bool hasValidated = false;
        private CableHolderUtility script;
        private int components;
        private int cables;
        private static float alpha;

        private void OnEnable()
        {
            script = target as CableHolderUtility;

            components = script.GetComponentsInChildren<OriginalComponent>(includeInactive: true).Length;
            cables = script.GetComponentsInChildren<CableSpawner>(includeInactive: true).Length;

            Validate();
        }

        public override void OnInspectorGUI()
        {
            DrawDefaultInspector();

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
            EditorGUILayout.LabelField($"Components: {components} | Wires: {cables}", EditorStyles.miniLabel);
            EditorGUILayout.EndVertical();

            EditorGUI.BeginChangeCheck();
            alpha = EditorGUILayout.Slider(alpha, 0f, 1f);

            if (EditorGUI.EndChangeCheck())
            {
                var c = SO_CableData.I.invisibleMaterial.color;
                c.a = alpha;
                SO_CableData.I.invisibleMaterial.color = c;
            }

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Cable Holder Utilities", EditorStyles.boldLabel);

            Color defaultGUIBackground = GUI.backgroundColor;

            GUIStyle renameButtonStyle = new GUIStyle(GUI.skin.button);
            renameButtonStyle.normal.textColor = new Color(0.3f, 0.6f, 1f);
            renameButtonStyle.fontStyle = FontStyle.Bold;
            renameButtonStyle.fixedHeight = 30;

            if (GUILayout.Button("🔄 Rename All Cable Components", renameButtonStyle))
            {
                RenameAllCableComponents();
            }

            EditorGUILayout.Space(5);

            GUIStyle spawnButtonStyle = new GUIStyle(GUI.skin.button);
            spawnButtonStyle.normal.textColor = new Color(0.2f, 0.8f, 0.2f);
            spawnButtonStyle.fontStyle = FontStyle.Bold;
            spawnButtonStyle.fixedHeight = 30;

            GUI.enabled = Application.isPlaying;
            if (GUILayout.Button("⚡ Spawn All Cables", spawnButtonStyle))
            {
                SpawnAll();
            }
            GUI.enabled = true;

            EditorGUILayout.Space(5);

            GUIStyle validateButtonStyle = new GUIStyle(GUI.skin.button);
            validateButtonStyle.normal.textColor = new Color(1f, 0.6f, 0.2f);
            validateButtonStyle.fontStyle = FontStyle.Bold;
            validateButtonStyle.fixedHeight = 30;

            if (GUILayout.Button("✓ Validate Connections", validateButtonStyle))
            {
                Validate();
            }

            if (hasValidated)
            {
                EditorGUILayout.Space(10);
                EditorGUILayout.LabelField("Validation Results", EditorStyles.boldLabel);

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.LabelField("🔍 Search:", GUILayout.Width(75));
                searchFilter = EditorGUILayout.TextField(searchFilter);
                if (GUILayout.Button("Clear", GUILayout.Width(50)))
                {
                    searchFilter = "";
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.Space(5);

                EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                EditorGUILayout.LabelField($"Found: {foundedCodes.Count} | Missing: {missingCodes.Count}", EditorStyles.miniLabel);
                EditorGUILayout.EndVertical();

                scrollPosition = EditorGUILayout.BeginScrollView(scrollPosition, GUILayout.MaxHeight(300));

                if (foundedCodes.Count > 0)
                {
                    EditorGUILayout.LabelField("✓ Found Codes", EditorStyles.boldLabel);
                    foreach (string code in foundedCodes)
                    {
                        if (string.IsNullOrEmpty(searchFilter) || code.ToLower().Contains(searchFilter.ToLower()))
                        {
                            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                            GUIStyle foundStyle = new GUIStyle(EditorStyles.label);
                            foundStyle.normal.textColor = new Color(0.2f, 0.8f, 0.2f);
                            foundStyle.fontStyle = FontStyle.Bold;
                            EditorGUILayout.LabelField($"✓ {code}", foundStyle);
                            EditorGUILayout.EndVertical();
                        }
                    }
                    EditorGUILayout.Space(10);
                }

                if (missingCodes.Count > 0)
                {
                    EditorGUILayout.LabelField("✗ Missing Codes", EditorStyles.boldLabel);
                    foreach (string code in missingCodes)
                    {
                        if (string.IsNullOrEmpty(searchFilter) || code.ToLower().Contains(searchFilter.ToLower()))
                        {
                            EditorGUILayout.BeginVertical(EditorStyles.helpBox);
                            GUIStyle missingStyle = new GUIStyle(EditorStyles.label);
                            missingStyle.normal.textColor = new Color(1f, 0.3f, 0.3f);
                            missingStyle.fontStyle = FontStyle.Bold;
                            EditorGUILayout.LabelField($"✗ {code}", missingStyle);
                            EditorGUILayout.EndVertical();
                        }
                    }
                }

                EditorGUILayout.EndScrollView();

                EditorGUILayout.Space(5);
                if (GUILayout.Button("Clear Results"))
                {
                    foundedCodes.Clear();
                    missingCodes.Clear();
                    hasValidated = false;
                    searchFilter = "";
                }
            }
        }

        private void RenameAllCableComponents()
        {
            script.RenameAllCableComponents();
        }

        private void SpawnAll()
        {
            script.SpawnAll();
        }

        private void Validate()
        {
            foundedCodes.Clear();
            missingCodes.Clear();

            script.Validate(ref foundedCodes, ref missingCodes);

            hasValidated = true;
        }
    }
}