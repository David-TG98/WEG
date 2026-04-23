using UnityEngine;
using UnityEngine.Events;

namespace TechDemo.EletricPanel
{

    public class GenericClickable : MonoBehaviour, IClickable
    {
        [SerializeField] private UnityEvent OnClickEvent;
        [SerializeField] private UnityEvent OnHoverEnterEvent;
        [SerializeField] private UnityEvent OnHoverExitEvent;

        private void Start()
        {
            OnHoverExit();
        }
        public void OnClick()
        {
            OnClickEvent?.Invoke();
        }

        public void OnHoverEnter()
        {
            OnHoverEnterEvent?.Invoke();
        }

        public void OnHoverExit()
        {
            OnHoverExitEvent?.Invoke();
        }
        public void OnHoverUpdate(RaycastHit raycastHit) { }
    }
}