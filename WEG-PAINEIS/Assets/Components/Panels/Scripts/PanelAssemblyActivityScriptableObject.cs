using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Components.Panels
{
	[CreateAssetMenu(fileName = "Activity_ScriptableObject", menuName = "ScriptableObjects/Activity")]
	public partial class PanelAssemblyActivityScriptableObject : ScriptableObject
	{
		public Sprite thumbnail;
		public PanelScriptableObject panel;
		/*[HideInInspector] */public List<Connection> connections;

		//public Dictionary<Guid, PartAndPosition> partsAndPositions = new();

		public void SetCoordinate(Coordinate coordinate)
		{
			//partsAndPositions.Add(Guid.NewGuid(), new(part, position));
		}

		public void DeleteCoordinate(Coordinate coordinate)
		{
			//partsAndPositions.Remove(partGuid);
		}
	}

	[Serializable]
	public class Connection
	{
		public Coordinate coordinate;
		public string partName;
	}

	[Serializable]
	public class Coordinate
	{
		public int line;
		public int row;

		public Coordinate(int line, int row)
		{
			this.line = line;
			this.row = row;
		}
	}

#if UNITY_EDITOR
	[CustomEditor(typeof(PanelAssemblyActivityScriptableObject))]
	public class PanelAssemblyActivityEditor : Editor
	{
		public static PanelAssemblyActivityEditor Instance;
		public string cursorText;
		public GUIStyle partTextStyle;
		public Coordinate selectedCoordinate;

		private PanelAssemblyActivityScriptableObject scriptableObject;
		private Texture2D buttonTexture;
		private Texture2D idkITexture;
		private Texture2D idkIITexture;
		private Texture2D idkIIITexture;
		private Texture2D idkIVTexture;
		private Texture2D airOutletTexture;
		private Texture2D panelDoorTexture;
		private Texture2D emptyButtonTexture;
		private Texture2D rowTexture;
		private Texture2D pointTexture;


		private GUIStyle buttonStyle;
		private Vector2 defaultRectPos;

		private PartType currentSelectedPart = PartType.None;
		private PartTypeWithCode partTypeWithCode;
		private string currentCode;
		private CodeWindow codeWindow;
		private LineConfigurationWindow lineConfigurationWindow;
		private bool drawInSpot = false;
		private bool insert = false;

		private Vector2 scrollPosition = Vector2.zero;

		private void OnEnable()
		{
			Instance = this;

			scriptableObject = target as PanelAssemblyActivityScriptableObject;
			if (scriptableObject != null && scriptableObject.panel != null && scriptableObject.panel.LinesConfiguration.Count > 0)
			{
				UpdateRows();
			}
			buttonTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/EditorResources/Icon_Button.png");
			rowTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/EditorResources/Icon_Canaleta.png");
			idkITexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/EditorResources/IDK01.png");
			idkIITexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/EditorResources/IDK02.png");
			idkIIITexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/EditorResources/IDK03.png");
			idkIVTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/EditorResources/IDK04.png");
			pointTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/EditorResources/Point.png");
			panelDoorTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/EditorResources/PanelDoor.png");
			airOutletTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/EditorResources/AirOutlet.png");
			emptyButtonTexture = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Editor/EditorResources/EmptyButton.png");
		}

		private void UpdateRows()
		{
			for (int i = 0; i < scriptableObject.panel.LinesConfiguration.Count; i++)
			{
				if (scriptableObject.panel.LinesConfiguration[i].parts.Count > scriptableObject.panel.RowQuantity)
				{
					for (int j = scriptableObject.panel.LinesConfiguration[i].parts.Count - 1; j > scriptableObject.panel.RowQuantity; j--)
					{
						scriptableObject.panel.LinesConfiguration[i].parts.Add(new("", PartType.None));
					}
				}
				else if (scriptableObject.panel.LinesConfiguration[i].parts.Count < scriptableObject.panel.RowQuantity)
				{
					for (int j = scriptableObject.panel.LinesConfiguration[i].parts.Count; j < scriptableObject.panel.RowQuantity; j++)
					{
						scriptableObject.panel.LinesConfiguration[i].parts.Add(new("", PartType.None));
					}
				}
			}
		}

		private void SetTextStyle(SO_EditorResources soer)
		{
			partTextStyle = new(GUI.skin.label);
			partTextStyle.normal.textColor = soer.fontColor;
			partTextStyle.fontSize = soer.fontSize;
			partTextStyle.alignment = soer.alignment;
			partTextStyle.fontStyle = FontStyle.Bold;
		}

		private void SetButtonStyle()
		{
			buttonStyle = new GUIStyle(GUI.skin.button);
			buttonStyle.normal.background = null;
			buttonStyle.hover.background = null;
			buttonStyle.active.background = null;
			buttonStyle.border = new RectOffset(0, 0, 0, 0);
			buttonStyle.padding = new RectOffset(0, 0, 0, 0);
			buttonStyle.margin = new RectOffset(0, 0, 0, 0);
		}

		public override void OnInspectorGUI()
		{
			SO_EditorResources soer = SO_EditorResources.I;
			if (partTextStyle == null)
				SetTextStyle(soer);
			base.OnInspectorGUI();
			if (scriptableObject == null || scriptableObject.panel == null)
			{
				EditorGUILayout.HelpBox("Please assign a Panel Scriptable Object to this Activity.", MessageType.Warning);
				return;
			}

			if (scriptableObject.panel.LinesConfiguration.Where(lc => lc.parts.Count != scriptableObject.panel.RowQuantity).Count() > 0)
				UpdateRows();

			if (buttonStyle == null)
				SetButtonStyle();

			int cols = scriptableObject.panel.RowQuantity;
			int rows = scriptableObject.panel.LinesConfiguration.Count;
			int size = soer.buttonSize;

			defaultRectPos = EditorGUILayout.GetControlRect().position;
			Event currentEvent = Event.current;
			GUILayoutUtility.GetRect(cols * size + (cols - 1) * soer.buttonSpacing.x, rows * size + (rows - 1) * soer.buttonSpacing.y + soer.buttonOffset.y);
			Rect rect = new();

			for (int i = 0; i < 3; i++)
			{
				rect.position = defaultRectPos + new Vector2(soer.partDispenserpositionOffset.x + (i * soer.minDistanceBetweenParts.x) + (i * size), soer.partDispenserpositionOffset.y);
				rect.size = new Vector2(size, size);
				if (i < 3)
					DrawFirstTexture(rect, currentEvent, soer, i);
				//else if (i == 3)
				//	DrawAirOutlet(rect, currentEvent, soer, i);
			}

			defaultRectPos += soer.buttonOffset;

			for (int i = 0; i < rows; i++)
			{
				rect.position = soer.back_offset + (soer.spaceBetweenRows * i) + new Vector2(0, defaultRectPos.y);
				rect.size = new Vector2(500, 50);
				GUI.DrawTexture(rect, rowTexture);
				insert = false;
				if (currentEvent.type == EventType.MouseUp && rect.Contains(currentEvent.mousePosition) && currentSelectedPart != PartType.None)
				{
					if (currentEvent.button == 0)
					{
						if (codeWindow != null && !codeWindow.hasClosed)
							EditorUtility.DisplayDialog("No code", "Please, fill a code before continuing", "OK");
						else
							insert = true;
					}
				}
				drawInSpot = false;
				if (currentSelectedPart != PartType.None && rect.Contains(currentEvent.mousePosition))
				{
					drawInSpot = true;
				}

				for (int j = 0; j < cols; j++)
				{
					DrawLines(rect, size, soer, currentEvent, i, j);
				}
			}

			GUILayout.BeginVertical(GUILayout.Height(Screen.height / 3.25f));
			scrollPosition = GUILayout.BeginScrollView(scrollPosition);
			for (int i = 0; i < 1; i++)
			{
				rect.position = defaultRectPos + new Vector2(soer.secondPartDispenserpositionOffset.x + (i * soer.secondMinDistanceBetweenParts.x) + (i * size), soer.secondPartDispenserpositionOffset.y);
				rect.size = new Vector2(size, size);
				if (i < 3)
					DrawAirOutlet(rect, currentEvent, soer);
				//else if (i == 3)
				//	DrawAirOutlet(rect, currentEvent, soer, i);
			}
			rect.position += defaultRectPos / 2;
			DrawDoorPanel(rect);
			GUILayout.EndScrollView();
			GUILayout.EndVertical();

			if (cursorText != string.Empty)
			{
				Rect textRect = new Rect(currentEvent.mousePosition.x - 100, currentEvent.mousePosition.y, 200, 20);
				EditorGUI.LabelField(textRect, cursorText, partTextStyle);
				Repaint();
			}
		}

		private void DrawLines(Rect rect, float size, SO_EditorResources soer, Event currentEvent, int i, int j)
		{
			rect = new(j * size, i * size, size, size);
			rect.position += defaultRectPos;
			rect.position += new Vector2(j * soer.buttonSpacing.x, i * soer.buttonSpacing.y);

			if (scriptableObject.panel.LinesConfiguration[i].parts[j].partType != PartType.None)
			{
				if (GUI.Button(rect, GetIconByPartType(scriptableObject.panel.LinesConfiguration[i].parts[j].partType), buttonStyle))
				{
					if (currentEvent.button == 0)
					{
						partTypeWithCode = scriptableObject.panel.LinesConfiguration[i].parts[j];
						lineConfigurationWindow = EditorWindow.GetWindow<LineConfigurationWindow>(true);
						lineConfigurationWindow.partTypeWithCode = partTypeWithCode;
						lineConfigurationWindow.partTexture = GetIconByPartType(partTypeWithCode.partType);
						lineConfigurationWindow.pointTexture = pointTexture;
						lineConfigurationWindow.rowsAndColumns = new Vector2(3, 2);
						lineConfigurationWindow.Show(true);
					}
					else if (currentEvent.button == 1)
					{
						if (scriptableObject.panel.LinesConfiguration[i].parts[j].partType != PartType.None)
						{
							scriptableObject.panel.LinesConfiguration[i].parts[j].partType = PartType.None;
							scriptableObject.panel.LinesConfiguration[i].parts[j].code = string.Empty;
						}
					}
					currentEvent.Use();
					GUI.changed = true;

					EditorUtility.SetDirty(this);
					EditorUtility.SetDirty(scriptableObject);
					EditorUtility.SetDirty(scriptableObject.panel);
				}
				if (scriptableObject.panel.LinesConfiguration[i].parts[j].partType != PartType.None)
					GUI.Label(rect, scriptableObject.panel.LinesConfiguration[i].parts[j].code, partTextStyle);
			}
			else if (insert)
			{
				if (scriptableObject.panel.LinesConfiguration.Where(lc => lc.parts.Where(p => p.code == codeWindow.currentCode).Count() > 0).Count() == 0)
				{
					scriptableObject.panel.LinesConfiguration[i].parts[j].partType = PartType.Button;
					scriptableObject.panel.LinesConfiguration[i].parts[j].code = codeWindow.currentCode;
					currentSelectedPart = PartType.None;
					currentEvent.Use();
					GUI.changed = true;
					EditorUtility.SetDirty(this);
					EditorUtility.SetDirty(scriptableObject);
					EditorUtility.SetDirty(scriptableObject.panel);
					Repaint();
				}
				else
				{
					EditorUtility.DisplayDialog("Code", "Code already in use", "OK");
					codeWindow = EditorWindow.GetWindow<CodeWindow>(true);
					codeWindow.currentCode = currentCode;
					codeWindow.Show(true);
				}
				insert = false;
			}
			else if (drawInSpot)
			{
				GUI.DrawTexture(rect, GetIconByPartType(currentSelectedPart), ScaleMode.ScaleToFit);
				Repaint();
				drawInSpot = false;
			}
			else if (scriptableObject.panel.LinesConfiguration[i].parts.Count >= j + 1 && scriptableObject.panel.LinesConfiguration[i].parts[j + 1].partType != PartType.None)
			{
				scriptableObject.panel.LinesConfiguration[i].parts[j].partType = scriptableObject.panel.LinesConfiguration[i].parts[j + 1].partType;
				scriptableObject.panel.LinesConfiguration[i].parts[j].code = scriptableObject.panel.LinesConfiguration[i].parts[j + 1].code;
				scriptableObject.panel.LinesConfiguration[i].parts[j + 1].partType = PartType.None;
				scriptableObject.panel.LinesConfiguration[i].parts[j + 1].code = string.Empty;
				GUI.changed = true;
				EditorUtility.SetDirty(this);
				EditorUtility.SetDirty(scriptableObject);
				EditorUtility.SetDirty(scriptableObject.panel);
				Repaint();
			}
		}

		private void DrawDoorPanel(Rect rect)
		{
			GUILayout.Label(panelDoorTexture);
			DrawDoorPanelSlots(rect);
		}

		private void DrawDoorPanelSlots(Rect rect)
		{
			DrawDoorPanelAirSlot(rect);
		}

		private void DrawDoorPanelAirSlot(Rect rect)
		{
			GUILayout.Button(airOutletTexture, buttonStyle);
		}

		private void DrawFirstTexture(Rect rect, Event currentEvent, SO_EditorResources soer, int i)
		{
			if (scriptableObject.panel.LinesConfiguration.Where(lc => lc.parts.Where(p => p.code == $"59Q7{i}").Count() > 0).Count() == 0)
			{
				if (GUI.Button(rect, idkITexture, buttonStyle))
				{
					if (currentEvent.button == 1)
					{
						if (currentSelectedPart == PartType.Button)
							currentSelectedPart = PartType.None;
					}
					else if (currentEvent.button == 0)
					{
						currentSelectedPart = PartType.Button;
						currentCode = $"59Q7{i}";
						codeWindow = EditorWindow.GetWindow<CodeWindow>(true);
						codeWindow.currentCode = currentCode;
						codeWindow.Show(true);
						cursorText = string.Empty;
						selectedCoordinate = null;
					}
					currentEvent.Use();
					GUI.changed = true;
				}
			}
			else
				GUI.DrawTexture(rect, idkITexture, ScaleMode.ScaleToFit);
			GUI.Label(rect, $"59Q7{i}", partTextStyle);
		}

		private void DrawAirOutlet(Rect rect, Event currentEvent, SO_EditorResources soer)
		{
			if (GUILayout.Button(airOutletTexture, buttonStyle, GUILayout.Height(rect.size.y), GUILayout.Width(rect.size.x)))
			{
				currentSelectedPart = PartType.AirOutlet;
			}
		}

		private Texture2D GetIconByPartType(PartType partType)
		{
			switch (partType)
			{
				case PartType.Button:
				case PartType.Panel:
				case PartType.AirOutlet:
				case PartType.ExtractorFan:
				case PartType.PanelCommandBox:
				case PartType.Transformer:
				case PartType.Switch:
				case PartType.Handle:
					return idkITexture;
				case PartType.None:
				default:
					return buttonTexture;
			}
		}
	}

	public class CodeWindow : EditorWindow
	{
		public string currentCode = "";
		public bool hasClosed = true;

		private void OnGUI()
		{
			hasClosed = false;
			GUILayout.Label("Enter code for the button:");
			currentCode = GUILayout.TextField(currentCode);
			if (GUILayout.Button("OK"))
			{
				Close();
			}
		}

		private void OnDisable()
		{
			hasClosed = true;
		}
	}

	public class LineConfigurationWindow : EditorWindow
	{
		public PartTypeWithCode partTypeWithCode;
		public Texture2D partTexture;
		public Texture2D pointTexture;
		public Vector2 rowsAndColumns;

		private bool followCursor;

		private void OnEnable()
		{
			minSize = new Vector2(300, 300);
			maxSize = minSize;
			followCursor = PanelAssemblyActivityEditor.Instance.cursorText != string.Empty;
		}

		private void OnGUI()
		{
			GUI.DrawTexture(new Rect((minSize.x / 2) - (partTexture.width / 2), (minSize.y / 2) - (partTexture.height / 2), partTexture.width, partTexture.height), partTexture);
			for (int i = 0; i < rowsAndColumns.x; i++)
			{
				for (int j = 0; j < rowsAndColumns.y; j++)
				{
					if (GUI.Button(new Rect(SO_EditorResources.I.pointInitialPosition.x + (i * SO_EditorResources.I.pointOffset.x),
						SO_EditorResources.I.pointInitialPosition.y + (j * SO_EditorResources.I.pointOffset.y), SO_EditorResources.I.pointSize, SO_EditorResources.I.pointSize), pointTexture))
					{
						followCursor = true;
						PanelAssemblyActivityEditor.Instance.selectedCoordinate = new(i, j);
						PanelAssemblyActivityEditor.Instance.cursorText = $"{partTypeWithCode.code} - {partTypeWithCode.partType} - {j}/{i}";
					}
				}
			}
			if (followCursor)
			{
				Rect textRect = new Rect(Event.current.mousePosition.x - 100, Event.current.mousePosition.y, 200, 20);
				EditorGUI.LabelField(textRect, PanelAssemblyActivityEditor.Instance.cursorText, PanelAssemblyActivityEditor.Instance.partTextStyle);
				Repaint();
			}
		}
	}
#endif
}