using DG.Tweening;
using DG.Tweening.Core;
using DG.Tweening.Plugins.Options;
using System;
using System.Collections;
using UnityEngine;

namespace TechDemo.EletricPanel
{
    public class PanelInteractableComponent : MonoBehaviour, IInteractable
    {
        protected Sequence sequence;

        //protected Vector3 correctWorldPosition;
        protected Vector3 correctLocalPosition;
        private Vector3 defaultPosition;
        private Quaternion defaultRotation;

        private Transform defaultParent;
        protected OriginalComponent staticCloneObj;
        protected PanelInteractableOutlineView outlineView;
        protected static readonly RaycastHit[] hit = new RaycastHit[1];

        [field: SerializeField] public bool IsLinked { get; private set; }
        [field: SerializeField] public bool IsCorrect { get; protected set; }

        protected SO_InteractablesConfig Config => SO_ProjectConfig.I.defaultInteractablesConfig;

        private DoorRotation doorComponent;
        public event Action OnGrabComponent = delegate { };
        public static event Action<string> OnComponentHoverEnter = delegate { };
        public static event Action OnComponentHoverExit = delegate { };
        public static bool IsLinking = false;

        public bool CanInteract
        {
            get
            {
                if (doorComponent == null)
                    return true;

                if (doorComponent.blockInteractionIfClosed == false)
                    return true;

                return doorComponent.IsOpen();
            }
        }

        protected virtual void Start()
        {
            IsLinking = false;

            defaultPosition = transform.position;
            defaultRotation = transform.rotation;
            defaultParent = transform.parent;

            outlineView = gameObject.AddComponent<PanelInteractableOutlineView>();
        }

        public virtual void LinkToOriginal(OriginalComponent originalT)
        {
            this.staticCloneObj = originalT;

            //correctWorldPosition = originalT.transform.position;
            correctLocalPosition = staticCloneObj.transform.localPosition;
            originalT.gameObject.TryGetComponentInParent(out doorComponent);
        }

        public virtual void OnInteract(Transform pointer)
        {
            OnGrabComponent?.Invoke();

            sequence?.Kill();
            sequence = DOTween.Sequence();

            sequence.Append(MovementTween(pointer));
            sequence.Join(RotationTween());
            sequence.Play();

            ResetLinkConnections();
        }

        public void ResetLinkConnections()
        {
            IsLinking = false;
            IsLinked = false;
            IsCorrect = false;

            ComponentPlacementTracker.RemoveComponent(outlineView);
        }

        public virtual void OnRelease()
        {
            if (!CanInteract)
            {
                ReturnToDefaultPosition();
                return;
            }

            if (HasAnyPossibleNearPosition())
            {   //Peças que podem ser colocadas em lugares errados dão override neste método
                //Então todas que caem aqui são peças que só podem ser colocadas em uma única posição
                //Portanto, sempre corretas

                IsCorrect = true;
                LinkToPosition(true);
            }
            else
            {
                ReturnToDefaultPosition();
            }
        }

        public void ExternalReturnToDefaultPosition()
        {
            if (transform.parent != defaultParent)
                transform.parent = defaultParent;

            sequence?.Kill();
            sequence = DOTween.Sequence();

            sequence.Append(transform.DOMove(defaultPosition, Config.duration).SetEase(Config.ease));
            sequence.Join(transform.DORotateQuaternion(defaultRotation, Config.duration).SetEase(Config.ease));
            sequence.Play();
            //staticCloneObj.SetOutline(false);

            if (outlineView)
            {
                outlineView.Deactivate();
            }

            IsLinked = false;
            IsCorrect = false;
        }

        protected void ReturnToDefaultPosition()
        {
            if (transform.parent != defaultParent)
                transform.parent = defaultParent;

            sequence?.Kill();
            sequence = DOTween.Sequence();

            sequence.Append(transform.DOMove(defaultPosition, Config.duration).SetEase(Config.ease));
            sequence.Join(transform.DORotateQuaternion(defaultRotation, Config.duration).SetEase(Config.ease));
            sequence.Play();

            staticCloneObj.SetOutline(false);

            if (outlineView)
            {
                outlineView.Activate();
            }

            //outline.enabled = false;
            //outline.OutlineColor = Color.yellow;

            IsLinked = false;
            IsCorrect = false;
        }

