using Components.Panels;
using UnityEngine;

public class TestConnection : MonoBehaviour
{
	[SerializeField] private ConnectionBehaviour firstConnectionBehaviour;
	[SerializeField] private ConnectionBehaviour secondConnectionBehaviour;
	[SerializeField] private ConnectionsManager connectionsManager;
	[SerializeField] private Transform grabbable;

	[ContextMenu("TestConnection")]
	private void TestConnectionOne()
	{
		connectionsManager.Connect(firstConnectionBehaviour, grabbable);
	}

	[ContextMenu("TestEndConnection")]
	private void TestConnectionOneEnd()
	{
		connectionsManager.Connect(secondConnectionBehaviour, grabbable);
	}
}
