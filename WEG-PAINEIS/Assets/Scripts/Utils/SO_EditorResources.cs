using Components.Panels;
using UnityEngine;

//[CreateAssetMenu(menuName = "SO_EDITORRESOURCES")]
public class SO_EditorResources : SO_Singleton<SO_EditorResources>
{
	[Header("Parts dispenser")]
	public Vector2 partDispenserpositionOffset;
	public Vector2 minDistanceBetweenParts;

	[Header("Second Parts dispenser")]
	public Vector2 secondPartDispenserpositionOffset;
	public Vector2 secondMinDistanceBetweenParts;

	[Header("Button")]
	public int buttonSize;
	public Vector2 buttonSpacing;
	public Vector2 buttonOffset;

	[Header("Point")]
	public int pointSize;
	public Vector2 pointInitialPosition;
	public Vector2 pointOffset;

	[Header("Text")]
	public int fontSize;
	public Color fontColor;
	public TextAnchor alignment;

	/*[Header("Connector")]
    public float connectorSizeDiv = 2.5f;
    public Vector2 connectorOffsetLeft;
    public Vector2 connectorOffsetRight;
    public Vector2 connectorOffsetUp;
    public Vector2 connectorOffsetDown;

    [Header("Wire")]
    public Vector2 wire_size;
    public Vector2 wire_offset;
    public Vector2 wire_offsetUpper;
    public Vector2 wire_secondWireOffset;
    public Vector2 wire_secondWireOffsetUpper;
    public Vector2 wire_textOffset;
	public float wire_Rotation;*/

	[Header("Background")]
	public Vector2 back_offset;
	/*public Vector2 bigBack_size;
	public Vector2 smallBack_size;*/
	public Vector2 spaceBetweenRows;
	/*public Vector2 back_size6;
    public Vector2 back_size12;*/

#if UNITY_EDITOR
	private void OnValidate()
	{
		if (PanelAssemblyActivityEditor.Instance != null)
		{
			PanelAssemblyActivityEditor.Instance.Repaint();
		}
	}
#endif
}