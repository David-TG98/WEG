using UnityEngine;

namespace TechDemo.EletricPanel
{
    public class InputRotation : MonoBehaviour
    {
        [Header("Rotation Settings")]
        [Tooltip("Speed of rotation")]
        public float rotationSpeed = 100f;

        [Header("Controller Selection")]
        [Tooltip("Which controller to use for rotation")]
        public OVRInput.Controller controller = OVRInput.Controller.RTouch;

        [Header("Rotation Axes")]
        [Tooltip("Use thumbstick horizontal axis for Y rotation")]
        public bool useHorizontalAxis = true;

        [Tooltip("Use thumbstick vertical axis for X rotation")]
        public bool useVerticalAxis = true;

        private void Update()
        {
            if (PanelInteractableComponent.IsLinking)
                return;

            Vector2 thumbstick = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, controller);

            float rotationX = 0f;
            float rotationY = 0f;

            if (useVerticalAxis)
            {
                rotationX = -thumbstick.y * rotationSpeed * Time.deltaTime;
            }

            if (useHorizontalAxis)
            {
                rotationY = thumbstick.x * rotationSpeed * Time.deltaTime;
            }

            transform.Rotate(rotationX, rotationY, 0f, Space.Self);
        }

        [Button("Reset Rotation")]
        public void ResetRotation()
        {
            transform.rotation = Quaternion.identity;
        }
    }
}