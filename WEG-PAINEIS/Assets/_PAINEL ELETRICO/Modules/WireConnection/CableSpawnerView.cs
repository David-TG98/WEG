using TMPro;
using UnityEngine;

namespace TechDemo.EletricPanel
{
    public class CableSpawnerView : MonoBehaviour
    {
        [SerializeField] private MeshRenderer meshRenderer;

        private void OnEnable()
        {
            InteractionModeController.OnChangeInteractionMode += InteractionModeController_OnChangeInteractionMode;

            meshRenderer.enabled = InteractionModeController.CurrentInteractionMode == InteractionModeController.InteractionMode.Wire;
        }

        private void OnDisable()
        {
            InteractionModeController.OnChangeInteractionMode -= InteractionModeController_OnChangeInteractionMode;
        }

        private void InteractionModeController_OnChangeInteractionMode(InteractionModeController.InteractionModeData ctx)
        {
            bool isWireMode = ctx.mode == InteractionModeController.InteractionMode.Wire;

            meshRenderer.enabled = isWireMode;
        }
    }
}