using System;
using UnityEngine;
using UnityEngine.UI;
namespace TechDemo.EletricPanel
{
    public class InteractionModeOptionView : MonoBehaviour
    {
        [Serializable]
        private struct SelectedModeViewData
        {
            public InteractionModeController.InteractionMode interactionMode;
            public Sprite icon;
        }

        [SerializeField] private Image image;
        [SerializeField] private SelectedModeViewData[] selectedModes;

        private void OnEnable()
        {
            InteractionModeController.OnChangeInteractionMode += InteractionModeController_OnChangeInteractionMode;
        }

        private void OnDisable()
        {
            InteractionModeController.OnChangeInteractionMode -= InteractionModeController_OnChangeInteractionMode;
        }

        private void InteractionModeController_OnChangeInteractionMode(InteractionModeController.InteractionModeData ctx)
        {
            foreach (var item in selectedModes)
            {
                if (item.interactionMode != ctx.mode)
                    continue;

                image.sprite = item.icon;
                break;
            }
        }
    }
}