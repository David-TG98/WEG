using System.Collections.Generic;
using UnityEngine;
using Wire.Soft;
namespace TechDemo.EletricPanel
{
    public static class ComponentPlacementTracker
    {
        private static readonly List<IComponentValidationBaseBehaviour> placedComponents = new List<IComponentValidationBaseBehaviour>();
        public static IComponentValidationBaseBehaviour LastPlacedComponent { get; private set; }

        private static int cableStep;
        private static InteractionModeController.InteractionMode currentInteractionMode = InteractionModeController.InteractionMode.Component;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void OnEnable()
        {
            InteractionModeController.OnChangeInteractionMode += InteractionModeController_OnChangeInteractionMode;
        }

        private static void InteractionModeController_OnChangeInteractionMode(InteractionModeController.InteractionModeData ctx)
        {
            currentInteractionMode = ctx.mode;
            if (LastPlacedComponent == null)
                return;

            if ((ctx.mode == InteractionModeController.InteractionMode.Component && LastPlacedComponent is not CableComponent)
                || ctx.mode == InteractionModeController.InteractionMode.Wire && LastPlacedComponent is CableComponent)
            {
                LastPlacedComponent.Activate();
                if (LastPlacedComponent is CableComponent && placedComponents.Count > 1)
                    placedComponents[^2].Activate();
            }
            else
            {
                LastPlacedComponent.Deactivate();
                if (LastPlacedComponent is CableComponent && placedComponents.Count > 1)
                    placedComponents[^2].Deactivate();
            }
        }

        public static void AddComponent(IComponentValidationBaseBehaviour component)
        {
            if (placedComponents.Contains(component))
                return;

            if (LastPlacedComponent != null && (component is not CableComponent || cableStep == 2 || cableStep == 0))
            {
                cableStep = 0;
                LastPlacedComponent.Deactivate();
                if (LastPlacedComponent is CableComponent)
                {
                    if (placedComponents.Count >= 2)
                        placedComponents[^2].Deactivate();
                }
            }

            placedComponents.Add(component);
            LastPlacedComponent = component;
            if (component is CableComponent)
            {
                cableStep++;
                return;
            }
            LastPlacedComponent.Activate();
        }

        public static void RemoveComponent(IComponentValidationBaseBehaviour component)
        {
            if (!placedComponents.Contains(component))
                return;

            placedComponents.Remove(component);

            if (LastPlacedComponent != null)
            {
                LastPlacedComponent.Deactivate();
            }

            if (placedComponents.Count == 0)
                return;

            LastPlacedComponent = placedComponents[^1];
            if ((currentInteractionMode == InteractionModeController.InteractionMode.Wire && LastPlacedComponent is not CableComponent)
                || (currentInteractionMode == InteractionModeController.InteractionMode.Component && LastPlacedComponent is CableComponent))
                return;
            LastPlacedComponent.Activate();
            if (LastPlacedComponent is CableComponent && placedComponents.Count > 1 && placedComponents[^2] is CableComponent)
                placedComponents[^2].Activate();

        }

        public static void UpdateLastComponentValidation()
        {
            if (LastPlacedComponent != null)
            {
                LastPlacedComponent.Activate();
                if (LastPlacedComponent is CableComponent && placedComponents.Count > 1)
                    placedComponents[^2].Activate();
            }
        }

        public static void ResetPlacedComponents()
        {
            placedComponents.Clear();
            LastPlacedComponent = null;
        }

        public static bool IsLastPlacedComponent(IComponentValidationBaseBehaviour component)
        {
            return LastPlacedComponent.Equals(component);
        }
    }
}