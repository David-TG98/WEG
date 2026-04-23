using UnityEngine;
using DG.Tweening;
namespace TechDemo.EletricPanel
{
    public class DoorRotation : MonoBehaviour
    {
        public bool blockInteractionIfClosed = true;
        [SerializeField] private Vector3 targetRotation;
        [SerializeField] private float duration = 1.5f;
        [SerializeField] private Ease ease = Ease.OutQuart;
        [SerializeField] private RotateMode rotateMode = RotateMode.Fast;

        private Tween _tween;
        private Vector3 defaultRotation;
        private bool isInTargetRotation = false;
        private bool canInteract = true;

        private void Start()
        {
            defaultRotation = transform.localEulerAngles;
        }

        public bool IsOpen()
        {
            return canInteract;
            //return !isInTargetRotation;
        }

        [Button("Toggle Rotation")]
        public void ToggleRotation()
        {
            if (PanelInteractableComponent.IsLinking)
                return;

            _tween?.Kill();
            canInteract = false;
            _tween = transform.DOLocalRotate(isInTargetRotation ? defaultRotation : targetRotation, duration, rotateMode).SetEase(ease).OnComplete(() => canInteract = true);

            isInTargetRotation = !isInTargetRotation;
        }
    }
}