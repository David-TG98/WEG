using UnityEngine;
using UnityEngine.Events;

namespace TechDemo.EletricPanel
{

    public class ToggleClickable : MonoBehaviour, IClickable
    {
        private bool IsOn = true;

        [SerializeField] private UnityEvent OnToggleOn;
        [SerializeField] private UnityEvent OnToggleOff;
        [SerializeField] private UnityEvent OnHoverEnterEvent;
        [SerializeField] private UnityEvent OnHoverExitEvent;

        public void OnClick()
        {
            IsOn = !IsOn;
            if (IsOn)
            {
                OnToggleOn?.Invoke();
            }
            else
            {
                OnToggleOff?.Invoke();
            }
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