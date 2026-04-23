using UnityEngine;

namespace Components.Panels
{
	public class PartBehaviour : MonoBehaviour
	{
		[SerializeField] private PartScriptableObject _partScriptableObject;
		public PartScriptableObject PartScriptableObject => _partScriptableObject;
	}
}