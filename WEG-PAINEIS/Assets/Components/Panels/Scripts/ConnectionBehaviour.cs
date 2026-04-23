using UnityEngine;

namespace Components.Panels
{
	public class ConnectionBehaviour : MonoBehaviour
	{
		[SerializeField] private ConnectionType _connectionType;
		public ConnectionType connectionType => _connectionType;

		[SerializeField] private Vector3[] positionsOffset;

		public Vector3[] GetPositions()
		{
			Vector3[] positions = new Vector3[positionsOffset.Length];
			for (int i = 0; i < positionsOffset.Length; i++)
			{
				positions[i] = transform.position + positionsOffset[i];
			}
			return positions;
		}
	}
}