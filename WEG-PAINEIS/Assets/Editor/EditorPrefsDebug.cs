//using UnityEngine;
//using UnityEditor;

//public static class EditorPrefsDebug : EditorWindow
//{
//    [MenuItem("Tools/FMETP Prefs Debug")]
//    static void Open() => GetWindow<EditorPrefsDebug>();

//    string key = "";
//    void OnGUI()
//    {
//        key = EditorGUILayout.TextField("EditorPrefs Key", key);
//        if (GUILayout.Button("Read Value"))
//            Debug.Log(EditorPrefs.GetString(key, "NOT FOUND"));
//    }
//}
