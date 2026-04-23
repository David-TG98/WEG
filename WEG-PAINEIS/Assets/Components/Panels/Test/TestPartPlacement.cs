using Components.Panels;
using UnityEngine;

public class TestPartPlacement : MonoBehaviour
{
	[SerializeField] private PanelBehaviour panelExample;
	[SerializeField] private PartBehaviour partExample;

	private void Start()
	{
		for (int i = 0; i < panelExample.PanelScriptableObject.RowQuantity; i++)
		{
			PartBehaviour pb = Instantiate(partExample, panelExample.initialLinePosition[0]);
			pb.transform.localPosition = pb.transform.localPosition + new Vector3(0, 0, (i + 1) * partExample.PartScriptableObject.rowYOffset);
		}
	}
}
