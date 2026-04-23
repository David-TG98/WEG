using System.Collections.Generic;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace Components.Panels
{
	public class PanelBehaviour : MonoBehaviour
	{
		[SerializeField] private PanelScriptableObject _panelScriptableObject;
		public PanelScriptableObject PanelScriptableObject => _panelScriptableObject;
		[HideInInspector] public List<Transform> initialLinePosition;

	}

	#if UNITY_EDITOR
	[CustomEditor(typeof(PanelBehaviour))]
	public class PanelBehaviourCustomEditor : Editor
	{
		private PanelScriptableObject previousSO;

		public override void OnInspectorGUI()
		{
			base.OnInspectorGUI();
			PanelBehaviour panelBehaviour = (PanelBehaviour)target;
			//Debug.Log(panelBehaviour);
			previousSO = panelBehaviour.PanelScriptableObject;
			//Debug.Log(panelBehaviour.PanelScriptableObject);
			if (panelBehaviour.PanelScriptableObject == null)
				return;
			if (panelBehaviour.PanelScriptableObject != previousSO || panelBehaviour.initialLinePosition == null || (panelBehaviour.initialLinePosition.Count == 0 && panelBehaviour.PanelScriptableObject.LinesConfiguration.Count > 0))
			{
				panelBehaviour.initialLinePosition = new List<Transform>();
				for (int i = 0; i < panelBehaviour.PanelScriptableObject.LinesConfiguration.Count; i++)
				{
					//GameObject line = new GameObject($"Line {i + 1}");
					//line.transform.SetParent(panelBehaviour.transform);
					//line.transform.localPosition = new Vector3(0, -panelBehaviour.PanelScriptableObject.LinesConfiguration[i].rowQuantity * 0.5f, 0);
					panelBehaviour.initialLinePosition.Add(null);
					//panelBehaviour.initialLinePosition.Add(line.transform);
				}
				EditorUtility.SetDirty(panelBehaviour);
			}

			EditorGUI.BeginChangeCheck();
			for (int y = 0; y < panelBehaviour.initialLinePosition.Count; y++)
			{
				EditorGUILayout.BeginHorizontal();
				EditorGUILayout.LabelField($"Line Position {y + 1}", GUILayout.MaxWidth(100));
				panelBehaviour.initialLinePosition[y] = (Transform)EditorGUILayout.ObjectField(panelBehaviour.initialLinePosition[y], typeof(Transform), true);
				EditorGUILayout.EndHorizontal();
			}
			if (EditorGUI.EndChangeCheck())
				EditorUtility.SetDirty(panelBehaviour);
		}
	}
	#endif
}