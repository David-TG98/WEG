using UnityEngine;
using UnityEngine.UI;

namespace TechDemo.EletricPanel
{
    public class InteractionModeController : MonoBehaviour
    {
        public enum InteractionMode
        {
            Wire,
            Component
        }

        [System.Serializable]
        public struct InteractionModeData
        {
            public InteractionMode mode;
            public LayerMask mask;
            public Gradient raycastColor;
        }

        public static InteractionMode CurrentInteractionMode { get; private set; } = InteractionMode.Component;

        [SerializeField] private InputConjunt[] inputConjunt;
        [SerializeField] private InteractionModeData[] interactionModeDatas;

        public static event System.Action<InteractionModeData> OnChangeInteractionMode = delegate { };
        private int lenght;

        private void Start()
        {
            lenght = System.Enum.GetValues(typeof(InteractionMode)).Length;
            CurrentInteractionMode = InteractionMode.Component;
            OnChangeInteractionMode.Invoke(GetCurrentInteractionModeData());
        }

        private void Update()
        {
            if (ControllerInteractor.IsHoldingInteractableComponent)
                return;

            if (inputConjunt.GetDown())
            {
                ToggleInteractionMode();
            }
        }

        [Button("ToggleInteractionMode")]
        private void ToggleInteractionMode()
        {
            int cur = (int)CurrentInteractionMode;
            cur = cur + 1 >= lenght ? 0 : cur + 1;

            CurrentInteractionMode = (InteractionMode)cur;

            OnChangeInteractionMode?.Invoke(GetCurrentInteractionModeData());
        }

        private InteractionModeData GetCurrentInteractionModeData()
        {
            foreach (var imd in interactionModeDatas)
            {
                if (imd.mode == CurrentInteractionMode)
                    return imd;
            }

            return interactionModeDatas[0];
        }
    }
}