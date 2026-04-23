using UnityEngine;

namespace TechDemo.EletricPanel
{

    public class HoveredComponentController : MonoBehaviour
    {
        [SerializeField] private HoveredComponentView view;

        private void OnEnable()
        {
            PanelInteractableComponent.OnComponentHoverEnter += PanelInteractableComponent_OnComponentHoverEnter;
            PanelInteractableComponent.OnComponentHoverExit += PanelInteractableComponent_OnComponentHoverExit;
            ControllerInteractor.OnSelectInteractable += ControllerInteractor_OnSelectInteractable;
            CableSpawner.OnHoverEnterEvent += PanelInteractableComponent_OnComponentHoverEnter;
            CableSpawner.OnHoverExitEvent += PanelInteractableComponent_OnComponentHoverExit;

            view.OnHoverComponentExit();
        }

        private void OnDisable()
        {
            PanelInteractableComponent.OnComponentHoverEnter -= PanelInteractableComponent_OnComponentHoverEnter;
            PanelInteractableComponent.OnComponentHoverExit -= PanelInteractableComponent_OnComponentHoverExit;
            ControllerInteractor.OnSelectInteractable -= ControllerInteractor_OnSelectInteractable;
            CableSpawner.OnHoverEnterEvent -= PanelInteractableComponent_OnComponentHoverEnter;
            CableSpawner.OnHoverExitEvent -= PanelInteractableComponent_OnComponentHoverExit;
        }

        private void ControllerInteractor_OnSelectInteractable(IInteractable ctx)
        {
            view.SetContentActive(ctx == null);
        }

        private void PanelInteractableComponent_OnComponentHoverExit()
        {
            view.OnHoverComponentExit();
        }

        private void PanelInteractableComponent_OnComponentHoverEnter(string componentName)
        {
            view.OnHoverComponentEnter(componentName);
        }
    }
}