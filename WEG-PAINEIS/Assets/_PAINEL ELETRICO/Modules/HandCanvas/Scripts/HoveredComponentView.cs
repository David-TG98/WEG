using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TechDemo.EletricPanel
{

    public class HoveredComponentView : MonoBehaviour
    {
        [SerializeField] private GameObject contentHolder;
        [SerializeField] private TextMeshProUGUI txt_hoveredComponent;
        [SerializeField] private RectTransform[] rectsToRebuild;

        public void OnHoverComponentEnter(string componentName)
        {
            txt_hoveredComponent.text = componentName;

            foreach (RectTransform t in rectsToRebuild)
                t.RebuildRect();
        }

        public void OnHoverComponentExit()
        {
            txt_hoveredComponent.text = string.Empty;

            foreach (RectTransform t in rectsToRebuild)
                t.RebuildRect();
        }

        public void SetContentActive(bool value)
        {
            //contentHolder.SetActive(value);
        }
    }
}