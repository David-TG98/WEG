using System;
using System.Collections.Generic;
using UnityEngine;

namespace Components.Panels
{
	[CreateAssetMenu(fileName = "Panel_ScriptableObject", menuName = "ScriptableObjects/Panel"), Serializable]
	public class PanelScriptableObject : ScriptableObject
	{
		[SerializeField] private Sprite _thumbnail;
		public Sprite Thumbnail => _thumbnail;

		[SerializeField] private PanelType _panelType;
		public PanelType PanelType => _panelType;
		[SerializeField] private List<LineConfiguration> _linesConfiguration = new();
		public List<LineConfiguration> LinesConfiguration => _linesConfiguration;
		[SerializeField] private int _rowQuantity;
		public int RowQuantity => _rowQuantity;
	}

	public enum PanelType
	{
		Small,
		Large
	}

	[Serializable]
	public class LineConfiguration
	{
		public int lineOrder;
		public float height;
		[HideInInspector] public List<PartTypeWithCode> parts = new();
	}

	[Serializable]
	public class PartTypeWithCode
	{
		public string code;
		public PartType partType;

		public PartTypeWithCode(string code, PartType partType)
		{
			this.code = code;
			this.partType = partType;
		}
	}
}