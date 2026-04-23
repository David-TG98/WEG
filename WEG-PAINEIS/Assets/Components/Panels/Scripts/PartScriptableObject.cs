using UnityEngine;

namespace Components.Panels
{
	public abstract class PartScriptableObject : ScriptableObject
	{
		public string partName;
		public Sprite thumbnail;
		public float rowYOffset;
		public PartType partType;
	}

	public enum PartType
	{
		Button,
		Panel,
		AirOutlet,
		ExtractorFan,
		PanelCommandBox,
		Transformer,
		Switch,
		Handle,
		None,
	}
}