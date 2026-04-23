using UnityEngine;

namespace TechDemo.EletricPanel
{

    public class UILensController : MonoBehaviour, IHoverable
    {
        [SerializeField] private InputConjunt[] input_triggerRaycast;
        [SerializeField] private UILensView lensView;
        [SerializeField] private float magnitude;
        private bool isPressed;

        public void OnHoverEnter()
        {
            lensView.IncreaseSize();
        }

        public void OnHoverExit()
        {
            lensView.DecreaseSize();
        }

        public void OnHoverUpdate(RaycastHit raycastHit)
        {
            if (!isPressed)
                return;

            lensView.UpdatePosition(raycastHit.point);
        }

        private void Update()
        {
            isPressed = input_triggerRaycast.Get();

            if (isPressed)
                return;

            Vector2 axisInput = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.Touch);
            lensView.IncreasePosition(axisInput, magnitude);
        }
    }
}