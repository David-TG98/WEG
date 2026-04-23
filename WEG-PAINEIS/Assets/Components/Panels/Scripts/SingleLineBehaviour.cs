using UnityEngine;

namespace Components.Panels
{
	public class SingleLineBehaviour : MonoBehaviour
	{
		[SerializeField] private LineRenderer firstLineRenderer;
		[SerializeField] private LineRenderer secondLineRenderer;

		private ConnectionBehaviour firstConnection;
		private ConnectionBehaviour lastConnection;
		private Transform grabbable;
		private bool isBeenHeld;

		public void TestConnectFirstSpot(ConnectionBehaviour connection)
		{
			firstConnection = connection;
		}

		public void StartConnection(ConnectionBehaviour connection, Transform grabbable)
		{
			firstConnection = connection;
			this.grabbable = grabbable;
			isBeenHeld = true;
			secondLineRenderer.gameObject.SetActive(false);
		}

		public void SetColors(Color32 color)
		{
			firstLineRenderer.startColor = color;
			firstLineRenderer.endColor = color;
			secondLineRenderer.startColor = color;
			secondLineRenderer.endColor = color;
		}

		public void TestConnectLastConnection(ConnectionBehaviour connection)
		{
			lastConnection = connection;
		}

		public void EndConnection(ConnectionBehaviour connection)
		{
			lastConnection = connection;
			grabbable = null;
			isBeenHeld = false;
			secondLineRenderer.gameObject.SetActive(true);
		}

		private void Update()
		{
			if (firstConnection == null)
				return;
			else if (isBeenHeld)
				UpdateForCableInHand();
			else
			{
				UpdateForCableFullConnected(firstConnection, firstLineRenderer);
				UpdateForCableFullConnected(lastConnection, secondLineRenderer);
			}
		}

		private void UpdateForCableInHand()
		{
			for (int i = 0; i < 2; i++)
			{
				firstLineRenderer.SetPosition(i, firstConnection.GetPositions()[i]);
			}
			if (firstLineRenderer.positionCount > 2)
			{
				for (int i = 2; i < firstLineRenderer.positionCount; i++)
				{
					firstLineRenderer.SetPosition(i, grabbable.position);
				}
			}
		}

		private void UpdateForCableFullConnected(ConnectionBehaviour connection, LineRenderer lineRenderer)
		{
			int index = 0;
			foreach (Vector3 pos in connection.GetPositions())
			{
				lineRenderer.SetPosition(index, pos);
				index++;
			}
			if (lineRenderer.positionCount > index)
			{
				for (int i = index; i < lineRenderer.positionCount; i++)
				{
					lineRenderer.SetPosition(i, connection.GetPositions()[^1]);
				}
			}
		}
	}
}