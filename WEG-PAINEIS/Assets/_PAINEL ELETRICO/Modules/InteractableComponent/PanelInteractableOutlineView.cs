using UnityEngine;

namespace TechDemo.EletricPanel
{

    public class PanelInteractableOutlineView : MonoBehaviour, IComponentValidationBaseBehaviour
    {
        private Outline outline;
        private PanelInteractableComponent panelInteractableComponent;
        private bool init;

        private bool IsPracticeMode => ActivitySpawnerController_EletricPanel.CurrentActivityMode == ActivityMode.Practice;
        private bool IsCorrect => panelInteractableComponent.IsCorrect;

        private void Init()
        {
            if (init)
                return;

            panelInteractableComponent = GetComponent<PanelInteractableComponent>();
            outline = gameObject.AddComponent<Outline>();

            init = true;
        }

        public void Deactivate()
        {
            Init();

            if (outline)
                outline.enabled = false;
        }

        public void Activate()
        {
            Init();

            if (outline)
                outline.enabled = true;

            if (IsPracticeMode)
            {
                outline.OutlineColor = IsCorrect ? Color.green : Color.red;
                return;
            }

            Neutralize();
        }

        public void Neutralize()
        {
            if (outline)
                outline.OutlineColor = Color.white;
        }
    }
}