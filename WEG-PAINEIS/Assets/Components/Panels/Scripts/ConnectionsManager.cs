using System.Collections.Generic;
using UnityEngine;

namespace Components.Panels
{
	public enum ConnectionType
	{
		Energy,
		EnergyDoor,
		Command,
		CommandDoor,
		Grounding,
		GroudingEnd,
		HMI,
		HMIEnd,
	}

	public class ConnectionsManager : MonoBehaviour
	{
		[SerializeField] private SingleLineBehaviour singleLinePrefab;
		[SerializeField] private int startingPool;
		[SerializeField] private bool connectIfIncompatible;
		[SerializeField] private Color32/*[]*/ energyConnectionColor;
		[SerializeField] private Color32/*[]*/ commandConnectionColor;
		[SerializeField] private Color32/*[]*/ groundingConnectionColor;

		private List<SingleLineBehaviour> singleLines;
		private bool isConnecting;
		private ConnectionType currentConnectionType;
		private SingleLineBehaviour currentLine;

		private void Awake()
		{
			if (singleLines == null)
				singleLines = new();
			for (int i = 0; i < startingPool; i++)
			{
				singleLines.Add(Instantiate(singleLinePrefab));
				singleLines[i].gameObject.SetActive(false);
			}
		}

		public void Connect(/*Transform objectTransform*/ConnectionBehaviour connectionBehaviour, Transform grabbable)
		{
			if (!isConnecting)
			{
				currentConnectionType = connectionBehaviour.connectionType;
				currentLine = GetAvailableLine();
			}
			else if (!ValidateBothConnectionTypes(connectionBehaviour.connectionType) && !connectIfIncompatible)
			{
				currentConnectionType = connectionBehaviour.connectionType;
			}
			else
			{
				isConnecting = false;
				//currentLine.TestConnectLastConnection(objectTransform.position);
				currentLine.EndConnection(connectionBehaviour);
				currentLine = null;
				return;
			}
			//currentLine.TestConnectFirstSpot(objectTransform.position);
			currentLine.StartConnection(connectionBehaviour, grabbable);
			currentLine.SetColors(ColorsByType(currentConnectionType));
			isConnecting = true;
		}

		private bool ValidateBothConnectionTypes(ConnectionType connectionType)
		{
			switch (connectionType)
			{
				case ConnectionType.Energy:
					if (currentConnectionType == ConnectionType.EnergyDoor)
						return true;
					break;
				case ConnectionType.EnergyDoor:
					if (currentConnectionType == ConnectionType.Energy)
						return true;
					break;
				case ConnectionType.Command:
					if (currentConnectionType == ConnectionType.CommandDoor)
						return true;
					break;
				case ConnectionType.CommandDoor:
					if (currentConnectionType == ConnectionType.Command)
						return true;
					break;
				case ConnectionType.Grounding:
					if (currentConnectionType == ConnectionType.GroudingEnd)
						return true;
					break;
				case ConnectionType.GroudingEnd:
					if (currentConnectionType == ConnectionType.Grounding)
						return true;
					break;
				default:
					break;
			}
			return false;
		}

		private SingleLineBehaviour GetAvailableLine()
		{
			foreach (SingleLineBehaviour line in singleLines)
			{
				if (!line.gameObject.activeInHierarchy)
				{
					line.gameObject.SetActive(true);
					return line;
				}
			}
			SingleLineBehaviour newLine = Instantiate(singleLinePrefab);
			singleLines.Add(newLine);
			return newLine;
		}

		private Color32/*[]*/ ColorsByType(ConnectionType type)
		{
			return type switch
			{
				ConnectionType.Energy => energyConnectionColor,
				ConnectionType.EnergyDoor => energyConnectionColor,
				ConnectionType.Command => commandConnectionColor,
				ConnectionType.CommandDoor => commandConnectionColor,
				ConnectionType.Grounding => groundingConnectionColor,
				ConnectionType.GroudingEnd => groundingConnectionColor,
				_ => new Color32/*[1] { new*/(255, 255, 255, 255)/* }*/ // Default White
			};
		}
	}
}