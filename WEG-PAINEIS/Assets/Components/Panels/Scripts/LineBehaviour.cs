using UnityEngine;

namespace Components.Panels
{
	[RequireComponent(typeof(Outline)), RequireComponent(typeof(Collider))]
	public class LineBehaviour : MonoBehaviour
	{
		[SerializeField] private PanelBehaviour panelBehaviour;

		private Outline outline;
		private Collider _collider;
		public Collider Collider => _collider;

		private void Awake()
		{
			outline = GetComponent<Outline>();
			_collider = GetComponent<Collider>();
			SetOutline(false);
		}

		public void ProjectModel(GameObject model)
		{
			
		}

		public void SetOutline(bool value)
		{
			outline.enabled = value;
		}
	}
}