        private TweenerCore<float, float, FloatOptions> MovementTween(Transform pointer)
        {
            float value = 0;
            float valueTo = 1;

            return DOTween.To(() => value, x => value = x, valueTo, Config.duration).OnUpdate(() =>
            {
                transform.position = Vector3.Lerp(transform.position, DesiredPos(pointer), value);

            }).SetEase(Config.ease);
        }

        private TweenerCore<float, float, FloatOptions> RotationTween()
        {
            float value = 0;
            float valueTo = 1;

            return DOTween.To(() => value, x => value = x, valueTo, Config.duration).OnUpdate(() =>
            {
                transform.rotation = Quaternion.Slerp(transform.rotation, staticCloneObj.transform.rotation, value);

            }).SetEase(Config.ease);
        }

        public void OnHoverEnter()
        {
            if (ValidateManager.IsInValidation)
            {
                ValidateManager.IsInValidation = false;
                ValidateManager.ResetValidation();
            }

            //if (InteractionModeController.CurrentInteractionMode != InteractionModeController.InteractionMode.Component || IsLinked)
            //          return;

            OnComponentHoverEnter?.Invoke(gameObject.name);

            if (IsLinked && ComponentPlacementTracker.IsLastPlacedComponent(outlineView))
                return;

            if (outlineView)
            {
                outlineView.Activate();
                outlineView.Neutralize();
            }
        }

        public void OnHoverExit()
        {
            OnComponentHoverExit?.Invoke();

            if (IsLinked && ComponentPlacementTracker.IsLastPlacedComponent(outlineView))
                return;

            if (outlineView)
            {
                outlineView.Deactivate();
            }
        }

        public void OnHoverUpdate(RaycastHit raycastHit) { }

        public virtual void UpdatePosition(Transform pointer)
        {
            if (sequence != null && sequence.IsActive() && sequence.IsPlaying())
                return;

            transform.SetPositionAndRotation(DesiredPos(pointer), staticCloneObj.transform.rotation);

            if (IsInCorrectPosition())
            {
                IsCorrect = true;
                outlineView.Activate();
                staticCloneObj.SetOutline(true);
            }
            else
            {
                IsCorrect = false;
                outlineView.Deactivate();
                staticCloneObj.SetOutline(false);
            }
        }

        public void ActivateOutline()
        {
            outlineView.Activate();
        }

        public void DeactivateOutline()
        {
            outlineView.Deactivate();
        }

        public bool IsInCorrectPosition()
        {
            if (!CanInteract)
                return false;

            return Vector3.Distance(transform.position, staticCloneObj.transform.position) < Config.detectionRange;
        }

        protected bool HasAnyPossibleNearPosition()
        {
            if (!CanInteract)
                return false;

            return Vector3.Distance(transform.position, staticCloneObj.transform.position) < Config.detectionRange;
        }

        protected Vector3 DesiredPos(Transform pointer)
        {
            return pointer.position + Config.forwardDistance * transform.GetCombinedBounds().extents.magnitude * pointer.forward;
        }

        private void OnObjectIsPlaced()
        {
            IsLinked = true;
            staticCloneObj.SetOutline(false);

            ComponentPlacementTracker.AddComponent(outlineView);

            sequence?.Kill();
            sequence = DOTween.Sequence();

            StartCoroutine(IsBeeingLinked());
        }

        protected void LinkToPosition(bool correctPosition)
        {
            OnObjectIsPlaced();

            {
                transform.parent = staticCloneObj.transform.parent;
                //var destinationPos = correctPosition ? correctWorldPosition : staticCloneObj.transform.position;
                var destinationPos = staticCloneObj.transform.position;

                sequence.Append(transform.DOMove(destinationPos, Config.duration).SetEase(Config.ease));
                sequence.Append(transform.DORotateQuaternion(staticCloneObj.transform.rotation, Config.duration).SetEase(Config.ease));
            }

        }

        protected void LinkToTransform(Transform otherTransform)
        {
            OnObjectIsPlaced();

            {
                transform.parent = otherTransform.parent;
                var destinationPos = otherTransform.position;

                sequence.Append(transform.DOMove(destinationPos, Config.duration).SetEase(Config.ease));
                sequence.Append(transform.DORotateQuaternion(staticCloneObj.transform.rotation, Config.duration).SetEase(Config.ease));
            }
        }

        private IEnumerator IsBeeingLinked()
        {
            IsLinking = true;
            yield return new WaitForSeconds(1.1f);
            IsLinking = false;
        }
    }
}