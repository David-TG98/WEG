using Components.AppManager;
using System;
using UnityEngine;

namespace TechDemo.EletricPanel
{

    public partial class ControllerInteractor : MonoBehaviour
    {
        [SerializeField] private Transform forwardT;
        [SerializeField] private LineRenderer lineRenderer;
        [SerializeField] private float rayLength;
        [SerializeField] private float lineOffset;
        [SerializeField] private InputConjunt[] inputConjuncts;
        [SerializeField] private InputConjunt[] gripClickConjuncts;

        private IHoverable HoveredComponent;
        private IInteractable HoveredInteractable;
        private IInteractable SelectedInteractable;

        public static event Action<IInteractable> OnSelectInteractable = delegate { };
        public static bool IsHoldingInteractableComponent { get; private set; }
        private LayerMask targetMask;

        #region delegates
        private void OnEnable()
        {
            InteractionModeController.OnChangeInteractionMode += InteractionModeController_OnChangeInteractionMode;
        }

        private void OnDisable()
        {
            InteractionModeController.OnChangeInteractionMode -= InteractionModeController_OnChangeInteractionMode;

            if (SelectedInteractable != null)
            {
                SelectedInteractable.OnRelease();
                SelectedInteractable = null;
                OnSelectInteractable?.Invoke(null);
                IsHoldingInteractableComponent = false;
            }

            if (HoveredComponent != null)
            {
                PointerExit();
            }
        }
        #endregion

        private void InteractionModeController_OnChangeInteractionMode(InteractionModeController.InteractionModeData ctx)
        {
            targetMask = ctx.mask;
            lineRenderer.colorGradient = ctx.raycastColor;
        }

        private void Update()
        {
            if (SelectedInteractable != null)
            {
                UpdateHeldObject();
            }
            else
            {
                UpdateRaycast();
            }
        }

        private void UpdateHeldObject()
        {
            lineRenderer.enabled = false;
            SelectedInteractable.UpdatePosition(forwardT);
            IsHoldingInteractableComponent = true;

            if (inputConjuncts.GetDown())
            {
                SelectedInteractable.OnRelease();
                SelectedInteractable = null;
                OnSelectInteractable?.Invoke(null);
                IsHoldingInteractableComponent = false;
            }
        }

        private void UpdateRaycast()
        {
            lineRenderer.enabled = true;
            IsHoldingInteractableComponent = false;

            GetCurrentInteractable();

            if (inputConjuncts.GetDown() && HoveredInteractable != null)
            {
                HoveredInteractable.OnInteract(forwardT);
                SelectedInteractable = HoveredInteractable;
                OnSelectInteractable?.Invoke(SelectedInteractable);
            }
        }

        private void GetCurrentInteractable()
        {
            Vector3 rayStart = forwardT.position + forwardT.forward * lineOffset;
            Vector3 rayDirection = forwardT.forward;

            lineRenderer.SetPosition(0, rayStart);

            var ray = new Ray(rayStart, rayDirection);
            bool hasHit = Physics.Raycast(ray, out RaycastHit hitInfo, rayLength, targetMask);

            if (hasHit && ActivityManagerPanelAssembly.ActivityIsRunning)
            {
                lineRenderer.SetPosition(1, hitInfo.point);
                HandleHoverableComponent(hitInfo);

                bool inputConsumed = HandleInputInteractions(hitInfo);
                if (!inputConsumed)
                {
                    HandleInteractableComponent(hitInfo);
                }
            }
            else
            {
                lineRenderer.SetPosition(1, rayStart + rayDirection * rayLength);
                ClearHover();
            }
        }

        private void HandleHoverableComponent(RaycastHit hit)
        {
            if (hit.collider.gameObject.TryGetComponentInParent(out IHoverable hoverable))
            {
                if (HoveredComponent == null)
                {
                    PointerEnter(hoverable);
                }
                else if (HoveredComponent != hoverable)
                {
                    HoveredComponent.OnHoverExit();
                    HoveredInteractable = null;
                    HoveredComponent = null;

                    PointerEnter(hoverable);
                }
                hoverable.OnHoverUpdate(hit);
            }
            else
            {
                ClearHover();
            }
        }

        private bool HandleInputInteractions(RaycastHit hit)
        {
            bool inputConsumed = false;

            if (hit.collider.gameObject.TryGetComponentInParent(out IClickableGrip clickableGrip))
            {
                if (gripClickConjuncts.GetDown())
                {
                    clickableGrip.OnGripClick();
                    inputConsumed = true;
                }
            }

            if (!inputConsumed && hit.collider.gameObject.TryGetComponentInParent(out IClickable clickable))
            {
                if (inputConjuncts.GetDown())
                {
                    clickable.OnClick();
                    inputConsumed = true;
                }
            }

            return inputConsumed;
        }

        private void HandleInteractableComponent(RaycastHit hit)
        {
            if (InteractionModeController.CurrentInteractionMode == InteractionModeController.InteractionMode.Wire)
                return;

            if (!hit.collider.gameObject.TryGetComponentInParent(out IInteractable interactable))
                return;

            if (HoveredInteractable == interactable)
                return;

            if (HoveredComponent != null)
            {
                HoveredComponent.OnHoverExit();
                HoveredComponent = null;
            }

            HoveredInteractable = null;

            if (interactable is IHoverable hoverable)
            {
                PointerEnter(hoverable);
            }
            else
            {
                HoveredInteractable = interactable;
            }
        }

        private void ClearHover()
        {
            if (HoveredComponent != null)
            {
                PointerExit();
            }
        }

        private void PointerEnter(IHoverable hoverable)
        {
            HoveredComponent = hoverable;
            HoveredComponent.OnHoverEnter();

            if (hoverable is IInteractable interactable)
            {
                HoveredInteractable = interactable;
            }
        }

        private void PointerExit()
        {
            HoveredComponent?.OnHoverExit();

            HoveredComponent = null;
            HoveredInteractable = null;
        }
    }
}